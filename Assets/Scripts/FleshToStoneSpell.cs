using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    int fleshTarget=-1,fleshStopped=int.MaxValue;
    PrismCondition fleshProgress;
    bool fleshStone;
    long fleshDeadline;
    bool FleshRestrained(int id)=>fleshProgress!=null&&fleshProgress.Actor==id&&!fleshStone&&fleshStopped!=id;
    bool FleshPetrified(int id)=>fleshStone&&fleshProgress?.Actor==id;
    bool FleshStopped(int id)=>fleshStopped==id&&!MovementFreedom(id);
    void DrawFleshTargets()
    {
        foreach(int id in BreathActors())
            if(FleshError(id)==""&&GUILayout.Button((id==fleshTarget?"✓ ":"")+TransitActorName(id),button))fleshTarget=id;
    }
    string FleshError(int id)
    {
        if(worldRounds>long.MaxValue-10)return "时间超出范围。";
        if(CharmBlocksHarm(0,id))return CharmTargetError;
        return PowerStunTargetLegal(id,0)&&!WallAttackBlocked(0,id,spell:true)?"":"请选择60尺内可见且施法路径畅通的生物。";
    }
    IEnumerator CastStoneCurse(int id,int caster)
    {
        if(FleshError(id)!="")yield break;
        var plan=new SanctuaryPlan(id,"石化术");
        yield return CheckSanctuary(0,plan,(target,i)=>FleshError(target)=="");
        if(!plan.Accepted)yield break;
        id=plan.Targets[0];long dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        if(DivineCreatureType(id)!=3)yield return RollMappedAbilitySave(id,0,dc,failed,"石化术",2);
        else history.Insert(0,"石化术 · 构装生物自动通过初始豁免。");
        if(MovementFreedom(id)){history.Insert(0,"行动自如阻止束缚或速度降低。");yield break;}
        fleshStone=false;fleshDeadline=worldRounds+10;
        fleshProgress=new PrismCondition{Actor=id,Dc=dc,Revision=++wallRevision};
        fleshStopped=failed.Contains(id)?int.MaxValue:id;
        concentrationSpell="石化术";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=fleshDeadline;
        history.Insert(0,TransitActorName(id)+(fleshStopped==id?"速度降至0，持续到玩家下回合开始。":"陷入束缚，每回合结束进行体质豁免。"));
        SyncTimedBuffs();
    }
    void StopStoneCurse()
    {
        if(fleshProgress!=null&&fleshStone&&worldRounds>=fleshDeadline)petrified.Add(fleshProgress.Actor);
        fleshProgress=null;fleshStone=false;fleshStopped=int.MaxValue;
    }
    bool RestoreStone(int id)
    {
        bool removed=petrified.Remove(id);
        if(!FleshPetrified(id))return removed;
        fleshStone=false;EndConcentration("高等复原术解除石化");return true;
    }
    IEnumerator RepeatStoneCurse(int id)
    {
        var state=fleshProgress;
        if(!FleshRestrained(id)||MovementFreedom(id)||!LaughterAlive(id))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,0,state.Dc,failed,"石化术 · 回合末",2);
        if(fleshProgress!=state)yield break;
        if(failed.Contains(id))state.Failure++;else state.Success++;
        history.Insert(0,"石化术 · "+TransitActorName(id)+"成功"+state.Success+"次，失败"+state.Failure+"次。");
        if(state.Success>=3)EndConcentration("目标三次成功豁免");
        else if(state.Failure>=3)
        {
            if(FindSummon(id)?.PetrificationImmune==true){EndConcentration("目标免疫石化");yield break;}
            fleshStone=true;
            history.Insert(0,TransitActorName(id)+"陷入石化，维持专注满1分钟后持续至解除。");
            RefreshConcentration();
        }
        SyncTimedBuffs();
    }
}
