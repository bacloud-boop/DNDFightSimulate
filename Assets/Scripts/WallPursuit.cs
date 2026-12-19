using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    sealed class WallTarget
    {
        public WallGeometry Wall;
        public WallGeometry.Panel Panel;
        public int Distance;
    }
    WallTarget monsterWallTarget;

    // Measure to the nearest exposed part of a section, not its midpoint.
    WallTarget ReachPanel(Vector2Int cell,int n,WallGeometry wall,WallGeometry.Panel panel,int reach)
    {
        if(panel.Broken||!wall.Breakable&&!wall.Prism||!LiveWall(wall))return null;
        var origin=P.Center(cell,n);
        double best=double.MaxValue;
        foreach(var edge in wall.Edges)
        {
            if(edge.Panel!=panel)continue;
            double t=Math.Max(.001,Math.Min(.999,edge.Along(origin)/edge.Length));
            var p=P.Lerp(edge.A,edge.B,t);
            double dx=Math.Max(0,Math.Abs(p.X-origin.X)-n*.5);
            double dy=Math.Max(0,Math.Abs(p.Y-origin.Y)-n*.5);
            double feet=Math.Max(0,Math.Sqrt(dx*dx+dy*dy)-wall.Half)*5;
            if(feet>reach+1e-6||feet>=best)continue;
            if(walls.Exists(w=>w.Solid&&LiveWall(w)&&w.Edges.Exists(e=>e.Panel!=panel&&!e.Panel.Broken&&e.Crosses(origin,p,0,w.Half))))continue;
            best=feet;
        }
        return best==double.MaxValue?null:new WallTarget{Wall=wall,Panel=panel,Distance=(int)Math.Ceiling(best-1e-6)};
    }

    List<Vector2Int> MonsterWallRoute(int reach,bool needsWeapon)
    {
        monsterWallTarget=null;
        var start=map.Monster;
        int n=map.MonsterSpaces;
        int target=map.NearestEnemyFrom(start,n,!combat.PlayerDead,int.MaxValue,out _);
        if(target<0||!map.SceneBody(target,out var body,out int size))return null;
        var a=P.Center(start,n);var b=P.Center(body,size);
        var obstacles=new List<WallGeometry.Edge>();
        foreach(var w in walls)if(w.Breakable&&LiveWall(w))
            foreach(var e in w.Edges)if(!e.Panel.Broken&&e.Crosses(a,b,n*.5,w.Half))obstacles.Add(e);

        // Complete the reachable component before considering a breach.
        var cost=new Dictionary<Vector2Int,int>{{start,0}};
        var parent=new Dictionary<Vector2Int,Vector2Int>();
        var open=new List<Vector2Int>{start};
        var goal=start;
        bool found=false;
        while(open.Count>0)
        {
            int k=0;
            for(int i=1;i<open.Count;i++)if(cost[open[i]]<cost[open[k]])k=i;
            var p=open[k];open.RemoveAt(k);
            if(NearestMonsterShellVictim(p,reach)!=-2){goal=p;found=true;break;}
            for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
            {
                var q=p+new Vector2Int(dx,dy);
                if(cost.TryGetValue(q,out int old)&&old<=cost[p])continue;
                if(!map.CanWallShift(-1,q,n)||!map.WallEscapeClear(-1,p,q,n))continue;
                int step=map.WaterMovementCost(p,q,n,map.MonsterSwimmingSpeed,combat.MonsterProne,-1);
                if(step<=0||step>int.MaxValue-cost[p])continue;
                int next=cost[p]+step;
                if(cost.TryGetValue(q,out old)&&old<=next)continue;
                if(!cost.ContainsKey(q))open.Add(q);
                cost[q]=next;parent[q]=p;
            }
        }
        if(!found&&needsWeapon)
        {
            double best=double.MaxValue;
            foreach(var w in walls)if(w.Breakable&&LiveWall(w))
            foreach(var edge in w.Edges)
            {
                if(!obstacles.Contains(edge))continue;
                foreach(var pair in cost)
                {
                    if(pair.Value>=best)continue;
                    var hit=ReachPanel(pair.Key,n,w,edge.Panel,reach);
                    if(hit==null)continue;
                    double score=pair.Value+hit.Distance*.01+edge.Distance(b)*.001;
                    if(score>=best)continue;
                    goal=pair.Key;best=score;monsterWallTarget=hit;
                }
            }
        }
        var route=new List<Vector2Int>();
        while(goal!=start){route.Add(goal);goal=parent[goal];}
        route.Reverse();
        return route;
    }

    IEnumerator ChaseAroundWalls(int reach,bool needsWeapon)
    {
        var route=MonsterWallRoute(reach,needsWeapon);
        if(route==null)yield break;
        int n=map.MonsterSpaces;
        foreach(var cell in route)
        {
            if(!combat.MonsterCanMove||combat.BattleFinished||map.MonsterSpaces!=n||
                !map.CanMoveMonsterTo(cell)||map.MonsterMovementCost(cell)>map.MonsterMovementRemaining)yield break;
            yield return ResolveMovement(false,cell,false,true);
            if(map.Monster!=cell||combat.MonsterProne)yield break;
        }
    }
    bool CanStrikeMonsterWall()
    {
        if(monsterWallTarget==null)return false;
        monsterWallTarget=ReachPanel(map.Monster,map.MonsterSpaces,monsterWallTarget.Wall,monsterWallTarget.Panel,MonsterAttackReach);
        return monsterWallTarget!=null;
    }
    IEnumerator StrikeMonsterWall()=>StrikeWall(monsterWallTarget,null);
}
