param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$out=Join-Path $env:TEMP 'DNDFight_BeastIlluminationChecks.exe'
& $mono $csc -nologo -main:BeastIlluminationChecks "-out:$out" @files Assets/Scripts/BeastAttack.cs Assets/Scripts/BeastIlluminationRuntime.cs Tools/Tests/BeastIlluminationChecks.cs
if($LASTEXITCODE -ne 0){throw 'Beast illumination integration compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Beast illumination integration checks failed'}
