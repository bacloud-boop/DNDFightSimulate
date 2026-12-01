using System;
using System.Collections.Generic;
using System.Threading;

public enum ShapeChangeKind { WildShape, Polymorph, AnimalShapes }

// Candidates are rebuilt from live effects, so an expired or cleared source cannot survive in a cached stack.
public sealed class ShapeChangeLayer
{
    public int Actor {get;}
    public object Identity {get;}
    public object Source {get;}
    public ShapeChangeKind Kind {get;}
    public string Form {get;}
    public long AppliedOrder {get;}
    public long AppliedAt {get;}
    public long Expires {get;}

    public ShapeChangeLayer(int actor, object identity, object source, ShapeChangeKind kind,
        string form, long order, long appliedAt, long expires)
    {
        if(identity==null || source==null || string.IsNullOrEmpty(form) || order<=0 ||
            appliedAt<0 || expires<=appliedAt || !Enum.IsDefined(typeof(ShapeChangeKind),kind))
            throw new ArgumentException("Invalid transformation layer");
        Actor=actor; Identity=identity; Source=source; Kind=kind; Form=form;
        AppliedOrder=order; AppliedAt=appliedAt; Expires=expires;
    }

    public bool Active(long now)=>now>=AppliedAt && now<Expires;
}

public static class ShapeChangeOrder
{
    static long sequence;

    // One shared sequence also orders two successful changes in the same world round.
    public static long Next()
    {
        long next=Interlocked.Increment(ref sequence);
        if(next<=0)throw new InvalidOperationException("Transformation order exhausted");
        return next;
    }

    // Same-name Animal Shapes precedence must be resolved before its candidate is passed here.
    public static ShapeChangeLayer Resolve(int actor, object identity, long now,
        IEnumerable<ShapeChangeLayer> candidates, long beforeOrder=long.MaxValue)
    {
        if(identity==null || now<0 || candidates==null)return null;
        ShapeChangeLayer best=null;
        foreach(var candidate in candidates)
        {
            if(candidate==null || candidate.Actor!=actor || !ReferenceEquals(candidate.Identity,identity) ||
                !candidate.Active(now) || candidate.AppliedOrder>=beforeOrder)continue;
            if(best==null || candidate.AppliedOrder>best.AppliedOrder)best=candidate;
        }
        return best;
    }
}
