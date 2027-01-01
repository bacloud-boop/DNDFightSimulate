using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public Func<int,int> CreatureSizeIndex;
    public Func<int,bool> Incorporeal;
    public Func<Vector2Int,Vector2Int,int,bool> SpiritPathBlocked;
    bool PassesObjects(int actor)=>actor>0&&Incorporeal?.Invoke(actor)==true;
    public Func<int,bool> CreatureNimble,CreatureLiving,CreatureIncapacitated;
    public Action<int> ActorTurnEnded;
    int? transitStepActor;
    struct TransitBody {public int Id,Spaces;public Vector2Int Cell;public TransitBody(int id,Vector2Int cell,int spaces){Id=id;Cell=cell;Spaces=spaces;}}
    IEnumerable<TransitBody> TransitBodies(int actor)
    {
        if(actor!=0&&actor!=riderMountId&&OccupiedSpaces(true)>0&&!(actor==RescueId&&RescueCargoId==0))yield return new TransitBody(0,Player,PlayerSpaces);
        if(actor!=-1&&OccupiedSpaces(false)>0&&!(actor==RescueId&&RescueCargoId==-1))yield return new TransitBody(-1,Monster,MonsterSpaces);
        if(OrbPassenger!=RescueId&&actor!=RescueId&&OnScene(RescueId)&&RescuePosition.HasValue)yield return new TransitBody(RescueId,RescuePosition.Value,RescueSpaces);
        foreach(var u in summons)if(OrbPassenger!=u.Id&&u.OccupiesSpace&&OnScene(u.Id)&&u.Id!=actor&&!(actor==0&&u.Id==riderMountId))yield return new TransitBody(u.Id,new Vector2Int(u.X,u.Y),u.Spaces);
    }
    public bool MovementBody(int actor,out Vector2Int cell,out int spaces)
    {
        if(actor==0){cell=Player;spaces=OccupiedSpaces(true);return spaces>0;}
        if(actor==-1){cell=Monster;spaces=OccupiedSpaces(false);return spaces>0;}
        if(actor==RescueId){cell=RescuePosition??Vector2Int.zero;spaces=RescueSpaces;return OnScene(RescueId)&&RescuePosition.HasValue;}
        foreach(var u in summons)if(u.Id==actor&&u.Alive){cell=new Vector2Int(u.X,u.Y);spaces=u.Spaces;return true;}
        cell=Vector2Int.zero;spaces=0;return false;
    }
    bool IsLivingCreature(int actor)=>CreatureLiving==null||CreatureLiving(actor);
    int TransitSize(int actor,int spaces)=>CreatureSizeIndex!=null?CreatureSizeIndex(actor):spaces<=1?2:spaces==2?3:spaces==3?4:5;
    bool TransitAllies(int a,int b)=>a!=-1&&b!=-1;
    bool CanPassBody(int actor,int spaces,TransitBody body)
    {
        if(PassesObjects(actor))return true;
        if(!IsLivingCreature(body.Id))return false;
        // Preserve standalone legacy map behavior until creature data is bound.
        if(CreatureSizeIndex==null)return actor==0&&body.Id>0||actor>0&&body.Id!=-1;
        return CreatureTransitRules.CanPass(TransitSize(actor,spaces),TransitSize(body.Id,body.Spaces),TransitAllies(actor,body.Id),CreatureIncapacitated!=null&&CreatureIncapacitated(body.Id),CreatureNimble!=null&&CreatureNimble(actor));
    }
    bool RemainsClearForMove(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        foreach(var b in AllRemains()){
            if(actor==RescueId&&RescueCargoId==b.Id)continue;
            var cell=new Vector2Int(b.X,b.Y);int n=RemainsSpaces(b);
            if(Overlap(to,spaces,cell,n)&&!(transitStepActor==actor&&Overlap(from,spaces,cell,n)))return false;
        }return true;
    }
    public System.Func<int,bool> PrisonLock;
    bool CanOccupyForMove(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        if(PrisonLock?.Invoke(actor)==true||!Inside(to,spaces)||!PassesObjects(actor)&&!RemainsClearForMove(actor,from,to,spaces))return false;
        if((actor==0||actor==-1)&&(IsContained(actor==0)||IsCarried(actor==0)))return false;
        foreach(var body in TransitBodies(actor))if(Overlap(to,spaces,body.Cell,body.Spaces)&&!(PassesObjects(actor)&&!IsLivingCreature(body.Id))&&!(transitStepActor==actor&&(CanPassBody(actor,spaces,body)||Overlap(from,spaces,body.Cell,body.Spaces))))return false;
        return true;
    }
    public Func<int,Vector2Int,int,bool> PhysicalTouchAllowed;
    public bool PhysicalTouchClear(int actor,Vector2Int target,int spaces)=>PhysicalTouchAllowed==null||PhysicalTouchAllowed(actor,target,spaces);
    public Func<Vector2Int,int,bool> WallSpaceBlocked;
    public Func<Vector2Int,Vector2Int,int,bool> WallPathBlocked;
    public Func<int,Vector2Int,Vector2Int,int,bool> QuadrupleStep;
    public Func<int,Vector2Int,Vector2Int,int,bool> PhysicalPathAllowed;
    public bool PhysicalPathClear(int actor,Vector2Int from,Vector2Int to,int spaces)=>PrisonLock?.Invoke(actor)!=true&&(PassesObjects(actor)?SpiritPathBlocked:WallPathBlocked)?.Invoke(from,to,spaces)!=true&&(PhysicalPathAllowed==null||PhysicalPathAllowed(actor,from,to,spaces));
    bool CreaturePathClear(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        if(!PhysicalPathClear(actor,from,to,spaces))return false;
        foreach(var body in TransitBodies(actor))if(SegmentCrossesBody(from,to,spaces,body.Cell,body.Spaces)&&!Overlap(from,spaces,body.Cell,body.Spaces)&&!CanPassBody(actor,spaces,body))return false;
        return PassesObjects(actor)||!CrossesRemains(from,to,spaces,actor==RescueId?RescueCargoId??0:0);
    }
    public bool SpiritInsideObject(int id,Vector2Int cell,int spaces)
    {
        if(!PassesObjects(id))return false;
        if(WallSpaceBlocked?.Invoke(cell,spaces)==true||!RemainsFootprintClear(cell,spaces))return true;
        foreach(var body in TransitBodies(id))
            if(!IsLivingCreature(body.Id)&&Overlap(cell,spaces,body.Cell,body.Spaces))return true;
        return false;
    }
    bool SpiritRoughStep(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        if(!PassesObjects(actor))return false;
        if(WallPathBlocked?.Invoke(from,to,spaces)==true||!RemainsFootprintClear(to,spaces))return true;
        foreach(var body in TransitBodies(actor))
            if(Overlap(to,spaces,body.Cell,body.Spaces))return true;
        return false;
    }
    public bool ShuntSpirit(SummonedUnit unit,out int distance)
    {
        distance=0;
        var from=new Vector2Int(unit.X,unit.Y);
        int n=unit.Spaces;
        if(!unit.Alive||!summons.Contains(unit)||!SpiritInsideObject(unit.Id,from,n))return false;
        var best=from;
        for(int y=0;y<=Size-n;y++)for(int x=0;x<=Size-n;x++){
            var cell=new Vector2Int(x,y);
            int d=FeetBetween(from,cell);
            if(d==0||distance>0&&d>=distance||!CanPlaceSummon(cell,n,unit.Id)||
                SpiritPathBlocked?.Invoke(from,cell,n)==true)continue;
            unit.X=x;unit.Y=y;
            if(RecoverySafe(Player,Monster)){best=cell;distance=d;}
            unit.X=from.x;unit.Y=from.y;
        }
        if(distance==0)return false;
        unit.X=best.x;unit.Y=best.y;
        SyncWaterPositions();
        MovementObserved?.Invoke(unit.Id,from,best,n,n,true);
        return true;
    }
    public bool CreaturePathNeedsSteps(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        foreach(var body in TransitBodies(actor))if(SegmentCrossesBody(from,to,spaces,body.Cell,body.Spaces))return true;
        foreach(var b in AllRemains())if(Overlap(from,spaces,new Vector2Int(b.X,b.Y),RemainsSpaces(b)))return true;
        return false;
    }
    // Scoped to a committed route section, never to player-selected destinations.
    public bool WithCreatureTransitStep(int actor,Func<bool> operation)
    {
        var previous=transitStepActor;transitStepActor=actor;try{return operation();}finally{transitStepActor=previous;}
    }
    public bool HasSharedPosition(int actor)
    {
        Vector2Int from;int spaces;if(!MovementBody(actor,out from,out spaces))return false;
        foreach(var body in TransitBodies(actor))if(Overlap(from,spaces,body.Cell,body.Spaces))return true;return false;
    }
    public bool SharedTurnNeedsProne(int actor)
    {
        Vector2Int from;int spaces;if(!IsLivingCreature(actor)||!MovementBody(actor,out from,out spaces))return false;
        foreach(var body in TransitBodies(actor))if(IsLivingCreature(body.Id)&&Overlap(from,spaces,body.Cell,body.Spaces)&&CreatureTransitRules.SharedTurnProne(TransitSize(actor,spaces),TransitSize(body.Id,body.Spaces)))return true;return false;
    }
    bool CreatureCellRough(int actor,int x,int y)
    {
        if(CreatureSizeIndex==null||actor==int.MaxValue)return false;
        foreach(var body in TransitBodies(actor))if(IsLivingCreature(body.Id)&&!TransitAllies(actor,body.Id)&&TransitSize(body.Id,body.Spaces)!=0&&x>=body.Cell.x&&y>=body.Cell.y&&x<body.Cell.x+body.Spaces&&y<body.Cell.y+body.Spaces)return true;return false;
    }
    public System.Func<int,int,int,bool> SurfaceTerrain;
    bool RoughTerrainAt(int actor,Vector2Int cell,int spaces,bool surfaced=false)
    {
        if(HasMovementFreedom(actor))return false;
        bool surface=SurfaceTerrain!=null && (surfaced || ActorAquatic(actor)?.Submerged!=true ||
            !AquaticState.FullyInWater(WaterCells(cell,spaces),spaces*spaces));
        for(int y=cell.y;y<cell.y+spaces;y++)
        for(int x=cell.x;x<cell.x+spaces;x++)
        {
            if(DifficultTerrain?.Invoke(x,y,1)==true||EnemyTerrain?.Invoke(actor,x,y)==true)continue;
            if(surface && SurfaceTerrain(actor,x,y))continue;
            if(actor==int.MaxValue || !CreatureCellRough(actor,x,y))return false;
        }
        return spaces>0;
    }
}
