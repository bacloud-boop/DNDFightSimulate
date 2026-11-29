using System;
using System.Collections.Generic;
public sealed class HadarEffect
{
 public int X{get;private set;}public int Y{get;private set;}public int Scene{get;private set;}public int Slot{get;private set;}public bool StrongCold{get;private set;}
 public long Dc{get;private set;}public long Revision{get;private set;}public long Expires{get;private set;}long begins=-1;
 readonly Dictionary<int,long> starts=new Dictionary<int,long>(),ends=new Dictionary<int,long>();
 public bool Active(long now)=>begins>=0&&now>=begins&&now<Expires;
 public bool Begin(int x,int y,int scene,int slot,long dc,bool cold,long now){if(x<0||y<0||scene<0||slot<3||slot>9||now<0||now>long.MaxValue-10)return false;Clear();X=x;Y=y;Scene=scene;Slot=slot;Dc=dc;StrongCold=cold;begins=now;Expires=now+10;return true;}
 public int Dice(bool cold)=>2+(cold==StrongCold?Slot-3:0);
 public bool Cell(double x,double y,long now){double dx=x-X,dy=y-Y;return Active(now)&&dx*dx+dy*dy<=16.000001;}
 public bool Intersects(int x,int y,int n,long now){for(int j=0;j<n;j++)for(int i=0;i<n;i++)if(Cell((double)x+i,(double)y+j,now))return true;return false;}
 public bool Fully(double x,double y,int n,long now){if(n<1||!Active(now))return false;for(int j=0;j<n;j++)for(int i=0;i<n;i++)if(!Cell(x+i,y+j,now))return false;return true;}
 public bool Available(int actor,long turn,bool start,long now){long previous;return Active(now)&&(!(start?starts:ends).TryGetValue(actor,out previous)||previous!=turn);}
 public bool Claim(int actor,long turn,bool start,long now){if(!Available(actor,turn,start,now))return false;(start?starts:ends)[actor]=turn;return true;}
 public bool Blocks(double ax,double ay,double bx,double by,long now){if(!Active(now))return false;double dx=bx-ax,dy=by-ay,length=dx*dx+dy*dy,t=length==0?0:Math.Max(0,Math.Min(1,((X*5-ax)*dx+(Y*5-ay)*dy)/length));double x=ax+t*dx-X*5,y=ay+t*dy-Y*5;return x*x+y*y<=400.000001;}
 public void Clear(){begins=-1;Expires=0;starts.Clear();ends.Clear();Revision++;}
}
