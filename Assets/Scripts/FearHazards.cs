using System;
using UnityEngine;
public sealed partial class TrainingGame
{
 bool FearHazardCell(int actor,Vector2Int p,int n)
 {
  if(!WhispersSafeCell(actor,p,n))return true;
  if(sleetStorm.Scene==map.SceneOf(actor)&&sleetStorm.Intersects(p.x,p.y,n,worldRounds))return true;
  if(hadar.Scene==map.SceneOf(actor)&&hadar.Intersects(p.x,p.y,n,worldRounds))return true;
  if(!ActorDiving(actor)&&stinkingCloud.Scene==map.SceneOf(actor)&&stinkingCloud.Intersects(p.x,p.y,n,worldRounds))return true;
  if(moonbeam.Scene==map.SceneOf(actor)&&moonbeam.Intersects(p.x,p.y,n,worldRounds)&&moonbeam.Available(actor,terrainTurn,worldRounds))return true;
  if(guardians.Available(actor,terrainTurn,worldRounds)&&map.SameScene(0,actor)&&!map.IsContained(true)&&BattleMap.BodyDistance(p,n,map.Player,map.PlayerSpaces)<=15)return true;
  if(GustMover(actor)&&CurrentGust().Intersects(p.x,p.y,n))return true;
  return cordon.Strongest(actor,p.x,p.y,n,map.SceneOf(actor),worldRounds)!=null;
 }
 bool FearOpportunityRisk(int actor,Vector2Int from,Vector2Int to,int n)
 {
  if(combat.Aftermath||actor==BattleMap.RescueId)return false;
  if(actor==-1){
   int ps,ms;if(PlayerWeaponReactionReady&&combat.PlayerCanAct&&combat.PlayerReactionAvailable&&!combat.PlayerReactionsBlocked&&!combat.PlayerOpportunityBlocked&&BattleMap.LeavesReach(from,to,map.Player,PlayerMeleeReach,n,map.PlayerSpaces)&&OpportunitySight(false,from,to,PlayerMeleeReach,out ps,out ms))return true;
   foreach(var unit in map.SceneSummons)if(unit.Alive&&unit.ControllerReady&&CanSpiritOpportunity(unit)&&(!IsSteed(unit)||!ControlledSteed)&&unit.ReactionAvailable&&BattleMap.LeavesReach(from,to,new Vector2Int(unit.X,unit.Y),UndeadOpportunityReach(unit),n,unit.Spaces)){
    double at=VisionState.ReachExit(from.x,from.y,to.x,to.y,n,unit.X,unit.Y,unit.Spaces,UndeadOpportunityReach(unit));var body=MovingBodyAt(from,to,n,at);
    if(at>=0&&SpiritSeesAt(unit,-1,unit.X,unit.Y,body.X,body.Y,n))return true;
   }
   return false;
  }
  if(MonsterAvoidsTarget(actor)||!MonsterCanCastAttack||!combat.MonsterCanAct||!combat.MonsterReactionAvailable||combat.MonsterReactionsBlocked||combat.MonsterOpportunityBlocked||!BattleMap.LeavesReach(from,to,map.Monster,MonsterAttackReach,n,map.MonsterSpaces))return false;
  if(actor==0){if(haste.Disengaged)return false;if(PlayerInBeastForm&&BeastAttack.Find(PlayerBeast.name).Agile)return false;int ps,ms;return OpportunitySight(true,from,to,MonsterAttackReach,out ps,out ms);}
  var moving=FindSummon(actor);if(moving==null||moving.Disengaged)return false;double exit=VisionState.ReachExit(from.x,from.y,to.x,to.y,n,map.Monster.x,map.Monster.y,map.MonsterSpaces,MonsterAttackReach);var target=MovingBodyAt(from,to,n,exit);
  return exit>=0&&VisibilityBetween(false,map.Monster.x,map.Monster.y,map.MonsterSpaces,target.X,target.Y,n)<2;
 }
 int FearRisk(int actor,Vector2Int from,Vector2Int to,int n)=>FearHazardCell(actor,to,n)||FearOpportunityRisk(actor,from,to,n)?1:0;
}
