using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
public static class MonsterSpellSequence {public static int AttackBonus(int p,int a)=>0;}
public static class CreatureCover {public struct Body {public Body(double x,double y,int n){}}}
public sealed partial class TrainingGame
{
 bool DispelEvilActive=>false;bool DispelEvilType(int actor)=>false;
 // Explicit scene/sense/secondary-condition hosts; production attack coroutine remains intact.
 sealed partial class MapStub {public int DistanceFeet=>BattleMap.BodyDistance(Player,PlayerSpaces,Monster,MonsterSpaces);public int CreatureCoverFromPoint(Vector2Int p,int actor)=>0;public int CreatureCoverAt(int a,int b,CreatureCover.Body from,CreatureCover.Body to)=>0;}
 sealed partial class Unit {public bool Restrained,Dodging,ControllerReady=true,FeignDeath;public int EffectiveSpeed=30,Armor=10;}
 sealed class ProtectionFighter {public bool ConsumeAdvantage(int n)=>false;public void RecordMiss(int n){}}
 readonly ProtectionFighter fighter=new ProtectionFighter();sealed class ProtectionMonsterSpells {public int Ability=4;}readonly ProtectionMonsterSpells monsterSpells=new ProtectionMonsterSpells();readonly Breath monsterBreathing=new Breath();int PlayerAquaticD20Penalty=>0;bool mirrorIntercepted;
 bool SummonTarget(int id,out Vector2Int p,out int n,out string name)=>HealingHandsTarget(id,out p,out n,out name);
 int Visibility(bool a,bool b)=>visible?0:2;bool SpiritSees(Unit u,int id,Vector2Int p,int n)=>visible;
 bool Entangled(bool p)=>false;bool FaerieAdvantage(int actor,bool seen,int source=0)=>false;bool MentalDisadvantage(bool p)=>false;bool RayAttackDisadvantage(bool p,int a)=>false;bool BlurDisadvantage(bool source,bool target)=>false;
 int EffectiveMonsterAbility(int a)=>10;void BreakOrdinaryInvisibility(bool p,string reason){}bool PerceivesWithSpecialSense(bool a,bool b)=>false;IEnumerator ResolvePlayerHitDefense(int value,long total,bool sees,bool special,int cover){yield break;}
 bool HealingHandsCanTouch(int a,int b){Vector2Int x,y;int n,m;string label;return map.SameScene(a,b)&&HealingHandsTarget(a,out x,out n,out label)&&HealingHandsTarget(b,out y,out m,out label)&&BattleMap.BodyDistance(x,n,y,m)<=5;}
 static TrainingGame Protected(){var g=Charmer();g.evilGoodWilling=true;return g;}
 public static void CheckProtection(){
  var g=Protected();g.evilGoodWilling=false;C(g.EvilGoodError()!=""&&!g.combat.BattleStarted,"consent validation before action");g.evilGoodWilling=true;g.evilGoodTarget=-1;C(g.EvilGoodError()!="","out of touch target blocked");g.evilGoodTarget=0;C(g.EvilGoodError()==""&&g.combat.TryUseMagicAction(),"self touch valid and caller pays real magic action");g.CastEvilGoodProtection(0);C(g.concentrationSpell==EvilGoodTitle&&g.evilGoodProtection.Expires==100&&!g.combat.ActionAvailable,"actual cast grants ten-minute one-target protection");
  for(int t=0;t<14;t++){g.monsterProfile.TypeIndex=t;bool yes=t==0||t==2||t==5||t==6||t==7||t==13;C(g.EvilGoodAttackPenalty(-1,0)==yes&&g.NewCharmImmune(0,-1)==yes&&g.NewFearImmune(0,-1)==yes,"type filter "+t);C(!g.EvilGoodAttackPenalty(-1,8),"nearby actor not automatically protected");}
  g.monsterProfile.TypeIndex=13;g.MonsterPolymorphed=true;C(!g.EvilGoodAttackPenalty(-1,0),"current Beast transformation overrides configured Undead");g.MonsterPolymorphed=false;g.map.Units.Add(new Unit{Id=8,CreatureType=7});C(g.EvilGoodAttackPenalty(8,0)&&!g.EvilGoodAttackPenalty(0,0),"summon Fiend source protected against, humanoid source not");
  g.map.Units.Add(new Unit{Id=9,Alive=false});g.evilGoodTarget=9;C(g.EvilGoodError()!="","stale dead summon cannot be protected");g.evilGoodTarget=0;
  g.charms.Add("old monster charm",-1,0,0);C(g.CharmedBy(0,-1)&&g.NewCharmImmune(0,-1),"existing source charm remains active while new same-source charm blocked");g.evilGoodProtection.Clear();g.CastEvilGoodProtection(0);C(g.CharmedBy(0,-1),"casting protection does not remove or suppress existing Charmed");
  var failed=new HashSet<int>();UnityEngine.Random.Dice.Enqueue(2);UnityEngine.Random.Dice.Enqueue(19);CR(g,g.RollMappedAbilitySave(0,-1,14,failed,"existing fear save",3,avoidsFrightened:true));C(g.calmRolls[g.calmRolls.Count-1].Length==2&&!failed.Contains(0),"actual mapped save runtime grants advantage vs protected fear source");
  UnityEngine.Random.Dice.Enqueue(2);CR(g,g.RollMappedAbilitySave(0,-1,14,failed,"unrelated spell",3));C(g.calmRolls[g.calmRolls.Count-1].Length==1,"unrelated saving throw has no protection advantage");
  g.worldRounds=99;g.RefreshEvilGoodProtection();C(g.EvilGoodAttackPenalty(-1,0),"active through last round");g.worldRounds=100;g.RefreshEvilGoodProtection();C(g.concentrationSpell==""&&!g.EvilGoodAttackPenalty(-1,0),"exact expiry clears concentration and penalties");
  g=Protected();g.CastEvilGoodProtection(0);g.monsterProfile.TypeIndex=13;UnityEngine.Random.Dice.Enqueue(20);UnityEngine.Random.Dice.Enqueue(1);var hit=new SpellAttackResult();CR(g,g.RollMappedSpellAttack(-1,0,0,"protected attack",hit));C(!hit.Hit&&g.calmRolls[g.calmRolls.Count-1].Length==2,"actual spell attack takes lower natural1 against protection");
  g.combat.ApplyGuidingLight(true);UnityEngine.Random.Dice.Enqueue(20);hit=new SpellAttackResult();CR(g,g.RollMappedSpellAttack(-1,0,0,"cancelled advantage",hit));C(hit.Hit&&hit.Critical&&g.calmRolls[g.calmRolls.Count-1].Length==1,"actual attack advantage cancels protection disadvantage and preserves natural20 critical");
  C(!EvilGoodProtectionEffect.ValidTime(-1)&&!EvilGoodProtectionEffect.ValidTime(long.MaxValue-99),"time overflow rejected");g=Protected();g.worldRounds=long.MaxValue-100;g.CastEvilGoodProtection(0);C(g.evilGoodProtection.Expires==long.MaxValue,"maximum legal time has exact non-overflowing expiry");
  Console.WriteLine("PASS: actual Protection cast/consent/touch, source types/form/summons, target isolation, new condition immunity vs retained old charm, mapped repeat-save advantage and exact duration");
 }
}
class ProtectionChecksMain {static void Main()=>TrainingGame.CheckProtection();}
