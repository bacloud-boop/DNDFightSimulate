using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly FearEffect fearSpell=new FearEffect();bool fearCasting,fearOrderPending,fearFirst=true;int fearOrderChoice;
 bool FearSpellActive(int actor)=>!HolyShield(actor,0)&&fearSpell.Active(actor,worldRounds)&&!FearConditionImmune(actor);
 void EndFearSpell(){fearSpell.Clear();startStatuses.RemoveAll(e=>e.Kind==12);}
 void RefreshFearSpell(){foreach(int actor in fearSpell.Targets())if(!LaughterAlive(actor))fearSpell.Remove(actor);if(!fearCasting&&concentrationSpell=="恐惧术"&&(fearSpell.Count==0||worldRounds>=fearSpell.Expires))EndConcentration("所有恐惧术目标摆脱效果、死亡或持续时间结束");}
 bool FearSourceSeen(int actor)
 {
  if(!map.SameScene(0,actor))return false;if(actor==0)return CanSeeOwnBody();if(actor==-1)return MonsterSeesPlayer;
  var unit=FindSummon(actor);if(unit!=null)return SpiritSees(unit,0,map.Player,map.PlayerSpaces);
  if(actor!=BattleMap.RescueId||!map.RescuePosition.HasValue||ActorBlinded(actor)||InvisibleWithFaerie(true))return false;
  var from=map.RescuePosition.Value;for(int y=0;y<map.RescueSpaces;y++)for(int x=0;x<map.RescueSpaces;x++)for(int j=0;j<map.PlayerSpaces;j++)for(int i=0;i<map.PlayerSpaces;i++)if((map.SceneOf(actor)>0?0:vision.Quality((from.x+x)*5,(from.y+y)*5,(map.Player.x+i)*5,(map.Player.y+j)*5,rescueCarrier.Species.Darkvision,worldRounds))<2)return true;return false;
 }
 bool FearSpellVisible(int actor)=>FearSpellActive(actor)&&FearSourceSeen(actor);
 bool FearSpellMovementAllowed(int actor,Vector2Int cell,bool additionalFear=false)
 {
  if(!additionalFear&&!FearSpellActive(actor)||!map.SameScene(0,actor))return true;Vector2Int from;int n;if(!CommandBody(actor,out from,out n))return true;
  int before=BattleMap.BodyDistance(from,n,map.Player,map.PlayerSpaces);foreach(var step in BattleMap.MovementAnchors(from,cell))if(BattleMap.BodyDistance(step,n,map.Player,map.PlayerSpaces)<before)return false;return true;
 }
 IEnumerator CastFear(BreathTemplate template,int caster)
 {
  if(!template.Valid||!fearSpell.Begin(worldRounds,8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)])))yield break;
  fearCasting=true;long revision=fearSpell.Revision;concentrationSpell="恐惧术";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=fearSpell.Expires;
  try{
   var failed=new HashSet<int>();foreach(int actor in BreathTargets(0,template))yield return RollMappedAbilitySave(actor,0,fearSpell.Dc,failed,"恐惧术",3,avoidsFrightened:true);
   if(revision!=fearSpell.Revision)yield break;
   foreach(int actor in failed)if(LaughterAlive(actor)){if(!NewFearImmune(actor,0))fearSpell.Add(actor);CommandDrop(actor);if(actor==0&&FlameBladeHeld)ReleaseFlameBlade("恐惧术丢弃手持物");if(actor>0){var follower=Undead(FindSummon(actor));if(follower!=null&&follower.Equipped!=null)DropUndeadItem(follower,follower.Equipped);}history.Insert(0,"恐惧术："+TransitActorName(actor)+(NewFearImmune(actor,0)?"感知失败，丢弃手持物；免疫恐慌。":"感知失败，丢弃手持物并恐慌；每回合自动疾走并沿风险路段最少的路线逃离。"));}
  }finally{fearCasting=false;RefreshFearSpell();}
 }
 bool FearEndAvailable(int actor)=>!fearSpell.Panic&&fearSpell.Available(actor,terrainTurn,false,worldRounds)&&LaughterAlive(actor)&&!FearSourceSeen(actor);
 void QueueFearEnd(int actor){if(FearEndAvailable(actor)&&fearSpell.Claim(actor,terrainTurn,false,worldRounds))startStatuses.Add(new StartStatus{Actor=actor,Kind=12,Revision=fearSpell.Revision});}
 IEnumerator RepeatFearSave(int actor,long revision)
 {
  if(revision!=fearSpell.Revision||!fearSpell.Active(actor,worldRounds)||!LaughterAlive(actor))yield break;
  var failed=new HashSet<int>();yield return RollMappedAbilitySave(actor,0,fearSpell.Dc,failed,"恐惧术回合末",3,avoidsFrightened:true);
  if(revision!=fearSpell.Revision)yield break;if(!failed.Contains(actor)){fearSpell.Remove(actor);history.Insert(0,TransitActorName(actor)+"通过回合末感知豁免，摆脱恐惧术。");}RefreshFearSpell();
 }
 List<int> PlanFearRoute(int actor,int budget)
 {
  Vector2Int from;int n;if(actor==0||!map.SameScene(0,actor)||!CommandBody(actor,out from,out n))return new List<int>();int width=map.Size;
  return FearRoute.Plan(width,from.y*width+from.x,budget,(a,b)=>map.CommandStepCost(actor,new Vector2Int(a%width,a/width),new Vector2Int(b%width,b/width)),c=>BattleMap.BodyDistance(new Vector2Int(c%width,c/width),n,map.Player,map.PlayerSpaces),(a,b)=>FearRisk(actor,new Vector2Int(a%width,a/width),new Vector2Int(b%width,b/width),n),c=>map.CommandCanEnd(actor,new Vector2Int(c%width,c/width)));
 }
 void FearDash(int actor)
 {
  if(actor==0){if(combat.Aftermath?combat.TryUseObjectAction():combat.TryUseAction())map.Dash();}
  else if(actor==-1){if(combat.TryUseCompelledMonsterAction())map.GrantMonsterDash(combat.MonsterSpeed);}
  else if(actor==BattleMap.RescueId)rescueCarrier.Dash();else FindSummon(actor)?.Dash();
 }
 IEnumerator FollowFear(int actor)
 {
  if(!FearSpellActive(actor)||!CommandCanMove(actor)||!fearSpell.Claim(actor,terrainTurn,true,worldRounds))yield break;
  int oldActor=commandActor;bool busy=rolling;commandActor=actor;rolling=true;
  try{
   if(actor==0){if(fearSpell.Panic)FearDash(actor);yield break;}
   int potential=(int)Math.Min(int.MaxValue,(long)CommandBudget(actor)+WhispersSpeed(actor));if(PlanFearRoute(actor,potential).Count==0){
    if(fearSpell.Panic)FearDash(actor);
    history.Insert(0,TransitActorName(actor)+(fearSpell.Panic?"摄心目光：尝试疾走，无路可逃。":"恐惧术：无处可逃，未额外消耗动作。"));yield break;}
   FearDash(actor);CommandStand(actor);var route=PlanFearRoute(actor,CommandBudget(actor));
   foreach(int step in route){
    Vector2Int before;int n;if(!FearSpellActive(actor)||!CommandCanMove(actor)||!CommandBody(actor,out before,out n))break;var cell=new Vector2Int(step%map.Size,step/map.Size);bool prone=ActorProne(actor);int cost=map.CommandStepCost(actor,before,cell);if(cost<1||cost==int.MaxValue||cost>CommandBudget(actor))break;
    if(actor==-1)yield return ResolveMovement(false,cell,false,true,false,true,cost,n);
    else if(actor==BattleMap.RescueId){map.WithCreatureTransitStep(actor,()=>map.WithMovementCost(cell,cost,()=>map.MoveRescue(cell,rescueCarrier.Move)));if(PendingTerrainCount>0)yield return DrainGreaseEntries();}
    else yield return MoveSpiritWithReactions(FindSummon(actor),cell,true,cost);
    if(actor==-1&&!prone&&ActorProne(actor))CommandStand(actor);
    Vector2Int actual;int m;if(!CommandBody(actor,out actual,out m)||actual!=cell||m!=n||!prone&&ActorProne(actor))break;
   }
   history.Insert(0,TransitActorName(actor)+(fearSpell.Panic?"完成摄心目光的逃离移动。":"完成恐惧术逃离；其他未消耗的资源保留。"));
  }finally{ObserveForcedSharedStop(actor);commandActor=oldActor;rolling=busy;}
 }
 bool choosingCompulsion;
 IEnumerator ChooseFearCommandOrder(){fearOrderChoice=0;fearOrderPending=true;try{while(fearOrderChoice==0)yield return null;fearFirst=fearOrderChoice==1;}finally{fearOrderPending=false;}}
 void DrawFearCommandOrder(){Surface(new Rect(430,220,740,430),paperTexture);GUILayout.BeginArea(new Rect(460,250,680,370));GUILayout.Label(choosingCompulsion?"强迫术与命令术 · 选择先后":"恐惧术与命令术 · 选择先后",heading);GUILayout.Label(choosingCompulsion?"先执行强迫术会先按指定方向移动；命令术优先时跳过其余操作。":"先执行恐惧术会先疾走逃离，再执行命令；先执行命令术会按命令跳过该回合剩余操作。",small);if(GUILayout.Button(choosingCompulsion?"先强迫术，再命令术":"先恐惧术，再命令术",button))fearOrderChoice=1;if(GUILayout.Button("先命令术，跳过剩余操作",button))fearOrderChoice=2;GUILayout.EndArea();}
 IEnumerator FollowCommand(int actor,CommandResolution result)
 {
  if(symbolConditions.Count!=0)yield return FleeGlyph(actor);
  if(HasInfluence(actor))yield return FollowInfluence(actor);
  if(CompulsionPending(actor)&&commandEffect.Next(actor)!=null){
   choosingCompulsion=true;
   try{yield return ChooseFearCommandOrder();}finally{choosingCompulsion=false;}
   if(!fearFirst){compelledMoves.Remove(actor);yield return FollowCommandOnly(actor,result);yield break;}
  }
  if(compelledMoves.ContainsKey(actor))yield return FollowCompulsion(actor);
  if(FearSpellActive(actor)&&commandEffect.Next(actor)!=null){yield return ChooseFearCommandOrder();if(fearFirst)yield return FollowFear(actor);yield return FollowCommandOnly(actor,result);yield break;}
  yield return FollowFear(actor);yield return FollowCommandOnly(actor,result);
  if(!result.Consumed&&Confused(actor))yield return FollowConfusion(actor,result);
  if(!result.Consumed&&crown!=null)yield return FollowCrown(actor);
  if(!result.Consumed&&domination!=null)yield return FollowDomination(actor,result);
  if(!result.Consumed&&FollowingService(actor))yield return FollowService(actor,result);
 }
}
