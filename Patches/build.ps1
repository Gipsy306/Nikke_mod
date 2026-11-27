<#
.SYNOPSIS
  Build and (optionally) install the Harmony companion for Nikke.

.DESCRIPTION
  The companion is OPTIONAL. Install it only when you actually add patches; the
  two bundled rules are examples (arrival log + selling veto):

      powershell -ExecutionPolicy Bypass -File build.ps1              build + install to Mods\nikke_patches
      powershell -ExecutionPolicy Bypass -File build.ps1 -NoDeploy    build only

  Installing it makes the game ask the player to approve DynamicCode + Files.
  That prompt is the reason this DLL is not part of Nikke.dll.
#>
[CmdletBinding()]
param(
    [switch]$NoDeploy,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $PSScriptRoot
$gameRoot = Resolve-Path (Join-Path $here '..')
$target = Join-Path $gameRoot 'Mods\nikke_patches'

$mainDll = Join-Path $here 'bin\Release\Nikke.dll'
if (-not (Test-Path $mainDll)) { throw "build the main mod first: pwsh -File Tools\build.ps1" }

Push-Location $PSScriptRoot
try {
    & dotnet build Nikke.Patches.csproj -c $Configuration --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "build failed (exit $LASTEXITCODE)" }
}
finally {
    Pop-Location
}

if ($NoDeploy) { return }

New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $PSScriptRoot "bin\$Configuration\Nikke.Patches.dll") $target -Force
Copy-Item (Join-Path $PSScriptRoot 'manifest.xml') $target -Force

Write-Host "deployed: $target" -ForegroundColor Green