using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const int ContagionTrigger=30;
    sealed class Infection
    {
        public int Actor,Ability,Passed,Failed,Slot=5;
        public long Until,Dc,Revision;
        public object Identity;
    }
    readonly List<Infection> infections=new List<Infection>();
    long infectionSerial;
    int contagionTarget=-1,contagionAbility;
    bool InfectionPresent(Infection x)=>x.Until>worldRounds&&ReferenceEquals(x.Identity,FriendsIdentity(x.Actor));
    bool ResistsPoison(int id)=>LandPoisonImmune(id)||FeastProtected(id)||Petrified(id)||Feigning(id)||FindSummon(id)?.PoisonImmune==true;
    Infection LeadingInfection(int actor)
    {
        Infection best=null;
        foreach(var x in infections)
            if(x.Actor==actor&&InfectionPresent(x)&&(best==null||x.Dc>=best.Dc))best=x;
        return best!=null&&!ResistsPoison(actor)?best:null;
    }
    bool ContagionPenalty(int actor,int ability)=>ability>=0&&LeadingInfection(actor)?.Ability==ability;
    bool HasRepeatInfection(int actor)=>infections.Exists(x=>x.Actor==actor&&x.Failed<3&&InfectionPresent(x));
    void QueueInfections(int actor,bool cure)
    {
        infections.RemoveAll(x=>!InfectionPresent(x));
        foreach(var x in infections)
        {
            if(x.Actor!=actor||!cure&&x.Failed>=3)continue;
            long group=cure?1:0;
            if(!startStatuses.Exists(e=>e.Kind==ContagionTrigger&&e.Revision==x.Revision&&e.Group==group))
                startStatuses.Add(new StartStatus{Kind=ContagionTrigger,Actor=actor,Revision=x.Revision,Group=group});
        }
    }
    IEnumerator RepeatInfection(StartStatus entry)
    {
        var x=infections.Find(i=>i.Revision==entry.Revision&&InfectionPresent(i));
        bool cure=entry.Group==1;
        if(x==null||!LaughterAlive(x.Actor)||!cure&&x.Failed>=3)yield break;
        var failed=new HashSet<int>();
        string title="疫病术 #"+x.Revision+(cure?" 解毒":" 回合末");
        yield return RollMappedAbilitySave(x.Actor,0,x.Dc,failed,title,2,avoidsPoisoned:true);
        bool ok=!failed.Contains(x.Actor);
        if(!cure){if(ok)x.Passed++;else x.Failed++;}
        bool ends=cure?ok:x.Passed==3;
        if(ends)infections.Remove(x);
        history.Insert(0,title+(ends?" · 疫病解除":cure?" · 保留该次疫病中毒":x.Failed==3?
            " · 三次失败，不再重复豁免，持续至原到期时间":" · 成功 "+x.Passed+"，失败 "+x.Failed));
    }
    string ContagionError(int actor)
    {
        if(worldRounds>long.MaxValue-100800)return "世界时间超出范围。";
        if(CharmBlocksHarm(0,actor))return CharmTargetError;
        return LaughterAlive(actor)&&HealingHandsCanTouch(0,actor)&&!WallAttackBlocked(0,actor,spell:true)?
            "":"请选择可接触的生物。";
    }
    void DrawContagion()
    {
        foreach(int actor in BreathActors())
            if(ContagionError(actor)==""&&GUILayout.Button((actor==contagionTarget?"✓ ":"")+TransitActorName(actor),button))
                contagionTarget=actor;
        GUILayout.Label("中毒期间具有劣势的豁免",small);
        contagionAbility=GUILayout.SelectionGrid(contagionAbility,PlayerAttributes.Names,3,button);
    }
    IEnumerator CastContagion(int actor,int ability,int caster,int slot=5)
    {
        if(ContagionError(actor)!="")yield break;
        var plan=new SanctuaryPlan(actor,"疫病术");
        yield return CheckSanctuary(0,plan,(id,i)=>ContagionError(id)=="");
        if(!plan.Accepted)yield break;
        actor=plan.Targets[0];
        long dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,dc,failed,"疫病术",2,avoidsPoisoned:true);
        if(!failed.Contains(actor))yield break;
        int sum=0;
        int[] rolls=new int[11];
        for(int i=0;i<rolls.Length;i++)sum+=rolls[i]=Random.Range(1,9);
        yield return PresentRoll(8,rolls,"疫病术 · 11d8 死灵 "+sum);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,sum,"死灵","疫病术",reduced);
        int damage=ApplyMappedAreaDamage(actor,0,reduced.Amount,8,"疫病术",true);
        if(!ResistsPoison(actor)&&LaughterAlive(actor))
        {
            infections.Add(new Infection{Slot=slot,Actor=actor,Ability=ability,Dc=dc,Identity=FriendsIdentity(actor),
                Revision=++infectionSerial,Until=worldRounds+100800});
            history.Insert(0,TransitActorName(actor)+"感染疫病 #"+infectionSerial+" · "+PlayerAttributes.Names[ability]+"豁免劣势，体质 DC "+dc);
        }
        if(actor==0)yield return MaintainConcentration(damage);
        RefreshBestialSpirit();
        ReconcileFallenRescue();
        CheckBattleOutcome();
    }
}
