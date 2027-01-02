param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data',[switch]$HailThorns,[switch]$CallLightning,[switch]$SleetStorm,[switch]$SpiritGuardians,[switch]$StinkingCloud,[switch]$GustWind,[switch]$Resistance,[switch]$Moonbeam,[switch]$Laughter,[switch]$Prayer,[switch]$Cordon,[switch]$Ensnaring,[switch]$LightningArrow,[switch]$Hadar,[switch]$Fear,[switch]$Calm,[switch]$Charm,[switch]$Enthrall,[switch]$Tentacles,[switch]$Hypnotic,[switch]$Protection,[switch]$Sanctuary,[switch]$Friends,[switch]$Duel,[switch]$Foresight)
$ErrorActionPreference='Stop'
if($Foresight){$Friends=$true}
if($Duel){$Friends=$true}
if($Friends){$Sanctuary=$true}
if($Sanctuary){$Protection=$true}
if($Enthrall -or $Tentacles -or $Hypnotic -or $Protection){$Charm=$true}
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe";$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP 'DNDFight_ConjureAnimalsRuntimeChecks.exe'
$map=Get-Content Assets/Scripts/BattleMap.cs -Raw -Encoding utf8
$a=$map.IndexOf('    public static int BodyDistance(');$b=$map.IndexOf('    public static bool LeavesReach(',$a)
if($a -lt 0 -or $b -lt 0){throw 'Production geometry not found'}
$geometry='using System;using System.Collections;using System.Collections.Generic;using UnityEngine;using Random=UnityEngine.Random;public static class BattleMap {public const int RescueId=int.MinValue;public static int FeetBetween(Vector2Int a,Vector2Int b)=>Mathf.RoundToInt(Vector2Int.Distance(a,b)*5);public static bool Overlap(Vector2Int a,int n,Vector2Int b,int m)=>a.x<b.x+m&&a.x+n>b.x&&a.y<b.y+m&&a.y+n>b.y;'+$map.Substring($a,$b-$a)
$path=Get-Content Assets/Scripts/GreaseMovementMap.cs -Raw -Encoding utf8
$geometry+=[regex]::Match($path,'public static List<Vector2Int> MovementAnchors\([^\r\n]+').Value+'}'
$queue=Get-Content Assets/Scripts/GreaseSpell.cs -Raw -Encoding utf8
$a=$queue.IndexOf(' IEnumerator DrainGreaseEntries()');$b=$queue.IndexOf(' bool GreasePathNeeded',$a)
if($a -lt 0 -or $b -lt 0){throw 'Production dispatcher not found'}
$count=[regex]::Match((Get-Content Assets/Scripts/SpikeGrowthSpell.cs -Raw -Encoding utf8),'int PendingTerrainCount=>[^;]+;').Value
$adapter='using System;using System.Collections;using System.Collections.Generic;using UnityEngine;public sealed partial class TrainingGame {'+$count+$queue.Substring($a,$b-$a)
$save=Get-Content Assets/Scripts/ResurrectionRuntime.cs -Raw -Encoding utf8
$a=$save.IndexOf('    ArmorSaveRoll RollD20Test(');$b=$save.IndexOf('    void RecordResurrectionExertion(',$a)
$adapter+=$save.Substring($a,$b-$a)
$save=Get-Content Assets/Scripts/BreathWeapon.cs -Raw -Encoding utf8
$a=$save.IndexOf('    IEnumerator RollMappedAbilitySave(');$b=$save.IndexOf('    IEnumerator UseBreath(',$a)
$adapter+=$save.Substring($a,$b-$a)
if($HailThorns){
 $weapon=Get-Content Assets/Scripts/TrainingGame.cs -Raw -Encoding utf8
 $a=$weapon.IndexOf('        if(hailHit.Before)yield return ResolveHailThorns(hailHit);')
 $b=$weapon.IndexOf('        dice=hitLabel+', $a)
 if($a -lt 0 -or $b -lt 0){throw 'Production Hail/weapon damage dispatch not found'}
 $adapter+='IEnumerator ProductionHailOrder(HailHit hailHit,int damage){bool critical=false;(int HpBefore,int HpAfter) searingHit=(0,0);var ensnaringHit=new EnsnaringHit();var weaponTypes=combat.CaptureAdjustedDamage(false);var reduced=new RayDamage{Raw=weaponTypes};if(reduced.Raw==null){reduced.Raw=new long[14];reduced.Raw[13]=damage;}'+$weapon.Substring($a,$b-$a)+'yield break;}'
}
if($SleetStorm -or $Hadar -or $Tentacles){
 # These fixtures do not create custom relief, quakes or blade walls.
 $adapter+='bool ReliefRough(int x,int y)=>false;bool QuakeCell(int x,int y)=>false;'
 $adapter+='bool BladeTerrain(int x,int y)=>false;'
 if($Hadar){$adapter+='bool FeyShadowBlocks(double ax,double ay,double bx,double by,long now)=>false;'}
 $grease=Get-Content Assets/Scripts/GreaseSpell.cs -Raw -Encoding utf8
 # No Speak with Plants casting in these isolated fixtures.
 $adapter+='bool PlantDifficulty(int x,int y,int actor)=>entangle.FullFootprint(x,y,1,worldRounds)||spikeGrowth.Cell(x,y,worldRounds);'
 $a=$grease.IndexOf(' bool FullDifficultTerrain(');$b=$grease.IndexOf(' void ObserveGreaseMovement(')
 if($a -lt 0 -or $b -le $a){throw 'Production terrain adapter not found'}
 $adapter+=$grease.Substring($a,$b-$a)
}
if($SleetStorm){
 $vision=Get-Content Assets/Scripts/VisionSystem.cs -Raw -Encoding utf8
 $a=$vision.IndexOf('if(sleetStorm.Scene==');$b=$vision.IndexOf('if(SensoryAfflictions.BlocksSight',$a)
 if($a -lt 0 -or $b -lt 0){throw 'Production Sleet visibility adapter not found'}
 $adapter+='int SleetVision(double ax,double ay,double bx,double by,int blind){bool viewerPlayer=true;int sightScene=map.SceneOf(0);double distance=Vector2Int.Distance(new Vector2Int((int)ax,(int)ay),new Vector2Int((int)bx,(int)by));int quality=0;'+$vision.Substring($a,$b-$a)+'return quality;}'
}
if($StinkingCloud){$adapter+='bool LandPoisonImmune(int actor)=>false;'}
if($StinkingCloud -or $Calm -or $Charm -or $Tentacles){$adapter+='bool FeastProtected(int actor)=>false;enum Consecration{Courage}bool HolyRite(int actor,Consecration rite)=>false;bool HolyShield(int target,int source)=>false;'}
if($SpiritGuardians){
 $adapter+='bool PowerStunSpeedZero(int actor)=>false;'
 $movement=Get-Content Assets/Scripts/BattleMap.cs -Raw -Encoding utf8
 $a=$movement.IndexOf('    public System.Func<int> MonsterTurnSpeed;');$b=$movement.IndexOf('    public int TacticalMovementRemaining',$a)
 if($a -lt 0 -or $b -lt 0){throw 'Production live movement budget not found'}
 $adapter+='sealed partial class MapStub {'+$movement.Substring($a,$b-$a)+'}'
}
if($Ensnaring){
 $entangle=Get-Content Assets/Scripts/EntangleSpell.cs -Raw -Encoding utf8
 $a=$entangle.IndexOf('    IEnumerator EscapeMonsterEntangle(');$b=$entangle.IndexOf('    IEnumerator EscapeSpiritEntangle(',$a)
 $adapter+=$entangle.Substring($a,$b-$a)
 $weapon=Get-Content Assets/Scripts/TrainingGame.cs -Raw -Encoding utf8
 $a=$weapon.IndexOf('        if(ensnaringHit.Before)yield return ResolveEnsnaringHit(ensnaringHit);');$b=$weapon.IndexOf('        dice=hitLabel+', $a)
 $adapter+='IEnumerator ProductionEnsnaringOrder(EnsnaringHit ensnaringHit,int damage){bool critical=false;(int HpBefore,int HpAfter) searingHit=(0,0);var hailHit=new HailHit();long[] weaponTypes=null;var reduced=new RayDamage{Raw=new long[13]};reduced.Raw[0]=damage;'+$weapon.Substring($a,$b-$a)+'yield break;}'
}
if($LightningArrow){
 $weapon=Get-Content Assets/Scripts/TrainingGame.cs -Raw -Encoding utf8
 $a=$weapon.IndexOf('        bool critical=hitRoll==20;');$b=$weapon.IndexOf('        string hitLabel=',$a)
 if($a -lt 0 -or $b -lt 0){throw 'Production Lightning Arrow attack hook missing'}
 $adapter+='IEnumerator ProductionLightningAttack(int hitRoll,int hitTotal,int targetArmor,bool underwaterMiss,bool melee=false){var attackWeapon=new ArrowWeapon{IsMelee=melee};string hitDetails="original hit";'+$weapon.Substring($a,$b-$a)+'originalWeaponEffects++;combat.ApplyDamage(7);rolling=false;}'
}
if($Calm -or $Charm){
 $fearSource=Get-Content Assets/Scripts/FearSpell.cs -Raw -Encoding utf8
 $adapter+=[regex]::Match($fearSource,'bool FearSpellActive\([^\r\n]+').Value
 $area=Get-Content Assets/Scripts/MonsterAreaSpells.cs -Raw -Encoding utf8
 $a=$area.IndexOf('    List<int> MonsterAreaTargets(');$b=$area.IndexOf('    bool TryPlanMonsterArea(',$a)
 $adapter+=$area.Substring($a,$b-$a)
}
if($Charm){
 $targeting=Get-Content Assets/Scripts/CharmTargeting.cs -Raw -Encoding utf8
 $a=$targeting.IndexOf(' const string CharmTargetError=');$b=$targeting.IndexOf(' string CharmDamageSpellError(',$a)
 $adapter+=$targeting.Substring($a,$b-$a)
 $game=Get-Content Assets/Scripts/TrainingGame.cs -Raw -Encoding utf8
 $a=$game.IndexOf('combat.DamageReceived=');$b=$game.IndexOf(';InitializeWaterWalk()',$a)
 if($a -lt 0 -or $b -lt 0){throw 'Production source-aware damage hook missing'}
 $adapter+='void InstallCharmProductionDamageHook(){'+$game.Substring($a,$b-$a)+';}'
 $library=Get-Content Assets/Scripts/SpellLibrary.cs -Raw -Encoding utf8
 $a=$library.IndexOf('bool charmEngagedBeforeCast=combat.BattleStarted');$b=$library.IndexOf('bool paid=!copy&&spell.Bonus', $a)
 if($a -lt 0 -or $b -le $a){throw 'Charm engagement must be snapshotted before action payment'}
}
if($Hypnotic){
 $adapter+='bool PrisonSleep(int id)=>false; sealed partial class Unit{public bool IsPhantom;}'
 $hooks=Get-Content Assets/Scripts/LaughterSpell.cs -Raw -Encoding utf8
 $a=$hooks.IndexOf('combat.ExtraIncapacitated=');$b=$hooks.IndexOf('combat.ConditionDamageReceived=',$a)
 $adapter+='void InstallHypnoticProductionConditionHooks(){'+$hooks.Substring($a,$b-$a)+'}'
 $wake=Get-Content Assets/Scripts/HypnoticWakeActions.cs -Raw -Encoding utf8
 $a=$wake.IndexOf(' bool CanWakeHypnotic(');$b=$wake.IndexOf(' void DrawHypnoticWakeChoices(',$a)
 $adapter+=$wake.Substring($a,$b-$a)
}
if($Foresight){
 $src=Get-Content Assets/Scripts/SummonSpellEffects.cs -Raw -Encoding utf8
 $a=$src.IndexOf('    ArmorSaveRoll RollSummonSavingThrow(');$b=$src.IndexOf('    IEnumerator RollSummonSave(',$a)
 $adapter+=$src.Substring($a,$b-$a).Replace('SummonedUnit','Unit')
 $src=Get-Content Assets/Scripts/WebSpell.cs -Raw -Encoding utf8
 $a=$src.IndexOf('    ArmorSaveRoll RollRescueSave(');$b=$src.IndexOf('    void InitializeWeb(',$a)
 $adapter+=$src.Substring($a,$b-$a)
 $src=Get-Content Assets/Scripts/SpellLibrary.cs -Raw -Encoding utf8
 if($src.IndexOf('if(spell.Name==ForesightName)foresight.Clear();') -lt $src.IndexOf('if(!embedded&&!(spell.Bonus?') -or $src.IndexOf('if(spell.Name==ForesightName)foresight.Clear();') -gt $src.IndexOf('var interruption=new SpellInterruption();')){throw 'Foresight recast must end prior effect after payment before counterspell'}
}
$adapter+='readonly HasteEffect haste=new HasteEffect();}'+(Get-Content Assets/Scripts/HasteEffect.cs -Raw -Encoding utf8).Replace('using System;','').Replace('using System.Collections.Generic;','')
$file=Join-Path $env:TEMP 'DNDFight_ConjureAnimalsProductionAdapters.cs'
Set-Content -LiteralPath $file -Encoding utf8 -Value ($geometry+$adapter.Replace('using System;using System.Collections;using System.Collections.Generic;using UnityEngine;',''))
if($Laughter){
 $laughterFile=Join-Path $env:TEMP 'DNDFight_LaughterProduction.cs'
 Set-Content -LiteralPath $laughterFile -Encoding utf8 -Value ((Get-Content Assets/Scripts/LaughterSpell.cs -Raw -Encoding utf8).Replace('SummonedUnit','Unit'))
}
$extra=@('-main:PackChecksMain');if($HailThorns){$extra=@('-main:HailChecksMain','Assets/Scripts/HailThornsSpell.cs','Tools/Tests/HailThornsRuntimeChecks.cs')}
if($CallLightning){$extra=@('-main:LightningChecksMain','Assets/Scripts/CallLightningEffect.cs','Assets/Scripts/CallLightningSpell.cs','Tools/Tests/CallLightningRuntimeChecks.cs')}
if($SleetStorm){$extra=@('-define:SLEET_RUNTIME','-main:SleetChecksMain','Assets/Scripts/SleetStormEffect.cs','Assets/Scripts/SleetStormSpell.cs','Tools/Tests/SleetStormRuntimeChecks.cs')}
if($SpiritGuardians){$extra=@('-define:GUARDIANS_RUNTIME','-main:GuardiansChecksMain','Assets/Scripts/DamageTypes.cs','Assets/Scripts/Alignment2024.cs','Assets/Scripts/SpiritGuardiansEffect.cs','Assets/Scripts/SpiritGuardiansSpell.cs','Tools/Tests/SpiritGuardiansRuntimeChecks.cs')}
if($StinkingCloud){$extra=@('-define:STINKING_RUNTIME','-main:StinkingChecksMain','Assets/Scripts/StinkingCloudEffect.cs','Assets/Scripts/StinkingCloudSpell.cs','Tools/Tests/StinkingCloudRuntimeChecks.cs')}
if($GustWind){$extra=@('-define:GUST_RUNTIME','-main:GustChecksMain','Assets/Scripts/BreathWeaponRules.cs','Assets/Scripts/GustWindEffect.cs','Assets/Scripts/GustWindSpell.cs','Assets/Scripts/VisionState.cs','Assets/Scripts/StinkingCloudEffect.cs','Tools/Tests/GustWindRuntimeChecks.cs')}
if($Resistance){$extra=@('-define:RESISTANCE_RUNTIME','-main:ResistanceChecksMain','Assets/Scripts/ResistanceEffect.cs','Assets/Scripts/ResistanceSpell.cs','Assets/Scripts/DamageTypes.cs','Tools/Tests/ResistanceRuntimeChecks.cs')}
if($Moonbeam){$extra=@('-define:MOONBEAM_RUNTIME','-main:MoonbeamChecksMain','Assets/Scripts/MoonbeamEffect.cs','Assets/Scripts/MoonbeamSpell.cs','Assets/Scripts/VisionState.cs','Assets/Scripts/SizeChangeEffect.cs','Tools/Tests/MoonbeamRuntimeChecks.cs')}
if($Laughter){$extra=@('-define:LAUGHTER_RUNTIME','-main:LaughterChecksMain','Assets/Scripts/LaughterEffect.cs',$laughterFile,'Assets/Scripts/DamageEffectOrder.cs','Tools/Tests/LaughterRuntimeChecks.cs')}
if($Prayer){$extra=@('-define:PRAYER_RUNTIME','-main:PrayerChecksMain','Assets/Scripts/PrayerCasting.cs','Assets/Scripts/HitDicePool.cs','Assets/Scripts/HitDiceRuntime.cs','Assets/Scripts/PrayerOfHealingSpell.cs','Tools/Tests/PrayerRuntimeChecks.cs')}
if($Cordon){$extra=@('-define:CORDON_RUNTIME','-main:CordonChecksMain','Assets/Scripts/CordonArrowsEffect.cs','Assets/Scripts/CordonArrowsSpell.cs','Tools/Tests/CordonRuntimeChecks.cs')}
if($Ensnaring){$extra=@('-define:ENSNARING_RUNTIME','-main:EnsnaringChecksMain','Assets/Scripts/EnsnaringStrikeEffect.cs','Assets/Scripts/EnsnaringStrikeSpell.cs','Tools/Tests/EnsnaringRuntimeChecks.cs')}
if($Charm){$extra=@('-define:CALM_RUNTIME,CHARM_RUNTIME','-main:CharmChecksMain','Assets/Scripts/CalmEmotionsEffect.cs','Assets/Scripts/CalmEmotionsSpell.cs','Assets/Scripts/CharmEffects.cs','Assets/Scripts/CharmSpell.cs','Assets/Scripts/FearEffect.cs','Assets/Scripts/BreathWeaponRules.cs','Assets/Scripts/VisionState.cs','Tools/Tests/CalmRuntimeChecks.cs','Tools/Tests/CharmRuntimeChecks.cs')}
if($Enthrall){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,ENTHRALL_RUNTIME';$extra[1]='-main:EnthrallChecksMain';$extra+=@('Assets/Scripts/EnthrallEffect.cs','Assets/Scripts/EnthrallSpell.cs','Tools/Tests/EnthrallRuntimeChecks.cs')}
if($Tentacles){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,TENTACLES_RUNTIME';$extra[1]='-main:TentaclesChecksMain';$extra+=@('Assets/Scripts/BlackTentaclesEffect.cs','Assets/Scripts/BlackTentaclesSpell.cs','Tools/Tests/BlackTentaclesRuntimeChecks.cs')}
if($Hypnotic){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,HYPNOTIC_RUNTIME';$extra[1]='-main:HypnoticChecksMain';$extra+=@('Assets/Scripts/HypnoticPatternSpell.cs','Assets/Scripts/HypnoticPatternVision.cs','Assets/Scripts/HadarEffect.cs','Assets/Scripts/SleetStormEffect.cs','Tools/Tests/HypnoticRuntimeChecks.cs')}
if($Protection){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,PROTECTION_RUNTIME';$extra[1]='-main:ProtectionChecksMain';$extra+=@('Assets/Scripts/EvilGoodProtectionEffect.cs','Assets/Scripts/EvilGoodProtectionSpell.cs','Tools/Tests/ProtectionRuntimeChecks.cs','Assets/Scripts/RangedSpellAttack.cs')}
if($Sanctuary){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,PROTECTION_RUNTIME,SANCTUARY_RUNTIME';$extra[1]='-main:SanctuaryChecksMain';$extra+=@('Assets/Scripts/SanctuaryEffects.cs','Assets/Scripts/SanctuarySpell.cs','Assets/Scripts/SanctuaryTargeting.cs','Assets/Scripts/DirectSpell.cs','Assets/Scripts/MonsterSpellCatalog.cs','Assets/Scripts/MagicMissile.cs','Assets/Scripts/ScorchingRay.cs','Tools/Tests/SanctuaryRuntimeChecks.cs')}
if($Friends){
 $paid=$library.IndexOf('if(!embedded&&!(spell.Bonus?');$record=$library.IndexOf('friendsRepeated=BeginFriendsCast');$counter=$library.IndexOf('var interruption=new SpellInterruption();yield return TryInterruptSpell',$paid)
 if($paid -lt 0 -or $record -le $paid -or $counter -le $record){throw 'Friends must record after action payment and before counterspell'}
}
if($Friends){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,PROTECTION_RUNTIME,SANCTUARY_RUNTIME,FRIENDS_RUNTIME';$extra[1]='-main:FriendsChecksMain';$extra+=@('Assets/Scripts/FriendsCastHistory.cs','Assets/Scripts/FriendsSpell.cs','Tools/Tests/FriendsRuntimeChecks.cs')}
if($Duel){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,PROTECTION_RUNTIME,SANCTUARY_RUNTIME,FRIENDS_RUNTIME,DUEL_RUNTIME';$extra[1]='-main:DuelChecksMain';$extra+=@('Assets/Scripts/CompelledDuelEffect.cs','Assets/Scripts/CompelledDuelSpell.cs','Assets/Scripts/DuelSpellTargets.cs','Tools/Tests/DuelRuntimeChecks.cs','Assets/Scripts/FireStormRules.cs')}
if($Foresight){$extra[0]='-define:CALM_RUNTIME,CHARM_RUNTIME,PROTECTION_RUNTIME,SANCTUARY_RUNTIME,FRIENDS_RUNTIME,FORESIGHT_RUNTIME';$extra[1]='-main:ForesightChecksMain';$extra+=@('Assets/Scripts/ForesightEffect.cs','Assets/Scripts/ForesightSpell.cs','Assets/Scripts/AnimateDeadControl.cs','Tools/Tests/ForesightRuntimeChecks.cs')}
if($Calm){$extra=@('-define:CALM_RUNTIME','-main:CalmChecksMain','Assets/Scripts/CalmEmotionsEffect.cs','Assets/Scripts/CalmEmotionsSpell.cs','Assets/Scripts/FearEffect.cs','Assets/Scripts/BreathWeaponRules.cs','Assets/Scripts/VisionState.cs','Tools/Tests/CalmRuntimeChecks.cs')}
if($Fear){$extra=@('-define:FEAR_RUNTIME','-main:FearChecksMain','Assets/Scripts/FearEffect.cs','Assets/Scripts/FearRoute.cs','Assets/Scripts/FearSpell.cs','Assets/Scripts/CommandEffect.cs','Assets/Scripts/BreathWeaponRules.cs','Assets/Scripts/VisionState.cs','Tools/Tests/FearRuntimeChecks.cs')}
if($Hadar){$extra=@('-define:HADAR_RUNTIME','-main:HadarChecksMain','Assets/Scripts/HadarEffect.cs','Assets/Scripts/HadarSpell.cs','Assets/Scripts/VisionState.cs','Tools/Tests/HadarRuntimeChecks.cs')}
if($LightningArrow){$extra=@('-define:LIGHTNING_ARROW_RUNTIME','-main:LightningArrowChecksMain','Assets/Scripts/LightningArrowSpell.cs','Tools/Tests/LightningArrowRuntimeChecks.cs')}
& $mono $csc -nologo -nowarn:0649,0414 @extra "-out:$out" Tools/Tests/ConjureAnimalsRuntimeChecks.cs Tools/Tests/MapValueStubs.cs Assets/Scripts/ConjureAnimalsEffect.cs Assets/Scripts/ConjureAnimalsSpell.cs Assets/Scripts/ConjureAnimalsControl.cs Assets/Scripts/RouteCostMeter.cs Assets/Scripts/PoisonProtectionEffect.cs Assets/Scripts/CombatState.cs Assets/Scripts/PlayerClasses.cs Assets/Scripts/Subclasses2024.cs $file
if($LASTEXITCODE -ne 0){throw 'Conjure Animals runtime harness compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Conjure Animals runtime checks failed'}
