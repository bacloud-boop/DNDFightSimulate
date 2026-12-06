using System;
using System.Collections.Generic;

// Each failed save keeps its own fixed duration. Removing one condition never
// removes the other conditions, another target, or a planar return prohibition.
public sealed class DivineWordEffects
{
    sealed class Affliction {public int Target,Mask;public long Until;}
    sealed class ReturnBan {public int Target,Plane;public long Until;}
    readonly List<Affliction> afflictions=new List<Affliction>();
    readonly List<ReturnBan> bans=new List<ReturnBan>();
    public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-14400;
    public static bool PlanarType(int type)=>type==2||type==5||type==6||type==7;
    public static bool Lethal(int hp)=>hp>=0&&hp<=20;
    public bool AddConditions(int actor,int hp,long now)
    {
        if(!ValidTime(now)||hp<=20||hp>50)return false;
        int mask=hp<=30?(1<<0)|(1<<1)|(1<<4):hp<=40?(1<<0)|(1<<1):1<<1;
        afflictions.Add(new Affliction{Target=actor,Mask=mask,Until=now+(hp<=30?600:hp<=40?100:10)});return true;
    }
    public bool Has(int actor,int condition,long now)=>condition>=0&&condition<5&&afflictions.Exists(e=>e.Target==actor&&now<e.Until&&(e.Mask&(1<<condition))!=0);
    public int EndCondition(int actor,int condition,long now)
    {
        if(condition<0||condition>4)return 0;int count=0;
        foreach(var e in afflictions)if(e.Target==actor&&now<e.Until&&(e.Mask&(1<<condition))!=0){e.Mask&=~(1<<condition);count++;}
        afflictions.RemoveAll(e=>e.Mask==0||now>=e.Until);return count;
    }
    public long Remaining(int actor,int condition,long now)
    {
        long result=0;foreach(var e in afflictions)if(e.Target==actor&&(e.Mask&(1<<condition))!=0)result=Math.Max(result,e.Until-now);return result;
    }
    public bool ProhibitReturn(int actor,int plane,long now)
    {
        if(plane<0||!ValidTime(now))return false;
        bans.Add(new ReturnBan{Target=actor,Plane=plane,Until=now+14400});return true;
    }
    public bool CanEnter(int actor,int plane,long now)=>!bans.Exists(e=>e.Target==actor&&e.Plane==plane&&now<e.Until);
    public void Expire(long now){afflictions.RemoveAll(e=>now>=e.Until);bans.RemoveAll(e=>now>=e.Until);}
    public void Clear(){afflictions.Clear();bans.Clear();}
}
