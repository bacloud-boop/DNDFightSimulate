param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP 'DNDFight_GlibnessChecks.exe'
& $mono $csc -nologo -nowarn:0649,0414 "-out:$out" Assets/Scripts/GlibnessEffect.cs Assets/Scripts/GlibnessSpell.cs Assets/Scripts/SkillCheckRules.cs Tools/Tests/GlibnessChecks.cs
if($LASTEXITCODE -ne 0){throw 'Glibness runtime compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Glibness runtime checks failed'}
