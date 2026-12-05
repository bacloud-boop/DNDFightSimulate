param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe";$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$output=Join-Path $env:TEMP 'DNDFight_BreathingChecks.exe'
& $mono $csc -nologo "-out:$output" Assets/Scripts/BreathingState.cs Assets/Scripts/BeastBreathRules.cs Assets/Scripts/DeathWardEffect.cs Tools/Tests/BreathingChecks.cs
if($LASTEXITCODE -ne 0){throw 'Breathing model compile failed'}
& $mono $output
if($LASTEXITCODE -ne 0){throw 'Breathing model checks failed'}
