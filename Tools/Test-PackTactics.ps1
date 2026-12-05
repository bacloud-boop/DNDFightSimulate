param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$out=Join-Path $env:TEMP 'DNDFight_PackTacticsChecks.exe'
& $mono $csc -nologo -main:PackTacticsChecks "-out:$out" @files Assets/Scripts/SummonGeometry.cs Assets/Scripts/PackTacticsRuntime.cs Assets/Scripts/CreatureCoverRuntime.cs Tools/Tests/PackTacticsChecks.cs
if($LASTEXITCODE -ne 0){throw 'Pack tactics integration compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Pack tactics integration checks failed'}
