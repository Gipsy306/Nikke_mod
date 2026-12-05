<#
.SYNOPSIS
  Validate content before building: JSON syntax, duplicate ids, localization
  coverage, missing sprites.

.DESCRIPTION
  Checks the Content/ root:

      Content/                     your content

  The mod validates content at runtime too, but a bad JSON array simply fails to
  parse and the feature disappears with one log line. This script fails loudly and
  early. It is the file-level check; Tools\verify.ps1 is the authoritative one
  (it parses the built DLL with the real loader).

      powershell -ExecutionPolicy Bypass -File Tools\validate.ps1

  Exit code is non-zero when an error (not a warning) is found.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot

$contentRoots = @((Join-Path $projectRoot 'Content'))
$locRoots = @((Join-Path $projectRoot 'Localization'))
$textureRoots = @((Join-Path $projectRoot 'Textures\Items'))

$errors = [System.Collections.Generic.List[string]]::new()
$warnings = [System.Collections.Generic.List[string]]::new()

function Add-Error([string]$message) { $errors.Add($message) }
function Add-Warning([string]$message) { $warnings.Add($message) }

# --- JSON ------------------------------------------------------------------
$documents = @{}
foreach ($root in $contentRoots) {
    if (-not (Test-Path $root)) { continue }
    foreach ($file in Get-ChildItem $root -Recurse -Filter *.json) {
        $relative = $file.FullName.Substring($root.Length + 1)
        $label = $relative
        try {
            $documents[$label] = Get-Content $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
        }
        catch {
            Add-Error "$label : invalid JSON - $($_.Exception.Message)"
        }
    }
}

# --- duplicate ids (across files) ------------------------------------------
# Some ids are intentionally shared across two content kinds: an item and its
# readable doc, a visitor and its dialogue NPC, an archetype and its faction.
# Those pairs may repeat; anything else is a real clash.
function Get-ContentKind([string]$path) {
    if ($path -match '^items\\') { return 'item' }
    if ($path -match '^docs\\') { return 'doc' }
    if ($path -match '^visitors\\') { return 'visitor' }
    if ($path -match '^npcs\\') { return 'npc' }
    if ($path -match '^archetypes\\') { return 'archetype' }
    if ($path -match '^factions\\') { return 'faction' }
    return 'other'
}
$allowedDuplicatePairs = @('doc|item', 'npc|visitor', 'archetype|faction')

$ids = @{}
foreach ($pair in $documents.GetEnumerator()) {
    foreach ($item in @($pair.Value)) {
        if ($null -eq $item) { continue }
        $id = $item.id
        if (-not $id) { $id = $item.table }
        if (-not $id) { continue }

        if ($ids.ContainsKey($id)) {
            $kinds = @((Get-ContentKind $pair.Key), (Get-ContentKind $ids[$id])) | Sort-Object
            $pairKey = $kinds -join '|'
            if ($allowedDuplicatePairs -notcontains $pairKey) {
                Add-Error "duplicate id '$id' in $($pair.Key) and $($ids[$id])"
            }
        }
        else {
            $ids[$id] = $pair.Key
        }
    }
}

# --- localization (merged view) --------------------------------------------
$locales = @{}
foreach ($root in $locRoots) {
    if (-not (Test-Path $root)) { continue }
    foreach ($file in Get-ChildItem $root -Filter *.csv) {
        if (-not $locales.ContainsKey($file.BaseName)) { $locales[$file.BaseName] = @{} }
        $map = $locales[$file.BaseName]
        $lineNumber = 0
        foreach ($line in Get-Content $file.FullName -Encoding UTF8) {
            $lineNumber++
            if ([string]::IsNullOrWhiteSpace($line)) { continue }
            if ($line.TrimStart().StartsWith('#')) { continue }

            $comma = $line.IndexOf(',')
            if ($comma -lt 1) { Add-Warning "$($file.Name):$lineNumber has no comma"; continue }

            $key = $line.Substring(0, $comma).Trim()
            $value = $line.Substring($comma + 1).Trim()
            if ($value.StartsWith('"') -and $value.EndsWith('"') -and $value.Length -ge 2) {
                $value = $value.Substring(1, $value.Length - 2)
            }
            $map[$key] = $value
        }
    }
}

if (-not $locales.ContainsKey('en') -and $ids.Count -gt 0) { Add-Warning "no en.csv found (it is the fallback locale)" }

if ($locales.ContainsKey('en')) {
    $en = $locales['en']
    foreach ($locale in $locales.Keys) {
        if ($locale -eq 'en') { continue }
        foreach ($key in $en.Keys) {
            if (-not $locales[$locale].ContainsKey($key)) {
                Add-Warning "$locale is missing '$key' (falls back to English)"
            }
        }
    }

    foreach ($pair in $documents.GetEnumerator()) {
        foreach ($item in @($pair.Value)) {
            if ($null -eq $item -or -not $item.id) { continue }
            $id = $item.id

            $prefix = switch -Regex ($pair.Key) {
                'items\\' { 'item' }
                'machines\\' { 'machine' }
                'npcs\\' { 'npc' }
                'locations\\' { 'loc' }
                'quests\\' { 'quest' }
                'shops\\' { 'shop' }
                'panels\\' { 'panel' }
                'docs\\' { 'doc' }
                'codex\\' { 'codex' }
                'factions\\' { 'faction' }
                'visitors\\' { 'visitor' }
                default { $null }
            }
            if (-not $prefix) { continue }

            $suffix = switch ($prefix) {
                'item' { 'name' }
                'machine' { 'name' }
                'npc' { 'name' }
                'loc' { 'name' }
                'visitor' { 'name' }
                'faction' { 'name' }
                default { 'title' }
            }

            $key = "$prefix.$id.$suffix"
            if (-not $en.ContainsKey($key)) {
                Add-Warning "en.csv has no '$key' (falls back to the JSON text)"
            }
        }
    }
}

# --- sprites ---------------------------------------------------------------
# Textures live in category folders (Textures/Items/nk_material/...); the build
# flattens them for the game, so validation maps by file base name, not path.
$spriteFiles = @()
foreach ($root in $textureRoots) {
    if (Test-Path $root) {
        $spriteFiles += Get-ChildItem $root -Recurse -File -Filter '*.png'
    }
}
$spritesByKey = @{}
foreach ($file in $spriteFiles) {
    if (-not $spritesByKey.ContainsKey($file.BaseName)) { $spritesByKey[$file.BaseName] = $file }
}

foreach ($pair in $documents.GetEnumerator()) {
    if ($pair.Key -notmatch 'items\\|machines\\') { continue }
    foreach ($item in @($pair.Value)) {
        if ($null -eq $item -or -not $item.id) { continue }
        $key = $item.id
        if ($item.PSObject.Properties.Name -contains 'sprite' -and $item.sprite) { $key = $item.sprite }
        if (-not $spritesByKey.ContainsKey($key)) {
            Add-Warning "no sprite: Textures\Items\**\$key.png"
        }
    }
}

# --- report ----------------------------------------------------------------
Write-Host "== content report ==" -ForegroundColor Cyan
Write-Host ("roots   : {0}" -f $contentRoots.Count)
Write-Host ("files   : {0}" -f $documents.Count)
Write-Host ("ids     : {0}" -f $ids.Count)
Write-Host ("locales : {0}" -f $locales.Count)
Write-Host ("errors  : {0}" -f $errors.Count) -ForegroundColor ($(if ($errors.Count) { 'Red' } else { 'Green' }))
Write-Host ("warnings: {0}" -f $warnings.Count) -ForegroundColor ($(if ($warnings.Count) { 'Yellow' } else { 'Green' }))

foreach ($message in $errors) { Write-Host "  ERROR   $message" -ForegroundColor Red }
foreach ($message in $warnings) { Write-Host "  warning $message" -ForegroundColor Yellow }

if ($errors.Count -gt 0) { exit 1 }
exit 0