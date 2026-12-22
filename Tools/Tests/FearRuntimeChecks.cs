using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 bool Confused(int actor)=>false; IEnumerator FollowConfusion(int actor,CommandResolution result){yield break;}
 object crown,domination; IEnumerator FollowCrown(int actor){yield break;}
 IEnumerator FollowDomination(int actor,CommandResolution result){yield break;}
 readonly Dictionary<int,Vector2Int> compelledMoves=new Dictionary<int,Vector2Int>();
 bool CompulsionPending(int actor)=>false;
 IEnumerator FollowCompulsion(int actor){yield break;}
 sealed class CommandResolution {public bool Consumed;}
 readonly CommandEffect commandEffect=new CommandEffect();readonly VisionState vision=new VisionState();
 readonly List<int[]> fearSaveDice=new List<int[]>();readonly List<int> fearDrops=new List<int>();readonly List<string> fearCommands=new List<string>();
 int commandActor=int.MaxValue,forcedSteps;bool fearImmune,canFearMove=true;int fearOrderAnswer=1;
 sealed class Follower {public object Equipped;}
 sealed class SpeciesStub {public int Darkvision;}
 sealed partial class Unit {public bool Dash()=>true;}
 sealed partial class Rescue {public SpeciesStub Species=new SpeciesStub();public bool Dash()=>true;public bool Move(int cost)=>true;}
 sealed partial class MapStub {
  public Vector2Int? RescuePosition;public int RescueSpaces=1,MonsterMovementRemaining=30;
  public int CommandStepCost(int actor,Vector2Int from,Vector2Int to)=>Inside(to,1)?BattleMap.FeetBetween(from,to):int.MaxValue;
  public bool CommandCanEnd(int actor,Vector2Int p)=>Inside(p,1)&&!BattleMap.Overlap(p,1,Player,PlayerSpaces);
  public void Dash(){}public void GrantMonsterDash(int amount){MonsterMovementRemaining+=amount;}
  public bool WithCreatureTransitStep(int actor,Func<bool> action)=>action();public bool WithMovementCost(Vector2Int to,int cost,Func<bool> action)=>action();public bool MoveRescue(Vector2Int to,Func<int,bool> move)=>move(5);
 }
 bool FearConditionImmune(int actor)=>fearImmune;bool HeroismImmune(int actor)=>fearImmune;bool CanSeeOwnBody()=>visible;bool MonsterSeesPlayer=>visible;bool ActorBlinded(int actor)=>false;bool InvisibleWithFaerie(bool player)=>false;
 bool SpiritSees(Unit unit,int id,Vector2Int p,int n)=>visible;
 bool LaughterAlive(int actor)=>actor==0?!combat.PlayerDead:actor==-1?combat.Hp>0:FindSummon(actor)?.Alive==true;
 List<int> BreathTargets(int source,BreathTemplate template){var result=new List<int>{-1};foreach(var unit in map.Units)result.Add(unit.Id);return result;}
 void CommandDrop(int actor){fearDrops.Add(actor);}bool FlameBladeHeld=>false;void ReleaseFlameBlade(string reason){}Follower Undead(Unit unit)=>null;void DropUndeadItem(Follower follower,object item){}
 bool CommandBody(int actor,out Vector2Int p,out int n){string name;return HealingHandsTarget(actor,out p,out n,out name);}
 bool CommandCanMove(int actor)=>canFearMove&&LaughterAlive(actor);void CommandStand(int actor){}
 int CommandBudget(int actor)=>map.MonsterMovementRemaining;int WhispersSpeed(int actor)=>30;
 int FearRisk(int actor,Vector2Int from,Vector2Int to,int n)=>to.x>=10?1:0;
 bool ActorProne(int actor)=>false;void ObserveForcedSharedStop(int actor){}
 IEnumerator ResolveMovement(bool player,Vector2Int cell,bool tactical,bool preserveBusy,bool jumping,bool greaseStep,int? prepaid,int? expectedSpaces){map.MonsterMovementRemaining-=prepaid.Value;map.Monster=cell;forcedSteps++;yield break;}
 IEnumerator MoveSpiritWithReactions(Unit unit,Vector2Int cell,bool step,int? cost){unit.X=cell.x;unit.Y=cell.y;map.MonsterMovementRemaining-=cost.Value;forcedSteps++;yield break;}
 IEnumerator FollowCommandOnly(int actor,CommandResolution result){var order=commandEffect.Take(actor);if(order!=null){fearCommands.Add("command");result.Consumed=true;}yield break;}
 void EndConcentration(string reason){EndFearSpell();concentrationSpell="";}
 static void FRun(TrainingGame g,IEnumerator routine){var stack=new Stack<IEnumerator>();stack.Push(routine);int ticks=0;while(stack.Count>0){if(++ticks>10000)throw new Exception("Fear coroutine stalled");var r=stack.Peek();if(!r.MoveNext()){stack.Pop();continue;}if(g.fearOrderPending)g.fearOrderChoice=g.fearOrderAnswer;if(r.Current is IEnumerator)stack.Push((IEnumerator)r.Current);}}
 static TrainingGame Afraid(){var g=new TrainingGame();g.fearSpell.Begin(0,12);g.fearSpell.Add(-1);g.concentrationSpell="恐惧术";return g;}
 public static void CheckFear()
 {
  var g=new TrainingGame();var template=default(BreathTemplate);BreathTemplate.TryCreate(0,0,1,0,1,10,.5,false,out template,false,30);FRun(g,g.CastFear(template,1));C(g.FearSpellActive(-1)&&g.fearDrops.Contains(-1)&&g.fearSaveDice.Count==1&&g.fearSpell.Expires==10,"failed initial Wisdom creates fright and immediate held-item drop, no damage");C(g.damageActors.Count==0&&g.forcedSteps==0,"casting itself never moves or damages target");
  UnityEngine.Random.D20=20;g=new TrainingGame();FRun(g,g.CastFear(template,1));C(!g.FearSpellActive(-1)&&g.fearDrops.Count==0&&g.concentrationSpell=="","successful initial save drops nothing and no-target spell ends");UnityEngine.Random.D20=1;
  g=new TrainingGame();g.fearImmune=true;FRun(g,g.CastFear(template,1));C(!g.FearSpellActive(-1)&&g.fearDrops.Contains(-1),"fright immunity prevents condition but not independent held-item drop on failed save");
  g=Afraid();g.combat.StartMonsterTurn(false);FRun(g,g.FollowFear(-1));C(!g.combat.MonsterActionAvailable&&g.combat.MonsterBonusActionAvailable&&g.forcedSteps>0,"flee spends one Dash action, leaves bonus available and moves");C(g.map.Monster.x<10&&BattleMap.BodyDistance(g.map.Monster,1,g.map.Player,1)>35,"actual flee runtime chooses risk-free farther route");int count=g.forcedSteps;FRun(g,g.FollowFear(-1));C(g.forcedSteps==count,"duplicate turn hook cannot move again");
  g=Afraid();g.canFearMove=false;g.combat.StartMonsterTurn(false);FRun(g,g.FollowFear(-1));C(g.combat.MonsterActionAvailable&&g.forcedSteps==0,"restrained/no movement does not waste action or mark flee already completed");g.canFearMove=true;FRun(g,g.FollowFear(-1));C(g.forcedSteps>0,"can flee after escaping restraint during the same turn");
  g=Afraid();g.map.Size=1;g.map.Monster=new Vector2Int(0,0);g.combat.StartMonsterTurn(false);FRun(g,g.FollowFear(-1));C(g.combat.MonsterActionAvailable&&g.forcedSteps==0,"nowhere to flee preserves action");
  g=Afraid();C(!g.FearSpellMovementAllowed(-1,new Vector2Int(6,0))&&g.FearSpellMovementAllowed(-1,new Vector2Int(8,0)),"fright forbids closer voluntary movement regardless visibility");g.visible=false;C(!g.FearSpellMovementAllowed(-1,new Vector2Int(6,0)),"losing sight does not itself remove closer-movement prohibition");
  g=Afraid();g.QueueFearEnd(-1);C(g.startStatuses.Count==0,"visible caster gives no end save");g.visible=false;g.QueueFearEnd(-1);g.QueueFearEnd(-1);C(g.startStatuses.Count==1,"unseen caster queues one end save");UnityEngine.Random.D20=20;FRun(g,g.DrainGreaseEntries());C(!g.FearSpellActive(-1)&&g.concentrationSpell=="","successful eligible repeat ends target and final concentration");UnityEngine.Random.D20=1;
  g=Afraid();g.fearSpell.Add(8);g.map.Units.Add(new Unit{Id=8});g.visible=false;UnityEngine.Random.D20=20;FRun(g,g.RepeatFearSave(-1,g.fearSpell.Revision));C(!g.FearSpellActive(-1)&&g.FearSpellActive(8)&&g.concentrationSpell=="恐惧术","repeat success ends only one target");UnityEngine.Random.D20=1;
  foreach(int choice in new[]{1,2}){g=Afraid();g.commandEffect.Add(0,-1,12,CommandWord.Halt);g.fearOrderAnswer=choice;var result=new CommandResolution();FRun(g,g.FollowCommand(-1,result));C(result.Consumed&&g.fearCommands.Count==1&&(choice==1?g.forcedSteps>0:g.forcedSteps==0),"selected simultaneous Fear/Command order controls whether flee happens before skipped remainder");}
  g=Afraid();long old=g.fearSpell.Revision;g.fearSpell.Begin(1,12);g.fearSpell.Add(-1);FRun(g,g.RepeatFearSave(-1,old));C(g.fearSaveDice.Count==0,"replacement revision cancels queued old save");g.worldRounds=11;g.RefreshFearSpell();C(g.concentrationSpell==""&&!g.FearSpellActive(-1),"exact expiry clears all effects");
  g=Afraid();g.combat.KillMonster();g.RefreshFearSpell();C(g.concentrationSpell=="","death removes last target");
  Console.WriteLine("PASS: production Fear cast/drop/immunity, actual flee routine and Dash resources, duplicate/blocked turn hooks, risk-first route, movement restriction, conditional independent end saves, command order and expiry cleanup");
 }
}
class FearChecksMain {static void Main()=>TrainingGame.CheckFear();}
