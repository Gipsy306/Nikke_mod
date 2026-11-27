<#
.SYNOPSIS
  Parse the built DLL's embedded content with the mod's OWN loader and report how
  many definitions each registry got.

.DESCRIPTION
  This is the authoritative content check: it does not re-implement the schema in
  PowerShell, it loads Lantern.dll and runs Lantern.ContentDb.Load(). A field with
  the wrong JSON type therefore fails here, with the file and index, instead of
  silently disappearing at runtime.

      powershell -ExecutionPolicy Bypass -File Tools\verify.ps1
      powershell -ExecutionPolicy Bypass -File Tools\verify.ps1 -AllowEmpty   # framework only

  Exit code 0 = content parsed (or empty with -AllowEmpty); 1 = failure.
#>
[CmdletBinding()]
param(
    [string]$Dll,
    [switch]$AllowEmpty
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$gameRoot = Resolve-Path (Join-Path $projectRoot '..')
$managed = Join-Path $gameRoot 'Probably Stolen_Data\Managed'

if (-not $Dll) { $Dll = Join-Path $projectRoot 'bin\Release\Lantern.dll' }
if (-not (Test-Path $Dll)) { throw "built DLL not found: $Dll (run build.ps1 first)" }

# The probe lives inside the framework, so this folder stays self-contained.
$probeProject = Join-Path $PSScriptRoot 'ContentProbe\VerifyContent.csproj'
if (-not (Test-Path $probeProject)) { throw "verify harness missing: $probeProject" }

& dotnet build $probeProject -v quiet --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { throw "could not build the verify harness" }

$probe = Join-Path $PSScriptRoot 'ContentProbe\bin\Debug\net10.0\VerifyContent.dll'
$probeArgs = @($managed, $Dll, '--load')
if ($AllowEmpty) { $probeArgs += '--allow-empty' }

& dotnet $probe @probeArgs
exit $LASTEXITCODE