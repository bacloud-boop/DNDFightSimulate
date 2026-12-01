param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data',[switch]$Fear,[switch]$Calm,[switch]$Charm,[switch]$Animation,[switch]$Tentacles)
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$names=@('CreatureProfile','ChallengeRatings','BattleMap','CreatureTransitMap','CreatureTransitRules','RetainedRemainsMap','RetainedRemains','ReincarnationRules','RevivalRules','SpeciesProfile','SpeciesSpellRules','SpeciesTurnPolicy','BodyWeight','WeightUnits','StoneSurfaceMap','ContainmentMap','SummonMap','WaterMap','WaterMovement','DifficultTerrainMap','GreaseMovementMap','RescueMap','RescueCargoMap','RescueReleasePlanner','RidingMap','RidingState','SummonedUnit','AquaticState','BreathingState','PolymorphEffect','ShapeChangeOrder','RouteCostMeter','CreatureCover','CreatureCoverMap','RescueCarrier','RescueSpecies','SpeciesProfile','SpeciesSpellRules','SpeciesTurnPolicy','SpeciesAbilityState','CorpseCarryingState','CarryingRules','WeaponInventory','Weapon','WeaponWeights','GroundWeaponState','PlayerAttributes','AcidSplash')
$names=@($names | Select-Object -Unique)

$names+=@('FeignDeathEffect','CombatState','PlayerClasses','Subclasses2024','SensoryAfflictions','RestorationRules','HealRules','MassHealRules')
$names+=@('CommandEffect','CommandRoute','CommandMap','FighterFeatures','TurnBoundConditions','BreathWeaponRules','MonsterSpellSequence','CloudOfDaggersEffect','WebEffect','AftermathTurns','VisionState','DirectSpell')
if($Fear){$names+=@('FearEffect','FearRoute')}
if($Calm){$names+=@('CalmEmotionsEffect','FireStormRules')}
if($Charm){$names+=@('CharmEffects','EnthrallEffect')}
if($Animation){$names+=@('AnimatedObjectRules','ObjectIntegrity','EquipmentObjects','ArmorDefinition','ArmorEquipment','ArmorFormulaRules')}
if($Tentacles){$names+=@('BlackTentaclesEffect')}
$check=if($Tentacles){'BlackTentaclesChecks'}elseif($Animation){'AnimatedObjectsChecks'}elseif($Charm){'CharmModelChecks'}elseif($Calm){'CalmModelChecks'}elseif($Fear){'FearRouteChecks'}else{'CommandChecks'}
$files=@("Tools/Tests/$check.cs",'Tools/Tests/MapValueStubs.cs','Tools/Tests/WeaponModelStubs.cs')
foreach($name in ($names|Select-Object -Unique)){$files+="Assets/Scripts/$name.cs"}
$out=Join-Path $env:TEMP ("DNDFight_"+$check+".exe")
& $mono $csc -nologo "-out:$out" @files
if($LASTEXITCODE -ne 0){throw 'Command model compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Command checks failed'}
