using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    static readonly string[] WallNames=new[]{"Wall of Fire","Wall of Ice","Wall of Force","Wall of Stone","Wall of Thorns","Wind Wall","Blade Barrier"};
    readonly List<P> wallVertices=new List<P>();
    readonly Dictionary<int,int> wallSides=new Dictionary<int,int>();
    bool wallRing,wallCorner,wallThin,wallHotPositive=true;
    int wallRadius=2;
    string wallDraftName="";
    sealed class WallPlan
    {
        public WallGeometry Wall;
        public readonly Dictionary<int,Vector2Int> Moves=new Dictionary<int,Vector2Int>();
        public readonly List<int> Hits=new List<int>();
        public string Error="";
    }
    static bool SupportsRing(string name)=>name!="Wind Wall" && name!="Wall of Stone";
    static bool FlexibleWall(string name)=>name=="Wind Wall" || name=="Wall of Stone";
    static int WallRadiusLimit(string name)=>name=="Blade Barrier"?6:name=="Prismatic Wall"?3:2;
    static int WallLength(string name,bool thin)=>name=="Prismatic Wall"?90:name=="Wind Wall"?50:name=="Wall of Fire"||name=="Wall of Thorns"?60:
        name=="Wall of Stone"&&thin?200:100;
    static int WallRange(string name)=>name=="Blade Barrier"?90:120;
    bool WallWater(WallGeometry w)
    {
        if(w.Name=="Wall of Force" || w.Name=="Blade Barrier" || w.Name=="Wind Wall")return false;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if(map.IsWater(p)&&w.Cuts(p,1))return true;
        }
        return false;
    }
    List<Vector2Int> WallLandings(WallGeometry w,int id,Vector2Int origin,int n,int side,Dictionary<int,Vector2Int> chosen)
    {
        var free=new List<Vector2Int>();
        for(int y=0;y<=map.Size-n;y++)for(int x=0;x<=map.Size-n;x++)
        {
            var p=new Vector2Int(x,y);
            if(w.Cuts(p,n)||w.Side(P.Center(p,n))!=side||!map.CanWallShift(id,p,n))continue;
            if(chosen.Any(pair=>map.MovementBody(pair.Key,out _,out int m)&&BattleMap.Overlap(p,n,pair.Value,m)))continue;
            // Push to the adjacent space on that side, never through another obstacle.
            if(!map.WallEscapeClear(id,origin,p,n))continue;
            free.Add(p);
        }
        free.Sort((a,b)=>BattleMap.FeetBetween(origin,a).CompareTo(BattleMap.FeetBetween(origin,b)));
        return free;
    }

    WallPlan PlanWall(string name,bool controls=false)
    {
        var plan=new WallPlan();
        var w=plan.Wall=new WallGeometry(name,name=="Wall of Stone" && wallThin){Scene=map.Scene,HotPositive=wallHotPositive};
        WallPlan Fail(string error){plan.Error=error;return plan;}
        if(worldRounds>long.MaxValue-100 || map.IsContained(true))return Fail("当前位置或时间不允许布墙。");
        if(wallDraftName!=name||wallVertices.Count==0)return Fail("请先添加起点或圆心。");
        if(wallRing && SupportsRing(name))
        {
            double r=name=="Wall of Thorns"?2:wallRadius;
            if(r<1||r>WallRadiusLimit(name))return Fail("半径超出法术限制。");
            w.Circle(wallVertices[0],r);
        }
        else
        {
            if(wallVertices.Count<2)return Fail("请添加第二个端点。");
            if(!FlexibleWall(name)&&wallVertices.Count!=2)return Fail("此墙只能为直线。");
            for(int i=1;i<wallVertices.Count;i++)w.Line(wallVertices[i-1],wallVertices[i]);
        }
        if(w.Edges.Count==0)return Fail("墙段长度必须大于0。");
        if(!w.Ring && (w.Edges.Sum(e=>e.Length)*5>WallLength(name,w.ThinStone)+1e-6||w.Solid&&w.Panels.Count>10))return Fail("长度或面板数超过限制。");
        if(w.Prism)
        {
            var middle=w.Ring?w.Center:w.Panels[0].Mid;
            var origin=P.Center(map.Player,map.PlayerSpaces);
            if(origin.Distance(middle)>12||WallBlocks(origin,middle))return Fail("中心须在60尺内且施法路径畅通。");
            foreach(int id in BreathActors())if(WallBody(id,out var q,out int size)&&w.Cuts(q,size))plan.Hits.Add(id);
            foreach(var id in prismFriends)w.Protected.Add(id);
            return plan;
        }
        foreach(var edge in w.Edges)foreach(var p in new[]{edge.A,edge.B})
        {
            if(p.X<0||p.Y<0||p.X>map.Size||p.Y>map.Size)return Fail("墙面须位于地图内。");
            var nearest=new P(Math.Max(map.Player.x,Math.Min(map.Player.x+map.PlayerSpaces,p.X)),
                              Math.Max(map.Player.y,Math.Min(map.Player.y+map.PlayerSpaces,p.Y)));
            if(nearest.Distance(p)*5>WallRange(name))return Fail("部分墙段超出施法距离。");
            if(WallBlocks(P.Center(map.Player,map.PlayerSpaces),p))return Fail("已有实体墙阻挡施法路径。");
        }
        if(WallWater(w))return Fail("需要整面墙都有陆地支撑。");
        foreach(int id in BreathActors())
        {
            if(!WallBody(id,out var from,out int n)||!w.Cuts(from,n))continue;
            plan.Hits.Add(id);
            if(!w.Solid || map.Riding&&id==map.RiderMountId)continue;
            var left=WallLandings(w,id,from,n,1,plan.Moves);
            var right=WallLandings(w,id,from,n,-1,plan.Moves);
            if(left.Count==0&&right.Count==0)return Fail(TransitActorName(id)+"两侧均无法落位。");
            if(!wallSides.TryGetValue(id,out int side))side=w.Side(P.Center(from,n));
            if(left.Count==0)side=-1;
            if(right.Count==0)side=1;
            if(controls)
            {
                GUILayout.Label(TransitActorName(id)+" · 推向"+(side==1?(w.Ring?"内侧":"正侧"):(w.Ring?"外侧":"负侧")),small);
                if(left.Count>0&&right.Count>0&&GUILayout.Button("切换推离方向",button))side=-side;
                wallSides[id]=side;
            }
            plan.Moves[id]=side>0?left[0]:right[0];
        }
        if((!w.Solid||w.Name=="Wall of Ice")&&!CharmSafeTargets(0,plan.Hits))return Fail(CharmTargetError);
        return plan;
    }

    IEnumerator CastWall(WallPlan plan,int caster,int slot)
    {
        if(plan.Error!="")yield break;
        var w=plan.Wall;
        w.Slot=slot;w.Dc=RouteSaveDc(caster);w.Revision=++wallRevision;
        w.Expires=worldRounds+(w.Name=="Wall of Fire"||w.Name=="Wind Wall"?10:100);
        if(w.Name=="Wall of Stone")yield return EscapeStoneEnclosure(plan);
        if(plan.Moves.Count!=0)map.ShiftForWall(plan.Moves);
        focusWall=w;walls.Add(w);
        concentrationSpell=DirectSpell.Find(w.Name).Chinese;
        concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=w.Expires;
        if(w.Name=="Wall of Fire")IgniteWebArea((x,y)=>w.Cuts(new Vector2Int(x,y),1));
        if(w.Name=="Wind Wall"){DisperseWindWall(w);CheckAllPrismElements();}
        history.Insert(0,concentrationSpell+"已形成，覆盖"+plan.Hits.Count+"名生物。");
        yield return WallDamage(w,plan.Hits,true);
        SyncTimedBuffs();
    }

    void DisperseWindWall(WallGeometry w)
    {
        foreach(var e in w.Edges)
        {
            vision.Zones.RemoveAll(z=>z.Fog && e.Distance(new P(z.X/5+.5,z.Y/5+.5))<=z.Radius/5+w.Half);
            if(stinkingCloud.Active(worldRounds)&&e.Distance(new P(stinkingCloud.X+.5,stinkingCloud.Y+.5))<=4+w.Half)EndStinkingCloud();
            if(CloudActive && e.Distance(new P(surfaceHazard.X+.5,surfaceHazard.Y+.5))<=4+w.Half)EndSurfaceHazard();
        }
    }
}
