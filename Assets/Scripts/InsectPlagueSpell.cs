using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int InsectSaveKind = 19;
    sealed class InsectArea
    {
        public Vector2Int Center;
        public int Scene, Dice;
        public long Expires, Dc, Revision;
        public readonly Dictionary<int,long> Triggered = new Dictionary<int,long>();
        public readonly HashSet<int> Diving = new HashSet<int>();
        public bool Covers(Vector2Int cell, int size) => size > 0 &&
            IceStormFields.Covers(Center.x, Center.y, cell.x, cell.y, size);
    }

    InsectArea insects;
    bool InsectsActive => insects != null && worldRounds < insects.Expires;
    bool InsectExposed(int actor) => InsectsActive && map.SceneOf(actor)==insects.Scene &&
        !ActorDiving(actor) && !((actor==0 || actor==-1) && map.IsContained(actor==0));

    void InitializeInsects()
    {
        map.SurfaceTerrain = InsectTerrain;
        map.SummonAdded += unit =>
        {
            if (InInsects(unit.Id)) QueueInsectSave(unit.Id);
        };
        map.WaterLayerChanged += InsectLayerChanged;
        map.MovementObserved += ObserveInsectMovement;
    }

    bool InsectTerrain(int actor, int x, int y)
    {
        if (!InsectsActive || !insects.Covers(new Vector2Int(x,y),1)) return false;
        return actor==int.MaxValue ? insects.Scene==map.Scene : insects.Scene==map.SceneOf(actor);
    }

    bool InsectObscured(int viewer, double x, double y)
    {
        if (!InsectExposed(viewer)) return false;
        double dx=x-insects.Center.x*5, dy=y-insects.Center.y*5;
        return dx*dx+dy*dy<=400;
    }

    bool InInsects(int actor) => InsectExposed(actor) && LaughterAlive(actor) &&
        HealingHandsTarget(actor,out var p,out int n,out _) && insects.Covers(p,n);

    List<int> InsectTargets(Vector2Int center)
    {
        var result = new List<int>();
        foreach (int id in BreathActors())
            if (map.SameScene(0,id) && !ActorDiving(id) && !((id==0 || id==-1) && map.IsContained(id==0)) &&
                HealingHandsTarget(id,out var p,out int n,out _) && IceStormFields.Covers(center.x,center.y,p.x,p.y,n))
                result.Add(id);
        return result;
    }

    string InsectError()
    {
        if (!VisionPoint(out var p) || map.DistanceToCell(true,p)>300) return "请选择300尺内的地图中心格。";
        if (map.IsContained(true)) return "吞咽内部无法在体外召出虫群。";
        if (worldRounds>long.MaxValue-100) return "世界时间超出范围。";
        return CharmSafeTargets(0,InsectTargets(p)) ? "" : CharmTargetError;
    }

    void DrawInsectChoices()
    {
        GUILayout.Label("中心列／行 · 半径20尺，轻度遮蔽、困难地形。仅影响陆地和水面，浮出水面视为进入。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        if (VisionPoint(out var p))
            GUILayout.Label("覆盖 · "+string.Join("、",InsectTargets(p).Select(TransitActorName)),small);
        GUILayout.Label((directSlotLevel-1)+"d10穿刺 · 出现、进入或回合结束时体质豁免，成功减半。每名生物每回合最多一次。",small);
    }

    void DrawInsectArea(Rect board)
    {
        var point=Vector2Int.zero;
        bool preview=panel=="spells" && selectedSpellName=="Insect Plague" && VisionPoint(out point);
        bool active=InsectsActive && insects.Scene==map.Scene;
        if (!preview && !active) return;
        for (int y=0;y<map.Size;y++) for (int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if (active && insects.Covers(p,1)) Fill(CellRect(board,p),new Color(.64f,.62f,.07f,.36f));
            if (preview && IceStormFields.Covers(point.x,point.y,x,y)) Fill(CellRect(board,p),new Color(.98f,.81f,.2f,.34f));
        }
    }

    void EndInsects()
    {
        insects=null;
        startStatuses.RemoveAll(e=>e.Kind==InsectSaveKind);
    }

    IEnumerator CastInsects(Vector2Int center,int caster,int slot)
    {
        var area=insects=new InsectArea{Center=center,Scene=map.SceneOf(0),Dice=slot-1,
            Dc=RouteSaveDc(caster),Expires=worldRounds+100,Revision=spellCastSequence};
        concentrationSpell="疫病虫群";
        concentrationExpiresWorld=area.Expires;
        concentrationExpiresRound=int.MaxValue;
        foreach (int id in BreathActors()) if (ActorDiving(id)) area.Diving.Add(id);
        var initial=InsectTargets(center);
        foreach (int id in initial) area.Triggered[id]=terrainTurn;
        if (initial.Count!=0) yield return ResolveInsects(area,initial);
    }

    bool InsectUnused(int actor) => InsectsActive &&
        (!insects.Triggered.TryGetValue(actor,out long turn) || turn!=terrainTurn);
    bool InsectEndAvailable(int actor) => InsectUnused(actor) && InInsects(actor);

    void QueueInsectSave(int actor)
    {
        if (!InsectUnused(actor) || !InsectExposed(actor) || !LaughterAlive(actor)) return;
        insects.Triggered[actor]=terrainTurn;
        startStatuses.Add(new StartStatus{Actor=actor,Kind=InsectSaveKind,Revision=insects.Revision});
    }

    void InsectLayerChanged(int actor)
    {
        if (!InsectsActive) return;
        if (ActorDiving(actor)) insects.Diving.Add(actor);
        else if (insects.Diving.Remove(actor) && InInsects(actor)) QueueInsectSave(actor);
        if (map.Riding && actor==map.RiderMountId) InsectLayerChanged(0);
        if (actor==BattleMap.RescueId && map.RescueCargoPlayer.HasValue) InsectLayerChanged(map.RescueCargoPlayer.Value?0:-1);
    }

    void ObserveInsectMovement(int actor,Vector2Int from,Vector2Int to,int oldSize,int size,bool landing)
    {
        if (!InsectsActive) return;
        if (actor==BattleMap.RescueId && map.RescueCargoPlayer.HasValue)
        {
            bool player=map.RescueCargoPlayer.Value;
            var pos=player?map.Player:map.Monster;
            int n=player?map.PlayerSpaces:map.MonsterSpaces;
            ObserveInsectMovement(player?0:-1,pos-(to-from),pos,n,n,landing);
        }
        bool wasDiving=insects.Diving.Contains(actor);
        InsectLayerChanged(actor);
        if (!InsectExposed(actor) || !InsectUnused(actor)) return;
        bool inside=!wasDiving && insects.Covers(from,oldSize);
        if (landing && !map.MovementIsJump || from==to)
        {
            if (!inside && insects.Covers(to,size)) QueueInsectSave(actor);
            return;
        }
        foreach (var p in BattleMap.MovementAnchors(from,to))
        {
            if (wasDiving && map.WaterCells(p,size)==size*size) continue;
            wasDiving=false;
            bool next=insects.Covers(p,size);
            if (!inside && next) { QueueInsectSave(actor); return; }
            inside=next;
        }
    }

    IEnumerator ResolveInsectSave(int actor,long revision)
    {
        if (InsectsActive && revision==insects.Revision && LaughterAlive(actor) && !ActorDiving(actor))
            yield return ResolveInsects(insects,new List<int>{actor});
    }

    IEnumerator ResolveInsects(InsectArea area,List<int> actors)
    {
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try
        {
            foreach (int actor in actors)
                yield return RollMappedAbilitySave(actor,0,area.Dc,failed,"疫病虫群",2);
            var rolls=new int[area.Dice];
            int sum=0;
            for (int i=0;i<rolls.Length;i++) sum+=rolls[i]=Random.Range(1,11);
            yield return PresentRoll(10,rolls,"疫病虫群 · "+rolls.Length+"d10 穿刺 = "+sum);
            var reduced=new RayDamage();
            yield return ReduceRayDamage(true,sum,"穿刺","疫病虫群",reduced);
            int self=0;
            foreach (int actor in actors)
            {
                bool full=failed.Contains(actor);
                int amount=ApplyMappedAreaDamage(actor,0,full?reduced.Amount:reduced.Amount/2,1,"疫病虫群",full);
                if (actor==0) self=amount;
            }
            if (self>0) yield return MaintainConcentration(self);
            ReconcileFallenRescue();
            RefreshBestialSpirit();
            NoticeCastingInterruption();
        }
        finally { outcomeDeferDepth--; CheckBattleOutcome(); }
    }
}
