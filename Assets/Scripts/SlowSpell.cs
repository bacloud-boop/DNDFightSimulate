using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int SlowSaveKind = 18;
    const int SlowWidth = 8;
    readonly HashSet<int> slowTargets = new HashSet<int>();
    readonly Dictionary<int,object> slowedActors = new Dictionary<int,object>();
    long slowDc, slowRevision;

    bool Slowed(int actor) =>
        slowedActors.TryGetValue(actor, out var identity) && worldRounds < concentrationExpiresWorld &&
        ReferenceEquals(identity, FriendsIdentity(actor)) && LaughterAlive(actor);

    int TimeSpellSpeed(int actor, int speed)
    {
        if (DreamingMessenger(actor)||DanceActive(actor)||VineHeld(actor)) return 0;
        int current = haste.Speed(actor, speed);
        if (MovementFreedom(actor)) return current;
        if (turnConditions.Has(actor,TurnBoundConditions.WebSlow,worldRounds)) return 0;
        if (stoneSluggish.Contains(actor)) current /= 2;
        return Slowed(actor) ? current / 2 : current;
    }

    List<int> SlowCovered(Vector2Int origin)
    {
        var ids = new List<int>();
        foreach (int actor in BreathActors())
        {
            if (!map.SameScene(0, actor) || !HealingHandsTarget(actor, out var cell, out var spaces, out _)) continue;
            if (map.IsContained(true))
            {
                if (actor == 0 || actor == -1) ids.Add(actor);
                continue;
            }
            if (actor == -1 && map.IsContained(false)) continue;
            if (bestialSpirit.Active && actor == bestialSpirit.Unit.Id || actor > 0 && Animated(FindSummon(actor)) != null) continue;
            if (BattleMap.Overlap(origin, SlowWidth, cell, spaces)) ids.Add(actor);
        }
        return ids;
    }

    string SlowError()
    {
        if (!VisionPoint(out var origin) || map.DistanceToCell(true, origin) > 120) return "请选择120尺内的起始格。";
        if (map.IsContained(true) && !BattleMap.Overlap(origin, 1, map.Monster, map.MonsterSpaces)) return "只能选择吞咽者体内。";
        if (worldRounds > long.MaxValue - 10) return "世界时间超出范围。";
        if (slowTargets.Count < 1 || slowTargets.Count > 6) return "请选择1至6名目标。";
        var covered = SlowCovered(origin);
        return slowTargets.IsSubsetOf(covered) ? "" : "有目标不在范围内或将随专注切换消失。";
    }

    void DrawSlowChoices()
    {
        GUILayout.Label("起始列／行 · 向列号和行号增大的方向延伸8×8格。", small);
        visionColumn = IntegerField(visionColumn, false);
        visionRow = IntegerField(visionRow, false);
        if (!VisionPoint(out var origin)) return;
        var covered = SlowCovered(origin);
        slowTargets.RemoveWhere(id => !covered.Contains(id));
        foreach (int actor in covered)
        {
            if (GUILayout.Toggle(slowTargets.Contains(actor), TransitActorName(actor), label)) slowTargets.Add(actor);
            else slowTargets.Remove(actor);
        }
        GUILayout.Label("已选 " + slowTargets.Count + "/6 · 感知豁免失败后每回合末可再次豁免。", small);
    }

    void DrawSlowArea(Rect board)
    {
        if (panel != "spells" || selectedSpellName != "Slow" || !VisionPoint(out var origin)) return;
        var tint = new Color(.68f,.54f,.95f,.32f);
        if (map.IsContained(true)) { Fill(BodyRect(board, map.Monster, map.MonsterSpaces), tint); return; }
        for (int y = origin.y; y < origin.y + SlowWidth && y < map.Size; y++)
            for (int x = origin.x; x < origin.x + SlowWidth && x < map.Size; x++)
                Fill(CellRect(board, new Vector2Int(x, y)), tint);
    }

    IEnumerator CastSlow(Vector2Int origin, List<int> chosen, int caster)
    {
        var covered = SlowCovered(origin);
        covered.RemoveAll(id => !chosen.Contains(id));
        if (covered.Count == 0 || covered.Count > 6 || covered.Count != chosen.Count) yield break;
        var failed = new HashSet<int>();
        slowDc = RouteSaveDc(caster);
        slowRevision = spellCastSequence;
        foreach (int actor in covered)
            yield return RollMappedAbilitySave(actor, 0, slowDc, failed, "缓慢术", 3);
        foreach (int actor in failed)
            if (LaughterAlive(actor)) slowedActors[actor] = FriendsIdentity(actor);
        if (slowedActors.Count == 0) yield break;
        concentrationSpell = "缓慢术";
        concentrationExpiresWorld = worldRounds + 10;
        concentrationExpiresRound = int.MaxValue;
        if (Slowed(0)) fighter.CancelAttackAction();
        SyncTimedBuffs();
    }

    void EndSlow()
    {
        if (slowedActors.Count == 0) return;
        slowedActors.Clear();
        startStatuses.RemoveAll(entry => entry.Kind == SlowSaveKind);
        SyncTimedBuffs();
    }

    void QueueSlowSave(int actor)
    {
        if (Slowed(actor)) startStatuses.Add(new StartStatus { Actor = actor, Kind = SlowSaveKind, Revision = slowRevision });
    }

    IEnumerator RepeatSlowSave(int actor, long revision)
    {
        if (revision != slowRevision || !Slowed(actor)) yield break;
        var failed = new HashSet<int>();
        yield return RollMappedAbilitySave(actor, 0, slowDc, failed, "缓慢术回合末", 3);
        if (failed.Contains(actor) || revision != slowRevision || !Slowed(actor)) yield break;
        slowedActors.Remove(actor);
        history.Insert(0, TransitActorName(actor) + "摆脱缓慢术。");
        SyncTimedBuffs();
        RefreshConcentration();
    }

    IEnumerator CheckSlowCasting(bool affected, string[] components, SpellInterruption result)
    {
        if (!affected || components == null || System.Array.IndexOf(components, "姿势") < 0) yield break;
        int die = Random.Range(1, 5);
        yield return PresentRoll(4, new[] { die }, "缓慢术 · 姿势施法");
        result.Cancelled = die == 1;
        dice = "缓慢术 · 1d4 = " + die + (result.Cancelled ? "，施法失败。" : "，继续施法。");
        history.Insert(0, dice);
    }
}
