using System;
using System.Collections.Generic;
public sealed class EnthrallEffect
{
    readonly HashSet<int> targets=new HashSet<int>();long starts=-1;
    public long Expires{get;private set;}public long Revision{get;private set;}
    public int Count=>targets.Count;
    public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-10;
    public bool Begin(long now){if(!ValidTime(now))return false;Clear();starts=now;Expires=now+10;return true;}
    public bool Active(int actor,long now)=>starts>=0&&now>=starts&&now<Expires&&targets.Contains(actor);
    public int CheckPenalty(int actor,int ability,int skill,long now)=>ability==3&&skill==12&&Active(actor,now)?-10:0;
    public long Passive(int actor,long bonus,bool advantage,bool disadvantage,long now)=>10+bonus+CheckPenalty(actor,3,12,now)+(advantage==disadvantage?0:advantage?5:-5);
    public void Add(int actor)=>targets.Add(actor);public bool Remove(int actor)=>targets.Remove(actor);
    public int[] Actors(){var result=new int[targets.Count];targets.CopyTo(result);return result;}
    public void Clear(){starts=-1;Expires=0;targets.Clear();Revision++;}
}
