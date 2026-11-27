<#
.SYNOPSIS
  Produce a clean, upload-ready folder and zip for Steam Workshop.

.DESCRIPTION
  A Workshop item is the CONTENTS of the mod folder, not the source tree. This
  script builds (which assembles your content + the optional example pack) and
  then stages exactly what was deployed to Mods\Lantern.

  Packaging from the deployed folder is deliberate: localization merging and
  texture precedence happen during deploy, so staging from source would produce a
  package that differs from what you tested.

      powershell -ExecutionPolicy Bypass -File Tools\package.ps1
      powershell -ExecutionPolicy Bypass -File Tools\package.ps1 -NoSample
#>
[CmdletBinding()]
param(
    [string]$Version,
    [switch]$NoSample
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$projectRoot = Split-Path -Parent $PSScriptRoot
$gameRoot = Resolve-Path (Join-Path $projectRoot '..')
$deployed = Join-Path $gameRoot 'Mods\Nikke'
$distRoot = Join-Path $projectRoot 'dist'
$stage = Join-Path $distRoot 'Nikke'

Write-Host "== packaging Nikke ==" -ForegroundColor Cyan

$buildArgs = @{ Configuration = 'Release' }
if ($NoSample) { $buildArgs['NoSample'] = $true }
& (Join-Path $PSScriptRoot 'build.ps1') @buildArgs
if ($LASTEXITCODE -ne 0) { throw "build failed" }

# If the game was running, build.ps1 skips deploy and Mods\Lantern is stale.
$built = Join-Path $projectRoot 'bin\Release\Nikke.dll'
$shipped = Join-Path $deployed 'Nikke.dll'
if (-not (Test-Path $shipped)) { throw "nothing deployed at $deployed" }

$builtHash = (Get-FileHash $built -Algorithm SHA256).Hash
$shippedHash = (Get-FileHash $shipped -Algorithm SHA256).Hash
if ($builtHash -ne $shippedHash) {
    throw "deploy was skipped (game running?). Close Probably Stolen and rerun packaging."
}

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null

Copy-Item (Join-Path $deployed '*') $stage -Recurse -Force

# --- sanity checks ---------------------------------------------------------
$manifest = [xml](Get-Content (Join-Path $stage 'manifest.xml') -Raw)
$declared = $manifest.Manifest.Assemblies.Assembly
if ($declared -ne 'Nikke.dll') { throw "manifest lists '$declared', expected Nikke.dll" }

$localeCount = @(Get-ChildItem (Join-Path $stage 'Localization') -Filter *.csv -ErrorAction SilentlyContinue).Count
$textureCount = @(Get-ChildItem (Join-Path $stage 'Textures') -Include *.png,*.jpg -Recurse -ErrorAction SilentlyContinue).Count
Write-Host "locales  : $localeCount file(s)"
Write-Host "textures : $textureCount file(s)"

if (-not $Version) { $Version = $manifest.Manifest.ModVersion }

$zip = Join-Path $distRoot ("Nikke-{0}.zip" -f $Version)
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal

$size = [math]::Round((Get-Item $zip).Length / 1KB, 1)
Write-Host "package  : $zip ($size KB)" -ForegroundColor Green
Write-Host "upload   : the CONTENTS of $stage into the Workshop item."