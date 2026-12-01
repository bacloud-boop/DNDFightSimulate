using System;
public sealed class EvilGoodProtectionEffect
{
 public int Target {get;private set;}=int.MaxValue;public long Started {get;private set;}public long Expires {get;private set;}
 public static bool ProtectedType(int type)=>type==0||type==2||type==5||type==6||type==7||type==13;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-100;
 public bool Begin(int target,long now){if(!ValidTime(now))return false;Target=target;Started=now;Expires=now+100;return true;}
 public bool Active(int target,long now)=>Target==target&&now>=Started&&now<Expires;
 public bool Opposes(int target,int sourceType,long now)=>Active(target,now)&&ProtectedType(sourceType);
 public void Clear(){Target=int.MaxValue;Started=Expires=0;}
}
