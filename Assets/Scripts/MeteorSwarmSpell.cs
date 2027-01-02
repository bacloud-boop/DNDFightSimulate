using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly List<Vector2Int> meteorPoints = new List<Vector2Int>();
    List<Vector2Int> monsterMeteors;
    const int MeteorRadius = 40;

    bool MeteorPointAllowed(bool player, Vector2Int p)
    {
        if (p.x < 0 || p.y < 0 || p.x >= map.Size || p.y >= map.Size || map.DistanceToCell(player,p) > 1500) return false;
        if (map.IsContained(player) && !BattleMap.Overlap(p,1,player ? map.Monster : map.Player,player ? map.MonsterSpaces : map.PlayerSpaces)) return false;
        return VisibilityAt(player,p,1) < 2;
    }

    static bool MeteorCovers(Vector2Int point, Vector2Int body, int spaces) =>
        BattleMap.BodyDistance(point,1,body,spaces) <= MeteorRadius;

    string MeteorError()
    {
        if (meteorPoints.Count != 4 || meteorPoints.Distinct().Count() != 4) return "请选择四个不同的落点。";
        if (meteorPoints.Any(p => !MeteorPointAllowed(true,p))) return "每个落点都必须在1500尺内且可见。";
        return CharmSafeTargets(0,MeteorTargets(0,meteorPoints)) ? "" : CharmTargetError;
    }

    List<int> MeteorTargets(int source, List<Vector2Int> points)
    {
        var ids = new List<int>();
        foreach (var point in points)
            foreach (int actor in SphereActors(source,point,MeteorRadius))
                if (!ids.Contains(actor)) ids.Add(actor);
        return ids;
    }

    void DrawMeteorChoices()
    {
        GUILayout.Label("指定4个不同的可见落点。每个半径40尺，重叠只受一次伤害。",small);
        visionColumn = IntegerField(visionColumn,false);
        visionRow = IntegerField(visionRow,false);
        if (VisionPoint(out var point) && MeteorPointAllowed(true,point) && !meteorPoints.Contains(point) && meteorPoints.Count < 4)
        {
            if (GUILayout.Button("添加落点",button)) meteorPoints.Add(point);
        }
        for (int i=0;i<meteorPoints.Count;i++)
            if (GUILayout.Button("移除落点 " + (i+1) + " · 列" + (meteorPoints[i].x+1) + "／行" + (meteorPoints[i].y+1),button))
            { meteorPoints.RemoveAt(i); break; }
        if (GUILayout.Button("清空落点",button)) meteorPoints.Clear();
        GUILayout.Label("覆盖生物 · " + string.Join("、",MeteorTargets(0,meteorPoints).Select(TransitActorName)),small);
    }

    void DrawMeteorPreview(Rect board)
    {
        var points = monsterMeteors ?? (panel=="spells" && selectedSpellName=="Meteor Swarm" ? meteorPoints : null);
        if (points == null || points.Count == 0) return;
        if (monsterMeteors == null && map.IsContained(true))
        {
            Fill(BodyRect(board,map.Monster,map.MonsterSpaces),new Color(1,.35f,.1f,.35f));
            return;
        }
        for (int y=0;y<map.Size;y++) for (int x=0;x<map.Size;x++)
        {
            var p = new Vector2Int(x,y);
            foreach (var point in points)
                if (MeteorCovers(point,p,1))
                {
                    Fill(CellRect(board,p),new Color(1,.3f,.08f,points.Contains(p) ? .85f : .25f));
                    break;
                }
        }
    }

    // Only maximal coverage sets are needed to find the best union. Keep all
    // safe cells separately to complete the required four distinct points.
    bool PlanMonsterMeteors(out List<Vector2Int> plan)
    {
        plan = null;
        if (map.IsContained(false)) return false;
        var safe = new List<Vector2Int>();
        var options = new List<(Vector2Int point, HashSet<int> hits)>();
        var enemies = BreathActors().Where(id => (id==0 || id>0) && MonsterLocatedEnemy(id) &&
            (id!=0 || !map.IsContained(true))).ToList();
        if (enemies.Count == 0) return false;
        for (int y=0;y<map.Size;y++) for (int x=0;x<map.Size;x++)
        {
            var p = new Vector2Int(x,y);
            if (MeteorCovers(p,map.Monster,map.MonsterSpaces) || !MeteorPointAllowed(false,p) ||
                !MonsterCalmSafe((a,b,n) => MeteorCovers(p,new Vector2Int(a,b),n)) || !CharmSafeCircle(-1,p,1,MeteorRadius)) continue;
            safe.Add(p);
            var hits = new HashSet<int>();
            foreach (int id in enemies)
                if (HealingHandsTarget(id,out var cell,out int n,out _) && MeteorCovers(p,cell,n)) hits.Add(id);
            if (hits.Count == 0 || options.Any(o => o.hits.IsSupersetOf(hits))) continue;
            options.RemoveAll(o => hits.IsSupersetOf(o.hits));
            options.Add((p,hits));
        }
        if (safe.Count < 4 || options.Count == 0) return false;
        options.Sort((a,b) => b.hits.Count.CompareTo(a.hits.Count));
        var current = new List<Vector2Int>();
        var best = new List<Vector2Int>();
        int score = 0;
        void Search(int start, HashSet<int> covered)
        {
            if (covered.Count > score) { score=covered.Count; best=new List<Vector2Int>(current); }
            if (current.Count == 4 || score == enemies.Count) return;
            for (int i=start;i<options.Count;i++)
            {
                var option = options[i];
                if (score == enemies.Count || covered.Count + (4-current.Count)*option.hits.Count <= score) return;
                if (covered.IsSupersetOf(option.hits)) continue;
                var more = new HashSet<int>(covered);
                more.UnionWith(option.hits);
                current.Add(option.point);
                Search(i+1,more);
                current.RemoveAt(current.Count-1);
            }
        }
        Search(0,new HashSet<int>());
        foreach (var p in safe)
        {
            if (best.Count == 4) break;
            if (!best.Contains(p)) best.Add(p);
        }
        plan = best;
        return true;
    }

    Vector2Int MeteorOrigin(int actor, List<Vector2Int> points)
    {
        HealingHandsTarget(actor,out var cell,out int n,out _);
        var origin = points[0];
        int best = int.MaxValue;
        foreach (var point in points)
        {
            if (!MeteorCovers(point,cell,n)) continue;
            int cover = map.CreatureCoverFromPoint(point,actor);
            if (cover < best) { origin = point; best = cover; }
        }
        return origin;
    }

    IEnumerator ResolveMeteors(bool player, int caster, List<Vector2Int> points)
    {
        int source = player ? 0 : -1;
        var targets = MeteorTargets(source,points);
        var failed = new HashSet<int>();
        long dc = player ? RouteSaveDc(caster) : MonsterSpellDc;
        bool oldFire = webAreaFire;
        outcomeDeferDepth++;
        try
        {
            if(player)yield return SculptArea("Meteor Swarm",9,targets);
            foreach (int actor in targets)
                yield return RollMappedAbilitySave(actor,source,dc,failed,"流星爆",1,MeteorOrigin(actor,points));
            var raw = new long[13];
            foreach (int type in new[]{5,0})
            {
                var rolls = new int[20];
                for (int i=0;i<rolls.Length;i++) raw[type] += rolls[i] = Random.Range(1,7);
                yield return PresentRoll(6,rolls,"流星爆 · 20d6" + (type==5 ? "火焰" : "钝击") + " = " + raw[type]);
            }
            if(player)raw[5]=SubclassSpellDamage("Meteor Swarm",caster,"火焰",(int)raw[5]);
            var reduced = new RayDamage();
            yield return ReduceRayPacket(player,raw,true,"流星爆合并伤害",reduced);
            if (!map.IsContained(player)) IgniteWebArea((x,y) => points.Any(p => MeteorCovers(p,new Vector2Int(x,y),1)));
            webAreaFire = true;
            int self = 0;
            foreach (int actor in targets)
            {
                bool saved = !failed.Contains(actor);
                int amount = ApplyMappedDamagePacket(actor,source,IceStormRules.AfterSave(reduced.Raw,saved));
                if (actor == 0) self = amount;
                history.Insert(0,"流星爆 · " + TransitActorName(actor) + (saved ? "豁免成功" : "豁免失败") + "，结算 " + amount + " 点。");
            }
            webAreaFire = oldFire;
            yield return MaintainConcentration(self);
            SyncTimedBuffs();
            ReconcileFallenRescue();
            RefreshBestialSpirit();
            dice = "流星爆 · " + targets.Count + "名目标已结算";
        }
        finally { webAreaFire=oldFire; outcomeDeferDepth--; CheckBattleOutcome(); }
    }
}
