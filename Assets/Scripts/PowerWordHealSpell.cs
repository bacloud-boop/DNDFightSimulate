using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    int powerHealTarget,powerHealStandChoice;
    bool powerHealStandPending;
    string powerHealStandName="";
    string PowerHealTargetError(int actor)
    {
        Vector2Int cell;int spaces;string name;
        if(!HealingHandsTarget(actor,out cell,out spaces,out name)||!map.SameScene(0,actor))return "请选择同一场景内尚未死亡的生物。";
        if(actor!=0&&map.IsContained(true)&&actor!=-1||(actor==0||actor==-1)&&map.IsContained(actor==0)&&actor!=0&&!map.IsContained(true))return "不能隔着吞咽者的身体选择目标。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)>60)return "目标超出60尺。";
        return ConjuredTargetVisible(true,actor)?"":"法术必须能看见目标。";
    }
    void DrawPowerHealChoices()
    {
        foreach(int actor in BreathActors())if(GUILayout.Button((powerHealTarget==actor?"✓ ":"")+TransitActorName(actor)+(PowerHealTargetError(actor)==""?"":"（当前不合法）"),button))powerHealTarget=actor;
        GUILayout.Label("一个60尺内可见生物恢复全部生命，解除魅惑、恐慌、麻痹、中毒及震慑，不解除目盲、耳聋或睡眠。满血或治疗受阻仍解除上述状态。倒地目标可选择消耗反应免费起身，不消耗移动力；速度为0时不能起身。",small);
    }
    void ClearPowerHealConditions(int actor)
    {
        foreach(var entry in new List<CharmEffects.Entry>(charms.Entries))if(entry.Target==actor)EndCharm(entry,"律令医疗解除魅惑");
        EndRepulsion(actor);RemoveWeirdFear(actor);fearSpell.Remove(actor);steedFears.Remove(actor);EndGhostFear(actor);wrathfulSmite.EndTarget(actor);
        if(actor==0||actor==-1){RestorationRules.EndCondition(combat,sensory,actor==0,2,worldRounds);combat.ClearPoison(actor==0);}
        EndAuxiliaryCondition(actor,2,worldRounds);EndAuxiliaryCondition(actor,3,worldRounds);EndAuxiliaryCondition(actor,4,worldRounds);
        RefreshFearSpell();RefreshHypnotic();RefreshFriends();SyncFeignDeath();SyncTimedBuffs();
    }
    bool PowerHealCanStand(int actor)
    {
        if(actor==0)return combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerParalyzed&&!combat.PlayerFeignDeath&&!combat.PlayerReactionsBlocked&&combat.PlayerReactionAvailable&&combat.PlayerProne&&!combat.ConditionProne(true)&&map.PlayerSpeed>0;
        if(actor==-1)return combat.Hp>0&&!combat.MonsterParalyzed&&!combat.MonsterFeignDeath&&combat.MonsterSleepStage==0&&!combat.MonsterReactionsBlocked&&combat.MonsterReactionAvailable&&combat.MonsterProne&&!combat.ConditionProne(false)&&combat.MonsterSpeed>0;
        if(actor==BattleMap.RescueId)return rescueCarrier.Conscious&&rescueCarrier.ReactionAvailable&&rescueCarrier.Prone&&!rescueCarrier.ConditionProne&&rescueCarrier.EffectiveSpeed>0;
        var unit=FindSummon(actor);return unit!=null&&unit.Alive&&unit.ControllerReady&&!unit.FeignDeath&&unit.SleepStage==0&&!unit.Banished&&unit.ReactionAvailable&&unit.Prone&&!unit.ConditionProne&&unit.EffectiveSpeed>0;
    }
    bool PowerHealStand(int actor)
    {
        if(!PowerHealCanStand(actor))return false;
        bool used=actor==0||actor==-1?combat.TryUseCompelledReaction(actor==0):actor==BattleMap.RescueId?rescueCarrier.TryUseReaction():FindSummon(actor).UseReaction();
        if(!used)return false;
        if(actor==0)combat.PlayerProne=false;else if(actor==-1)combat.MonsterProne=false;else if(actor==BattleMap.RescueId)rescueCarrier.Prone=false;else FindSummon(actor).Prone=false;
        SyncTimedBuffs();return true;
    }
    IEnumerator ResolvePowerWordHeal(int actor)
    {
        string error=PowerHealTargetError(actor);if(error!=""){history.Insert(0,"律令医疗未生效："+error);yield break;}
        int actual=actor==0?combat.HealPlayer(int.MaxValue):actor==-1?combat.HealMonster(int.MaxValue):actor==BattleMap.RescueId?rescueCarrier.Heal(int.MaxValue):FindSummon(actor).Heal(int.MaxValue);
        ClearPowerHealConditions(actor);
        if(actor==0)ApplySteedLifeBond(actual,9);
        string name=TransitActorName(actor);history.Insert(0,"律令医疗："+name+"实际恢复 "+actual+" HP；清除魅惑、恐慌、麻痹、中毒及震慑的全部来源，其他状态保留。");dice="律令医疗 · 实际恢复 "+actual+" HP";
        if(PowerHealCanStand(actor))
        {
            powerHealStandName=name;powerHealStandChoice=0;powerHealStandPending=true;
            try{while(powerHealStandChoice==0)yield return null;if(powerHealStandChoice==1)history.Insert(0,PowerHealStand(actor)?name+"消耗反应起身，不消耗移动力。":name+"已无法起身，未消耗反应。");}
            finally{powerHealStandPending=false;powerHealStandName="";}
        }
        ObserveDeaths();RefreshConcentration();
    }
    void DrawPowerHealStandPrompt()
    {
        Surface(new Rect(430,250,740,350),paperTexture);GUILayout.BeginArea(new Rect(460,280,680,290));
        GUILayout.Label("律令医疗 · "+powerHealStandName,heading);GUILayout.Label("是否消耗1次反应免费起身？不会消耗移动力、动作或附赠动作。",label);
        if(GUILayout.Button("使用反应起身",button))powerHealStandChoice=1;
        if(GUILayout.Button("保持倒地，保留反应",button))powerHealStandChoice=2;
        GUILayout.EndArea();
    }
}
