using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string HolyAuraTitle="圣洁灵光";
    readonly HashSet<int> holyChoices=new HashSet<int>{0};
    readonly Dictionary<int,object> holyTargets=new Dictionary<int,object>();
    long holyDc;

    bool InHolyRange(int actor)
    {
        if(actor==0) return true;
        if(!map.SameScene(0,actor) || map.IsContained(true) || actor==-1 && map.IsContained(false)) return false;
        return map.SceneBody(actor,out var cell,out int spaces)
            && BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)<=30
            && !WallAttackBlocked(0,actor,spell:true);
    }
    bool HolyAura(int actor) => concentrationSpell==HolyAuraTitle && worldRounds<concentrationExpiresWorld
        && holyTargets.TryGetValue(actor,out var identity) && ReferenceEquals(identity,FriendsIdentity(actor))
        && LaughterAlive(actor) && InHolyRange(actor);
    void DrawHolyChoices()
    {
        var actors=BreathActors();
        holyChoices.RemoveWhere(id=>!actors.Contains(id));
        GUILayout.Label("选择受保护的生物。灵光随你移动，离开范围时暂停保护，回来后恢复。",small);
        foreach(int id in actors)
        {
            bool chosen=GUILayout.Toggle(holyChoices.Contains(id),TransitActorName(id)
                +(InHolyRange(id)?" · 范围内":" · 当前范围外"),label);
            if(chosen)holyChoices.Add(id);else holyChoices.Remove(id);
        }
    }
    string HolyError() => worldRounds>long.MaxValue-12 ? "世界时间超出范围。" :
        !holyChoices.Overlaps(BreathActors()) ? "请选择要保护的生物。" : "";
    void CastHolyAura(List<int> selected,int caster)
    {
        holyTargets.Clear();
        foreach(int id in selected)
            if(LaughterAlive(id)&&map.SameScene(0,id))holyTargets[id]=FriendsIdentity(id);
        if(holyTargets.Count==0)return;
        holyDc=RouteSaveDc(caster);
        concentrationSpell=HolyAuraTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+10;
        history.Insert(0,"圣洁灵光 · 30尺内的选定生物所有豁免具有优势，其他生物攻击它们具有劣势。");
    }

    // Called only for a confirmed melee hit, after Mirror Image and Shield.
    IEnumerator HolyMeleeHit(int attacker,int target)
    {
        if(!HolyAura(target))yield break;
        int type=DivineCreatureType(attacker);
        if(type!=7&&type!=13)yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(attacker,0,holyDc,failed,HolyAuraTitle,2,otherPurityCondition:true);
        if(failed.Contains(attacker) && turnConditions.Add(attacker,attacker,0,worldRounds,terrainActor==attacker))
            history.Insert(0,TransitActorName(attacker)+"受圣洁灵光影响，目盲至其下个回合结束。");
    }
}
