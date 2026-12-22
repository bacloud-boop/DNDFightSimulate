using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class DominationRule
    {
        public readonly string Name,Title;
        public readonly int Level;
        public DominationRule(string name,string title,int level){Name=name;Title=title;Level=level;}
        public int Rounds(int slot)
        {
            int tier=slot-Level+(Level==8?2:0);
            return tier<=0?10:tier==1?100:tier==2?600:4800;
        }
    }
    static readonly DominationRule[] DominationRules={
        new DominationRule("Dominate Beast","支配野兽",4),
        new DominationRule("Dominate Person","支配类人",5),
        new DominationRule("Dominate Monster","支配怪物",8)
    };
    int dominationTarget=-1;
    CharmEffects.Entry domination;
    long dominationDc;
    readonly Queue<CharmEffects.Entry> dominationSaves=new Queue<CharmEffects.Entry>();

    bool DominationTarget(DominationRule rule,int actor)=>
        CharmCanSelect(actor,rule.Name,60)&&!WallAttackBlocked(0,actor,spell:true)&&
        (rule.Level==8||(rule.Level==4?CharmBeast(actor):CalmHumanoid(actor)));
    bool DominationEngaged(int actor)=>combat.BattleStarted&&!combat.Aftermath&&CharmEngagementTarget(actor);
    string DominationError(DominationRule rule,int slot)
    {
        if(!DominationTarget(rule,dominationTarget))return "请选择60尺内可见、路径畅通且类型符合的生物。";
        return charms.CanAdd(worldRounds,1,rule.Rounds(slot))?"":"世界时间或魅惑记录超出范围。";
    }
    void DrawDomination(DominationRule rule)
    {
        GUILayout.Label("感知豁免失败则受支配，交战时具有优势。每次受伤重新豁免。心灵指令不消耗动作，指挥借机攻击须双方各消耗反应。",small);
        foreach(int actor in BreathActors()){
            bool old=GUI.enabled;
            GUI.enabled=old&&DominationTarget(rule,actor);
            if(GUILayout.Button((actor==dominationTarget?"✓ ":"")+TransitActorName(actor),button))dominationTarget=actor;
            GUI.enabled=old;
        }
    }
    IEnumerator CastDomination(DominationRule rule,int target,int caster,int slot,bool fighting)
    {
        if(!DominationTarget(rule,target)||NewCharmImmune(target,0)){
            history.Insert(0,rule.Title+" · 目标已失效或免疫魅惑。");
            yield break;
        }
        var failed=new HashSet<int>();
        long dc=RouteSaveDc(caster);
        yield return RollMappedAbilitySave(target,0,dc,failed,rule.Title,3,advantage:fighting,avoidsCharmed:true);
        if(!failed.Contains(target)||!LaughterAlive(target)||NewCharmImmune(target,0))yield break;
        domination=charms.Add(rule.Title,0,target,worldRounds,rule.Rounds(slot),false,false);
        if(domination==null)yield break;
        dominationDc=dc;
        dominationOrder=MindOrder.Defend;
        concentrationSpell=rule.Title;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=domination.Expires;
        history.Insert(0,rule.Title+" · "+TransitActorName(target)+"受到支配，可在法术面板下达指令。");
    }
    bool Dominated(int actor)=>domination!=null&&domination.Target==actor&&concentrationSpell==domination.Spell&&
        worldRounds<domination.Expires&&charms.Contains(domination)&&LaughterAlive(actor)&&!CharmConditionImmune(actor);
    void QueueDominationSave(int actor)
    {
        // Suppression stops orders but does not end the underlying spell.
        if(domination?.Target==actor&&charms.Contains(domination)&&worldRounds<domination.Expires)
            dominationSaves.Enqueue(domination);
    }
    IEnumerator RepeatDominationSave(CharmEffects.Entry entry)
    {
        if(entry!=domination||!charms.Contains(entry)||worldRounds>=entry.Expires||!LaughterAlive(entry.Target))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(entry.Target,0,dominationDc,failed,entry.Spell+" · 受伤",3,
            advantage:DominationEngaged(entry.Target),avoidsCharmed:true);
        if(entry==domination&&!failed.Contains(entry.Target))EndConcentration(entry.Spell+"受伤豁免成功");
    }
    void RefreshDomination()
    {
        if(domination==null)return;
        if(concentrationSpell!=domination.Spell)EndDomination();
        else if(!charms.Contains(domination)||!LaughterAlive(domination.Target)||worldRounds>=domination.Expires)
            EndConcentration("支配结束");
    }
    void EndDomination()
    {
        if(domination!=null)EndCharm(domination,"支配结束");
        domination=null;
        dominationSaves.Clear();
        dominationOrder=MindOrder.Defend;
    }
}
