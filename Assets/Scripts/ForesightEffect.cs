using System;
public sealed class ForesightEffect
{
 public const long Duration=4800;
 public int Target{get;private set;}=int.MaxValue;public long Started{get;private set;}=-1;public long Expires{get;private set;}=-1;object identity;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-Duration;
 public bool Begin(int target,object body,long now){if(body==null||!ValidTime(now))return false;Target=target;identity=body;Started=now;Expires=now+Duration;return true;}
 public bool Active(int actor,object body,long now)=>actor==Target&&body!=null&&ReferenceEquals(identity,body)&&now>=Started&&now<Expires;
 public void Clear(){Target=int.MaxValue;identity=null;Started=Expires=-1;}
}
