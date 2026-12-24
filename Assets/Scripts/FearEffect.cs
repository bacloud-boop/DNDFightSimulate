using System;
using System.Collections.Generic;
public sealed class FearEffect
{
 readonly HashSet<int> targets=new HashSet<int>();readonly Dictionary<int,long> turns=new Dictionary<int,long>(),saves=new Dictionary<int,long>();
 public long Revision{get;private set;}public long Expires{get;private set;}public long Dc{get;private set;}long begins=-1;
 public bool Panic{get;set;}
 public int Count=>targets.Count;
 public bool Begin(long now,long dc){if(now<0||now>long.MaxValue-10)return false;Clear();begins=now;Expires=now+10;Dc=dc;return true;}
 public bool Active(int actor,long now)=>begins>=0&&now>=begins&&now<Expires&&targets.Contains(actor);
 public void Add(int actor)=>targets.Add(actor);public bool Remove(int actor)=>targets.Remove(actor);
 public int[] Targets(){var copy=new int[targets.Count];targets.CopyTo(copy);return copy;}
 public bool Available(int actor,long turn,bool fleeing,long now){long old;var ledger=fleeing?turns:saves;return Active(actor,now)&&(!ledger.TryGetValue(actor,out old)||old!=turn);}
 public bool Claim(int actor,long turn,bool fleeing,long now){if(!Available(actor,turn,fleeing,now))return false;(fleeing?turns:saves)[actor]=turn;return true;}
 public void Clear(){Panic=false;targets.Clear();turns.Clear();saves.Clear();begins=-1;Expires=0;Revision++;}
}
