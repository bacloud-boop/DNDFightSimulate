using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 object label=new object();
 int MagicalType(int id)=>id==0?(PlayerPolymorphed?1:9):id==-1?(MonsterPolymorphed||monsterProfile.IsBeast?1:!monsterProfile.IsHumanoid&&monsterProfile.TypeIndex==9?0:monsterProfile.TypeIndex):FindSummon(id)?.CreatureType??9;
 sealed class Profile {public bool IsHumanoid=true,IsBeast;public int TypeIndex=9;}
 sealed class CalmSpecies {public int Darkvision;}
 sealed partial class Unit {public int CreatureType=1;}
 sealed partial class Rescue {public CalmSpecies Species=new CalmSpecies();}
 sealed partial class MapStub {
  public Vector2Int? RescuePosition;public int RescueSpaces=1;public Func<int,bool> EnemyEligible;
  public IEnumerable<Unit> SceneSummons=>Units;
  public int NearestEnemyInReach(bool player,int reach){int chosen=-1,best=int.MaxValue;if(player&&(EnemyEligible==null||EnemyEligible(0))){best=BattleMap.BodyDistance(Monster,MonsterSpaces,Player,PlayerSpaces);if(best<=reach)chosen=0;}
   foreach(var unit in Units)if(unit.Alive&&(EnemyEligible==null||EnemyEligible(unit.Id))){int d=BattleMap.BodyDistance(Monster,MonsterSpaces,new Vector2Int(unit.X,unit.Y),unit.Spaces);if(d<=reach&&d<best){chosen=unit.Id;best=d;}}return chosen;}
 }
 readonly Profile monsterProfile=new Profile();readonly VisionState vision=new VisionState();readonly FearEffect fearSpell=new FearEffect();readonly List<int[]> calmRolls=new List<int[]>();readonly HashSet<int> neutral=new HashSet<int>();bool PlayerInBeastForm,PlayerPolymorphed,MonsterPolymorphed,heroImmunity,calmBlind;
#if !CHARM_RUNTIME
 bool CharmedBy(int target,int source)=>false;bool MonsterAvoidsTarget(int target)=>CalmIndifferent(-1,target);
#endif
 bool HeroismImmune(int actor)=>heroImmunity;bool Feigning(int actor)=>false;bool NeutralUndead(int actor)=>neutral.Contains(actor);bool ActorBlinded(int actor)=>calmBlind;
 bool MonsterCanSeeTarget(int target)=>visible&&!calmBlind;bool MonsterSeesPlayer=>MonsterCanSeeTarget(0);bool InvisibleWithFaerie(bool player)=>false;
 bool LaughterAlive(int actor)=>actor==0?!combat.PlayerDead:actor==-1?combat.Hp>0:actor==BattleMap.RescueId?!rescueCarrier.Dead:FindSummon(actor)?.Alive==true;
 bool CommandBody(int actor,out Vector2Int p,out int n){string name;return HealingHandsTarget(actor,out p,out n,out name);}
 int VisibilityBetween(bool player,double x,double y,int n,double tx,double ty,int m,bool invisible=false)=>!visible||calmBlind||invisible?2:vision.Quality(x*5,y*5,tx*5,ty*5,0,worldRounds);
 bool SpiritSeesAt(Unit unit,int target,double x,double y,double tx,double ty,int n)=>visible&&!calmBlind;
 void EndConcentration(string reason){
#if FORESIGHT_RUNTIME
 foresightChannel=null;
#endif
#if ENTHRALL_RUNTIME
 EndEnthrall();
#endif

#if TENTACLES_RUNTIME
 EndBlackTentacles();
#endif

#if DUEL_RUNTIME
 EndDuel();
#endif
#if FRIENDS_RUNTIME
 EndFriends();
#endif
#if PROTECTION_RUNTIME
 EndEvilGoodProtection();
#endif
#if HYPNOTIC_RUNTIME
 EndHypnotic();
#endif
 EndCalmEmotions();concentrationSpell="";}
 static TrainingGame Calm(){var g=new TrainingGame();g.map.EnemyEligible=g.MonsterHostileTo;return g;}
 static void CR(TrainingGame g,IEnumerator routine){var stack=new Stack<IEnumerator>();stack.Push(routine);int ticks=0;while(stack.Count>0){if(++ticks>1000)throw new Exception("Calm coroutine stalled");var next=stack.Peek();if(!next.MoveNext()){stack.Pop();continue;}if(next.Current is IEnumerator)stack.Push((IEnumerator)next.Current);}}
 static void CalmCast(TrainingGame g,bool immunity=false,bool voluntary=true){var modes=new Dictionary<int,int>{{-1,immunity?0:1}};var toward=new Dictionary<int,HashSet<int>>{{-1,new HashSet<int>{0}}};var willing=voluntary?new HashSet<int>{0,-1}:new HashSet<int>();CR(g,g.CastCalmEmotions(new Vector2Int(3,0),5,modes,toward,willing));}
 public static void CheckCalm()
 {
  var g=Calm();CalmCast(g);C(g.CalmIndifferent(-1,0)&&g.CalmConditionImmune(0)&&g.calmRolls.Count==0,"per-target modes and voluntary-failure casting avoid unwanted shared mode or dice");C(g.concentrationSpell=="安定心神"&&g.calmEmotions.Expires==10,"one minute concentration");
  C(!g.MonsterHostileTo(0)&&g.map.NearestEnemyInReach(true,100)==-1,"indifferent player excluded by actual hostile predicate and nearest target selection");g.CalmMonsterDodge();C(g.combat.MonsterDodgeActive&&!g.combat.MonsterActionAvailable&&g.MonsterDodgeAgainst(0),"no other enemies uses one action to Dodge");UnityEngine.Random.Dice.Enqueue(2);UnityEngine.Random.Dice.Enqueue(19);var save=g.RollD20Test(false,ability:1);C(save.Dice.Length==2&&save.Value==19,"actual common Dexterity saving runtime gains Dodge advantage");g.visible=false;C(!g.MonsterDodgeAgainst(0),"unseen attacker not penalized by Dodge");g.visible=true;g.combat.MonsterParalyzed=true;C(!g.combat.MonsterDodgeActive,"incapacitation suppresses Dodge");g.combat.MonsterParalyzed=false;g.combat.StartMonsterTurn(false);C(!g.combat.MonsterDodgeActive,"Dodge expires at next monster turn start");
  g=Calm();g.map.Units.Add(new Unit{Id=8,X=8,Y=0});CalmCast(g);C(g.map.NearestEnemyInReach(true,100)==8&&!g.CalmMonsterIdle,"monster can still select another hostile enemy");g.CalmMonsterDodge();C(g.combat.MonsterActionAvailable,"remaining hostile enemy prevents idle Dodge");
  g=Calm();UnityEngine.Random.D20=20;CalmCast(g,false,false);C(!g.CalmIndifferent(-1,0)&&!g.CalmConditionImmune(0)&&g.concentrationSpell=="","successful charisma saves apply neither mode and empty spell ends");UnityEngine.Random.D20=1;
  g=Calm();g.PlayerInBeastForm=true;g.PlayerPolymorphed=true;g.monsterProfile.IsHumanoid=false;g.map.RescuePosition=new Vector2Int(4,0);var targets=g.CalmTargets(new Vector2Int(3,0));C(targets.Count==1&&targets[0]==BattleMap.RescueId,"only Humanoids affected, rescuer included but beast and configured monster type excluded");
  g=Calm();g.map.Contained=true;C(!g.CalmTargets(new Vector2Int(3,0)).Contains(0),"swallowed creature excluded from outside sphere");g.map.Contained=false;g.map.PlayerScene=1;C(!g.CalmTargets(new Vector2Int(3,0)).Contains(-1),"other-plane creature excluded");
  g=Calm();CalmCast(g);g.map.Monster=new Vector2Int(20,20);C(g.CalmIndifferent(-1,0),"leaving original sphere does not end attached effect");g.NoteCalmDamage(-1,0,g.map.Monster,1,0);C(g.CalmIndifferent(-1,0),"zero damage never breaks indifference");g.NoteCalmDamage(-1,1,g.map.Monster,1,0);C(!g.CalmIndifferent(-1,0)&&g.CalmConditionImmune(0),"positive damage ends only damaged target's indifference, preserves immunity mode");
  g=Calm();g.calmEmotions.Begin(0,12);g.calmEmotions.Add(0,false,new[]{-1});g.calmEmotions.Add(-1,true,null);g.concentrationSpell="安定心神";g.map.Units.Add(new Unit{Id=8,X=2,Y=0});g.NoteCalmDamage(8,1,new Vector2Int(2,0),1,0);C(!g.calmEmotions.HasIndifference(0,0)&&g.CalmConditionImmune(-1),"witnessing ally damage ends only witness's indifferent mode");
  g=Calm();g.calmEmotions.Begin(0,12);g.calmEmotions.Add(0,false,new[]{-1});g.concentrationSpell="安定心神";g.visible=false;g.NoteCalmDamage(8,1,new Vector2Int(2,0),1,0);C(g.calmEmotions.HasIndifference(0,0),"unseen ally damage does not trigger witnessed damage");g.visible=true;g.neutral.Add(8);g.NoteCalmDamage(8,1,new Vector2Int(2,0),1,0);C(g.calmEmotions.HasIndifference(0,0),"uncontrolled neutral undead not treated as ally");
  g=Calm();g.calmEmotions.Begin(0,12);g.calmEmotions.Add(-1,true,null);g.fearSpell.Begin(0,12);g.fearSpell.Add(-1);C(!g.FearSpellActive(-1)&&g.fearSpell.Active(-1,0),"production fear predicate suppresses raw still-timed condition");g.EndCalmEmotions();C(g.FearSpellActive(-1),"ending immunity restores still-valid fear");
  g=Calm();CalmCast(g);g.map.Player=new Vector2Int(2,0);g.map.Monster=new Vector2Int(0,0);var cone=default(BreathTemplate);BreathTemplate.TryCreate(0,0,1,0,1,8,.5,false,out cone,false,30);C(!g.MonsterCalmSafeTemplate(cone),"monster cone forbidden when it would hit indifferent player");C(g.MonsterAreaHostiles(new Vector2Int(2,0),5)==0,"area planner rejects a center covering indifferent player");g.map.Units.Add(new Unit{Id=8,X=8,Y=0});C(g.MonsterAreaHostiles(new Vector2Int(8,0),5)==1,"area planner still scores safe hostile-only center");
  g=Calm();CalmCast(g);g.worldRounds=10;g.RefreshCalmEmotions();C(g.concentrationSpell==""&&!g.CalmConditionImmune(0)&&!g.CalmIndifferent(-1,0),"exact expiry cleans all target modes");
  Console.WriteLine("PASS: production Calm Emotions target types/per-target modes/optional save, attached duration, hostile filtering, action Dodge and Dexterity dice, damage/witness/ally distinctions, fear suppression and safe NPC area planning");
 }
}
class CalmChecksMain {static void Main()=>TrainingGame.CheckCalm();}
