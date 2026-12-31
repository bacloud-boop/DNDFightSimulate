using System;
using System.Collections.Generic;
public sealed class VisionZone
{
    public double X,Y;public int Level;public bool Dark,Fog,Sunlight;public int FogRadius;public long End;
    public int LightGroup,BrightRadius=60,DimRadius=120;
    public int WardRadius;
    public double Radius=>WardRadius>0?WardRadius:Fog?FogRadius:Dark?15:DimRadius;
    // Cleared regions belong to this particular casting, never to the map.
    internal readonly List<VisionZone> Cleared = new List<VisionZone>();
    internal readonly List<double[]> FogCuts=new List<double[]>();
    public bool ClearFogSquare(double x,double y,double side)
    {
        if(!Fog||side<=0)return false;
        double dx=Math.Max(x-X,Math.Max(0,X-x-side)),dy=Math.Max(y-Y,Math.Max(0,Y-y-side));
        if(dx*dx+dy*dy>Radius*Radius)return false;
        FogCuts.Add(new[]{x,y,x+side,y+side});return true;
    }
    public bool FogRemoved(double x,double y)=>FogCuts.Exists(r=>x>=r[0]&&x<=r[2]&&y>=r[1]&&y<=r[3]);
    public bool ClearedAt(double x,double y) =>
        Cleared.Exists(c=>VisionState.Distance(c.X,c.Y,x,y)<=c.Radius+.000001);

    public bool Cut(double x,double y,int radius)
    {
        if (!Overlaps(x,y,radius)) return false;
        Cleared.Add(new VisionZone{X=x,Y=y,DimRadius=radius});
        return true;
    }
    public bool Overlaps(double x,double y,double radius)
    {
        if (VisionState.Distance(x,y,X,Y)>radius+Radius) return false;
        if (Cleared.Count==0) return true;
        // Between circle intersections, membership is constant along each arc.
        if (OpenArc(X,Y,Radius,x,y,radius) || OpenArc(x,y,radius,X,Y,Radius))return true;
        // Several overlapping bursts can leave an island bounded only by cuts.
        foreach(var cut in Cleared)
            if(OpenArc(cut.X,cut.Y,cut.Radius,x,y,radius,cut))return true;
        return false;
    }
    bool OpenArc(double x,double y,double radius,double ox,double oy,double other,VisionZone edge=null)
    {
        var angles=new List<double>{0,2*Math.PI};
        Action<double,double,double> split=(cx,cy,r)=>{
            double d=VisionState.Distance(x,y,cx,cy);
            if(d<.000001||d>r+radius||d<Math.Abs(r-radius))return;
            double a=Math.Atan2(cy-y,cx-x);
            double b=Math.Acos(Math.Max(-1,Math.Min(1,(d*d+radius*radius-r*r)/(2*d*radius))));
            angles.Add((a+b+2*Math.PI)%(2*Math.PI));
            angles.Add((a-b+2*Math.PI)%(2*Math.PI));
        };
        split(ox,oy,other);
        if(edge!=null)split(X,Y,Radius);
        foreach(var c in Cleared)split(c.X,c.Y,c.Radius);
        angles.Sort();
        for(int i=1;i<angles.Count;i++)
        {
            double a=(angles[i-1]+angles[i])/2,px=x+radius*Math.Cos(a),py=y+radius*Math.Sin(a);
            if(edge==null){
                if(VisionState.Distance(px,py,ox,oy)<=other+.000001&&!ClearedAt(px,py))return true;
            }else if(VisionState.Distance(px,py,ox,oy)<other-.000001 &&
                     VisionState.Distance(px,py,X,Y)<Radius-.000001 &&
                     !Cleared.Exists(c=>c!=edge&&VisionState.Distance(px,py,c.X,c.Y)<=c.Radius+.000001))
                return true;
        }
        return false;
    }
}
public sealed class VisionState
{
    // 0 bright, 1 dim, 2 dark. Coordinates are in feet, at occupied cell centers.
    public int BaseLight,PlayerRange,MonsterRange;
    public Func<double,double,int,int> AmbientLight;
    public Func<double,double,long,bool> LightObscuration,AbsoluteDarkness;
    // Native illumination is suppressed inside magical darkness, never dispelled as a spell.
    public Func<double,double,int> NaturalLight,SiteLight;
    public Func<double,double,double,double,VisionZone,bool> SiteShadow;
    public Func<double,double,double,double,long,bool> DarknessPath;
    readonly long[] darkvisionEnd={-1,-1};
    public readonly List<VisionZone> Zones=new List<VisionZone>();
    readonly HashSet<int> dispelledLightGroups=new HashSet<int>();
    public void ClearLightGroup(int group){Zones.RemoveAll(z=>z.LightGroup==group);dispelledLightGroups.Remove(group);}
    public void HideLightGroup(int group){Zones.RemoveAll(z=>z.LightGroup==group);}
    public bool ConsumeDispelledLightGroup(int group)=>dispelledLightGroups.Remove(group);
    public bool SetDimLightGroup(int group,IEnumerable<double[]> points,int radius,int slot,long end,long now)
        =>SetLightGroup(group,points,0,radius,slot,end,now);
    public bool SetLightGroup(int group,IEnumerable<double[]> points,int brightRadius,int radius,int slot,long end,long now,bool sunlight=false)
    {
        Refresh(now);Zones.RemoveAll(z=>z.LightGroup==group);
        // -1 is an ongoing spell with no timed expiry, rather than a large
        // artificial timestamp that would eventually remove its illumination.
        if(group==0||brightRadius<0||brightRadius>radius||radius<1||slot<0||slot>9||end<-1||end!=-1&&end<=now||dispelledLightGroups.Remove(group))return false;
        var added=new List<VisionZone>();
        foreach(var point in points){
            if(slot<=2&&Zones.Exists(z=>z.Dark&&z.Overlaps(point[0],point[1],radius)))return false;
            added.Add(new VisionZone{X=point[0],Y=point[1],Level=slot,End=end,LightGroup=group,Sunlight=sunlight,BrightRadius=brightRadius,DimRadius=radius});
        }
        Zones.AddRange(added);return true;
    }
    public void GrantDarkvision(bool player,long now){darkvisionEnd[player?0:1]=now+4800;}
    public int SpellRange(bool player,long now)=>now<darkvisionEnd[player?0:1]?150:0;
    public int Range(bool player,long now)=>Math.Max(player?PlayerRange:MonsterRange,SpellRange(player,now));
    static bool Contains(VisionZone z,double x,double y,double radius)=>Distance(z.X,z.Y,x,y)<=radius+.000001;
    public static double Distance(double ax,double ay,double bx,double by)=>Math.Sqrt((ax-bx)*(ax-bx)+(ay-by)*(ay-by));
    public void Refresh(long now){Zones.RemoveAll(z=>z.End!=-1&&now>=z.End);}
    public void AddFog(double x,double y,int slot,long now){Refresh(now);Zones.Add(new VisionZone{X=x,Y=y,Fog=true,FogRadius=20*slot,Level=slot,End=now+600});}
    public void EndFog(){Zones.RemoveAll(z=>z.Fog);}
    public bool FogAt(double x,double y,long now){Refresh(now);return Zones.Exists(z=>z.Fog&&!z.FogRemoved(x,y)&&Contains(z,x,y,z.Radius));}
    public void DispelDarkness(double x,double y,int radius,long now)
    {
        Refresh(now);
        Zones.RemoveAll(z=>z.Dark && z.Cut(x,y,radius) && !z.Overlaps(z.X,z.Y,z.Radius));
    }
    public void EndDarkness(){Zones.RemoveAll(z=>z.Dark);}
    public bool HasDarkness(long now){Refresh(now);return Zones.Exists(z=>z.Dark);}
    public void AddZone(bool dark,double x,double y,int slot,long now){
        Refresh(now);var added=new VisionZone{Dark=dark,Sunlight=!dark,X=x,Y=y,Level=slot,End=now+(dark?100:600)};
        // Only Daylight dispels Darkness; another light-producing spell does not.
        if(dark&&slot<=3&&Zones.Exists(z=>!z.Fog&&!z.Dark&&z.LightGroup==0&&Distance(z.X,z.Y,x,y)<=z.Radius+added.Radius))return;
        // The outer dim-light region is part of the light spell's area.
        Zones.RemoveAll(z=>{bool remove=!z.Fog&&z.Dark!=dark&&z.Overlaps(x,y,added.Radius)&&z.Level<=(dark?2:3);if(remove&&z.LightGroup!=0)dispelledLightGroups.Add(z.LightGroup);return remove;});
        // Existing Darkness also dispels a newly overlapping light spell of level <=2.
        if(!dark&&slot<=2&&Zones.Exists(z=>z.Dark&&z.Overlaps(x,y,added.Radius)))return;
        Zones.Add(added);
    }
    public int Light(double x,double y,long now){
        Refresh(now);int site=SiteLight?.Invoke(x,y)??-1;if(site>=0)return site;if(AbsoluteDarkness!=null&&AbsoluteDarkness(x,y,now))return 2;int magical=2;bool dark=false;
        foreach(var z in Zones){if(z.Fog)continue;if(z.Dark){dark|=Contains(z,x,y,15)&&!z.ClearedAt(x,y);}else if(Contains(z,x,y,z.Radius))magical=Math.Min(magical,z.BrightRadius>0&&Contains(z,x,y,z.BrightRadius)?0:1);}
        return dark?magical:Math.Min(Math.Min(AmbientLight?.Invoke(x,y,BaseLight)??BaseLight,magical),NaturalLight==null?2:NaturalLight(x,y));
    }
    // Exact interval of a line segment inside a circular area.
    static bool Interval(VisionZone z,double ax,double ay,double bx,double by,out double lo,out double hi){
        double dx=bx-ax,dy=by-ay,a=dx*dx+dy*dy,ox=ax-z.X,oy=ay-z.Y;lo=0;hi=1;
        if(a<.000001)return Contains(z,ax,ay,z.Radius);
        double b=2*(ox*dx+oy*dy),c=ox*ox+oy*oy-z.Radius*z.Radius,d=b*b-4*a*c;if(d<0)return false;
        lo=Math.Max(0,(-b-Math.Sqrt(d))/(2*a));hi=Math.Min(1,(-b+Math.Sqrt(d))/(2*a));return lo<=hi;
    }
    static bool ClipAxis(double a,double delta,double min,double max,ref double lo,ref double hi)
    {
        if(Math.Abs(delta)<.000001)return a>=min&&a<=max;
        double x=(min-a)/delta,y=(max-a)/delta;
        lo=Math.Max(lo,Math.Min(x,y));hi=Math.Min(hi,Math.Max(x,y));
        return lo<=hi;
    }
    public static bool BlocksSegment(VisionZone zone,double ax,double ay,double bx,double by,List<VisionZone> lights=null)
    {
        if(!Interval(zone,ax,ay,bx,by,out var lo,out var hi))return false;
        var clear=new List<double[]>();
        Action<VisionZone> add=z=>{
            if(Interval(z,ax,ay,bx,by,out var start,out var end))clear.Add(new[]{start,end});
        };
        foreach(var cut in zone.Cleared)add(cut);
        foreach(var square in zone.FogCuts){
            double a=0,b=1;
            if(ClipAxis(ax,bx-ax,square[0],square[2],ref a,ref b)&&ClipAxis(ay,by-ay,square[1],square[3],ref a,ref b))
                clear.Add(new[]{a,b});
        }
        if(lights!=null)foreach(var light in lights)if(!light.Dark&&!light.Fog)add(light);
        clear.Sort((a,b)=>a[0].CompareTo(b[0]));
        double covered=lo;
        foreach(var interval in clear){
            if(interval[1]<covered)continue;
            if(interval[0]>covered+.000001)return true;
            covered=interval[1];
            if(covered>=hi-.000001)return false;
        }
        return true;
    }
    bool MagicalBlock(double ax,double ay,double bx,double by,long now){
        if(SiteShadow?.Invoke(ax,ay,bx,by,null)==true)return true;
        foreach(var dark in Zones)if(dark.Dark&&(SiteShadow?.Invoke(ax,ay,bx,by,dark)??BlocksSegment(dark,ax,ay,bx,by,Zones)))return true;
        return false;
    }
    // 0 clear, 1 dim/visual Perception disadvantage, 2 cannot see.
    public int Quality(double ax,double ay,double bx,double by,int darkvision,long now,int blindsight=0,bool truesight=false,bool devilSight=false){
        Refresh(now);double distance=Distance(ax,ay,bx,by);if(blindsight>0&&Math.Round(distance)<=blindsight)return 0;
        foreach(var fog in Zones)if(fog.Fog&&BlocksSegment(fog,ax,ay,bx,by))return 2;
        bool obscured=LightObscuration!=null&&LightObscuration(bx,by,now);if(truesight)return obscured?1:0;
        if(devilSight&&Math.Round(distance)<=darkvision)return obscured?1:0;
        if(DarknessPath!=null&&DarknessPath(ax,ay,bx,by,now))return 2;
        if(MagicalBlock(ax,ay,bx,by,now))return 2;
        int light=Light(bx,by,now);if(darkvision>0&&Math.Round(distance)<=darkvision)light=Math.Max(0,light-1);return obscured?Math.Max(1,light):light;
    }
    // Last position inside any defender reach circle along a multi-cell mover's path.
    public static double ReachExit(double ax,double ay,double bx,double by,int moverSize,double defenderX,double defenderY,int defenderSize,int reach){
        double vx=bx-ax,vy=by-ay,a=vx*vx+vy*vy,best=-1,radius=(reach+.49999)/5.0;if(a==0)return -1;
        for(int my=0;my<moverSize;my++)for(int mx=0;mx<moverSize;mx++)for(int dy=0;dy<defenderSize;dy++)for(int dx=0;dx<defenderSize;dx++){
            double x=ax+mx-defenderX-dx,y=ay+my-defenderY-dy,b=2*(x*vx+y*vy),c=x*x+y*y-radius*radius,d=b*b-4*a*c;if(d<0)continue;
            double enter=(-b-Math.Sqrt(d))/(2*a),exit=(-b+Math.Sqrt(d))/(2*a);if(enter<=1&&exit>=0)best=Math.Max(best,Math.Min(1,exit));
        }return best;
    }
    public void ClearEffects(){Zones.Clear();dispelledLightGroups.Clear();darkvisionEnd[0]=darkvisionEnd[1]=-1;}
    public void EndDarkvision(bool player){darkvisionEnd[player?0:1]=-1;}
}
