using System;
using System.Collections.Generic;

public sealed class PowerWordStunEffects
{
    public sealed class Entry
    {
        public long Id,Dc,UntilSourceTurn,LastEndTurn=-1;
        public int Source,Target;
        public bool Stunned;
    }
    readonly List<Entry> entries=new List<Entry>();
    readonly Dictionary<int,long> starts=new Dictionary<int,long>();
    long sequence;
    long SourceTurns(int source){long value;return starts.TryGetValue(source,out value)?value:0;}
    public bool CanAdd(int source)=>sequence<long.MaxValue&&SourceTurns(source)<long.MaxValue;
    public Entry Add(int source,int target,int hp,long dc)
    {
        if(hp<0||!CanAdd(source))return null;
        var e=new Entry{Id=++sequence,Source=source,Target=target,Dc=dc,Stunned=hp<=150,UntilSourceTurn=SourceTurns(source)+1};entries.Add(e);return e;
    }
    public bool Stunned(int actor)=>entries.Exists(e=>e.Target==actor&&e.Stunned);
    public bool SpeedZero(int actor)=>entries.Exists(e=>e.Target==actor&&!e.Stunned);
    public List<Entry> Pending(int actor)=>entries.FindAll(e=>e.Target==actor&&e.Stunned);
    public bool Contains(Entry entry)=>entry!=null&&entries.Contains(entry);
    public Entry Find(long id)=>entries.Find(e=>e.Id==id);
    public bool ClaimEnd(Entry entry,long turn)
    {
        if(!Contains(entry)||!entry.Stunned||turn<0||entry.LastEndTurn==turn)return false;entry.LastEndTurn=turn;return true;
    }
    public void StartTurn(int source)
    {
        long previous=SourceTurns(source);if(previous<long.MaxValue)starts[source]=previous+1;
        entries.RemoveAll(e=>!e.Stunned&&e.Source==source&&SourceTurns(source)>=e.UntilSourceTurn);
    }
    public int EndStunned(int actor)=>entries.RemoveAll(e=>e.Target==actor&&e.Stunned);
    public bool End(long id)=>entries.RemoveAll(e=>e.Id==id)>0;
    public void RemoveMissing(Func<int,bool> alive)=>entries.RemoveAll(e=>!alive(e.Target));
    public void Clear(){entries.Clear();starts.Clear();sequence=0;}
}
