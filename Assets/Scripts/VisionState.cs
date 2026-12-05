using System;
using System.Collections.Generic;
public sealed class VisionZone
{
    public double X,Y;public int Level;public bool Dark,Fog;public int FogRadius;public long End;
    public int LightGroup,BrightRadius=60,DimRadius=120;
    public double Radius=>Fog?FogRadius:Dark?15:DimRadius;
}
public sealed class VisionState
{
    // 0 bright, 1 dim, 2 dark. Coordinates are in feet, at occupied cell centers.
    public int BaseLight,PlayerRange,MonsterRange;
    public Func<double,double,long,bool> LightObscuration,AbsoluteDarkness;
    // Native illumination is suppressed inside magical darkness, never dispelled as a spell.
    public Func<double,double,int> NaturalLight;
    public Func<double,double,double,double,long,bool> DarknessPath;
    readonly long[] darkvisionEnd={-1,-1};
    public readonly List<VisionZone> Zones=new List<VisionZone>();
    readonly HashSet<int> dispelledLightGroups=new HashSet<int>();
    public void ClearLightGroup(int group){Zones.RemoveAll(z=>z.LightGroup==group);dispelledLightGroups.Remove(group);}
    public void HideLightGroup(int group){Zones.RemoveAll(z=>z.LightGroup==group);}
    public bool ConsumeDispelledLightGroup(int group)=>dispelledLightGroups.Remove(group);
    public bool SetDimLightGroup(int group,IEnumerable<double[]> points,int radius,int slot,long end,long now)
        =>SetLightGroup(group,points,0,radius,slot,end,now);
    public bool SetLightGroup(int group,IEnumerable<double[]> points,int brightRadius,int radius,int slot,long end,long now)
    {
        Refresh(now);Zones.RemoveAll(z=>z.LightGroup==group);
        // -1 is an ongoing spell with no timed expiry, rather than a large
        // artificial timestamp that would eventually remove its illumination.
        if(group==0||brightRadius<0||brightRadius>radius||radius<1||slot<0||slot>9||end<-1||end!=-1&&end<=now||dispelledLightGroups.Remove(group))return false;
        var added=new List<VisionZone>();
        foreach(var point in points){
            if(slot<=2&&Zones.Exists(z=>z.Dark&&Distance(z.X,z.Y,point[0],point[1])<=z.Radius+radius))return false;
            added.Add(new VisionZone{X=point[0],Y=point[1],Level=slot,End=end,LightGroup=group,BrightRadius=brightRadius,DimRadius=radius});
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
    public bool FogAt(double x,double y,long now){Refresh(now);return Zones.Exists(z=>z.Fog&&Contains(z,x,y,z.Radius));}
    public void EndDarkness(){Zones.RemoveAll(z=>z.Dark);}
    public bool HasDarkness(long now){Refresh(now);return Zones.Exists(z=>z.Dark);}
    public void AddZone(bool dark,double x,double y,int slot,long now){
        Refresh(now);var added=new VisionZone{Dark=dark,X=x,Y=y,Level=slot,End=now+(dark?100:600)};
        // Only Daylight dispels Darkness; another light-producing spell does not.
        if(dark&&slot<=3&&Zones.Exists(z=>!z.Fog&&!z.Dark&&z.LightGroup==0&&Distance(z.X,z.Y,x,y)<=z.Radius+added.Radius))return;
        // The outer dim-light region is part of the light spell's area.
        Zones.RemoveAll(z=>{bool remove=!z.Fog&&z.Dark!=dark&&Distance(z.X,z.Y,x,y)<=z.Radius+added.Radius&&z.Level<=(dark?2:3);if(remove&&z.LightGroup!=0)dispelledLightGroups.Add(z.LightGroup);return remove;});
        // Existing Darkness also dispels a newly overlapping light spell of level <=2.
        if(!dark&&slot<=2&&Zones.Exists(z=>z.Dark&&Distance(z.X,z.Y,x,y)<=z.Radius+added.Radius))return;
        Zones.Add(added);
    }
    public int Light(double x,double y,long now){
        Refresh(now);if(AbsoluteDarkness!=null&&AbsoluteDarkness(x,y,now))return 2;int magical=2;bool dark=false;
        foreach(var z in Zones){if(z.Fog)continue;if(z.Dark){dark|=Contains(z,x,y,15);}else if(Contains(z,x,y,z.Radius))magical=Math.Min(magical,z.BrightRadius>0&&Contains(z,x,y,z.BrightRadius)?0:1);}
        return dark?magical:Math.Min(Math.Min(BaseLight,magical),NaturalLight==null?2:NaturalLight(x,y));
    }
    // Exact interval of a line segment inside a circular area.
    static bool Interval(VisionZone z,double ax,double ay,double bx,double by,out double lo,out double hi){
        double dx=bx-ax,dy=by-ay,a=dx*dx+dy*dy,ox=ax-z.X,oy=ay-z.Y;lo=0;hi=1;
        if(a<.000001)return Contains(z,ax,ay,z.Radius);
        double b=2*(ox*dx+oy*dy),c=ox*ox+oy*oy-z.Radius*z.Radius,d=b*b-4*a*c;if(d<0)return false;
        lo=Math.Max(0,(-b-Math.Sqrt(d))/(2*a));hi=Math.Min(1,(-b+Math.Sqrt(d))/(2*a));return lo<=hi;
    }
    bool MagicalBlock(double ax,double ay,double bx,double by,long now){
        foreach(var dark in Zones)if(dark.Dark){double lo,hi;if(!Interval(dark,ax,ay,bx,by,out lo,out hi))continue;
            var lights=new List<double[]>();foreach(var light in Zones)if(!light.Fog&&!light.Dark){double a,b;if(Interval(light,ax,ay,bx,by,out a,out b))lights.Add(new[]{a,b});}
            lights.Sort((a,b)=>a[0].CompareTo(b[0]));double covered=lo;foreach(var light in lights){if(light[1]<covered)continue;if(light[0]>covered+.000001)break;covered=Math.Max(covered,light[1]);}if(covered<hi-.000001||hi==lo&&Light(ax+(bx-ax)*lo,ay+(by-ay)*lo,now)==2)return true;
        }return false;
    }
    // 0 clear, 1 dim/visual Perception disadvantage, 2 cannot see.
    public int Quality(double ax,double ay,double bx,double by,int darkvision,long now,int blindsight=0,bool truesight=false){
        Refresh(now);double distance=Distance(ax,ay,bx,by);if(blindsight>0&&Math.Round(distance)<=blindsight)return 0;
        foreach(var fog in Zones)if(fog.Fog){double lo,hi;if(Interval(fog,ax,ay,bx,by,out lo,out hi))return 2;}
        bool obscured=LightObscuration!=null&&LightObscuration(bx,by,now);if(truesight)return obscured?1:0;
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
}
