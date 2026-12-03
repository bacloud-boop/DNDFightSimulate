param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe";$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$wild=Get-Content Assets/Scripts/WildShape.cs -Raw -Encoding utf8
$a=$wild.IndexOf('    IEnumerator RollNaturalAttack(');$b=$wild.LastIndexOf('}')
if($a -lt 0 -or $b -le $a){throw 'Actual natural attack coroutine not found'}
$adapter='using System;using System.Collections;using UnityEngine;public sealed partial class TrainingGame {'+$wild.Substring($a,$b-$a)
$source=Get-Content Assets/Scripts/UnderwaterCombat.cs -Raw -Encoding utf8
$adapter+=[regex]::Match($source,'int PlayerSwimSpeed=>[^;]+;').Value
$source=Get-Content Assets/Scripts/WaterBreathingRuntime.cs -Raw -Encoding utf8
$a=$source.IndexOf('    bool WaterBreathingAllowed(');$b=$source.IndexOf('    void ObserveWaterBreathing(',$a)
$adapter+=$source.Substring($a,$b-$a)
$source=Get-Content Assets/Scripts/ShapeBodyRuntime.cs -Raw -Encoding utf8
$a=$source.IndexOf('    void BodyBreathing(');$b=$source.IndexOf('    int BodyWalkSpeed(',$a)
if($a -lt 0 -or $b -le $a){throw 'Production body breathing not found'}
$adapter+=$source.Substring($a,$b-$a)
$source=Get-Content Assets/Scripts/FindSteedSpell.cs -Raw -Encoding utf8
$a=$source.IndexOf('    long RiderWeight(');$b=$source.IndexOf('    int SummonSaveModifier(',$a)
$adapter+=$source.Substring($a,$b-$a)
$source=Get-Content Assets/Scripts/PoisonProtectionSpell.cs -Raw -Encoding utf8
$adapter+=[regex]::Match($source,'bool BeastDamageResistance\([^\r\n]+').Value
$source=Get-Content Assets/Scripts/PolymorphSpell.cs -Raw -Encoding utf8
$a=$source.IndexOf('    static MonsterDamage CreateBeastDamagePacket(');$b=$source.IndexOf('    string PolymorphError(',$a)
if($a -lt 0 -or $b -le $a){throw 'Shared production beast damage packet not found'}
$adapter+=$source.Substring($a,$b-$a)+'}'
$path=Join-Path (Get-Location) 'Temp/AlterSelfProductionAdapter.cs'
[IO.File]::WriteAllText($path,$adapter,[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_AlterSelfChecks.exe'
& $mono $csc -nologo -nowarn:0649,0414 "-out:$out" Tools/Tests/AlterSelfRuntimeChecks.cs Tools/Tests/MapValueStubs.cs Assets/Scripts/AlterSelfEffect.cs Assets/Scripts/AlterSelfSpell.cs Assets/Scripts/BodyWeight.cs Assets/Scripts/WeightUnits.cs Assets/Scripts/CarryingRules.cs Assets/Scripts/CorpseCarryingState.cs Assets/Scripts/FighterFeatures.cs Assets/Scripts/CombatState.cs Assets/Scripts/PlayerClasses.cs Assets/Scripts/Subclasses2024.cs Assets/Scripts/BeastAttack.cs Assets/Scripts/MonsterDamage.cs Assets/Scripts/DamageTypes.cs Assets/Scripts/AquaticState.cs Assets/Scripts/UnderwaterCombatRules.cs $path
if($LASTEXITCODE -ne 0){throw 'Alter Self static runtime harness compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Alter Self model/runtime checks failed'}
