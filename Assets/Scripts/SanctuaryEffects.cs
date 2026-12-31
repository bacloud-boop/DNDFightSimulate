using System;
using System.Collections.Generic;
public sealed class SanctuaryEffects
{
 public sealed class Entry {public int Slot=1;public int Target,Source;public long Id,Started,Expires,Dc;}
 readonly List<Entry> entries=new List<Entry>();long sequence;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-10;
 public bool CanAdd(long now)=>ValidTime(now)&&sequence<long.MaxValue;
 public Entry Add(int target,int source,long dc,long now,int slot=1){if(!CanAdd(now))return null;var e=new Entry{Slot=slot,Target=target,Source=source,Dc=dc,Started=now,Expires=now+10,Id=++sequence};entries.Add(e);return e;}
 public Entry Active(int target,long now){Entry best=null;foreach(var e in entries)if(e.Target==target&&now>=e.Started&&now<e.Expires&&(best==null||e.Dc>best.Dc||e.Dc==best.Dc&&e.Id>best.Id))best=e;return best;}
 public Entry[] Existing(int target,long now)=>entries.FindAll(e=>e.Target==target&&now>=e.Started&&now<e.Expires).ToArray();
 public bool EndEntry(Entry entry)=>entries.Remove(entry);
 public int End(int target)=>entries.RemoveAll(e=>e.Target==target);
 public void Refresh(long now,Func<int,bool> alive)=>entries.RemoveAll(e=>now>=e.Expires||!alive(e.Target));
 public void Clear(){entries.Clear();sequence=0;}
}
