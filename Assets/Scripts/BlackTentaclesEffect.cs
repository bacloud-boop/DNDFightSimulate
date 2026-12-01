using System;
using System.Collections.Generic;
public sealed class BlackTentaclesEffect
{
 readonly HashSet<int> held=new HashSet<int>();readonly Dictionary<int,long> turns=new Dictionary<int,long>();long begins=-1;int mask;
 public int X{get;private set;}public int Y{get;private set;}public long Dc{get;private set;}public long Expires{get;private set;}public long Revision{get;private set;}
 public bool Active(long now)=>begins>=0&&now>=begins&&now<Expires;
 public void Begin(int x,int y,int land,long dc,long now){if(now<0||now>long.MaxValue-10||land<0||land>65535)throw new ArgumentOutOfRangeException();Clear();X=x;Y=y;mask=land;Dc=dc;begins=now;Expires=now+10;}
 public bool Cell(int x,int y,long now){long dx=(long)x-X,dy=(long)y-Y;return Active(now)&&dx>=0&&dx<4&&dy>=0&&dy<4&&(mask&(1<<(int)(dy*4+dx)))!=0;}
 public bool Intersects(int x,int y,int n,long now){for(int j=0;j<n;j++)for(int i=0;i<n;i++)if(Cell(x+i,y+j,now))return true;return false;}
 public bool Available(int actor,long turn,long now){long previous;return Active(now)&&(!turns.TryGetValue(actor,out previous)||previous!=turn);}
 public bool Claim(int actor,long turn,long now){long previous;if(!Active(now)||turns.TryGetValue(actor,out previous)&&previous==turn)return false;turns[actor]=turn;return true;}
 public bool Bind(int actor,long now)=>Active(now)&&held.Add(actor);public bool Restrained(int actor,long now)=>Active(now)&&held.Contains(actor);public bool Release(int actor)=>held.Remove(actor);
 public void Clear(){held.Clear();turns.Clear();begins=-1;Expires=0;mask=0;Revision++;}
}
