using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string BestowName="Bestow Curse",BestowTitle="降咒";
    const int CurseStartKind=38;
    enum CurseMode { Ability,Attacks,Dodge,Damage }
    sealed class BestowEffect
    {
        public int Actor,Ability,Slot;
        public long Serial,Dc,Until;
        public CurseMode Mode;
        public object Identity;
    }
    readonly List<BestowEffect> bestowEffects=new List<BestowEffect>();
    static readonly string[] curseModes={"属性检定与豁免劣势","攻击施法者劣势","迫使闪避","追加死灵伤害"};
    BestowEffect focusedCurse;
    int bestowTarget=-1,bestowAbility;
    CurseMode bestowMode;
    long bestowSequence;
    bool playerCurseDodge;
    bool PlayerDodgeActive=>playerCurseDodge&&combat.PlayerCanAct&&map.PlayerSpeed>0;
    static long BestowDuration(int slot)=>slot==3?10:slot==4?100:slot<=6?4800:slot<=8?14400:long.MaxValue;
    bool BestowPresent(BestowEffect effect)=>effect.Until>worldRounds&&
        ReferenceEquals(effect.Identity,FriendsIdentity(effect.Actor));
    BestowEffect LeadingCurse(int actor)
    {
        BestowEffect best=null;
        foreach(var effect in bestowEffects)
            if(effect.Actor==actor&&BestowPresent(effect)&&(best==null||effect.Dc>=best.Dc))best=effect;
        return best;
    }
    bool CursedAbility(int actor,int ability)
    {
        if(ability<0)return false;
        var curse=LeadingCurse(actor);
        return curse!=null&&curse.Mode==CurseMode.Ability&&curse.Ability==ability;
    }
    bool BestowAttackPenalty(int source,int target)
    {
        if(target!=0)return false;
        if(LeadingCurse(source)?.Mode==CurseMode.Attacks)return true;
        if(!PlayerDodgeActive||source==0)return false;
        return source==-1?PlayerSeesMonster:HealingHandsTarget(source,out var p,out int n,out _)&&VisibilityAt(true,p,n)<2;
    }
    string BestowError(int actor,int slot)
    {
        if(slot<3||slot>9||slot<9&&worldRounds>long.MaxValue-BestowDuration(slot))return "施法环阶或持续时间超出范围。";
        if(CharmBlocksHarm(0,actor))return CharmTargetError;
        return LaughterAlive(actor)&&LocationKnown(0,actor)?CurseTouchError(actor):"请选择5尺内可接触的生物。";
    }
    void DrawBestow()
    {
        foreach(int actor in BreathActors())
            if(BestowError(actor,directSlotLevel)==""&&GUILayout.Button((bestowTarget==actor?"✓ ":"")+TransitActorName(actor),button))
                bestowTarget=actor;
        bestowMode=(CurseMode)GUILayout.SelectionGrid((int)bestowMode,curseModes,2,button);
        if(bestowMode==CurseMode.Ability)
            bestowAbility=GUILayout.SelectionGrid(bestowAbility,PlayerAttributes.Names,3,button);
        GUILayout.Label(directSlotLevel==3?"专注，至多1分钟":directSlotLevel==4?"专注，至多10分钟":
            directSlotLevel<=6?"无需专注，持续8小时":directSlotLevel<=8?"无需专注，持续24小时":"无需专注，直至被解除",small);
    }
    IEnumerator CastBestow(int actor,CurseMode mode,int ability,int caster,int slot)
    {
        if(BestowError(actor,slot)!="")yield break;
        var plan=new SanctuaryPlan(actor,BestowTitle);
        yield return CheckSanctuary(0,plan,(id,index)=>BestowError(id,slot)=="");
        if(!plan.Accepted)yield break;
        actor=plan.Targets[0];
        long dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,dc,failed,BestowTitle,3);
        if(!failed.Contains(actor)||!LaughterAlive(actor))yield break;
        bestowEffects.RemoveAll(effect=>!BestowPresent(effect));
        var curse=new BestowEffect{Actor=actor,Mode=mode,Ability=ability,Slot=slot,Dc=dc,
            Serial=++bestowSequence,Identity=FriendsIdentity(actor),Until=slot==9?long.MaxValue:worldRounds+BestowDuration(slot)};
        bestowEffects.Add(curse);
        if(slot<5){
            focusedCurse=curse;concentrationSpell=BestowTitle;
            concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=curse.Until;
        }
        history.Insert(0,TransitActorName(actor)+"受到降咒 · "+BestowDescription(curse)+"。");
    }
    string BestowDescription(BestowEffect curse)=>
        (curse.Mode==CurseMode.Ability?PlayerAttributes.Names[curse.Ability]:"")+curseModes[(int)curse.Mode]+
        " · DC "+curse.Dc+(curse.Slot==9?" · 直至解除":" · 剩余"+(curse.Until-worldRounds)+"轮");
    void EndFocusedCurse()
    {
        if(focusedCurse!=null)bestowEffects.Remove(focusedCurse);
        focusedCurse=null;
    }
    bool RemoveBestow(int actor,bool all)
    {
        var effect=LeadingCurse(actor);
        if(effect==null)return false;
        if(focusedCurse!=null&&focusedCurse.Actor==actor&&(all||focusedCurse==effect))
            EndConcentration("降咒被解除");
        bestowEffects.RemoveAll(x=>x.Actor==actor&&(all||x==effect));
        return true;
    }
    void ResetBestow()
    {
        bestowEffects.Clear();focusedCurse=null;bestowSequence=0;playerCurseDodge=false;
        bestowTarget=-1;bestowMode=CurseMode.Ability;bestowAbility=0;curseRolls.Clear();
    }
    void StartBestowTurn(int actor)
    {
        if(actor==0)playerCurseDodge=false;
        if(combat.Aftermath||!LaughterAlive(actor))return;
        var effect=LeadingCurse(actor);
        if(effect?.Mode==CurseMode.Dodge)
            startStatuses.Add(new StartStatus{Actor=actor,Kind=CurseStartKind,Revision=effect.Serial});
    }
    IEnumerator ResolveCurseTurn(StartStatus entry)
    {
        int actor=entry.Actor;
        var effect=LeadingCurse(actor);
        if(effect==null||effect.Serial!=entry.Revision||combat.Aftermath||!LaughterAlive(actor))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,effect.Dc,failed,"降咒 · 闪避",3);
        if(!failed.Contains(actor)||LeadingCurse(actor)!=effect)yield break;
        bool spent=actor==0?combat.TryUseAction():actor==-1?combat.TryMonsterDodge():FindSummon(actor)?.Dodge()==true;
        if(actor==0)playerCurseDodge=spent;
        history.Insert(0,TransitActorName(actor)+(spent?"受降咒影响，消耗一个动作闪避。":"受降咒影响，但当前没有可用于闪避的动作。"));
    }
}
