using System;
using System.Collections.Generic;

// Grid coordinates denote occupied-cell centers. The boundary is the 10-foot
// rounded expansion of the caster's occupied footprint, not a solid interior.
public sealed class AntilifeShellEffect
{
    public struct Body
    {
        public double X,Y;public int Spaces;
        public Body(double x,double y,int spaces){X=x;Y=y;Spaces=spaces;}
    }
    public Body Origin {get;private set;}
    public int Scene {get;private set;}
    public long Expires {get;private set;}=-1;
    public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-600;
    public static bool ExemptType(int type)=>type==3||type==13;
    public bool Active(long now)=>now>=0&&now<Expires;
    public bool Begin(Body origin,int scene,long now)
    {
        if(!ValidTime(now)||scene<0||origin.Spaces<1||origin.Spaces>4)return false;
        Origin=origin;Scene=scene;Expires=now+600;return true;
    }
    public void Follow(Body origin,int scene){Origin=origin;Scene=scene;}
    double DistanceSquared(double x,double y)
    {
        double dx=Math.Max(0,Math.Max(Origin.X-x,x-(Origin.X+Origin.Spaces-1)));
        double dy=Math.Max(0,Math.Max(Origin.Y-y,y-(Origin.Y+Origin.Spaces-1)));return dx*dx+dy*dy;
    }
    public bool Inside(double x,double y)=>DistanceSquared(x,y)<=4+1e-9;
    static double PointSegmentSquared(double x,double y,double ax,double ay,double bx,double by)
    {
        double dx=bx-ax,dy=by-ay,den=dx*dx+dy*dy;
        double t=den==0?0:Math.Max(0,Math.Min(1,((x-ax)*dx+(y-ay)*dy)/den));
        double px=x-ax-dx*t,py=y-ay-dy*t;return px*px+py*py;
    }
    static bool Clip(double from,double delta,double low,double high,ref double first,ref double last)
    {
        if(Math.Abs(delta)<1e-12)return from>=low&&from<=high;
        double a=(low-from)/delta,b=(high-from)/delta;if(a>b){double temp=a;a=b;b=temp;}
        first=Math.Max(first,a);last=Math.Min(last,b);return first<=last;
    }
    double SegmentMinimumSquared(double ax,double ay,double bx,double by)
    {
        double first=0,last=1;
        if(Clip(ax,bx-ax,Origin.X,Origin.X+Origin.Spaces-1,ref first,ref last)&&Clip(ay,by-ay,Origin.Y,Origin.Y+Origin.Spaces-1,ref first,ref last))return 0;
        double best=Math.Min(DistanceSquared(ax,ay),DistanceSquared(bx,by));
        for(int x=0;x<2;x++)for(int y=0;y<2;y++)best=Math.Min(best,PointSegmentSquared(Origin.X+x*(Origin.Spaces-1),Origin.Y+y*(Origin.Spaces-1),ax,ay,bx,by));
        return best;
    }
    public bool Crosses(double ax,double ay,double bx,double by)
    {
        bool a=Inside(ax,ay),b=Inside(bx,by);if(a!=b)return true;
        if(a)return false;
        return SegmentMinimumSquared(ax,ay,bx,by)<4-1e-9;
    }
    public bool CrossesBody(Body from,Body to)
    {
        for(int y=0;y<from.Spaces;y++)for(int x=0;x<from.Spaces;x++)if(Crosses(from.X+x,from.Y+y,to.X+x,to.Y+y))return true;return false;
    }
    public bool CasterCrosses(Body to,IEnumerable<Body> others)
    {
        double dx=to.X-Origin.X,dy=to.Y-Origin.Y;
        foreach(var body in others)if(CrossesBody(body,new Body(body.X-dx,body.Y-dy,body.Spaces)))return true;return false;
    }
    public bool AllowsReach(Body from,Body target,int range,bool ranged=false,bool reachWeapon=false)
    {
        if(ranged||reachWeapon)return true;
        for(int y=0;y<from.Spaces;y++)for(int x=0;x<from.Spaces;x++)
        for(int ty=0;ty<target.Spaces;ty++)for(int tx=0;tx<target.Spaces;tx++){
            double ax=from.X+x,ay=from.Y+y,bx=target.X+tx,by=target.Y+ty,dx=ax-bx,dy=ay-by;
            if(Math.Round(Math.Sqrt(dx*dx+dy*dy)*5)<=range&&!Crosses(ax,ay,bx,by))return true;
        }return false;
    }
    public void Clear(){Expires=-1;Scene=0;Origin=default(Body);}
}
