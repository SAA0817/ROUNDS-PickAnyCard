[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Game,
    [string]$Core,
    [string]$OutDir,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$Game = (Resolve-Path -LiteralPath $Game).Path
if (!$Core) { $Core = Join-Path $Game 'BepInEx\core' }
$Core = (Resolve-Path -LiteralPath $Core).Path
if (!$OutDir) { $OutDir = Join-Path $root 'build' }
[IO.Directory]::CreateDirectory($OutDir) | Out-Null
$OutDir = (Resolve-Path -LiteralPath $OutDir).Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$managed = Join-Path $Game 'ROUNDS_Data\Managed'
$src = Join-Path $root 'src\PickAnyCard.cs'
$dll = Join-Path $OutDir 'PickAnyCard.dll'
$refs = @('mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule',
    'Unity.Localization','Unity.Addressables','Unity.ResourceManager','UnityEngine.UI',
    'UnityEngine.UIModule','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule',
    'UnityEngine.SharedInternalsModule','Photon3Unity3D','PhotonRealtime','PhotonUnityNetworking',
    'Assembly-CSharp') | ForEach-Object { "/reference:$managed\$_.dll" }
$refs += "/reference:$Core\BepInEx.dll","/reference:$Core\0Harmony.dll"
& $csc /nologo /codepage:65001 /target:library /optimize+ /nostdlib+ /noconfig "/out:$dll" @refs $src
if ($LASTEXITCODE) { throw "Plugin build failed" }
Write-Output "Built $dll"
if ($Test) {
    & "$PSScriptRoot\Test.ps1" -Game $Game -Core $Core -Dll $dll -OutDir $OutDir
}
