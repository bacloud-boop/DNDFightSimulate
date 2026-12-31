using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string AntiName="Antimagic Field";
    bool antiField,refreshingAnti;
    readonly Dictionary<int,(int Scene,Vector2Int Anchor)> absentMagic=new Dictionary<int,(int,Vector2Int)>();
    bool AntiLive=>antiField&&worldRounds<concentrationExpiresWorld&&map.SceneOf(0)>=0;
    // Coordinates are in half-grid units. A 10-foot radius is exactly four of these units.
    bool AntiCell(int scene,Vector2Int p,int n)
    {
        if(!AntiLive||scene!=map.SceneOf(0)||n<1)return false;
        long x=2L*(p.x-map.Player.x)+n-map.PlayerSpaces,y=2L*(p.y-map.Player.y)+n-map.PlayerSpaces;
        return x*x+y*y<=16;
    }
    bool AntiActor(int actor)
    {
        if(!AntiLive)return false;
        if(actor==0)return true;
        if(absentMagic.ContainsKey(actor))return true;
        if(map.IsContained(true))return false;
        return map.SceneBody(actor,out var p,out int n)&&AntiCell(map.SceneOf(actor),p,n);
    }
    bool AntiItem(int id)
    {
        if(!AntiLive||id<=0)return false;
        var item=equipmentObjects.Find(id);
        if(item==null||!EquipmentObjectPose(item,out var pose))return false;
        if(pose.Carrier.HasValue)return AntiActor(pose.Carrier.Value);
        if(pose.Scene!=map.SceneOf(0))return false;
        double x=pose.X-5*(map.Player.x+(map.PlayerSpaces-1)*.5);
        double y=pose.Y-5*(map.Player.y+(map.PlayerSpaces-1)*.5);
        return x*x+y*y<=100;
    }
    void StartAntimagic()
    {
        StartMotionFocus("反魔法场",600);antiField=true;
        timedBuffs.SuppressActor=AntiActor;timedBuffs.SuppressItem=AntiItem;
        RefreshAntimagic();SyncTimedBuffs();
        history.Insert(0,"反魔法场 · 10尺内停止施法和魔法动作，持续魔法仍计时。");
    }
    void EndAntimagic()
    {
        if(!antiField)return;
        antiField=false;RefreshAntimagic();
        timedBuffs.SuppressActor=null;timedBuffs.SuppressItem=null;
        SyncTimedBuffs();
    }
    void ResetAntimagic()
    {
        antiField=refreshingAnti=false;absentMagic.Clear();suppressedShapes.Clear();
        timedBuffs.SuppressActor=null;timedBuffs.SuppressItem=null;
    }
    bool SustainedCreature(SummonedUnit u)=>u!=null&&(SnowUnit(u)||u.IsPhantom||u==bestialSpirit.Unit||
        Animated(u)!=null||runeBeasts.ContainsKey(u.Id));
    void RefreshAntimagic()
    {
        if(refreshingAnti||!antiField&&absentMagic.Count==0&&suppressedShapes.Count==0)return;
        refreshingAnti=true;
        try{
            foreach(var id in new List<int>(absentMagic.Keys)){
                var u=FindSummon(id);var old=absentMagic[id];
                if(u==null){absentMagic.Remove(id);continue;}
                if(AntiCell(old.Scene,old.Anchor,u.Spaces))continue;
                if(!map.ReturnMagicUnit(u,old.Scene,old.Anchor,out bool shared))continue;
                absentMagic.Remove(id);
                if(shared)ObserveForcedSharedStop(id);
                history.Insert(0,u.Name+"脱离反魔法场，重新出现。");
            }
            foreach(var u in map.Summons){
                if(!u.Alive||u.MagicAbsent||!SustainedCreature(u)||!AntiActor(u.Id))continue;
                if(map.RiderMountId==u.Id)map.DismountRider();
                absentMagic.Add(u.Id,(map.SceneOf(u.Id),new Vector2Int(u.X,u.Y)));
                u.MagicAbsent=true;
                map.SetActorScene(u.Id,BattleMap.MagicSpace);
                if(summonTurns.Current==u)summonEndRequested=true;
                history.Insert(0,u.Name+"在反魔法场内暂时消失。");
            }
            var actors=new HashSet<int>(suppressedShapes);
            if(AntiLive)foreach(int actor in BreathActors())actors.Add(actor);
            foreach(int actor in actors){
                bool covered=suppressedShapes.Contains(actor);
                if(!map.SceneBody(actor,out var cell,out int oldN)){suppressedShapes.Remove(actor);continue;}
                bool hide=AntiActor(actor);
                if(covered==hide||hide&&CurrentTransformation(actor)==null)continue;
                if(hide)suppressedShapes.Add(actor);else suppressedShapes.Remove(actor);
                var ids=new[]{actor};
                if(TryPrepareEndedAnimalBodies(ids,out var plan,out var release,out _)&&
                   map.RestoreShapeGroupDeferred(plan.Placements,release,()=>ApplyRestoredAnimalBodies(ids),out var notes))
                    notes.Dispatch();
                else if(map.ForceMagicBody(actor,cell,CurrentShapeBaseSize(actor),out bool shared)){
                    ApplyRestoredAnimalBodies(ids);
                    if(shared)ObserveForcedSharedStop(actor);
                }else{
                    if(hide)suppressedShapes.Remove(actor);else suppressedShapes.Add(actor);
                }
            }
        }finally{refreshingAnti=false;}
    }
    void DrawAntimagic(Rect board)
    {
        if(!AntiLive||map.Scene!=map.SceneOf(0))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            if(AntiCell(map.Scene,p,1))Fill(CellRect(board,p),new Color(.33f,.12f,.65f,.36f));
        }
    }
}

public sealed partial class BattleMap
{
    public const int MagicSpace=int.MinValue+723;
    // Suppression is local displacement, not planar travel. Prefer the original anchor.
    bool MagicLanding(int id,int scene,Vector2Int home,int n,out Vector2Int target,out bool shared)
    {
        int view=Scene;Scene=scene;target=home;shared=false;
        try{
            long best=long.MaxValue,overlapBest=long.MaxValue;
            var forced=home;
            for(int y=0;y<=Size-n;y++)for(int x=0;x<=Size-n;x++){
                var p=new Vector2Int(x,y);
                if(WallSpaceBlocked?.Invoke(p,n)==true)continue;
                long dx=x-home.x,dy=y-home.y,d=dx*dx+dy*dy;
                if(d<overlapBest){overlapBest=d;forced=p;}
                if(d>=best||!SummonFootprintClear(p,n,id)||
                    id!=0&&Overlap(p,n,Player,OccupiedSpaces(true))||id!=-1&&Overlap(p,n,Monster,OccupiedSpaces(false)))continue;
                best=d;target=p;
            }
            if(best!=long.MaxValue)return true;
            shared=true;target=forced;return overlapBest!=long.MaxValue;
        }finally{Scene=view;}
    }
    public bool ReturnMagicUnit(SummonedUnit u,int scene,Vector2Int home,out bool shared)
    {
        shared=false;
        if(!u.MagicAbsent||!MagicLanding(u.Id,scene,home,u.Spaces,out var target,out shared))return false;
        u.X=target.x;u.Y=target.y;u.MagicAbsent=false;
        if(scene==0)actorScenes.Remove(u.Id);else actorScenes[u.Id]=scene;
        SyncWaterPositions();MovementObserved?.Invoke(u.Id,home,target,u.Spaces,u.Spaces,true);
        return true;
    }
    public bool ForceMagicBody(int id,Vector2Int home,int size,out bool shared)
    {
        shared=false;
        if(!SceneBody(id,out _,out int before)||size<0||size>5)return false;
        int n=CreatureProfile.SpacesForSize(size);
        if(!MagicLanding(id,SceneOf(id),home,n,out var dest,out shared))return false;
        if(id==0||id==-1||id==RescueId)SetReincarnationBody(id,dest,n);
        else foreach(var u in summons)if(u.Id==id){u.ShapeSizeOverride=size;u.X=dest.x;u.Y=dest.y;break;}
        SyncContainedPosition();SyncWaterPositions();
        MovementObserved?.Invoke(id,home,dest,before,n,true);
        return true;
    }
}
