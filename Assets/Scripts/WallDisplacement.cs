using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public bool WallEscapeClear(int actor,Vector2Int from,Vector2Int to,int n)=>CreaturePathClear(actor,from,to,n);
    public bool CanWallShift(int actor,Vector2Int cell,int size)
    {
        if(!Inside(cell,size)||!RemainsFootprintClear(cell,size,actor)||WallSpaceBlocked?.Invoke(cell,size)==true)return false;
        foreach(var b in TransitBodies(actor))if(Overlap(cell,size,b.Cell,b.Spaces))return false;
        return RecoverySafe(actor==0?cell:Player,actor==-1?cell:Monster);
    }
    public void ShiftForWall(Dictionary<int,Vector2Int> plan)
    {
        var old=new Dictionary<int,Vector2Int>();
        foreach(var pair in plan)
        {
            if(!MovementBody(pair.Key,out var from,out int n))continue;
            old[pair.Key]=from;
            if(pair.Key==0){Player=pair.Value;if(Riding){RiderMount.X=Player.x;RiderMount.Y=Player.y;}}
            else if(pair.Key==-1)Monster=pair.Value;
            else if(pair.Key==RescueId)RescuePosition=pair.Value;
            else foreach(var u in summons)if(u.Id==pair.Key){u.X=pair.Value.x;u.Y=pair.Value.y;}
        }
        SyncRescueCargo();
        SyncContainedPosition();
        SyncWaterPositions();
        foreach(var pair in old)
            if(MovementBody(pair.Key,out var p,out int n))MovementObserved?.Invoke(pair.Key,pair.Value,p,n,n,true);
    }
}
