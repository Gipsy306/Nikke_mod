<#
.SYNOPSIS
  Snapshot the Nikke working tree into _dev\_archive\ as a timestamped zip.

.DESCRIPTION
  This is the "archive" step: a self-contained copy of everything needed to resume
  or roll back, without dragging build output along.

      powershell -ExecutionPolicy Bypass -File Tools\archive.ps1
      powershell -ExecutionPolicy Bypass -File Tools\archive.ps1 -Note "before visitor rework"

  Included: Source, Content, Localization, Textures, Docs, Tools, manifest, csproj,
            README, CHANGELOG, PROJECT-STATE, preview.png, and the optional
            _dev\Nikke.Patches companion project.
  Excluded: bin, obj, dist (rebuildable), and _dev\_archive itself.

  The zip name carries the manifest version and a timestamp, so repeated runs never
  overwrite an earlier snapshot.
#>
[CmdletBinding()]
param(
    [string]$Note
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$projectRoot = Split-Path -Parent $PSScriptRoot                 # Nikke_mod (repo root)
$gameRoot = Split-Path -Parent $projectRoot                     # game root
$archiveRoot = Join-Path $gameRoot '_dev\_archive'
$patchesRoot = Join-Path $projectRoot 'Patches'

$manifest = [xml](Get-Content (Join-Path $projectRoot 'manifest.xml') -Raw)
$version = $manifest.Manifest.ModVersion
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$safeNote = if ($Note) { '-' + ($Note -replace '[^\w\-]', '_') } else { '' }
$zip = Join-Path $archiveRoot ("Nikke-{0}-{1}{2}.zip" -f $version, $stamp, $safeNote)

New-Item -ItemType Directory -Force $archiveRoot | Out-Null

# --- stage ---------------------------------------------------------------
$stage = Join-Path $archiveRoot ("_stage-" + $stamp)
$stageMod = Join-Path $stage 'Nikke'
New-Item -ItemType Directory -Force $stageMod | Out-Null

$items = @(
    'Source', 'Content', 'Templates', 'Localization', 'Textures',
    'Docs', 'Tools', 'Patches', 'manifest.xml', 'Nikke.csproj', 'README.md', 'CHANGELOG.md',
    'PROJECT-STATE.md', 'preview.png'
)

foreach ($item in $items) {
    $source = Join-Path $projectRoot $item
    if (-not (Test-Path $source)) { continue }
    Copy-Item $source $stageMod -Recurse -Force
}

# Never archive build output: it is large and reproducible. Tools\ContentProbe
# has its own bin/obj, so prune recursively, not just at the root.
Get-ChildItem $stageMod -Recurse -Directory |
    Where-Object { $_.Name -in @('bin', 'obj', 'dist') } |
    Sort-Object { $_.FullName.Length } -Descending |
    Remove-Item -Recurse -Force

# --- record what this snapshot is ---------------------------------------
$summary = Join-Path $stage 'SNAPSHOT.txt'
@(
    "Nikke snapshot",
    "version : $version",
    "created : $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')",
    "note    : $(if ($Note) { $Note } else { '-' })",
    "source  : $projectRoot",
    "",
    "Restore: copy the contents back over Nikke_mod\, then run Tools\build.ps1."
) | Set-Content $summary -Encoding UTF8

# --- zip ----------------------------------------------------------------
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

$size = [math]::Round((Get-Item $zip).Length / 1KB, 1)
Write-Host "archived: $zip ($size KB)" -ForegroundColor Green

# Keep the newest 10 snapshots; older ones are usually superseded.
$old = Get-ChildItem $archiveRoot -Filter 'Nikke-*.zip' | Sort-Object LastWriteTime -Descending | Select-Object -Skip 10
foreach ($file in $old) {
    Remove-Item $file.FullName -Force
    Write-Host "pruned  : $($file.Name)" -ForegroundColor DarkGray
}