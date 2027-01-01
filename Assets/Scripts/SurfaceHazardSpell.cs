using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int SurfaceSaveKind = 19;
    enum SurfaceKind { Insects, Cloudkill, Incendiary }
    sealed class SurfaceHazard
    {
        // Cell centres in grid units. Keep fractional coordinates during a drift.
        public double X, Y;
        public SurfaceKind Kind;
        public bool Fog => Kind!=SurfaceKind.Insects;
        public bool Fire => Kind==SurfaceKind.Incendiary;
        public int Sides => Fog ? 8 : 10;
        public int DamageType => Fire ? 5 : Fog ? 9 : 1;
        public string Spell => Fire ? "Incendiary Cloud" : Fog ? "Cloudkill" : "Insect Plague";
        public string Name => Fire ? "焚云术" : Fog ? "死云术" : "疫病虫群";
        public int Scene, Dice;
        public long Expires, Dc, Revision;
        public readonly Dictionary<int,long> Triggered = new Dictionary<int,long>();
        public readonly HashSet<int> Diving = new HashSet<int>();
        public bool Covers(Vector2Int cell, int size)
        {
            for (int y=cell.y;y<cell.y+size;y++)
                for (int x=cell.x;x<cell.x+size;x++)
                    if ((x-X)*(x-X)+(y-Y)*(y-Y)<=16.000001) return true;
            return false;
        }
    }

    SurfaceHazard surfaceHazard;
    string SurfaceSaveLabel => " · "+surfaceHazard.Name+(surfaceHazard.Fire?"敏捷豁免":"体质豁免");
    bool SurfaceActive => surfaceHazard != null && worldRounds < surfaceHazard.Expires;
    bool SurfaceExposed(int actor) => SurfaceActive && !WishImmune(actor,surfaceHazard.Spell) && map.SceneOf(actor)==surfaceHazard.Scene &&
        !ActorDiving(actor) && !((actor==0 || actor==-1) && map.IsContained(actor==0));

    void InitializeSurfaceHazards()
    {
        map.SurfaceTerrain = InsectTerrain;
        map.SummonAdded += unit =>
        {
            if (InSurfaceHazard(unit.Id)) QueueSurfaceSave(unit.Id);
        };
        map.WaterLayerChanged += SurfaceLayerChanged;
        map.MovementObserved += ObserveSurfaceMovement;
    }

    bool InSurfaceHazard(int actor) => SurfaceExposed(actor) && LaughterAlive(actor) &&
        HealingHandsTarget(actor,out var p,out int n,out _) && surfaceHazard.Covers(p,n);

    List<int> SurfaceTargets(Vector2Int center)
    {
        var result = new List<int>();
        foreach (int id in BreathActors())
            if (map.SameScene(0,id) && !ActorDiving(id) && !((id==0 || id==-1) && map.IsContained(id==0)) &&
                HealingHandsTarget(id,out var p,out int n,out _) && IceStormFields.Covers(center.x,center.y,p.x,p.y,n))
                result.Add(id);
        return result;
    }

    void EndSurfaceHazard()
    {
        surfaceHazard=null;
        cloudDirectionPending=false;
        startStatuses.RemoveAll(e=>e.Kind==SurfaceSaveKind || e.Kind==CloudDriftKind);
    }

    IEnumerator CastInsects(Vector2Int center,int caster,int slot) => CastSurfaceHazard(center,caster,slot,SurfaceKind.Insects);

    IEnumerator CastSurfaceHazard(Vector2Int center,int caster,int slot,SurfaceKind kind)
    {
        var area=surfaceHazard=new SurfaceHazard{X=center.x,Y=center.y,Kind=kind,Scene=map.SceneOf(0),
            Dice=kind==SurfaceKind.Incendiary?10:kind==SurfaceKind.Cloudkill?slot:slot-1,
            Dc=RouteSaveDc(caster),Expires=worldRounds+(kind==SurfaceKind.Incendiary?10:100),Revision=spellCastSequence};
        concentrationSpell=area.Name;
        concentrationExpiresWorld=area.Expires;
        concentrationExpiresRound=int.MaxValue;
        if(area.Fog&&DisperseWeatherClouds())yield break;
        foreach (int id in BreathActors()) if (ActorDiving(id)) area.Diving.Add(id);
        if (area.Fire) IgniteWebArea((x,y)=>area.Covers(new Vector2Int(x,y),1));
        var initial=SurfaceTargets(center);
        foreach (int id in initial) area.Triggered[id]=terrainTurn;
        if (initial.Count!=0) yield return ResolveSurfaceDamage(area,initial);
    }

    bool SurfaceUnused(int actor) => SurfaceActive &&
        (!surfaceHazard.Triggered.TryGetValue(actor,out long turn) || turn!=terrainTurn);
    bool SurfaceEndAvailable(int actor) => SurfaceUnused(actor) && InSurfaceHazard(actor);

    void QueueSurfaceSave(int actor)
    {
        if (!SurfaceUnused(actor) || !SurfaceExposed(actor) || !LaughterAlive(actor)) return;
        surfaceHazard.Triggered[actor]=terrainTurn;
        startStatuses.Add(new StartStatus{Actor=actor,Kind=SurfaceSaveKind,Revision=surfaceHazard.Revision});
    }

    void SurfaceLayerChanged(int actor)
    {
        if (!SurfaceActive) return;
        if (ActorDiving(actor)) surfaceHazard.Diving.Add(actor);
        else if (surfaceHazard.Diving.Remove(actor) && InSurfaceHazard(actor)) QueueSurfaceSave(actor);
        if (map.Riding && actor==map.RiderMountId) SurfaceLayerChanged(0);
        if (actor==BattleMap.RescueId && map.RescueCargoPlayer.HasValue) SurfaceLayerChanged(map.RescueCargoPlayer.Value?0:-1);
    }

    void ObserveSurfaceMovement(int actor,Vector2Int from,Vector2Int to,int oldSize,int size,bool landing)
    {
        if (!SurfaceActive) return;
        if (actor==BattleMap.RescueId && map.RescueCargoPlayer.HasValue)
        {
            bool player=map.RescueCargoPlayer.Value;
            var pos=player?map.Player:map.Monster;
            int n=player?map.PlayerSpaces:map.MonsterSpaces;
            ObserveSurfaceMovement(player?0:-1,pos-(to-from),pos,n,n,landing);
        }
        bool wasDiving=surfaceHazard.Diving.Contains(actor);
        SurfaceLayerChanged(actor);
        if (!SurfaceExposed(actor) || !SurfaceUnused(actor)) return;
        bool inside=!wasDiving && surfaceHazard.Covers(from,oldSize);
        if (landing && !map.MovementIsJump || from==to)
        {
            if (!inside && surfaceHazard.Covers(to,size)) QueueSurfaceSave(actor);
            return;
        }
        foreach (var p in BattleMap.MovementAnchors(from,to))
        {
            if (wasDiving && map.WaterCells(p,size)==size*size) continue;
            wasDiving=false;
            bool next=surfaceHazard.Covers(p,size);
            if (!inside && next) { QueueSurfaceSave(actor); return; }
            inside=next;
        }
    }

    IEnumerator ResolveSurfaceSave(int actor,long revision)
    {
        if (SurfaceActive && revision==surfaceHazard.Revision && LaughterAlive(actor) && !ActorDiving(actor))
            yield return ResolveSurfaceDamage(surfaceHazard,new List<int>{actor});
    }

    IEnumerator ResolveSurfaceDamage(SurfaceHazard area,List<int> actors)
    {
        actors.RemoveAll(id=>WishImmune(id,area.Spell));
        if(actors.Count==0)yield break;
        var failed=new HashSet<int>();
        bool priorFire=webAreaFire;
        outcomeDeferDepth++;
        try
        {
            foreach (int actor in actors)
                yield return RollMappedAbilitySave(actor,0,area.Dc,failed,area.Name,area.Fire?1:2,
                    new Vector2Int(Mathf.RoundToInt((float)area.X),Mathf.RoundToInt((float)area.Y)));
            var rolls=new int[area.Dice];
            int sum=0;
            for (int i=0;i<rolls.Length;i++) sum+=rolls[i]=Random.Range(1,area.Sides+1);
            yield return PresentRoll(area.Sides,rolls,area.Name+" · "+rolls.Length+"d"+area.Sides+" "+DamageTypes.Names[area.DamageType]+" = "+sum);
            var reduced=new RayDamage();
            yield return ReduceRayDamage(true,sum,DamageTypes.Names[area.DamageType],area.Name,reduced);
            if (area.Fire) webAreaFire=true;
            int self=0;
            foreach (int actor in actors)
            {
                bool full=failed.Contains(actor);
                int amount=ApplyMappedAreaDamage(actor,0,full?reduced.Amount:reduced.Amount/2,area.DamageType,area.Name,full);
                if (actor==0) self=amount;
            }
            webAreaFire=priorFire;
            if (self>0) yield return MaintainConcentration(self);
            ReconcileFallenRescue();
            RefreshBestialSpirit();
            NoticeCastingInterruption();
        }
        finally { webAreaFire=priorFire; outcomeDeferDepth--; CheckBattleOutcome(); }
    }
}
