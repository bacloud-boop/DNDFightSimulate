using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly PowerWordStunEffects powerWordStun=new PowerWordStunEffects();
    int powerStunTarget=-1;
    bool ActorStunned(int actor)=>Petrified(actor)||DivineStunned(actor)||powerWordStun.Stunned(actor)||turnConditions.Has(actor,4,worldRounds);
    string StunStatusText(int actor)=>Petrified(actor)?"石化 · 失能且不能移动":DivineStunned(actor)?"圣言震慑 · 剩余 "+divineWord.Remaining(actor,4,worldRounds)+"回合":powerWordStun.Stunned(actor)?"震慑 · 失能／回合末体质豁免":"震慑 · 失能／至施法者下回合末";
    bool PowerStunSpeedZero(int actor)=>Petrified(actor)||FleshStopped(actor)||powerWordStun.SpeedZero(actor)&&!MovementFreedom(actor);
    int PowerWordTargetHp(int actor)=>actor==0?combat.PlayerHp:actor==-1?combat.Hp:actor==BattleMap.RescueId?rescueCarrier.Hp:FindSummon(actor)?.Hp??-1;
    void DrawPowerStunChoices()
    {
        foreach(int actor in BreathActors())if(GUILayout.Button((powerStunTarget==actor?"✓ ":"")+TransitActorName(actor)+(PowerHealTargetError(actor)==""?"":"（当前不合法）"),button))powerStunTarget=actor;
        GUILayout.Label("60尺内一个可见生物。当前HP不超过150：立即震慑，无初始豁免，每次自身回合结束进行体质豁免，成功结束。超过150HP：只使速度为0，直到施法者下回合开始。临时生命不参与阈值判定。震慑使目标失能、力量与敏捷豁免自动失败，针对它的攻击具有优势；震慑本身不使其倒地或降速。",small);
    }
    bool PowerStunTargetLegal(int target,int source)
    {
        Vector2Int cell;int spaces;string name;if(!HealingHandsTarget(target,out cell,out spaces,out name)||!map.SameScene(source,target))return false;
        var origin=source==0?map.Player:map.Monster;int originSpaces=source==0?map.PlayerSpaces:map.MonsterSpaces;
        if(BattleMap.BodyDistance(origin,originSpaces,cell,spaces)>60)return false;
        return source==0?PowerHealTargetError(target)=="":ConjuredTargetVisible(false,target);
    }
    void ApplyPowerWordStun(int target,int source,long dc)
    {
        if(!LaughterAlive(target)||!PowerStunTargetLegal(target,source))return;
        var effect=powerWordStun.Add(source,target,PowerWordTargetHp(target),dc);if(effect==null)return;
        SyncTimedBuffs();RefreshConcentration();RefreshWildShape();
        history.Insert(0,"律令震慑："+TransitActorName(target)+(effect.Stunned?"当前HP不超过150，陷入震慑；回合末体质豁免，DC "+dc+"。":"当前HP超过150，速度降为0，至施法者下回合开始。"));dice="律令震慑 · "+(effect.Stunned?"震慑":"速度0");
    }
    void QueuePowerStunEnd(int actor)
    {
        if(!LaughterAlive(actor))return;
        foreach(var effect in powerWordStun.Pending(actor))if(powerWordStun.ClaimEnd(effect,terrainTurn))startStatuses.Add(new StartStatus{Actor=actor,Kind=14,Revision=effect.Id});
    }
    IEnumerator RepeatPowerStunSave(long id)
    {
        var effect=powerWordStun.Find(id);if(effect==null||!effect.Stunned||!LaughterAlive(effect.Target))yield break;
        var failed=new HashSet<int>();yield return RollMappedAbilitySave(effect.Target,effect.Source,effect.Dc,failed,"律令震慑 #"+id+" · 回合末",2,otherPurityCondition:true);
        if(!powerWordStun.Contains(effect))yield break;
        if(!failed.Contains(effect.Target)){powerWordStun.End(id);history.Insert(0,TransitActorName(effect.Target)+"通过体质豁免，解除本次律令震慑。");SyncTimedBuffs();}
    }
    void ResetPowerWordStun(){powerWordStun.Clear();startStatuses.RemoveAll(e=>e.Kind==14);}
}
