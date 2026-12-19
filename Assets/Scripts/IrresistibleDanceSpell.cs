using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string DanceTitle="奥图迷舞";
    sealed class DanceEffect
    {
        public int Actor,EndsRemaining;
        public object Identity;
        public long Dc;
        public CharmEffects.Entry Charm;
    }
    DanceEffect dance;
    int danceTarget=-1;
    bool DanceActive(int actor) => dance!=null && dance.Actor==actor && worldRounds<concentrationExpiresWorld
        && ReferenceEquals(dance.Identity,FriendsIdentity(actor)) && LaughterAlive(actor)
        && !MindBlank(actor) && (dance.Charm==null || !CharmConditionImmune(actor) && charms.Contains(dance.Charm));
    bool DancePenalty(int actor) => DanceActive(actor) && dance.Charm!=null;
    string DanceStatus(int actor) => !DanceActive(actor) ? "" : DancePenalty(actor)
        ? " · 奥图迷舞／原地舞蹈，攻击与敏捷豁免劣势" : " · 奥图迷舞／原地舞蹈至下回合结束";

    string DanceError(int actor)
    {
        if(!charms.CanAdd(worldRounds,1,10)) return "世界时间或魅惑记录超出范围。";
        if(CharmBlocksHarm(0,actor)) return CharmTargetError;
        if(!map.SameScene(0,actor)||WallAttackBlocked(0,actor,spell:true)) return "需要同场景内施法路径畅通的目标。";
        return HasteTargetError(actor);
    }
    void DrawDance()
    {
        foreach(int actor in BreathActors())
            if(DanceError(actor)=="" && GUILayout.Button((actor==danceTarget?"✓ ":"")+TransitActorName(actor),button))
                danceTarget=actor;
    }
    IEnumerator CastDance(int actor,int caster)
    {
        if(DanceError(actor)!="") yield break;
        var plan=new SanctuaryPlan(actor,DanceTitle);
        yield return CheckSanctuary(0,plan,(id,i)=>DanceError(id)=="");
        if(!plan.Accepted) yield break;
        actor=plan.Targets[0];
        if(MindBlank(actor)){history.Insert(0,"心灵屏障阻断奥图迷舞。");yield break;}
        long dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,dc,failed,DanceTitle,3,avoidsCharmed:true);
        if(!LaughterAlive(actor)) yield break;
        bool charmed=failed.Contains(actor);
        if(charmed && NewCharmImmune(actor,0)){history.Insert(0,TransitActorName(actor)+"免疫魅惑，未陷入迷舞。");yield break;}
        dance=new DanceEffect{Actor=actor,Identity=FriendsIdentity(actor),Dc=dc,
            EndsRemaining=actor==0?2:1,
            Charm=charmed?charms.Add(DanceTitle,0,actor,worldRounds,10,false,false):null};
        concentrationSpell=DanceTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+(charmed?10:2);
        history.Insert(0,TransitActorName(actor)+DanceStatus(actor));
        SyncTimedBuffs();
    }

    void StopDance()
    {
        if(dance?.Charm!=null) charms.End(dance.Charm);
        dance=null;
    }
    void EndDanceTurn(int actor)
    {
        if(dance!=null && dance.Actor==actor && dance.Charm==null && --dance.EndsRemaining==0)
        {
            EndConcentration("原地舞蹈结束");
            SyncTimedBuffs();
        }
    }
    void DrawDanceEscape(int actor)
    {
        if(!DancePenalty(actor)) return;
        bool old=GUI.enabled;
        GUI.enabled=old && !reactionPending && (actor==0 ? !rolling && PlayerTurnAllowed :
            actor==BattleMap.RescueId ? !rolling && rescueCarrier.TurnActive : !summonActing);
        if(GUILayout.Button("摆脱迷舞 · 感知豁免 DC "+dance.Dc+"（1动作）",button)) StartCoroutine(EscapeDance(actor));
        GUI.enabled=old;
    }
    IEnumerator EscapeDance(int actor)
    {
        if(!DancePenalty(actor)) yield break;
        bool paid=actor==0 ? PlayerTurnAllowed && combat.TryUseObjectAction() :
            actor==-1 ? combat.TryUseMonsterAction() :
            actor==BattleMap.RescueId ? rescueCarrier.UseAction() : FindSummon(actor)?.TryUseAction()==true;
        if(!paid) yield break;
        var current=dance;
        bool busy=rolling,acting=summonActing;
        rolling=true;
        summonActing=actor>0;
        try
        {
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(actor,0,current.Dc,failed,"摆脱迷舞",3,avoidsCharmed:true);
            if(dance!=current) yield break;
            if(failed.Contains(actor)) history.Insert(0,TransitActorName(actor)+"未能摆脱迷舞。");
            else { EndConcentration("目标成功摆脱迷舞"); SyncTimedBuffs(); }
        }
        finally {rolling=busy;summonActing=acting;}
    }
}
