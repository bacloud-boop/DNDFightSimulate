using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    long PerceptionBaseBonus(int actor)
    {
        var animal=CurrentAnimalShapeStats(actor);
        if(animal!=null){long penalty=actor==0?PlayerAquaticD20Penalty:actor==-1?combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty:actor==BattleMap.RescueId?rescueCarrier.RevivalPenalty+rescueCarrier.Breathing.D20Penalty:FindSummon(actor).Breathing.D20Penalty;return animal.Skill(12)+penalty;}
        if(actor==0){int score=EffectivePlayerAbility(3),tier=EffectivePlayerSkillTier(12);int value=SkillCheckRules.Modifier(score,tier,classes.ProficiencyBonus,true,!PlayerPolymorphed&&classes[5]>=2);
            if(PlayerPolymorphed)value=Shapechanging?Math.Max(value,polymorph.Skill(12,3)):polymorph.Skill(12,3);
            else if(IsWildShaped&&wildForm.skillModifiers!=null&&wildForm.skillModifiers.Length==18&&wildForm.skillModifiers[12]>-999){int beast=wildForm.skillModifiers[12],basis=AcidSplash.Modifier(wildForm.abilities[3]);if(beast>basis){int beastTier=Math.Min(2,Math.Max(1,(beast-basis)/2));value=Math.Max(value,Math.Max(beast,AcidSplash.Modifier(score)+classes.ProficiencyBonus*beastTier));}}
            return (long)value+PlayerAquaticD20Penalty;
        }
        if(actor==-1)return (MonsterPolymorphed?polymorph.Skill(12,3):(long)AcidSplash.Modifier(EffectiveMonsterAbility(3))+(long)EffectiveMonsterSkillTier(12)*combat.MonsterProficiencyBonus)+combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty;
        if(actor==BattleMap.RescueId)return AcidSplash.Modifier(rescueCarrier.Ability(3))+(long)rescueCarrier.SkillTier(12)*rescueCarrier.ProficiencyBonus+rescueCarrier.RevivalPenalty+rescueCarrier.Breathing.D20Penalty;
        var unit=FindSummon(actor);return unit==null?0:AcidSplash.Modifier(SummonAbility(unit,3))+(long)unit.Breathing.D20Penalty;
    }
    long PassivePerception(int actor,bool advantage=false,bool disadvantage=false)=>enthrall.Passive(actor,PerceptionBaseBonus(actor),advantage||Foresight(actor),disadvantage||HeavyRain(actor),worldRounds);
    void DrawPerceptionScores(){GUILayout.Label("被动察觉 · 固定部分（普通／优势／劣势）",heading);foreach(int actor in BreathActors())GUILayout.Label(TransitActorName(actor)+"："+PassivePerception(actor)+" / "+PassivePerception(actor,true)+" / "+PassivePerception(actor,false,true)+EnthrallStatus(actor),small);GUILayout.Label("10＋察觉固定加值，再按情境优势／劣势±5；同时存在时抵消。数值含注目术，当前探索结果沿用手动DC核对；视听条件、指定目标及需掷骰的临时加值按实际检定处理。",small);}
}
