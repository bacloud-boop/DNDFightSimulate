using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const long MindBlankRounds = 14400;
    readonly Dictionary<int,(object Body,long Until)> mindWards = new Dictionary<int,(object,long)>();
    int mindTarget;
    bool mindWilling;

    bool MindBlank(int actor) => mindWards.TryGetValue(actor,out var ward)
        && worldRounds < ward.Until && ReferenceEquals(ward.Body,FriendsIdentity(actor));

    bool CanWardMind(int actor) => LaughterAlive(actor) && map.SameScene(0,actor)
        && HealingHandsCanTouch(0,actor) && !WallAttackBlocked(0,actor,spell:true);

    string MindBlankError(int actor)
    {
        if (worldRounds > long.MaxValue - MindBlankRounds) return "世界时间超出范围。";
        if (!CanWardMind(actor)) return "请选择可接触的存活生物。";
        return actor == 0 || mindWilling ? "" : "请确认目标自愿接受心灵屏障。";
    }

    void DrawMindBlank()
    {
        foreach (int actor in BreathActors())
        {
            if (!CanWardMind(actor)) continue;
            if (GUILayout.Button((mindTarget == actor ? "✓ " : "") + TransitActorName(actor)
                + (MindBlank(actor) ? " · 已受保护" : ""),button) && actor != mindTarget)
            {
                mindTarget = actor;
                mindWilling = false;
            }
        }
        if (mindTarget != 0) mindWilling = GUILayout.Toggle(mindWilling,"目标自愿接受法术",label);
    }

    void CastMindBlank(int actor)
    {
        if (MindBlankError(actor) != "") return;
        mindWards[actor] = (FriendsIdentity(actor),worldRounds + MindBlankRounds);
        history.Insert(0,TransitActorName(actor)+"获得心灵屏障，24小时内免疫心灵伤害与魅惑，阻断魔法定位和心智控制。");
        SyncTimedBuffs();
    }
}
