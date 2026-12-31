using System;
using System.Collections.Generic;

// Owns each casting separately. HP tokens are opaque, revision-checked leases supplied by the game.
public sealed class AnimalShapesLifetime
{
    public sealed class TargetIdentity
    {
        public int Actor{get;}public object Identity{get;}
        internal TargetIdentity(int actor,object identity){Actor=actor;Identity=identity;}
    }
    public sealed class Casting
    {
        public AnimalShapesSession Session{get;}
        public long Generation{get;}
        public long Expires{get;}
        public IReadOnlyList<TargetIdentity> Targets{get;internal set;}
        public int Slot{get;internal set;}=8;
        internal readonly Dictionary<int,Lease> Leases=new Dictionary<int,Lease>();
        internal Casting(AnimalShapesSession session){Session=session;Generation=session.Generation;Expires=session.Expires;var targets=new List<TargetIdentity>();foreach(var target in session.Targets)targets.Add(new TargetIdentity(target.Actor,target.Identity));Targets=targets.AsReadOnly();}
    }
    internal sealed class Lease {public object Identity,Token;}
    public sealed class Offer
    {
        public Casting Cast{get;}
        public int Actor{get;}
        public object Identity{get;}
        public string Form{get;}
        public int Amount{get;}
        internal bool Completed;
        internal Offer(Casting cast,int actor,object identity,string form,int amount)
        {Cast=cast;Actor=actor;Identity=identity;Form=form;Amount=amount;}
    }
    readonly AnimalShapesLayers layers;
    readonly Func<int,object> identity;
    readonly Func<int,long,ShapeChangeLayer> visible;
    readonly Action<int,object,object> release;
    readonly Func<int,bool> canReceive;
    readonly List<Casting> casts=new List<Casting>();
    public IReadOnlyList<Casting> Casts=>casts.AsReadOnly();

    public AnimalShapesLifetime(AnimalShapesLayers layers,Func<int,object> identity,
        Func<int,long,ShapeChangeLayer> visible,Action<int,object,object> release,Func<int,bool> canReceive)
    {this.layers=layers??throw new ArgumentNullException(nameof(layers));this.identity=identity??throw new ArgumentNullException(nameof(identity));this.visible=visible??throw new ArgumentNullException(nameof(visible));this.release=release??throw new ArgumentNullException(nameof(release));this.canReceive=canReceive??throw new ArgumentNullException(nameof(canReceive));}

    public bool CanBegin(IReadOnlyList<AnimalShapesSession.Target> targets,long now)
    {
        if(targets==null||targets.Count==0||!AnimalShapesSession.ValidTime(now))return false;
        var ids=new HashSet<int>();foreach(var target in targets)
            if(target==null||!ids.Add(target.Actor)||!canReceive(target.Actor)||!ReferenceEquals(identity(target.Actor),target.Identity)||target.InitialTemporaryHp<1||!layers.ValidForm(target.InitialForm))return false;
        return true;
    }

    public bool CanTransform(AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Change> changes,long now)
    {
        if(session==null||changes==null||changes.Count==0||!session.Active(now))return false;
        bool registered=false;foreach(var cast in casts)if(cast.Session==session&&cast.Generation==session.Generation){registered=true;break;}
        if(!registered)return false;
        var ids=new HashSet<int>();foreach(var change in changes)
        {
            // A retained corpse keeps its form/link, but cannot join a later transformation until revived.
            if(change==null||!change.Willing||!ids.Add(change.Actor)||!canReceive(change.Actor)||!ReferenceEquals(identity(change.Actor),change.Identity)||!layers.ValidForm(change.Form))return false;
            var target=session.Find(change.Actor,change.Identity,now);if(target==null||now<target.AppliedAt)return false;
        }
        return true;
    }

    public Casting Register(AnimalShapesSession session,long now)
    {
        if(session==null)return null;
        foreach(var cast in casts)if(cast.Session==session&&cast.Generation==session.Generation)return null;
        if(!layers.Register(session,now))return null;
        var result=new Casting(session);casts.Add(result);return result;
    }

    public IReadOnlyList<int> PendingActors(long now)
    {
        var result=new List<int>();var seen=new HashSet<int>();
        foreach(var cast in casts){if(cast.Generation!=cast.Session.Generation)continue;foreach(var target in cast.Targets){
            if(!canReceive(target.Actor)||!ReferenceEquals(identity(target.Actor),target.Identity))continue;
            var current=visible(target.Actor,now);if(current==null||current.Kind!=ShapeChangeKind.AnimalShapes||current.Actor!=target.Actor||!ReferenceEquals(current.Identity,target.Identity)||current.Source!=cast.Session||!current.Active(now))continue;
            var state=cast.Session.Find(target.Actor,target.Identity,now);
            if(state!=null&&state.Transformed&&!state.InitialGrantOffered&&seen.Add(target.Actor))result.Add(target.Actor);
        }}return result.AsReadOnly();
    }
    public bool DeferOffer(Offer offer,long now)
    {
        if(offer==null||offer.Completed)return false;offer.Completed=true;
        if(offer.Cast.Generation!=offer.Cast.Session.Generation)return false;
        var state=offer.Cast.Session.Find(offer.Actor,offer.Identity,now);
        if(state==null||!ReferenceEquals(identity(offer.Actor),offer.Identity))return false;
        state.InitialGrantOffered=false;state.FirstForm="";state.FirstTemporaryHp=0;return true;
    }
    // Death defers the first opportunity; it never renews a previously completed offer.
    public Offer TakeOffer(int actor,long now,Func<string,int> hitPoints)
    {
        if(!canReceive(actor))return null;
        var current=visible(actor,now);object who=identity(actor);
        if(current==null||current.Kind!=ShapeChangeKind.AnimalShapes||current.Actor!=actor||!ReferenceEquals(current.Identity,who)||!current.Active(now))return null;
        foreach(var cast in casts)
        {
            if(cast.Session!=current.Source||cast.Generation!=cast.Session.Generation)continue;
            var target=cast.Session.Find(actor,who,now);
            if(target==null||target.Form!=current.Form||target.AppliedOrder!=current.AppliedOrder)return null;
            int amount;if(!layers.TakeVisibleGrant(cast.Session,actor,who,now,hitPoints,out amount))return null;
            return new Offer(cast,actor,who,current.Form,amount);
        }
        return null;
    }

    public bool CompleteOffer(Offer offer,object newPoolToken,long now)
    {
        if(offer==null||offer.Completed)return false;offer.Completed=true;
        bool valid=casts.Contains(offer.Cast)&&offer.Cast.Generation==offer.Cast.Session.Generation&&
            offer.Cast.Session.Find(offer.Actor,offer.Identity,now)!=null&&ReferenceEquals(identity(offer.Actor),offer.Identity);
        if(!valid){if(newPoolToken!=null)release(offer.Actor,offer.Identity,newPoolToken);return false;}
        if(newPoolToken!=null)
        {
            // One offer can be completed only once, even if a UI callback is delivered twice.
            if(offer.Cast.Leases.ContainsKey(offer.Actor))return false;
            offer.Cast.Leases.Add(offer.Actor,new Lease{Identity=offer.Identity,Token=newPoolToken});
        }
        return true;
    }

    // Dispel Magic on a creature only removes its own connection and temporary HP lease.
    public TargetIdentity Disconnect(Casting cast,int actor,long now)
    {
        if(cast==null||!casts.Contains(cast)||cast.Session.Generation!=cast.Generation)return null;
        object subject=identity(actor);
        if(!cast.Session.Disconnect(actor,subject,now))return null;
        var remaining=new List<TargetIdentity>(cast.Targets);
        remaining.RemoveAll(t=>t.Actor==actor);
        cast.Targets=remaining.AsReadOnly();
        if(cast.Leases.TryGetValue(actor,out var lease)){
            cast.Leases.Remove(actor);release(actor,lease.Identity,lease.Token);
        }
        if(remaining.Count==0){Release(cast);casts.Remove(cast);}
        return new TargetIdentity(actor,subject);
    }

    public IReadOnlyList<Casting> Refresh(long now)
    {
        var ended=new List<Casting>();if(now<0)return ended.AsReadOnly();
        for(int i=casts.Count-1;i>=0;i--)
        {
            var cast=casts[i];
            if(cast.Generation==cast.Session.Generation&&now<cast.Expires)continue;
            Release(cast);casts.RemoveAt(i);ended.Add(cast);
        }
        return ended.AsReadOnly();
    }

    void Release(Casting cast)
    {
        foreach(var lease in cast.Leases)release(lease.Key,lease.Value.Identity,lease.Value.Token);
        cast.Leases.Clear();layers.Forget(cast.Session,cast.Generation);
    }
    public void Reset()
    {
        foreach(var cast in casts){Release(cast);if(cast.Generation==cast.Session.Generation)cast.Session.Clear();}
        casts.Clear();
    }
}
