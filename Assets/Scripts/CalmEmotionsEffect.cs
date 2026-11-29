using System;
using System.Collections.Generic;
public sealed class CalmEmotionsEffect
{
 public sealed class Entry {public int Actor;public bool Immunity;public readonly HashSet<int> Toward=new HashSet<int>();}
 readonly Dictionary<int,Entry> entries=new Dictionary<int,Entry>();long begins=-1;
 public long Revision{get;private set;}public long Expires{get;private set;}public long Dc{get;private set;}public int Count=>entries.Count;
 public bool Begin(long now,long dc){if(now<0||now>long.MaxValue-10)return false;Clear();begins=now;Expires=now+10;Dc=dc;return true;}
 public bool Active(long now)=>begins>=0&&now>=begins&&now<Expires;
 public void Add(int actor,bool immunity,IEnumerable<int> toward){var entry=new Entry{Actor=actor,Immunity=immunity};if(toward!=null)foreach(int target in toward)if(target!=actor)entry.Toward.Add(target);entries[actor]=entry;}
 public bool Immune(int actor,long now)=>Active(now)&&entries.ContainsKey(actor)&&entries[actor].Immunity;
 public bool Indifferent(int actor,int target,long now)=>Active(now)&&entries.ContainsKey(actor)&&!entries[actor].Immunity&&entries[actor].Toward.Contains(target);
 public bool HasIndifference(int actor,long now)=>Active(now)&&entries.ContainsKey(actor)&&!entries[actor].Immunity;
 public bool EndIndifference(int actor){Entry entry;if(!entries.TryGetValue(actor,out entry)||entry.Immunity)return false;return entries.Remove(actor);}
 public bool Remove(int actor)=>entries.Remove(actor);public int[] Actors(){var result=new int[entries.Count];entries.Keys.CopyTo(result,0);return result;}
 public void Clear(){entries.Clear();begins=-1;Expires=0;Revision++;}
}
