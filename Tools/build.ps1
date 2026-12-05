<#
.SYNOPSIS
  Build Nikke and install it into the game's Mods folder.

.DESCRIPTION
  Compiles the framework, gates the build on a real content parse, then assembles
  one deployable mod folder:

      your Content/ + Localization/ + Textures/

  Build modes

      build.ps1                  compile + verify + deploy (normal loop)
      build.ps1 -NoDeploy        compile + verify, do not touch Mods\
      build.ps1 -SkipVerify      skip the content parse gate

  Why assembly happens here: the game loads one Localization file per locale and
  overwrites rather than merges, so each locale's CSVs are concatenated (yours
  last: your keys win). Textures are copied from Textures/ with their sub-paths.

.NOTES
  Run from anywhere; paths resolve relative to this script.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$NoDeploy,
    [switch]$SkipVerify
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot          # Nikke_mod
$gameRoot = Resolve-Path (Join-Path $projectRoot '..')
$project = Join-Path $projectRoot 'Nikke.csproj'
$modsRoot = Join-Path $gameRoot 'Mods'
$target = Join-Path $modsRoot 'Nikke'
$contentFiles = @(Get-ChildItem (Join-Path $projectRoot 'Content') -Recurse -Filter *.json -ErrorAction SilentlyContinue).Count

Write-Host "== Nikke ==" -ForegroundColor Cyan
Write-Host "project : $project"
Write-Host ("content : {0} content file(s)" -f $contentFiles)

# --- build -----------------------------------------------------------------
$buildArgs = @($project, '-c', $Configuration, '--nologo', '-v', 'minimal')

& dotnet build @buildArgs
if ($LASTEXITCODE -ne 0) { throw "build failed (exit $LASTEXITCODE)" }

$dll = Join-Path $projectRoot "bin\$Configuration\Nikke.dll"
if (-not (Test-Path $dll)) { throw "expected build output not found: $dll" }

# --- verify embedded content ------------------------------------------------
# Parses the built assembly with the mod's own loader, so a schema mistake fails
# the build instead of showing up as "0 items" in game.
if (-not $SkipVerify) {
    # Named parameters must be splatted from a hashtable; an array would pass
    # them positionally and fail to bind.
    if ($contentFiles -eq 0) {
        & (Join-Path $PSScriptRoot 'verify.ps1') -Dll $dll -AllowEmpty
    }
    else {
        & (Join-Path $PSScriptRoot 'verify.ps1') -Dll $dll
    }
    if ($LASTEXITCODE -ne 0) {
        throw "content verification failed - see the parse errors above (use -SkipVerify to bypass)"
    }
}

if ($NoDeploy) {
    Write-Host "built  : $dll" -ForegroundColor Green
    return
}

# --- deploy ----------------------------------------------------------------
# Only touch what this mod owns. Never delete the Mods folder itself: other mods
# and the player's enabled/order files live there.
New-Item -ItemType Directory -Force $target | Out-Null

# Windows keeps a loaded assembly mapped; deploying mid-game is not a failure.
try {
    Copy-Item $dll (Join-Path $target 'Nikke.dll') -Force
}
catch [System.IO.IOException] {
    Write-Host ""
    Write-Host "build OK, deploy SKIPPED: Mods\Nikke\Nikke.dll is in use." -ForegroundColor Yellow
    Write-Host "Close Probably Stolen completely, then rerun this script." -ForegroundColor Yellow
    Write-Host "built  : $dll" -ForegroundColor Green
    return
}

Copy-Item (Join-Path $projectRoot 'manifest.xml') (Join-Path $target 'manifest.xml') -Force
foreach ($extra in @('README.md', 'CHANGELOG.md', 'preview.png')) {
    $source = Join-Path $projectRoot $extra
    if (Test-Path $source) { Copy-Item $source (Join-Path $target $extra) -Force }
}

# --- textures --------------------------------------------------------------
$targetTextures = Join-Path $target 'Textures'
if (Test-Path $targetTextures) { Remove-Item $targetTextures -Recurse -Force }
New-Item -ItemType Directory -Force $targetTextures | Out-Null

$texRoot = Join-Path $projectRoot 'Textures'

if (Test-Path $texRoot) {
    # Source art is organised into category folders (Textures/Items/nk_material/...),
    # but the game only scans the TOP LEVEL of Textures/Items and Textures/Paper.
    # Flatten each top-level group on deploy: category folders stay in the repo,
    # the deployed mod stays engine-compatible.
    $seen = @{}
    foreach ($group in Get-ChildItem $texRoot -Directory) {
        $destDir = Join-Path $targetTextures $group.Name
        foreach ($file in Get-ChildItem $group.FullName -Recurse -File -Include *.png, *.jpg) {
            $key = $group.Name + '/' + $file.Name
            if ($seen.ContainsKey($key)) {
                throw "duplicate texture key '$key' (same file name in two category folders)"
            }
            $seen[$key] = $true

            New-Item -ItemType Directory -Force $destDir | Out-Null
            Copy-Item $file.FullName (Join-Path $destDir $file.Name) -Force
        }
    }
}

# --- localization: concatenate per locale ---------------------------------
$targetLoc = Join-Path $target 'Localization'
if (Test-Path $targetLoc) { Remove-Item $targetLoc -Recurse -Force }
New-Item -ItemType Directory -Force $targetLoc | Out-Null

$locales = @{}

foreach ($file in Get-ChildItem (Join-Path $projectRoot 'Localization') -Filter '*.csv') {
    if (-not $locales.ContainsKey($file.BaseName)) { $locales[$file.BaseName] = @() }
    $locales[$file.BaseName] += $file.FullName
}

# A Chinese install reports the short code "zh" while translations are authored
# as "zh-Hans": ship both so a missing short code can never fall back to English.
if ($locales.ContainsKey('zh-Hans') -and -not $locales.ContainsKey('zh')) {
    $locales['zh'] = $locales['zh-Hans']
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
foreach ($locale in $locales.Keys) {
    $lines = @()
    foreach ($path in $locales[$locale]) { $lines += [IO.File]::ReadAllLines($path, [Text.Encoding]::UTF8) }
    [IO.File]::WriteAllLines((Join-Path $targetLoc ($locale + '.csv')), $lines, $utf8)
}
Write-Host ("locales : {0} file(s)" -f $locales.Count)

Write-Host "deployed: $target" -ForegroundColor Green
Write-Host "restart the game (or re-enable the mod) to load the new build."