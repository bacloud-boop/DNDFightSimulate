param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$extra=@('Assets/Scripts/BeastLeapRules.cs','Assets/Scripts/NativeLeapMap.cs','Assets/Scripts/JumpMap.cs','Assets/Scripts/JumpEffect.cs','Assets/Scripts/BeastAttack.cs')
$out=Join-Path $env:TEMP 'DNDFight_NativeLeapChecks.exe'
& $mono $csc -nologo -main:NativeLeapChecks "-out:$out" @files @extra Tools/Tests/NativeLeapChecks.cs
if($LASTEXITCODE -ne 0){throw 'Native leap model compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Native leap model checks failed'}
# Keep the existing magical-jump behavior under the same native map dependencies.
$out=Join-Path $env:TEMP 'DNDFight_JumpChecks.exe'
& $mono $csc -nologo -main:JumpChecks "-out:$out" @files @extra Tools/Tests/JumpChecks.cs
if($LASTEXITCODE -ne 0){throw 'Magical jump regression compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Magical jump regression checks failed'}
