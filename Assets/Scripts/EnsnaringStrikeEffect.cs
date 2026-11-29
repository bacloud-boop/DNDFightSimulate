using System;
public sealed class EnsnaringStrikeEffect
{
    public int Target {get;private set;}=int.MaxValue;public int Slot {get;private set;}
    public long Dc {get;private set;}public long Revision {get;private set;}public long Expires {get;private set;}long begins=-1,lastStart=-1;
    public bool Bound {get;private set;}
    public bool Active(long now)=>begins>=0&&now>=begins&&now<Expires;
    public bool Restrained(int actor,long now)=>Active(now)&&Bound&&Target==actor;
    public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-10;
    public bool Begin(int target,int slot,long dc,long now){if(slot<1||slot>9||!ValidTime(now))return false;Clear();Target=target;Slot=slot;Dc=dc;begins=now;Expires=now+10;return true;}
    public void Bind(){Bound=true;}
    public bool ClaimStart(int actor,long stamp,long now){if(stamp<0||stamp==lastStart||!Restrained(actor,now))return false;lastStart=stamp;return true;}
    public void Clear(){Target=int.MaxValue;Bound=false;begins=-1;Expires=0;lastStart=-1;Revision++;}
}
