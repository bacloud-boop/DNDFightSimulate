using System;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly BattleMap map=new BattleMap();readonly CompelledDuelEffect compelledDuel=new CompelledDuelEffect();bool DuelActive=>compelledDuel.Active(0);
 bool CommandBody(int id,out Vector2Int p,out int n)=>map.SceneBody(id,out p,out n);
 static Vector2Int D(int x,int y=0)=>new Vector2Int(x,y);static void C(bool yes,string text){if(!yes)throw new Exception(text);}
 public static void CheckDuelMovement(){
  var g=new TrainingGame();g.map.Place(false,D(5));g.map.Lock();g.compelledDuel.Begin(-1,0);g.map.VoluntaryMovement=g.DuelMoveAllowed;
  C(g.map.CanMoveMonsterTo(D(6))&&!g.map.CanMoveMonsterTo(D(7)),"native walk boundary30/35");
  C(g.map.CommandStepCost(-1,D(5),D(6))<int.MaxValue&&g.map.CommandStepCost(-1,D(6),D(7))==int.MaxValue,"actual Command/Whispers planner step cost rejects exit boundary");
  C(g.map.CanReactionStep(-1,D(6)),"actual reaction predicate allows step toward boundary");C(g.map.MoveMonster(D(6)),"native move to boundary");C(!g.map.CanReactionStep(-1,D(7)),"actual reaction predicate blocks exit30ft");
  int budget=g.map.MonsterMovementRemaining;C(g.map.ForceMoveAway(false,g.map.Player,g.map.PlayerSpaces,5)==5&&g.map.Monster==D(7)&&g.map.MonsterMovementRemaining==budget,"native physical push crosses boundary without spending movement");
  g=new TrainingGame();g.map.Place(false,D(9,9));g.map.Lock();var unit=new SummonedUnit(8,"test",10,10,30,2,1);C(g.map.AddSummon(unit,D(5)),"add target unit");g.compelledDuel.Begin(8,0);g.map.VoluntaryMovement=g.DuelMoveAllowed;C(g.map.CanTeleportSummon(8,D(6),60)&&!g.map.CanTeleportSummon(8,D(7),60),"native voluntary teleport constrained by endpoint30ft");
  g=new TrainingGame();g.map.Place(false,D(9,9));g.map.Lock();unit=new SummonedUnit(9,"mount",20,10,60,3,1);C(g.map.AddSummon(unit,D(1))&&g.map.MountSummon(9),"mount target carries caster");g.compelledDuel.Begin(9,0);g.map.VoluntaryMovement=g.DuelMoveAllowed;C(g.map.CanTeleportSummon(9,D(7),60),"mounted target and caster travel together, no false distance restriction");
  Console.WriteLine("PASS: actual Duel predicate with native map walk, Command/Whispers costs, reaction step, forced push, voluntary teleport and mounted shared footprint");
 }
}
class DuelMapChecksMain {static void Main()=>TrainingGame.CheckDuelMovement();}
