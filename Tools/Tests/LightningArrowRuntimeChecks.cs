using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 sealed class ArrowTurns {public bool Active;}
 sealed class ArrowCaster {public bool CanCast=true;}
 sealed class SpellInterruption {public bool Cancelled;}
 sealed class ArrowWeapon {public bool IsMelee;public string Name="test bow";}
 sealed class ArrowFighter {public int Misses;public void RecordMiss(int level){Misses++;}}
 sealed partial class MapStub {public int DistanceFeet=>BattleMap.BodyDistance(Player,PlayerSpaces,Monster,MonsterSpaces);}
 readonly ArrowTurns summonTurns=new ArrowTurns();readonly ArrowCaster playerResurrectionCaster=new ArrowCaster();readonly ArrowFighter fighter=new ArrowFighter();
 readonly List<int[]> arrowShownDice=new List<int[]>();readonly List<int> arrowShownSides=new List<int>();
 bool CanCastInCurrentForm=true,arrowVoice=true,arrowArmor=true,arrowCountered,arrowAccept=true;int spellCastSequence,voiceEvents,originalWeaponEffects,arrowRayPenalty,arrowReductionCalls;
 bool ArmorSpellAllowed(string name)=>arrowArmor;bool SpellVoiceAllowed(bool player,string name)=>arrowVoice;
 void PlayerCastWhileSubmerged(string name){voiceEvents++;}
 IEnumerator TryInterruptSpell(bool player,string name,SpellInterruption result){result.Cancelled=arrowCountered;yield break;}
 static void ARun(TrainingGame g,IEnumerator routine){var stack=new Stack<IEnumerator>();stack.Push(routine);int ticks=0;while(stack.Count>0){if(++ticks>1000)throw new Exception("Lightning Arrow coroutine stalled");var r=stack.Peek();if(!r.MoveNext()){stack.Pop();continue;}if(g.lightningArrowPromptPending)g.lightningArrowChoice=g.arrowAccept?1:2;if(r.Current is IEnumerator)stack.Push((IEnumerator)r.Current);}}
 static TrainingGame ArrowNew(){var g=New();g.combat.SetSpeciesHpBonus(true,100,true);return g;}
 public static void CheckLightningArrow()
 {
  var g=ArrowNew();ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.combat.Hp==968&&g.originalWeaponEffects==0&&!g.combat.BonusActionAvailable,"hit replaces whole original weapon packet and riders with exactly4d8, spends one bonus");C(g.arrowShownDice[0].Length==4&&g.spellCastSequence==1&&g.voiceEvents==1&&g.concentrationSpell=="咒唤兽群","instant spell preserves concentration and uses ordinary casting/voice entry");
  g=ArrowNew();ARun(g,g.ProductionLightningAttack(1,100,10,false));C(g.combat.Hp==984&&g.fighter.Misses==1&&g.originalWeaponEffects==0,"natural1 miss still deals half4d8 and records original miss once");
  g=ArrowNew();ARun(g,g.ProductionLightningAttack(20,100,10,true));C(g.combat.Hp==984&&g.arrowShownDice[0].Length==4&&g.fighter.Misses==1,"underwater automatic miss overrides natural20 and never doubles miss damage");
  g=ArrowNew();g.map.Units.Add(new Unit{Id=8,X=9,Y=0});g.map.Units.Add(new Unit{Id=9,X=10,Y=0});ARun(g,g.ProductionLightningAttack(20,22,10,false));C(g.combat.Hp==936&&g.arrowShownDice[0].Length==8&&g.arrowShownDice[1].Length==2,"critical doubles only direct dice, never splash");C(g.damageActors.Count==2&&g.damageActors[0]==-1&&g.damageActors[1]==8,"original target excluded from splash and exact10ft ally included while15ft excluded");
  g=ArrowNew();g.lightningArrowSlot=9;g.map.Units.Add(new Unit{Id=8,X=9,Y=0});ARun(g,g.ProductionLightningAttack(20,22,10,false));C(g.arrowShownDice[0].Length==20&&g.arrowShownDice[1].Length==8&&g.combat.Hp==840,"ninth slot is10d8 direct (20d8 critical),8d8 splash, no damage modifier");
  g=ArrowNew();g.map.Monster=new Vector2Int(1,0);ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.combat.PlayerHp==94&&g.damageActors.Contains(0)&&g.arrowReductionCalls==2,"nearby caster takes splash; direct and shared burst are separate damage rolls");
  g=ArrowNew();g.map.Monster=new Vector2Int(1,0);g.combat.ApplyDamage(995);ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.combat.Hp==0&&g.combat.PlayerHp==94&&g.damageActors.Contains(0),"lethal primary damage preserves snapshot center and still resolves secondary targets");
  g=ArrowNew();g.map.Monster=new Vector2Int(1,0);g.arrowRayPenalty=1;g.combat.DamageResistance=(p,t)=>t==7;UnityEngine.Random.D20=20;ARun(g,g.ProductionLightningAttack(1,1,10,false));C(g.combat.Hp==993&&g.combat.PlayerHp==107,"Ray reduction before miss/save half; lightning resistance after half, flooring each step");UnityEngine.Random.D20=1;
  g=ArrowNew();g.arrowAccept=false;ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.combat.Hp==993&&g.originalWeaponEffects==1&&g.combat.BonusActionAvailable&&g.spellCastSequence==0,"decline preserves original damage/riders and bonus for another trigger");
  g=ArrowNew();g.arrowCountered=true;ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.combat.Hp==993&&g.originalWeaponEffects==1&&!g.combat.BonusActionAvailable&&g.arrowShownDice.Count==0,"counterspell consumes bonus but restores original hit with no lightning dice");
  g=ArrowNew();g.arrowCountered=true;ARun(g,g.ProductionLightningAttack(1,1,10,false));C(g.combat.Hp==1000&&g.originalWeaponEffects==0&&g.fighter.Misses==1,"countered spell on miss remains original miss");
  g=ArrowNew();ARun(g,g.ProductionLightningAttack(12,15,10,false,true));C(g.originalWeaponEffects==1&&g.combat.BonusActionAvailable,"actual attack hook ignores melee weapons");
  g=ArrowNew();g.terrainActor=-1;C(!g.LightningArrowReady,"offturn cannot bonus cast");g.terrainActor=0;g.summonTurns.Active=true;C(!g.LightningArrowReady,"summon phase blocked");g.summonTurns.Active=false;g.arrowVoice=false;C(!g.LightningArrowReady,"silence blocked");g.arrowVoice=true;g.arrowArmor=false;C(!g.LightningArrowReady,"somatic/armor entry gate");g.arrowArmor=true;g.playerResurrectionCaster.CanCast=false;C(!g.LightningArrowReady,"revival casting fatigue gate");
  g=ArrowNew();g.map.Contained=true;g.map.Monster=new Vector2Int(0,0);g.map.Units.Add(new Unit{Id=8,X=0,Y=0});ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.damageActors.Contains(0)&&!g.damageActors.Contains(8),"internal splash affects swallowed caster but not external summon");
  g=ArrowNew();g.map.PlayerSpaces=2;g.map.MonsterSpaces=2;g.map.Units.Add(new Unit{Id=8,X=10,Y=0});ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.damageActors.Contains(8)&&g.map.LastCoverSpaces==2,"multi-cell target footprint supplies splash distance and save-cover origin");
  g=ArrowNew();g.neutralSanctuaryBlock=true;ARun(g,g.ProductionLightningAttack(12,15,10,false));C(g.combat.Hp==993&&g.originalWeaponEffects==1&&!g.combat.BonusActionAvailable&&g.arrowShownDice.Count==0,"Sanctuary rejects paid new Lightning Arrows, preserving original weapon7 and riders without direct/splash spell damage");
  Console.WriteLine("PASS: production Lightning Arrow attack hook, hit/miss/crit replacement, bonuses and riders skipped, upcast, splash exclusion/range, lethal center, counters, decline, underwater, cover and typed damage ordering");
 }
}
class LightningArrowChecksMain {static void Main()=>TrainingGame.CheckLightningArrow();}
