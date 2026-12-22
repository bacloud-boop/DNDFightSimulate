using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string CrownTitle="疯狂冠冕";
    const int CrownSaveKind=36;
    int crownTarget=-1;
    CharmEffects.Entry crown;
    long crownDc,crownMaintained,crownLastSave;
    readonly List<int> crownChoices=new List<int>();
    bool crownPrompt;
    int crownChoice;
    Vector2 crownScroll;

    bool CrownSelectable(int actor)=>CharmCanSelect(actor,"Crown of Madness",120)&&!WallAttackBlocked(0,actor,spell:true);
    string CrownError()=>!CrownSelectable(crownTarget)?"请选择120尺内可见且路径畅通的目标。":
        !charms.CanAdd(worldRounds,1,10)?"无法记录持续时间。":"";
    void DrawCrown()
    {
        GUILayout.Label("非类人生物自动通过。目标回合移动前可指定一个近战目标，不指定则自由行动。后续玩家回合须以魔法动作维持。",small);
        foreach(int id in BreathActors()){
            bool old=GUI.enabled;
            GUI.enabled=old&&CrownSelectable(id);
            if(GUILayout.Button((id==crownTarget?"✓ ":"")+TransitActorName(id)+(CalmHumanoid(id)?"":"（自动成功）"),button))crownTarget=id;
            GUI.enabled=old;
        }
    }
    IEnumerator CastCrown(int actor,int caster)
    {
        if(!CrownSelectable(actor))yield break;
        if(!CalmHumanoid(actor)||NewCharmImmune(actor,0)){
            history.Insert(0,CrownTitle+" · 非类人生物或免疫魅惑，未受控制。");
            yield break;
        }
        var failed=new HashSet<int>();
        crownDc=RouteSaveDc(caster);
        yield return RollMappedAbilitySave(actor,0,crownDc,failed,CrownTitle,3,avoidsCharmed:true);
        if(!failed.Contains(actor)||!LaughterAlive(actor)||NewCharmImmune(actor,0))yield break;
        crown=charms.Add(CrownTitle,0,actor,worldRounds,10,false,false);
        if(crown==null)yield break;
        crownMaintained=worldRounds;
        crownLastSave=long.MinValue;
        concentrationSpell=CrownTitle;
        concentrationExpiresWorld=crown.Expires;
        concentrationExpiresRound=int.MaxValue;
        history.Insert(0,TransitActorName(actor)+"头顶浮现疯狂冠冕。");
    }
    bool CrownActive(int actor)=>crown?.Target==actor&&concentrationSpell==CrownTitle&&charms.Contains(crown)&&
        worldRounds<crown.Expires&&LaughterAlive(actor);
    void RefreshCrown()
    {
        if(crown==null)return;
        if(concentrationSpell!=CrownTitle)EndCrown();
        else if(!CrownActive(crown.Target))EndConcentration("疯狂冠冕失效");
    }
    void EndCrown()
    {
        if(crown!=null)EndCharm(crown,"疯狂冠冕结束");
        crown=null;
    }
    bool CrownNeedsAction=>crown!=null&&CrownActive(crown.Target)&&worldRounds>crownMaintained;
    bool CanMaintainCrown=>CrownNeedsAction&&PlayerTurnAllowed&&!rolling&&!reactionPending&&!summonTurns.Active&&
        (combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
    void MaintainCrown()
    {
        if(!CanMaintainCrown||!combat.TryUseAftermathMagicAction())return;
        crownMaintained=worldRounds;
        history.Insert(0,"消耗魔法动作维持疯狂冠冕，原持续时间不变。");
    }
    void FinishCrownMaintenance()
    {
        if(CrownNeedsAction)EndConcentration("未使用魔法动作维持疯狂冠冕");
    }
    void DrawCrownMaintenance()
    {
        GUILayout.Label(CrownTitle+" · "+TransitActorName(crown.Target)+" · 剩余 "+(crown.Expires-worldRounds)+" 轮",small);
        if(!CrownNeedsAction){GUILayout.Label("本回合已维持控制。",small);return;}
        bool old=GUI.enabled;
        GUI.enabled=old&&CanMaintainCrown;
        if(GUILayout.Button("维持疯狂冠冕（魔法动作）",button))MaintainCrown();
        GUI.enabled=old;
    }
    bool CrownSaveAvailable(int actor)=>CrownActive(actor)&&crownLastSave!=terrainTurn;
    void QueueCrownSave(int actor)
    {
        if(!CrownSaveAvailable(actor))return;
        crownLastSave=terrainTurn;
        startStatuses.Add(new StartStatus{Actor=actor,Kind=CrownSaveKind,Revision=crown.Id});
    }
    IEnumerator RepeatCrownSave(int actor,long id)
    {
        if(!CrownActive(actor)||crown.Id!=id)yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,crownDc,failed,"疯狂冠冕 · 回合末",3,avoidsCharmed:true);
        if(crown?.Id==id&&!failed.Contains(actor))EndConcentration("疯狂冠冕豁免成功");
    }
    bool CrownMelee(int actor,int target)
    {
        if(!MindVictimAllowed(actor,target)||!CommandBody(actor,out var from,out int n)||
            !CommandBody(target,out var to,out int m))return false;
        int distance=BattleMap.BodyDistance(from,n,to,m);
        if(actor==-1)return combat.MonsterCanAct&&combat.MonsterActionAvailable&&MonsterMeleeAttack&&MonsterCanCastAttack&&
            monsterActions.Enabled((int)MonsterActionKind.CustomAttack)&&distance<=MonsterAttackReach&&MonsterShellAttackAllowed(target);
        return CanForceSummonMelee(actor,target,distance);
    }
    bool CanForceSummonMelee(int actor,int target,int distance)
    {
        var unit=FindSummon(actor);
        if(unit==null||!unit.TurnActive||!unit.ActionAvailable||ControlledSteed&&unit==steed)return false;
        var profile=ProfileFor(unit);
        if(SummonNaturalAttack(unit)==null&&(Undead(unit)?.Equipped?.Melee==false||
            profile!=null&&(profile.RangedOnly||profile.Strike!=profile.Form)))return false;
        int range=MindReach(actor);
        return distance<=range&&ShellAttackAllowed(actor,target,range);
    }
    IEnumerator FollowCrown(int actor)
    {
        // Self and the rescue carrier already have a human controller.
        if(actor==0||actor==BattleMap.RescueId||combat.Aftermath||!CrownActive(actor)||CharmConditionImmune(actor))yield break;
        crownChoices.Clear();
        foreach(int target in BreathActors())if(CrownMelee(actor,target))crownChoices.Add(target);
        if(crownChoices.Count==0)yield break;
        var entry=crown;
        crownChoice=-1;
        crownPrompt=true;
        try{while(crownChoice<0&&CrownActive(actor)&&entry==crown)yield return null;}
        finally{crownPrompt=false;}
        if(crownChoice<=0||entry!=crown||!CrownActive(actor)||CharmConditionImmune(actor))yield break;
        int victim=crownChoices[crownChoice-1];
        if(!CrownMelee(actor,victim))yield break;
        if(actor==-1){
            if(combat.TryUseMonsterAction())yield return ResolveMonsterSpiritAttack(FindSummon(victim));
        }else yield return ResolveSpiritAttack(FindSummon(actor),victim);
    }
    void DrawCrownPrompt()
    {
        Surface(new Rect(440,150,720,600),paperTexture);
        GUILayout.BeginArea(new Rect(470,180,660,540));
        GUILayout.Label("疯狂冠冕 · 指定移动前的近战目标",heading);
        if(GUILayout.Button("不指定，允许正常行动",button))crownChoice=0;
        crownScroll=GUILayout.BeginScrollView(crownScroll);
        for(int i=0;i<crownChoices.Count;i++)
            if(GUILayout.Button("攻击 "+TransitActorName(crownChoices[i]),button))crownChoice=i+1;
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
