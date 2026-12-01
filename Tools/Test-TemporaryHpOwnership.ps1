param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe";$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$models=@('TemporaryHpOwnership','RevivalRules','CombatState','PlayerClasses','Subclasses2024','ResurrectionCasterState','PoisonProtectionEffect','RescueCarrier','RescueSpecies','SpeciesProfile','SpeciesSpellRules','SpeciesTurnPolicy','SpeciesAbilityState','CorpseCarryingState','CarryingRules','BodyWeight','WeightUnits','BreathingState','SummonedUnit','AquaticState','CreatureProfile','ChallengeRatings','PolymorphEffect','ShapeChangeOrder')
$sources=@('Tools/Tests/TemporaryHpOwnershipChecks.cs')+$models.ForEach({"Assets/Scripts/$_.cs"})
$out=Join-Path $env:TEMP 'DNDFight_TemporaryHpOwnershipChecks.exe'
& $mono $csc -nologo -nowarn:0649 "-out:$out" @sources
if($LASTEXITCODE -ne 0){throw 'Temporary HP source model compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Temporary HP source checks failed'}
