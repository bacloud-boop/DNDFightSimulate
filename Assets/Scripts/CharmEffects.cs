using System;
using System.Collections.Generic;
public sealed class CharmEffects
{
 public sealed class Entry {public long Id,Started,Expires;public int Source,Target,Slot;public string Spell;public bool Friendly,RevealsCharm,Hypnotic;}
 readonly List<Entry> entries=new List<Entry>();readonly HashSet<long> awareness=new HashSet<long>();long sequence;
 public IReadOnlyList<Entry> Entries=>entries.AsReadOnly();
 static long Pair(int target,int source)=>((long)target<<32)|(uint)source;
 public static bool ValidTime(long now,long duration=600)=>duration>0&&now>=0&&now<=long.MaxValue-duration;
 public bool CanAdd(long now,int count,long duration=600)=>ValidTime(now,duration)&&count>=0&&sequence<=long.MaxValue-count;
 public Entry Add(string spell,int source,int target,long now,long duration=600,bool friendly=true,bool revealsCharm=true,bool hypnotic=false){if(!CanAdd(now,1,duration))return null;var e=new Entry{Id=++sequence,Spell=spell,Source=source,Target=target,Started=now,Expires=now+duration,Friendly=friendly,RevealsCharm=revealsCharm,Hypnotic=hypnotic};entries.Add(e);return e;}
 public bool Active(int target,int source,long now)=>entries.Exists(e=>e.Target==target&&e.Source==source&&now>=e.Started&&now<e.Expires);
 public bool Friendly(int target,int source,long now)=>entries.Exists(e=>e.Target==target&&e.Source==source&&e.Friendly&&now>=e.Started&&now<e.Expires);
 public bool Pattern(int target,long now)=>entries.Exists(e=>e.Hypnotic&&e.Target==target&&now>=e.Started&&now<e.Expires);
 public bool Knows(int target,int source)=>awareness.Contains(Pair(target,source));
 public bool Contains(Entry entry)=>entries.Contains(entry);
 public bool End(Entry entry){if(!entries.Remove(entry))return false;if(entry.RevealsCharm)awareness.Add(Pair(entry.Target,entry.Source));return true;}
 public void Clear(){entries.Clear();awareness.Clear();sequence=0;}
}
