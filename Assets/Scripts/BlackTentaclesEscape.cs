using System;
using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
 void DrawTentaclesEscape(int actor){if(!Tentacled(actor))return;bool old=GUI.enabled;GUI.enabled=old&&!rolling&&!reactionPending&&(actor==0?PlayerTurnAllowed&&combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerParalyzed&&(combat.Aftermath?combat.ActionsRemaining>0:combat.ActionAvailable):rescueCarrier.Conscious&&rescueCarrier.TurnActive&&rescueCarrier.ActionsRemaining>0);if(GUILayout.Button("挣脱黑触手 · 力量（运动）DC "+blackTentacles.Dc+"（1动作）",button))StartCoroutine(EscapeBlackTentacles(actor));GUI.enabled=old;}
 IEnumerator EscapeBlackTentacles(int actor){if(!Tentacled(actor))yield break;long revision=blackTentacles.Revision,dc=blackTentacles.Dc;
  yield return EscapeWithAthletics(actor,dc,"挣脱黑触手",()=>{
   if(revision!=blackTentacles.Revision)return;
   blackTentacles.Release(actor);SyncEntangleActors();SyncTimedBuffs();
   history.Insert(0,"脱困成功，其他束缚来源与触手地形保留，已用移动力不返还。");
  });
 }
 IEnumerator EscapeWithAthletics(int actor,long dc,string title,Action onSuccess,bool free=false){
  if(actor==0){yield return RollSkillCheck(dc,true,success=>{if(success)onSuccess();},movementCheck:free);yield break;}
  var unit=actor>0?FindSummon(actor):null;if(!free&&(actor==-1?!combat.TryUseMonsterAction():actor==BattleMap.RescueId?!rescueCarrier.UseAction():unit==null||!unit.TryUseAction()))yield break;
  bool busy=rolling,acting=summonActing;rolling=true;summonActing=unit!=null;try{
   long modifier;bool advantage=false,disadvantage=CursedAbility(actor,0)||HeatDisadvantage(actor)||MentalDisadvantage(actor)||Nauseated(actor);
   if(actor==-1){modifier=MonsterPolymorphed?polymorph.Skill(0,0):(long)AcidSplash.Modifier(EffectiveMonsterAbility(0))+(long)EffectiveMonsterSkillTier(0)*combat.MonsterProficiencyBonus;modifier+=combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty;advantage=SizeStrengthAdvantage(false,0)||checkBuff.Advantage(false,0,worldRounds);disadvantage|=SizeStrengthDisadvantage(false,0)||RayStrengthDisadvantage(false,0)||ArmorD20Disadvantage(false,0)||combat.MonsterPoisoned||mark.CheckDisadvantage(false,0);}
   else if(actor==BattleMap.RescueId)modifier=rescueCarrier.SkillCheckModifier(0,0);
   else {modifier=AcidSplash.Modifier(SummonAbility(unit,0))+unit.Breathing.D20Penalty;disadvantage|=unit.Poisoned!=null&&unit.Poisoned();}
   int staticDie=StaticPenalty(actor);
   if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(actor,staticDie);}
   advantage|=Foresight(actor);int first=UnityEngine.Random.Range(1,21),second=advantage!=disadvantage?UnityEngine.Random.Range(1,21):0,value=second==0?first:advantage?Math.Max(first,second):Math.Min(first,second);yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},TransitActorName(actor)+title+" · "+value+" + "+modifier+" / DC "+dc);
   if((long)value+modifier>=dc)onSuccess();else if(!free)history.Insert(0,"脱困失败，消耗1动作。");
  }finally{rolling=busy;summonActing=acting;}
 }
}
