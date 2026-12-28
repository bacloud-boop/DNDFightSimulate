using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    void RefreshStonePassages()
    {
        if(stoneCuts.Count==0)return;
        int scene=map.Scene;
        try
        {
            foreach(var pair in stoneCuts.ToArray())
            {
                var w=pair.Key;
                if(!walls.Contains(w)){stoneCuts.Remove(w);continue;}
                var old=w.Edges.ToArray();
                if(!pair.Value.Expire(worldRounds))continue;
                if(pair.Value.Empty)stoneCuts.Remove(w);
                map.ViewScene(w.Scene);
                if(LiveWall(w))ClosePassage(w,old);
            }
        }
        finally{map.ViewScene(scene);}
    }
    Vector2Int PassageLanding(P center,int n,Func<Vector2Int,bool> free)
    {
        Vector2Int nearest=new Vector2Int(-1,-1);
        double best=double.MaxValue;
        for(int y=0;y<=map.Size-n;y++)for(int x=0;x<=map.Size-n;x++)
        {
            var cell=new Vector2Int(x,y);
            double distance=P.Center(cell,n).Distance(center);
            if(distance>=best||!free(cell))continue;
            best=distance;nearest=cell;
        }
        return nearest;
    }
    void ClosePassage(WallGeometry wall,WallGeometry.Edge[] previous)
    {
        // Only material restored at this expiry pushes occupants. Incorporeal bodies
        // already standing inside an intact section are unaffected.
        bool Caught(P p,double radius)=>wall.Edges.Exists(e=>!e.Panel.Broken&&e.CutsBody(p,radius,wall.Half))&&
            !previous.Any(e=>!e.Panel.Broken&&e.CutsBody(p,radius,wall.Half));
        void ReleaseDrag(int id)
        {
            if(map.RescueCargoDragging&&(id==BattleMap.RescueId||map.RescueCargoId==id)&&map.ForceReleaseRescueCargo())
            {rescueCarrier.Load.Clear();rescueDropMode=false;}
        }
        int count=0;
        var ids=new List<int>{0,-1,BattleMap.RescueId};
        ids.AddRange(map.SceneSummons.Where(u=>u.Alive&&(!map.Riding||map.RiderMountId!=u.Id)).Select(u=>u.Id));
        foreach(int id in ids)
        {
            if(!map.OnScene(id)||!map.MovementBody(id,out var from,out int n))continue;
            P center=P.Center(from,n);
            if(!Caught(center,n*.5))continue;
            ReleaseDrag(id);
            var to=PassageLanding(center,n,p=>map.CanWallShift(id,p,n));
            if(to.x<0)to=PassageLanding(center,n,p=>map.CanPlaceSummon(p,n,id));
            if(to.x<0)to=PassageLanding(center,n,p=>!WallAt(p,n));
            if(to.x<0)continue;
            map.ShiftForWall(new Dictionary<int,Vector2Int>{{id,to}});
            count++;
        }
        foreach(var body in map.Remains.Bodies)
        {
            int n=map.RemainsSpaces(body);
            var center=P.Center(new Vector2Int(body.X,body.Y),n);
            if(n==0||!Caught(center,n*.5))continue;
            ReleaseDrag(body.Id);
            var to=PassageLanding(center,n,p=>map.CanPlaceSummon(p,n,body.Id));
            if(to.x<0)continue;
            body.X=to.x;body.Y=to.y;count++;
        }
        bool ShiftItem(P point,out Vector2Int cell)
        {
            cell=default;
            if(!Caught(point,1e-6))return false;
            cell=PassageLanding(point,1,p=>map.CanPlaceSummon(p,1));
            if(cell.x<0)cell=PassageLanding(point,1,p=>!WallAt(p,1));
            if(cell.x<0)return false;
            count++;return true;
        }
        foreach(var weapon in DroppedWeapons())
        {
            if(!weapon.AccessibleFrom(null)||weapon.Scene!=wall.Scene||
                !ShiftItem(new P(weapon.CenterX2*.5,weapon.CenterY2*.5),out var p))continue;
            weapon.Eject(p.x,p.y,WeaponFallsInWater(p,1));
            foreach(var item in carriedWeapons.Items)if(item.Ground==weapon){item.X=p.x;item.Y=p.y;}
        }
        foreach(var orb in globes)
            if(orb.Scene==wall.Scene&&!orb.Holder.HasValue&&!orb.Inside.HasValue&&ShiftItem(P.Center(orb.Cell,1),out var p))orb.Cell=p;
        if(spectralHand!=null&&spectralHand.Scene==wall.Scene&&ShiftItem(P.Center(spectralHand.Cell,1),out var handCell))
        {
            spectralHand.Cell=handCell;
            spectralHand.Underwater&=map.IsWater(handCell);
            HandCargo(false);
        }
        SyncContainedWeapons();
        history.Insert(0,"穿墙术结束 · 通道闭合，安全移出"+count+"个单位或物件。");
    }
}
