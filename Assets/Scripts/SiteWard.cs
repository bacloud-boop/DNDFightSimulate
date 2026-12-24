using System;
using UnityEngine;

// Measurements use grid centres: the centre of the first cell is (0,0).
public sealed class SiteWard
{
    [Flags]
    public enum Screen { Sound=1, Sight=2, Sensors=4, Divination=8, Teleport=16, Planes=32 }
    public int Scene,Side,Types,Slot;
    public long Until,Dc;
    public bool Reverse;
    public Vector2Int Anchor;
    public Screen Screens;
    public bool Circle=>Side==0;
    public bool Active(int scene,long now)=>Scene==scene&&Until>now;
    public bool Has(Screen screen)=>(Screens&screen)!=0;
    public bool Affects(int type)=>type>=0&&type<14&&(Types&(1<<type))!=0;
    public bool Covers(Vector2Int p,int n=1)
    {
        if(n<1)return false;
        if(!Circle)return p.x<Anchor.x+Side&&p.x+n>Anchor.x&&p.y<Anchor.y+Side&&p.y+n>Anchor.y;
        int dx=Math.Max(Math.Max(Anchor.x-p.x-n+1,p.x-Anchor.x),0);
        int dy=Math.Max(Math.Max(Anchor.y-p.y-n+1,p.y-Anchor.y),0);
        return dx*dx+dy*dy<=4;
    }
    public bool Protected(Vector2Int p,int n)=>Reverse!=Covers(p,n);
    public bool CrossesInto(Vector2Int from,int size,Vector2Int to,int n)=>
        !Protected(from,size)&&Protected(to,n);
    bool Interior(double x,double y)=>x>Anchor.x-.5&&x<Anchor.x+Side-.5&&y>Anchor.y-.5&&y<Anchor.y+Side-.5;
    static bool Clip(double a,double b,double start,int size,ref double lo,ref double hi)
    {
        if(Math.Abs(a-b)<1e-9)return a>start&&a<start+size;
        double x=(start-a)/(b-a),y=(start+size-a)/(b-a);
        lo=Math.Max(lo,Math.Min(x,y));hi=Math.Min(hi,Math.Max(x,y));
        return hi-lo>1e-9;
    }
    // An outside-to-outside ray may cross the perimeter twice. Tangency alone is clear.
    public bool Crosses(double ax,double ay,double bx,double by)
    {
        if(Circle||Interior(ax,ay)&&Interior(bx,by))return false;
        double lo=0,hi=1;
        return Clip(ax,bx,Anchor.x-.5,Side,ref lo,ref hi)&&Clip(ay,by,Anchor.y-.5,Side,ref lo,ref hi);
    }
}
