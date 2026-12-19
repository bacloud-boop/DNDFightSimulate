using System;
using System.Collections.Generic;
using UnityEngine;

// Coordinates are in grid squares, with (0,0) at the upper left corner.
public sealed class WallGeometry
{
    public struct Point
    {
        public double X,Y;
        public Point(double x,double y){X=x;Y=y;}
        public static Point Center(Vector2Int p,int n)=>new Point(p.x+n*.5,p.y+n*.5);
        public static Point Lerp(Point a,Point b,double t)=>new Point(a.X+t*(b.X-a.X),a.Y+t*(b.Y-a.Y));
        public double Distance(Point b)=>Math.Sqrt((X-b.X)*(X-b.X)+(Y-b.Y)*(Y-b.Y));
    }
    public sealed class Panel
    {
        public int Hp,MaxHp;
        public bool Broken=>MaxHp>0 && Hp<=0;
        public Point Mid;
    }
    public sealed class Edge
    {
        public Point A,B;
        public Panel Panel;
        public double Length;
        public double Side(Point p)=>((B.X-A.X)*(p.Y-A.Y)-(B.Y-A.Y)*(p.X-A.X))/Length;
        public double Along(Point p)=>((B.X-A.X)*(p.X-A.X)+(B.Y-A.Y)*(p.Y-A.Y))/Length;
        public double Distance(Point p)=>p.Distance(Point.Lerp(A,B,Math.Max(0,Math.Min(1,Along(p)/Length))));
        // Separating axes of an axis-aligned creature and the oriented wall rectangle.
        public bool CutsBody(Point p,double half,double thickness)
        {
            double dx=Math.Abs(B.X-A.X)/Length,dy=Math.Abs(B.Y-A.Y)/Length;
            double extent=half*(dx+dy),along=Along(p);
            return Math.Abs(Side(p))<extent+thickness-1e-8 && along>-extent+1e-8 && along<Length+extent-1e-8 &&
                p.X>Math.Min(A.X,B.X)-half-dy*thickness+1e-8 && p.X<Math.Max(A.X,B.X)+half+dy*thickness-1e-8 &&
                p.Y>Math.Min(A.Y,B.Y)-half-dx*thickness+1e-8 && p.Y<Math.Max(A.Y,B.Y)+half+dx*thickness-1e-8;
        }
        static bool Clip(double a,double b,double min,double max,ref double low,ref double high)
        {
            if(Math.Abs(a-b)<1e-10)return a>min && a<max;
            double t=(min-a)/(b-a),u=(max-a)/(b-a);
            low=Math.Max(low,Math.Min(t,u));high=Math.Min(high,Math.Max(t,u));
            return low<high;
        }
        public bool Crosses(Point a,Point b,double half,double thickness)
        {
            double lo=0,hi=1;
            // A ray through a joint between panels must not slip through the seam.
            double tip=half==0?1e-8:0;
            double dx=Math.Abs(B.X-A.X)/Length,dy=Math.Abs(B.Y-A.Y)/Length;
            double ext=half*(dx+dy);
            return Clip(Side(a),Side(b),-thickness-ext+1e-8,thickness+ext-1e-8,ref lo,ref hi)
                && Clip(Along(a),Along(b),-ext-tip,Length+ext+tip,ref lo,ref hi)
                && Clip(a.X,b.X,Math.Min(A.X,B.X)-half-dy*thickness-tip,Math.Max(A.X,B.X)+half+dy*thickness+tip,ref lo,ref hi)
                && Clip(a.Y,b.Y,Math.Min(A.Y,B.Y)-half-dx*thickness-tip,Math.Max(A.Y,B.Y)+half+dx*thickness+tip,ref lo,ref hi);
        }
    }

    public readonly List<Edge> Edges=new List<Edge>();
    public readonly List<Panel> Panels=new List<Panel>();
    public readonly string Name;
    public readonly double Half;
    public readonly bool ThinStone;
    public int Scene,Slot;
    public long Dc,Expires,Revision;
    public bool Permanent,HotPositive=true;
    public bool Ring {get;private set;}
    public Point Center {get;private set;}
    public double Radius {get;private set;}
    public bool Prism=>Name=="Prismatic Wall";
    public int Layer;
    public readonly HashSet<int> Protected=new HashSet<int>{0};
    public bool Cage=>Name=="Forcecage";
    public bool Bars {get;private set;}
    public Vector2Int Corner {get;private set;}
    public int Span {get;private set;}
    public void Prison(Vector2Int corner,int span,bool bars)
    {
        Corner=corner;Span=span;Bars=bars;
        var a=new Point(corner.x,corner.y);var b=new Point(a.X+span,a.Y);
        var c=new Point(b.X,b.Y+span);var d=new Point(a.X,c.Y);
        Line(a,b);Line(b,c);Line(c,d);Line(d,a);
    }
    public bool Encloses(Vector2Int p,int n)=>p.x>=Corner.x&&p.y>=Corner.y&&p.x+n<=Corner.x+Span&&p.y+n<=Corner.y+Span;
    public bool Solid=>Cage||Name=="Wall of Ice"||Name=="Wall of Stone"||Name=="Wall of Force";
    public bool Opaque=>Prism||!Cage&&Name!="Wall of Force"&&(Solid||Name=="Wall of Fire"||Name=="Wall of Thorns");
    public bool Breakable=>Name=="Wall of Ice"||Name=="Wall of Stone";
    public int Armor=>Prism?10:Name=="Wall of Ice"?12:15;
    public int PanelHp=>Name=="Wall of Ice"?30:Name=="Wall of Stone"?(ThinStone?90:180):0;
    public readonly Dictionary<int,long> Entries=new Dictionary<int,long>();
    public readonly Dictionary<int,long> EndTurns=new Dictionary<int,long>();
    public WallGeometry(string name,bool thin=false)
    {
        Name=name;ThinStone=thin;
        Half=Prism?1.0/120:Cage?1.0/240:name=="Wall of Force"?1.0/480:name=="Wall of Stone"?(thin?.025:.05):
            name=="Blade Barrier"||name=="Wall of Thorns"?.5:.1;
    }
    void Add(Point a,Point b,Panel panel)
    {
        double len=a.Distance(b);
        if(len>1e-7)Edges.Add(new Edge{A=a,B=b,Length=len,Panel=panel});
    }
    Panel Section(Point mid)
    {
        var panel=new Panel{Mid=mid,Hp=PanelHp,MaxHp=PanelHp};
        Panels.Add(panel);
        return panel;
    }
    public void Line(Point a,Point b)
    {
        double length=a.Distance(b);
        if(length<1e-7)return;
        double section=Solid?(ThinStone?4:2):length;
        for(double start=0;start<length-1e-7;start+=section)
        {
            double end=Math.Min(length,start+section);
            Add(Point.Lerp(a,b,start/length),Point.Lerp(a,b,end/length),Section(Point.Lerp(a,b,(start+end)/(2*length))));
        }
    }
    public void Circle(Point center,double radius)
    {
        Ring=true;Center=center;Radius=radius;
        int count=Math.Max(1,(int)Math.Ceiling(Math.PI*radius));
        int pieces=(int)Math.Ceiling(128.0/count);
        Point At(double t)=>new Point(center.X+radius*Math.Cos(t*2*Math.PI),center.Y+radius*Math.Sin(t*2*Math.PI));
        for(int i=0;i<count;i++)
        {
            var panel=Section(At((i+.5)/count));
            for(int j=0;j<pieces;j++)
                Add(At((i+(double)j/pieces)/count),At((i+(j+1.0)/pieces)/count),panel);
        }
    }
    public bool Cuts(Vector2Int p,int n,bool broken=false)
    {
        // The bars sit on the boundary. Adjacent cells on either side are usable.
        if(Cage&&!Panels.Exists(part=>part.Broken))return BattleMap.Overlap(p,n,Corner,Span)&&!Encloses(p,n);
        var center=Point.Center(p,n);
        foreach(var e in Edges)if(e.Panel.Broken==broken && e.CutsBody(center,n*.5,Cage?0:Half))return true;
        return false;
    }
    public bool Cross(Point from,Point to,double half=0,bool broken=false)
    {
        foreach(var e in Edges)if(e.Panel.Broken==broken && e.Crosses(from,to,half,Cage&&half>0?0:Half))return true;
        return false;
    }
    public int Side(Point p)
    {
        if(Ring)return p.Distance(Center)<Radius?1:-1;
        Edge best=null;double distance=double.MaxValue;
        foreach(var e in Edges)if(e.Distance(p)<distance){best=e;distance=e.Distance(p);}
        return best!=null && best.Side(p)>=0?1:-1;
    }
    public bool Hot(Vector2Int p,int n)
    {
        if(Cuts(p,n))return true;
        for(int y=p.y;y<p.y+n;y++)for(int x=p.x;x<p.x+n;x++)
        {
            var q=new Point(x+.5,y+.5);
            if((Side(q)>0)!=HotPositive)continue;
            if(Ring?Math.Abs(q.Distance(Center)-Radius)<=2+Half:Edges[0].Distance(q)<=2+Half)return true;
        }
        return false;
    }
    public bool BladeCover(CreatureCover.Body source,CreatureCover.Body target)
    {
        for(int i=0;i<4;i++)
        {
            var p=new Point(source.X+(i%2)*source.Size,source.Y+(i/2)*source.Size);
            int blocked=0;
            for(int j=0;j<4;j++)
                if(Cross(p,new Point(target.X+(j%2)*target.Size,target.Y+(j/2)*target.Size)))blocked++;
            if(blocked<3)return false;
        }
        return true;
    }
}
