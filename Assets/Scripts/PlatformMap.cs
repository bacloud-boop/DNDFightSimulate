using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public void RefreshGateCargo()
    {
        if(HasContainedCreature)SyncContainedPosition();
        if(RescueCargoId.HasValue)SyncRescueCargo();
        SyncWaterPositions();
    }
    public bool PlatformBody(int id,out Vector2Int cell,out int spaces)
    {
        var remains=Remains.Find(id);
        if(id==0){cell=Player;spaces=PlayerSpaces;return OnScene(0);}
        if(remains==null)return SceneBody(id,out cell,out spaces)&&OnScene(id);
        cell=new Vector2Int(remains.X,remains.Y);spaces=RemainsSpaces(remains);
        return spaces>0;
    }
    public void FollowOrb(int id,Vector2Int cell)
    {
        if(id>0&&!summons.Exists(u=>u.Id==id))return;
        PlacePlatformBody(id,cell);SyncWaterPositions();
    }
    void PlacePlatformBody(int id,Vector2Int cell)
    {
        if(id==0)Player=cell;
        else if(id==-1)Monster=cell;
        else if(id==RescueId)RescuePosition=cell;
        else if(id>0){var unit=summons.Find(u=>u.Id==id);unit.X=cell.x;unit.Y=cell.y;}
        else {var body=Remains.Find(id);body.X=cell.x;body.Y=cell.y;}
    }
    // Preview and commit the same translation, so a failed move cannot split a group or
    // leave a transformed creature without enough space to return to its original body.
    public bool SlidePlatform(IList<int> ids,Vector2Int delta,bool commit,bool landing=true)
    {
        if(ids.Count==0||delta==Vector2Int.zero)return true;
        var positions=new Vector2Int[ids.Count];var sizes=new int[ids.Count];
        for(int i=0;i<ids.Count;i++){
            int id=ids[i];
            if(!PlatformBody(id,out positions[i],out sizes[i]))return false;
            var at=positions[i]+delta;int n=sizes[i];
            if(!Inside(at,n)||WallSpaceBlocked?.Invoke(at,n)==true||
                !ids.Contains(0)&&Overlap(at,n,Player,OccupiedSpaces(true))||
                !ids.Contains(-1)&&Overlap(at,n,Monster,OccupiedSpaces(false))||
                !ids.Contains(RescueId)&&OnScene(RescueId)&&RescuePosition.HasValue&&Overlap(at,n,RescuePosition.Value,RescueSpaces))return false;
            foreach(var u in summons)if(!ids.Contains(u.Id)&&u.OccupiesSpace&&OnScene(u.Id)&&Overlap(at,n,new Vector2Int(u.X,u.Y),u.Spaces))return false;
            foreach(var b in Remains.Bodies)if(!ids.Contains(b.Id)&&Overlap(at,n,new Vector2Int(b.X,b.Y),RemainsSpaces(b)))return false;
        }
        bool stay=false;
        try{
            for(int i=0;i<ids.Count;i++)PlacePlatformBody(ids[i],positions[i]+delta);
            if(!RecoverySafe(Player,Monster))return false;
            stay=commit;
        }finally{if(!stay)for(int i=0;i<ids.Count;i++)PlacePlatformBody(ids[i],positions[i]);}
        if(commit){
            SyncWaterPositions();
            for(int i=0;i<ids.Count;i++)if(Remains.Find(ids[i])==null)
                MovementObserved?.Invoke(ids[i],positions[i],positions[i]+delta,sizes[i],sizes[i],landing);
        }
        return true;
    }
}
