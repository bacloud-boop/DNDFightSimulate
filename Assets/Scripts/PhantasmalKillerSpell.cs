using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string KillerName="Phantasmal Killer";
    const int KillerSaveKind=16;
    int killerChoice=-1;
    sealed class Nightmare
    {
        public int Actor, Dice;
        public long Dc, End, Revision;
        public object Identity;
    }
    Nightmare nightmare;
    bool NightmareActive(int actor) => nightmare!=null && nightmare.Actor==actor && worldRounds<nightmare.End &&
        LaughterAlive(actor) && ReferenceEquals(nightmare.Identity,FriendsIdentity(actor));
    bool MentalDisadvantage(bool player)=>MentalDisadvantage(player?0:-1);
    bool MentalDisadvantage(int actor)=>NightmareActive(actor)||FearDisadvantage(actor);
    void EndNightmare()
    {
        nightmare=null;
        startStatuses.RemoveAll(e=>e.Kind==KillerSaveKind);
    }
    void RefreshNightmare()
    {
        if(nightmare!=null&&!NightmareActive(nightmare.Actor))EndConcentration("魅影杀手已到期或失去目标");
    }
    bool KillerTargetLegal(int actor) => SanctuaryLegal(0,actor,120,sight:true) &&
        !(bestialSpirit.Active&&actor==bestialSpirit.Unit.Id) && !(actor>0&&Animated(FindSummon(actor))!=null);
    string KillerError() => worldRounds>long.MaxValue-10?"世界时间超出范围。":
        !KillerTargetLegal(killerChoice)?"需要120尺内可见、切换专注后仍存在的合法生物。":"";
    void DrawKillerChoices()
    {
        foreach(int actor in BreathActors()){
            bool legal=KillerTargetLegal(actor);
            if(GUILayout.Toggle(killerChoice==actor,TransitActorName(actor)+(legal?"":" · 不可选"),label))killerChoice=actor;
        }
        GUILayout.Label("感知豁免，首次成功只受半伤。失败受到"+directSlotLevel+"d10心灵伤害，攻击和属性检定具有劣势。每回合末重新豁免，失败再次受伤，成功结束。",small);
    }
    IEnumerator CastKiller(int actor,int caster,int slot)
    {
        var plan=new SanctuaryPlan(actor,"魅影杀手");
        yield return CheckSanctuary(0,plan,(id,index)=>KillerTargetLegal(id));
        if(!plan.Accepted||combat.ConditionIncapacitated(true))yield break;
        actor=plan.Targets[0];
        var effect=new Nightmare{Actor=actor,Identity=FriendsIdentity(actor),Dice=slot,End=worldRounds+10,
            Dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),Revision=spellCastSequence};
        yield return ResolveKiller(effect,true);
    }
    void QueueKillerSave(int actor)
    {
        if(NightmareActive(actor))startStatuses.Add(new StartStatus{Actor=actor,Kind=KillerSaveKind,Revision=nightmare.Revision});
    }
    IEnumerator RepeatKillerSave(long revision)
    {
        if(nightmare!=null&&nightmare.Revision==revision&&NightmareActive(nightmare.Actor))
            yield return ResolveKiller(nightmare,false);
    }
    IEnumerator ResolveKiller(Nightmare effect,bool initial)
    {
        int actor=effect.Actor;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,effect.Dc,failed,initial?"魅影杀手":"魅影杀手 · 回合末",3);
        if(!initial && nightmare!=effect)yield break;
        bool saved=!failed.Contains(actor);
        if(!initial && saved){EndConcentration("目标在回合末通过感知豁免");yield break;}
        if(initial && !saved){
            nightmare=effect;
            concentrationSpell="魅影杀手";
            concentrationExpiresRound=int.MaxValue;
            concentrationExpiresWorld=effect.End;
        }
        int sum=0;
        var rolls=new int[effect.Dice];
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,11);sum+=rolls[i];}
        dice="魅影杀手 · 心灵伤害";
        yield return PresentRoll(10,rolls,effect.Dice+"d10 = "+sum);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,sum,"心灵","魅影杀手",reduced);
        var packet=new long[13];packet[10]=saved?reduced.Amount/2:reduced.Amount;
        int dealt=ApplyMappedDamagePacket(actor,0,packet);
        history.Insert(0,"魅影杀手 · "+TransitActorName(actor)+(saved?"首次豁免成功，半伤后结束":"感知豁免失败")+"，受到"+dealt+"点心灵伤害。");
        yield return MaintainConcentration(actor==0?dealt:0);
        RefreshUndeadFollowers();RefreshBestialSpirit();RefreshNightmare();RefreshHiding();CheckBattleOutcome();
    }
}
