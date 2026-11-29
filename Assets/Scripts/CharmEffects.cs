using System;
using System.Collections.Generic;
public sealed class CharmEffects
{
 public sealed class Entry {public long Id,Expires;public int Source,Target;public string Spell;}
 readonly List<Entry> entries=new List<Entry>();readonly HashSet<long> awareness=new HashSet<long>();long sequence;
 public IReadOnlyList<Entry> Entries=>entries.AsReadOnly();
 static long Pair(int target,int source)=>((long)target<<32)|(uint)source;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-600;
 public bool CanAdd(long now,int count)=>ValidTime(now)&&count>=0&&sequence<=long.MaxValue-count;
 public Entry Add(string spell,int source,int target,long now){if(!CanAdd(now,1))return null;var e=new Entry{Id=++sequence,Spell=spell,Source=source,Target=target,Expires=now+600};entries.Add(e);return e;}
 public bool Active(int target,int source,long now)=>entries.Exists(e=>e.Target==target&&e.Source==source&&now>=e.Expires-600&&now<e.Expires);
 public bool Knows(int target,int source)=>awareness.Contains(Pair(target,source));
 public bool End(Entry entry){if(!entries.Remove(entry))return false;awareness.Add(Pair(entry.Target,entry.Source));return true;}
 public void Clear(){entries.Clear();awareness.Clear();sequence=0;}
}
