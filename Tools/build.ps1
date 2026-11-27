<#
.SYNOPSIS
  Build Lantern and install it into the game's Mods folder.

.DESCRIPTION
  Lantern is a framework with an optional example chapter. This script assembles
  both into one deployable mod folder:

      your Content/ + Localization/ + Textures/     (always)
      Samples/Undercroft/...                        (unless -NoSample)

  Build modes

      build.ps1                  framework + example chapter (default, for testing)
      build.ps1 -NoSample        framework only, zero content: start your own pack
      build.ps1 -NoDeploy        compile + verify, do not touch Mods\
      build.ps1 -SkipVerify      skip the content parse gate

  Why assembly happens here: the game loads one Localization file per locale and
  overwrites rather than merges, so the two packs' CSVs are concatenated (example
  first, yours last: your keys win). Textures are copied in the same order.

.NOTES
  Run from anywhere; paths resolve relative to this script.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$NoDeploy,
    [switch]$NoSample,
    [switch]$SkipVerify
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot          # _dev\Nikke
$gameRoot = Resolve-Path (Join-Path $projectRoot '..')
$project = Join-Path $projectRoot 'Nikke.csproj'
$modsRoot = Join-Path $gameRoot 'Mods'
$target = Join-Path $modsRoot 'Nikke'
$sampleRoot = Join-Path $projectRoot 'Samples\Undercroft'
$hasSample = Test-Path (Join-Path $sampleRoot 'Content')
$includeSample = (-not $NoSample) -and $hasSample
$contentFiles = @(Get-ChildItem (Join-Path $projectRoot 'Content') -Recurse -Filter *.json -ErrorAction SilentlyContinue).Count

Write-Host "== Nikke ==" -ForegroundColor Cyan
Write-Host "project : $project"
Write-Host ("content : {0}" -f $(if ($includeSample) { 'framework + Samples\Undercroft' } else { "framework only ($contentFiles content file(s))" }))

# --- build -----------------------------------------------------------------
$buildArgs = @($project, '-c', $Configuration, '--nologo', '-v', 'minimal')
if (-not $includeSample) { $buildArgs += '-p:IncludeSample=false' }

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
    if (-not $includeSample -and $contentFiles -eq 0) {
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

# --- textures: sample first, yours second (same name -> yours wins) --------
$targetTextures = Join-Path $target 'Textures'
if (Test-Path $targetTextures) { Remove-Item $targetTextures -Recurse -Force }
New-Item -ItemType Directory -Force $targetTextures | Out-Null

$textureRoots = @()
if ($includeSample) { $textureRoots += (Join-Path $sampleRoot 'Textures') }
$textureRoots += (Join-Path $projectRoot 'Textures')

foreach ($root in $textureRoots) {
    if (-not (Test-Path $root)) { continue }

    # Copy only art. Authoring notes (README.md) must not end up in the deployed mod.
    Get-ChildItem $root -Recurse -File -Include *.png, *.jpg |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        ForEach-Object {
            $relative = $_.FullName.Substring($root.Length).TrimStart('\')
            $destination = Join-Path $targetTextures $relative
            New-Item -ItemType Directory -Force (Split-Path $destination) | Out-Null
            Copy-Item $_.FullName $destination -Force
        }
}
Write-Host ("textures: {0} root(s)" -f $textureRoots.Count)

# --- localization: concatenate per locale, example first, yours last ------
$targetLoc = Join-Path $target 'Localization'
if (Test-Path $targetLoc) { Remove-Item $targetLoc -Recurse -Force }
New-Item -ItemType Directory -Force $targetLoc | Out-Null

$locales = @{}
$locRoots = @()
if ($includeSample) { $locRoots += (Join-Path $sampleRoot 'Localization') }
$locRoots += (Join-Path $projectRoot 'Localization')

foreach ($root in $locRoots) {
    if (-not (Test-Path $root)) { continue }
    foreach ($file in Get-ChildItem $root -Filter '*.csv') {
        if (-not $locales.ContainsKey($file.BaseName)) { $locales[$file.BaseName] = @() }
        $locales[$file.BaseName] += $file.FullName
    }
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