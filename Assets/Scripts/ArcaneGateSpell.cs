using System;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string GateName="Arcane Gate";
    static readonly Vector2Int[] gateNormals={new Vector2Int(0,-1),new Vector2Int(1,0),new Vector2Int(0,1),new Vector2Int(-1,0)};
    sealed class Portal
    {
        public Vector2Int Anchor;
        public int Direction;
        public Vector2Int Normal=>gateNormals[Direction];
        public P Center=>P.Center(Anchor,2);
        public double Face(P p)=>(p.X-Center.X)*Normal.x+(p.Y-Center.Y)*Normal.y;
        double Side(P p)=>(p.X-Center.X)*(-Normal.y)+(p.Y-Center.Y)*Normal.x;
        // Half-open crossing on the active face prevents an immediate bounce at the exit.
        public bool Cross(P a,P b,out double lateral,bool both=false)
        {
            lateral=0;
            double x=Face(a),y=Face(b);
            if(!(x>0&&y<=0)&&!(both&&x<0&&y>=0))return false;
            double t=x/(x-y);
            lateral=Side(a)+(Side(b)-Side(a))*t;
            return Math.Abs(lateral)<1;
        }
        public Vector2Int Exit(double lateral,int n)
        {
            if(n==2)return Anchor+Normal;
            double d=lateral<=0?.5:-.5;
            return new Vector2Int((int)Math.Floor(Center.X+Normal.x*.5-Normal.y*d),
                (int)Math.Floor(Center.Y+Normal.y*.5+Normal.x*d));
        }
    }
    sealed class GatePair
    {
        public Portal A,B;
        public int Scene;
        public long Turn;
    }
    GatePair gates;
    bool GateActive=>gates!=null&&worldRounds<concentrationExpiresWorld&&map.Scene==gates.Scene&&!AntiCell(gates.Scene,gates.A.Anchor,2)&&!AntiCell(gates.Scene,gates.B.Anchor,2);
    bool GateGround(Vector2Int cell)
    {
        if(!map.Inside(cell,2))return false;
        for(int x=0;x<2;x++)for(int y=0;y<2;y++){
            var p=cell+new Vector2Int(x,y);
            if(map.IsWater(p)&&!FrozenCell(p))return false;
        }
        return true;
    }
    string GateError(GatePair pair)
    {
        if(worldRounds>long.MaxValue-100||map.IsContained(true))return "当前不能建立传送门。";
        foreach(var end in new[]{pair.A,pair.B}){
            int range=end==pair.A?10:500;
            if(!GateGround(end.Anchor))return "门口需要2×2的陆地或冰面。";
            if(!InSpellPath(end.Anchor,2,range)||!map.CanPlaceSummon(end.Anchor,2))
                return (end==pair.A?"近门":"远门")+"须为"+range+"尺内可见且路径畅通的空位。";
        }
        return BattleMap.Overlap(pair.A.Anchor,2,pair.B.Anchor,2)?"两门占地不能重叠。":"";
    }
    void OpenGates(GatePair pair)
    {
        if(GateError(pair)!="")return;
        gates=pair;gates.Scene=map.Scene;gates.Turn=-1;
        StartMotionFocus("秘法门",100);
        history.Insert(0,"秘法门已打开 · 从箭头所指一侧进入，背面不传送。");
    }
    void RefreshGates()
    {
        if(gates==null||gates.Scene!=0)return;
        int view=map.Scene;
        bool support;
        try{map.ViewScene(0);support=GateGround(gates.A.Anchor)&&GateGround(gates.B.Anchor);}
        finally{map.ViewScene(view);}
        if(!support)EndConcentration("冰面融化，秘法门失去支撑");
    }
    bool GateMist(P a,P b)=>GateActive&&(gates.A.Cross(a,b,out _,true)||gates.B.Cross(a,b,out _,true));
    bool CrossPortal(Vector2Int from,Vector2Int to,int n,out Vector2Int exit)
    {
        exit=to;
        if(!GateActive)return false;
        var a=P.Center(from,n);var b=P.Center(to,n);
        Portal dest;
        if(gates.A.Cross(a,b,out var side))dest=gates.B;
        else if(gates.B.Cross(a,b,out side))dest=gates.A;
        else return false;
        exit=dest.Exit(side,n);return true;
    }
    List<int> GateGroup(int id)
    {
        var ids=new List<int>{id};
        if(id==map.RiderMountId&&map.Riding)ids.Add(0);
        foreach(var p in phantoms)if(p.Seated&&p.Horse.Id==id&&!ids.Contains(p.Rider))ids.Add(p.Rider);
        return ids;
    }
    bool GateLanding(int id,Vector2Int exit,int n)
    {
        if(n>2||!map.Inside(exit,n)||WallAt(exit,n)||!map.MovementBody(id,out var at,out _)||
            map.TeleportBoundaryAllowed?.Invoke(id,exit,n)==false)return false;
        var group=GateGroup(id);
        if(exit==at)return true;
        return map.SlidePlatform(group,exit-at,false);
    }
    bool GateStepAllowed(int id,Vector2Int from,Vector2Int to,int n)
    {
        if(!GateActive||map.SceneOf(id)!=gates.Scene||ActorDiving(id)||BattleMap.FeetBetween(from,to)>7)return true;
        return !CrossPortal(from,to,n,out var exit)||GateLanding(id,exit,n);
    }
    void ObserveGate(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(!GateActive||landing||oldN<=0||oldN!=n||ActorDiving(id)||!map.OnScene(id)||PhantomRiding(id)||
            id==0&&map.Riding||!map.MovementBody(id,out var current,out _)||current!=to||
            !CrossPortal(from,to,n,out var exit))return;
        if(!GateLanding(id,exit,n)||!map.SlidePlatform(GateGroup(id),exit-to,true))return;
        map.RefreshGateCargo();
        history.Insert(0,TransportName(id)+"穿过秘法门，抵达"+(exit.x+1)+"列"+(exit.y+1)+"行。");
    }
    bool RotateGate(int a,int b)
    {
        if(!GateActive||!MotionReady||a<0||b<0||a>3||b>3||gates.Turn==terrainTurn||
            a==gates.A.Direction&&b==gates.B.Direction||!PayMotionBonus())return false;
        gates.A.Direction=a;gates.B.Direction=b;gates.Turn=terrainTurn;return true;
    }
}
