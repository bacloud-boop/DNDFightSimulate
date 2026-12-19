using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string StaticTitle="突触静止";
    const int StaticSaveKind=32;
    sealed class StaticEffect
    {
        public int Actor;
        public object Identity;
        public long Id,Dc,Until;
    }
    long staticSerial;
    readonly List<StaticEffect> staticEffects=new List<StaticEffect>();
    bool StaticActive(StaticEffect e)=>worldRounds<e.Until&&ReferenceEquals(e.Identity,FriendsIdentity(e.Actor));
    bool Muddled(int actor)=>staticEffects.Exists(e=>e.Actor==actor&&StaticActive(e));
    int StaticPenalty(int actor)=>Muddled(actor)?Random.Range(1,7):0;
    IEnumerator ShowStaticPenalty(int actor,int value)
    {
        string title=TransitActorName(actor)+" · 突触静止 1d6，检定总值 −"+value;
        history.Insert(0,title);
        yield return PresentRoll(6,new[]{value},title);
    }
    void QueueStaticSaves(int actor)
    {
        staticEffects.RemoveAll(e=>!StaticActive(e));
        foreach(var e in staticEffects)
            if(e.Actor==actor&&!startStatuses.Exists(s=>s.Kind==StaticSaveKind&&s.Revision==e.Id))
                startStatuses.Add(new StartStatus{Actor=actor,Kind=StaticSaveKind,Revision=e.Id,Group=e.Dc});
    }
    IEnumerator RepeatStatic(StartStatus entry)
    {
        var effect=staticEffects.Find(e=>e.Id==entry.Revision&&StaticActive(e));
        if(effect==null||!LaughterAlive(effect.Actor))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(effect.Actor,0,effect.Dc,failed,StaticTitle+" · 回合末",4);
        if(!failed.Contains(effect.Actor)){
            staticEffects.Remove(effect);
            history.Insert(0,TransitActorName(effect.Actor)+"通过智力豁免，解除突触静止 #"+effect.Id+"。");
        }
    }
    IEnumerator CastStatic(Vector2Int center,int caster)
    {
        var targets=SphereActors(0,center,20);
        long dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try{
            foreach(int actor in targets)yield return RollMappedAbilitySave(actor,0,dc,failed,StaticTitle,4,center);
            int sum=0;
            var rolls=new int[8];
            for(int i=0;i<8;i++)sum+=rolls[i]=Random.Range(1,7);
            yield return PresentRoll(6,rolls,StaticTitle+" · 共享心灵伤害 8d6 = "+sum);
            var damage=new RayDamage();
            yield return ReduceRayDamage(true,sum,"心灵",StaticTitle,damage);
            int self=0;
            staticEffects.RemoveAll(e=>!StaticActive(e));
            foreach(int actor in targets){
                bool full=failed.Contains(actor);
                int dealt=ApplyMappedAreaDamage(actor,0,full?damage.Amount:damage.Amount/2,10,StaticTitle,full);
                if(actor==0)self=dealt;
                if(!full||!LaughterAlive(actor)||MindBlank(actor))continue;
                staticEffects.Add(new StaticEffect{Actor=actor,Identity=FriendsIdentity(actor),Dc=dc,Until=worldRounds+10,Id=++staticSerial});
                history.Insert(0,TransitActorName(actor)+"思绪混乱 · 攻击、属性检定与维持专注豁免减1d6。");
            }
            yield return MaintainConcentration(self);
            RefreshUndeadFollowers();RefreshBestialSpirit();ReconcileFallenRescue();RefreshHiding();
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
