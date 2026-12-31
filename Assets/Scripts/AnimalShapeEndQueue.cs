using System;
using System.Collections.Generic;

// Tracks target completion independently: a blocked scene must not replay already restored bodies in another scene.
public sealed class AnimalShapeEndQueue
{
    sealed class Entry
    {
        public readonly AnimalShapesLifetime.Casting Cast;
        public readonly List<AnimalShapesLifetime.TargetIdentity> Remaining;
        public Entry(AnimalShapesLifetime.TargetIdentity target){Remaining=new List<AnimalShapesLifetime.TargetIdentity>{target};}
        public Entry(AnimalShapesLifetime.Casting cast){Cast=cast;Remaining=new List<AnimalShapesLifetime.TargetIdentity>(cast.Targets);}
    }
    readonly List<Entry> entries=new List<Entry>();
    public int Count=>entries.Count;
    public long Revision{get;private set;}
    public void EnqueueTarget(AnimalShapesLifetime.TargetIdentity target){if(target!=null)entries.Add(new Entry(target));}
    public void Enqueue(AnimalShapesLifetime.Casting cast)
    {if(cast==null)throw new ArgumentNullException(nameof(cast));foreach(var entry in entries)if(ReferenceEquals(entry.Cast,cast))return;entries.Add(new Entry(cast));}
    public IReadOnlyList<AnimalShapesLifetime.TargetIdentity> Pending()
    {
        var result=new List<AnimalShapesLifetime.TargetIdentity>();
        foreach(var entry in entries)foreach(var target in entry.Remaining)
        {bool exists=false;foreach(var selected in result)if(selected.Actor==target.Actor&&ReferenceEquals(selected.Identity,target.Identity)){exists=true;break;}if(!exists)result.Add(target);}
        return result.AsReadOnly();
    }
    public void Complete(int actor,object identity)
    {
        foreach(var entry in entries)entry.Remaining.RemoveAll(target=>target.Actor==actor&&ReferenceEquals(target.Identity,identity));
        entries.RemoveAll(entry=>entry.Remaining.Count==0);
    }
    public void Clear(){entries.Clear();Revision++;}
}
