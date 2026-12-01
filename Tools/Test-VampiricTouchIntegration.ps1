param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP 'DNDFight_VampiricTouchChecks.exe'
& $mono $csc Tools/Tests/SpellWardNeutralHost.cs -nologo "-out:$out" Tools/Tests/VampiricTouchChecks.cs Assets/Scripts/VampiricTouchEffect.cs Assets/Scripts/VampiricTouchSpell.cs
if($LASTEXITCODE -ne 0){throw 'Vampiric Touch harness compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Vampiric Touch checks failed'}
