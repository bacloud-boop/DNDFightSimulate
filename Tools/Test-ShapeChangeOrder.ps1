param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP 'DNDFight_ShapeChangeOrderChecks.exe'
function Read-StatMethodRange([string]$path,[string]$start,[string]$end){
    $source=Get-Content $path -Raw -Encoding utf8
    $a=$source.IndexOf($start);$b=$source.IndexOf($end,$a)
    if($a -lt 0 -or $b -le $a){throw "Native stat method not found in $path"}
    return $source.Substring($a,$b-$a)
}
$adapter='using System;using System.Collections.Generic;public sealed partial class TrainingGame { bool WishWeak=>false; int DrinkerAbility(int actor,int ability,int score)=>score; '
$adapter+=Read-StatMethodRange 'Assets/Scripts/Concentration.cs' '    int PlayerSavingThrowModifier(' '    IEnumerator MaintainConcentration('
$source=Get-Content Assets/Scripts/WildShape.cs -Raw -Encoding utf8
$adapter+=[regex]::Match($source,'int EffectivePlayerAbility[^\r\n]+').Value
$adapter+=Read-StatMethodRange 'Assets/Scripts/PolymorphSpell.cs' '    int EffectiveMonsterAbility(' '    int MonsterAttackReach'
$adapter+=Read-StatMethodRange 'Assets/Scripts/FindSteedSpell.cs' '    int SummonSaveModifier(' '    int SummonBaseAbility('
$adapter+=Read-StatMethodRange 'Assets/Scripts/PerceptionRuntime.cs' '    long PerceptionBaseBonus(' '    long PassivePerception('
$adapter+=Read-StatMethodRange 'Assets/Scripts/WildShape.cs' '    void RefreshWildShape()' '    string WildShapeInvalidReason('
$poly=Get-Content Assets/Scripts/PolymorphSpell.cs -Raw -Encoding utf8
$polyStart=$poly.IndexOf('    void EndPolymorph()');$polyEnd=$poly.LastIndexOf('}')
if($polyStart -lt 0 -or $polyEnd -le $polyStart){throw 'Native Polymorph retirement not found'}
$adapter+=$poly.Substring($polyStart,$polyEnd-$polyStart)
$adapter+='}'
$adapter+='namespace UnityEngine {} public sealed partial class BattleMap {'
$adapter+=Read-StatMethodRange 'Assets/Scripts/ShapeChangeMap.cs' '    public sealed class ShapePlacement' '    sealed class ShapeMapSnapshot'
$adapter+=Read-StatMethodRange 'Assets/Scripts/ShapePlacementSearch.cs' '    public sealed class ShapeProjection' '    void AddShapeProjection'
$adapter+='}'
$adapterPath=Join-Path (Get-Location) 'Temp/ShapeStatsProductionAdapter.cs'
[IO.File]::WriteAllText($adapterPath,$adapter,[Text.UTF8Encoding]::new($false))
$files=@('Assets/Scripts/ShapeChangeOrder.cs','Assets/Scripts/ShapeChangeRuntime.cs','Assets/Scripts/ShapeBodyRuntime.cs','Assets/Scripts/BeastBreathRules.cs','Assets/Scripts/AuxiliaryShapeBodies.cs','Assets/Scripts/BeastAttack.cs','Assets/Scripts/ShapeSizeBoundary.cs','Assets/Scripts/SizeChangeEffect.cs',
    'Assets/Scripts/AnimalShapeStats.cs','Assets/Scripts/SkillCheckRules.cs','Assets/Scripts/AcidSplash.cs',
    'Assets/Scripts/AnimalShapesSession.cs','Assets/Scripts/AnimalShapesLayers.cs','Assets/Scripts/AnimalShapesLifetime.cs','Assets/Scripts/AnimalShapePreview.cs','Assets/Scripts/AnimalShapePreparation.cs','Assets/Scripts/AnimalShapeConfirmation.cs','Assets/Scripts/AnimalShapeRestoration.cs',
    'Assets/Scripts/AnimalShapeBody.cs','Assets/Scripts/RetainedRemains.cs',
    'Assets/Scripts/BodyWeight.cs','Assets/Scripts/WeightUnits.cs','Assets/Scripts/ShapeCarryProfile.cs','Assets/Scripts/CarryingRules.cs','Assets/Scripts/AnimalShapeCarrying.cs','Assets/Scripts/AlterSelfEffect.cs',
    'Assets/Scripts/PolymorphEffect.cs','Assets/Scripts/CombatState.cs','Assets/Scripts/BreathingState.cs',
    'Assets/Scripts/PlayerClasses.cs','Assets/Scripts/Subclasses2024.cs',
    'Tools/Tests/ShapeChangeOrderChecks.cs',$adapterPath)
& $mono $csc -nologo -main:ShapeChangeOrderChecks "-out:$out" @files
if($LASTEXITCODE -ne 0){throw 'Transformation order native compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Transformation order native checks failed'}
# The actual successful Wild Shape path must use the shared clock, too.
$wild=Get-Content Assets/Scripts/WildShape.cs -Raw -Encoding utf8
if($wild -notmatch 'wildForm=form;wildShapeAppliedAt=worldRounds;wildShapeAppliedOrder=ShapeChangeOrder.Next\(\)'){
    throw 'Wild Shape successful commit is missing its transformation stamp'
}
