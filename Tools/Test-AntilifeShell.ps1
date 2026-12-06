param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$names=@('CreatureProfile','ChallengeRatings','BattleMap','CreatureTransitMap','CreatureTransitRules','RetainedRemainsMap','RetainedRemains','ReincarnationRules','RevivalRules','SpeciesProfile','SpeciesSpellRules','SpeciesTurnPolicy','BodyWeight','WeightUnits','StoneSurfaceMap','ContainmentMap','SummonMap','WaterMap','WaterMovement','DifficultTerrainMap','GreaseMovementMap','RescueMap','RescueCargoMap','RescueReleasePlanner','RidingMap','RidingState','SummonedUnit','AquaticState','BreathingState','PolymorphEffect','ShapeChangeOrder','RouteCostMeter','CreatureCover','CreatureCoverMap','RescueCarrier','RescueSpecies','SpeciesAbilityState','CorpseCarryingState','CarryingRules','WeaponInventory','Weapon','WeaponWeights','GroundWeaponState','PlayerAttributes','AcidSplash','CommandMap','AnimateDeadControl','AnimatedUndeadRules','AcidArrowResidue','IceStormFields','GreaseFields','MonsterActionPolicy','DirectSpell','CombatState','PlayerClasses','Subclasses2024','MonsterSpellSequence','MonsterSpellCatalog','BreathWeaponRules','AntilifeShellEffect','AntilifeShellSpell','JumpMap','NativeLeapMap')
$files=@('Tools/Tests/AntilifeShellChecks.cs','Tools/Tests/MapValueStubs.cs','Tools/Tests/WeaponModelStubs.cs')
foreach($name in $names){$files+="Assets/Scripts/$name.cs"}
$source=Get-Content Assets/Scripts/SummonActions.cs -Raw -Encoding utf8
$a=$source.IndexOf('    bool SummonTarget(');$b=$source.IndexOf('    bool SpiritSees(',$a)
if($a -lt 0 -or $b -le $a){throw 'Production summon target helper missing'}
$adapter='using UnityEngine;public sealed partial class TrainingGame {'+$source.Substring($a,$b-$a)+'}'
$adapterPath=Join-Path (Get-Location) 'Temp/AntilifeShellProductionAdapter.cs'
[IO.File]::WriteAllText($adapterPath,$adapter,[Text.UTF8Encoding]::new($false))
$files+=$adapterPath
$out=Join-Path $env:TEMP 'DNDFight_AntilifeShellChecks.exe'
& $mono $csc -nologo -nowarn:0649,0414 "-out:$out" @files
if($LASTEXITCODE -ne 0){throw 'Antilife Shell runtime compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Antilife Shell runtime checks failed'}
