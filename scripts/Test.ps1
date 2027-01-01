[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Game,
    [Parameter(Mandatory)][string]$Dll,
    [string]$Core,
    [string]$OutDir
)
$ErrorActionPreference='Stop'
$root = Split-Path $PSScriptRoot -Parent
if (!$OutDir) { $OutDir = Join-Path $root 'build' }
[IO.Directory]::CreateDirectory($OutDir) | Out-Null
$OutDir = (Resolve-Path -LiteralPath $OutDir).Path
$Game = (Resolve-Path -LiteralPath $Game).Path
if (!$Core) { $Core = Join-Path $Game 'BepInEx\core' }
$Core = (Resolve-Path -LiteralPath $Core).Path
$Dll = (Resolve-Path -LiteralPath $Dll).Path
$managed = Join-Path $Game 'ROUNDS_Data\Managed'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /codepage:65001 /target:exe "/out:$OutDir\Check.exe" "/r:$Core\Mono.Cecil.dll" "/r:$managed\PhotonRealtime.dll" "/r:$managed\Photon3Unity3D.dll" "/r:$managed\netstandard.dll" "$root\tests\Check.cs"
if ($LASTEXITCODE) { throw 'Test compilation failed' }
& "$OutDir\Check.exe" $managed $Core $Dll
if ($LASTEXITCODE) { throw 'Plugin checks failed' }
& $csc /nologo /codepage:65001 /target:exe "/out:$OutDir\Fixture.exe" /r:System.Drawing.dll "$root\tests\Fixture.cs" "$root\src\PickAnyCard.cs"
if ($LASTEXITCODE) { throw 'Fixture compilation failed' }
& "$OutDir\Fixture.exe"
if ($LASTEXITCODE) { throw 'Card picker checks failed' }
