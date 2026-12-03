param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe";$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP 'DNDFight_AnimalShapesSessionChecks.exe'
$source=Get-Content Assets/Scripts/TemporaryHpChoice.cs -Raw -Encoding utf8
$a=$source.IndexOf('    IEnumerator OfferActorTemporaryHp(');$b=$source.IndexOf('    void DrawTemporaryHpChoice(',$a)
if($a -lt 0 -or $b -le $a){throw 'Production temporary HP choice not found'}
$adapter='using System.Collections;public sealed partial class TrainingGame {'+$source.Substring($a,$b-$a)+'}'
$adapterPath=Join-Path (Get-Location) 'Temp/AnimalHpChoiceAdapter.cs'
[IO.File]::WriteAllText($adapterPath,$adapter,[Text.UTF8Encoding]::new($false))
& $mono $csc -nologo "-out:$out" Assets/Scripts/ShapeChangeOrder.cs Assets/Scripts/AnimalShapesLifetime.cs Assets/Scripts/AnimalShapesSession.cs Assets/Scripts/AnimalShapesLayers.cs Assets/Scripts/AnimalShapeStats.cs Assets/Scripts/AnimalShapeBody.cs Assets/Scripts/RetainedRemains.cs Assets/Scripts/BodyWeight.cs Assets/Scripts/WeightUnits.cs Assets/Scripts/CorpseCarryingState.cs Assets/Scripts/CarryingRules.cs Assets/Scripts/SkillCheckRules.cs Assets/Scripts/MonsterActionPolicy.cs Assets/Scripts/CombatState.cs Assets/Scripts/PlayerClasses.cs Assets/Scripts/Subclasses2024.cs Tools/Tests/AnimalShapesSessionChecks.cs Tools/Tests/AnimalLifetimeChecks.cs Tools/Tests/AnimalHpChoiceChecks.cs $adapterPath
if($LASTEXITCODE -ne 0){throw 'Animal Shapes state compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Animal Shapes state checks failed'}
