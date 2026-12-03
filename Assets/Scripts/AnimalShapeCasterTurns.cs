using System;
using System.Collections.Generic;

// A later Magic action is not a new casting and must occur on a later turn of the original caster.
public sealed class AnimalShapeCasterTurns
{
    sealed class Entry {public AnimalShapesSession Session;public long Generation,Turn;public int Actor;public object Identity;}
    readonly List<Entry> entries=new List<Entry>();
    public bool Register(AnimalShapesSession session,int caster,object identity,long turn,long now)
    {
        if(session==null||identity==null||turn<0||!session.Active(now)||session.Started!=now)return false;
        foreach(var entry in entries)if(ReferenceEquals(entry.Session,session)&&entry.Generation==session.Generation)return false;
        entries.Add(new Entry{Session=session,Generation=session.Generation,Actor=caster,Identity=identity,Turn=turn});return true;
    }
    public bool CanChange(AnimalShapesSession session,int caster,object identity,int activeActor,long turn,long now)
    {
        if(session==null||identity==null||caster!=activeActor||!session.Active(now))return false;
        foreach(var entry in entries)if(ReferenceEquals(entry.Session,session)&&entry.Generation==session.Generation&&entry.Actor==caster&&ReferenceEquals(entry.Identity,identity))return turn>entry.Turn;
        return false;
    }
    public void Refresh(long now)=>entries.RemoveAll(entry=>entry.Generation!=entry.Session.Generation||!entry.Session.Active(now));
    public void Clear()=>entries.Clear();
}
