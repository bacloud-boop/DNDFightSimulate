public sealed class CompelledDuelEffect
{
 public int Target {get;private set;}=int.MaxValue;public long Started {get;private set;}public long Expires {get;private set;}
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-10;
 public bool Begin(int target,long now){if(!ValidTime(now))return false;Target=target;Started=now;Expires=now+10;return true;}
 public bool Active(long now)=>Target!=int.MaxValue&&now>=Started&&now<Expires;
 public bool Disadvantage(int attacker,int victim,long now)=>Active(now)&&attacker==Target&&victim!=0;
 public void Clear(){Target=int.MaxValue;Started=Expires=0;}
}
