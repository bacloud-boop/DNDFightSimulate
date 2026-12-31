using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    // Forces are not creatures: only their actual passengers occupy the battle grid.
    abstract class ForceCarrier
    {
        public int Scene,Serial,Slot=1;
        public long Until;
        public Vector2Int Cell;
        public abstract string Label{get;}
        public virtual int Spaces=>1;
        public abstract void Release(TrainingGame game);
    }
    readonly List<ForceCarrier> forceCarriers=new List<ForceCarrier>();
    int nextForce;
    void EndForce(ForceCarrier carrier,string cause)
    {
        if(!forceCarriers.Remove(carrier))return;
        carrier.Release(this);
        history.Insert(0,carrier.Label+" #"+carrier.Serial+" · "+cause);
        RefreshLightSpell();
    }
    void RefreshForces()
    {
        for(int i=forceCarriers.Count-1;i>=0;i--){
            var f=forceCarriers[i];
            if(worldRounds>=f.Until)EndForce(f,"持续时间结束");
            else if(f is Disk d){
                if(map.SceneOf(0)!=d.Scene)EndForce(d,"施法者离开位面");
                else if(map.Scene==d.Scene&&!slidingDisk)CheckDiskLoad(d);
            }
        }
    }
    string ForcePlacement(Vector2Int p,bool servant)
    {
        if(worldRounds>long.MaxValue-600||nextForce==int.MaxValue)return "时间或编号超出范围。";
        if(!map.Inside(p,1)||map.IsContained(true)||map.DistanceToCell(true,p)>(servant?60:30))return "位置不在施法距离内。";
        if(!map.CanPlaceSummon(p,1)||WallBetween(map.Player,map.PlayerSpaces,p,1))return "请选择未被占据且路径畅通的格子。";
        if(servant&&map.IsWater(p)&&!FrozenCell(p))return "隐形仆役需在地面生成。";
        if(!servant&&VisibilityAt(true,p,1)>=2)return "浮碟起点必须可见。";
        return "";
    }
    bool CanDisintegrateForce(ForceCarrier f)=>forceCarriers.Contains(f)&&f.Scene==map.SceneOf(0)&&
        worldRounds<f.Until&&!map.IsContained(true)&&BattleMap.BodyDistance(map.Player,map.PlayerSpaces,f.Cell,f.Spaces)<=60&&
        !WallBetween(map.Player,map.PlayerSpaces,f.Cell,f.Spaces)&&
        VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,f.Cell.x,f.Cell.y,f.Spaces,f is InvisibleServant)<2;
    // Weighted shortest path, stable tie order. An unreachable endpoint can optionally fall back
    // to the nearest reachable square, for following the caster without crossing obstacles.
    List<Vector2Int> ForcePath(Vector2Int start,int spaces,Func<Vector2Int,int> distance,int goal,
        Func<Vector2Int,Vector2Int,bool> allowed,bool nearest=false)
    {
        var open=new List<Vector2Int>{start};
        var cost=new Dictionary<Vector2Int,int>{{start,0}};
        var previous=new Dictionary<Vector2Int,Vector2Int>();
        var best=start;int bestGap=distance(start);
        while(open.Count>0){
            int at=0;
            for(int i=1;i<open.Count;i++)if(cost[open[i]]<cost[open[at]])at=i;
            var p=open[at];open.RemoveAt(at);
            int gap=distance(p);
            if(gap<=goal){best=p;bestGap=gap;break;}
            if(gap<bestGap){best=p;bestGap=gap;}
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
                var to=p+new Vector2Int(x,y);
                int value=cost[p]+(x*y==0?5:7);
                if(!map.Inside(to,spaces)||cost.TryGetValue(to,out int old)&&old<=value||
                    PhysicalWall(p,to,spaces)||WallAt(to,spaces)||!allowed(p,to))continue;
                if(!cost.ContainsKey(to))open.Add(to);
                cost[to]=value;previous[to]=p;
            }
        }
        if(bestGap>goal&&!nearest)return null;
        var result=new List<Vector2Int>();
        for(var p=best;p!=start;p=previous[p])result.Add(p);
        result.Reverse();return result;
    }
    void DrawForceMarkers(Rect board)
    {
        foreach(var f in forceCarriers)if(f.Scene==map.Scene&&worldRounds<f.Until){
            var rect=BodyRect(board,f.Cell,f.Spaces);
            Fill(rect,new Color(.28f,.75f,.72f,.38f));
            GUI.Label(rect,(f is InvisibleServant?"仆":f is Disk?"碟":f.Label)+f.Serial,centered);
        }
    }
    bool ForceControlReady=>!rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&terrainActor==0&&
        (combat.Aftermath?combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerParalyzed&&!combat.PlayerFeignDeath&&
            !combat.ConditionIncapacitated(true):combat.PlayerCanAct);
    void ReleaseForceWeapon(GroundWeaponState ground)
    {
        if(ground==null||!ground.Unavailable)return;
        foreach(var f in forceCarriers){
            if(f is InvisibleServant s&&s.Hand.Load==ground)MoveForceCargo(s.Hand,true,s.Label);
            if(f is Disk d){
                var h=d.Gear.Find(g=>g.Load==ground);
                if(h!=null){d.Gear.Remove(h);MoveForceCargo(h,true,d.Label);}
            }
        }
    }
}
