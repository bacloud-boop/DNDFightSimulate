using System;

static class AnimalLifetimeChecks
{
    sealed class Token {public long Revision;}
    static void C(bool value,string message){if(!value)throw new Exception(message);}
    static AnimalShapesSession Cast(object who,long at,string form="Wolf",int actor=0)
    {var cast=new AnimalShapesSession();C(cast.Begin(new[]{new AnimalShapesSession.Target(actor,who,form,11)},at),"cast");return cast;}
    public static void Run()
    {
        var combat=new CombatState();object who=combat;bool hidden=false;
        var layers=new AnimalShapesLayers(name=>1);
        Action<int,object,object> release=(actor,identity,raw)=>{var token=(Token)raw;if(ReferenceEquals(who,identity)&&token.Revision==combat.PlayerTemporaryHpRevision&&combat.PlayerTemporaryHp>0)combat.ChooseTemporaryHp(true,0,true);};
        var runtime=new AnimalShapesLifetime(layers,actor=>who,(actor,now)=>hidden?null:layers.Candidate(actor,who,now),release,actor=>!combat.PlayerDead);
        var session=Cast(who,0);var first=runtime.Register(session,0);
        C(first!=null&&runtime.Register(session,0)==null,"register once");
        hidden=true;C(runtime.TakeOffer(0,0,n=>11)==null&&!session.Find(0,who,0).InitialGrantOffered,"hidden source preserves first offer");
        hidden=false;var offer=runtime.TakeOffer(0,0,n=>11);combat.ChooseTemporaryHp(true,offer.Amount,true);
        var token=new Token{Revision=combat.PlayerTemporaryHpRevision};
        C(runtime.CompleteOffer(offer,token,0)&&!runtime.CompleteOffer(offer,token,0)&&runtime.TakeOffer(0,0,n=>11)==null,"offer and completion are once-only");
        combat.ApplyPlayerDamage(3);C(combat.PlayerTemporaryHp==8&&runtime.Refresh(14399).Count==0,"damage preserves lease and original timer");
        C(runtime.Refresh(14400).Count==1&&combat.PlayerTemporaryHp==0&&runtime.Casts.Count==0&&first.Targets.Count==1,"exact expiry clears only remaining owned HP and retains target snapshot for body reconciliation");

        session=Cast(who,0);runtime.Register(session,0);offer=runtime.TakeOffer(0,0,n=>11);combat.ChooseTemporaryHp(true,11,true);runtime.CompleteOffer(offer,new Token{Revision=combat.PlayerTemporaryHpRevision},0);
        combat.ChooseTemporaryHp(true,30,true);runtime.Refresh(14400);C(combat.PlayerTemporaryHp==30,"another source replacing pool is protected");
        session=Cast(who,0);runtime.Register(session,0);offer=runtime.TakeOffer(0,0,n=>11);C(runtime.CompleteOffer(offer,null,0)&&!runtime.CompleteOffer(offer,new Token(),0),"retaining existing pool cannot later attach a lease");runtime.Refresh(14400);C(combat.PlayerTemporaryHp==30,"declined grant never owns old pool");

        session=Cast(who,0);first=runtime.Register(session,0);offer=runtime.TakeOffer(0,0,n=>11);combat.ChooseTemporaryHp(true,11,true);runtime.CompleteOffer(offer,new Token{Revision=combat.PlayerTemporaryHpRevision},0);
        session.Clear();C(session.Begin(new[]{new AnimalShapesSession.Target(-1,who,"Bear",15)},10),"reuse source object for different targets");
        C(runtime.Register(session,10)!=null&&runtime.Refresh(10).Count==1&&layers.Resolve(-1,who,10)!=null&&first.Targets[0].Actor==0,"old generation cleanup cannot unregister new casting or rewrite old target IDs");
        runtime.Reset();C(runtime.Casts.Count==0&&layers.Resolve(-1,who,10)==null&&!session.Active(10),"reset clears owned sessions and registrations");

        session=Cast(who,0);runtime.Register(session,0);offer=runtime.TakeOffer(0,0,n=>11);runtime.Refresh(14400);combat.ChooseTemporaryHp(true,11,true);
        C(!runtime.CompleteOffer(offer,new Token{Revision=combat.PlayerTemporaryHpRevision},14400)&&combat.PlayerTemporaryHp==0,"late UI result cannot leak HP from ended source");
        session=Cast(who,0);runtime.Register(session,0);offer=runtime.TakeOffer(0,0,n=>11);combat.ChooseTemporaryHp(true,11,true);runtime.CompleteOffer(offer,new Token{Revision=combat.PlayerTemporaryHpRevision},0);
        who=new object();runtime.Refresh(14400);C(combat.PlayerTemporaryHp==11,"reused actor identity cannot lose a different character's pool");
        who=combat;runtime.Reset();combat.ResetBattle();session=Cast(who,0);runtime.Register(session,0);
        hidden=true;combat.KillPlayer();hidden=false;
        C(runtime.PendingActors(1).Count==0&&runtime.TakeOffer(0,1,n=>11)==null&&!session.Find(0,who,1).InitialGrantOffered,"first visible corpse form retains unused first grant without awarding HP");
        C(combat.Revive(true,1,false)&&runtime.PendingActors(2).Count==1,"revival makes active visible unused source eligible");
        offer=runtime.TakeOffer(0,2,n=>11);combat.ChooseTemporaryHp(true,11,true);runtime.CompleteOffer(offer,new Token{Revision=combat.PlayerTemporaryHpRevision},2);
        combat.KillPlayer();combat.Revive(true,1,false);C(runtime.PendingActors(3).Count==0&&runtime.TakeOffer(0,3,n=>11)==null,"already-used first grant never refreshes on later revival");
        runtime.Reset();session=Cast(who,0);runtime.Register(session,0);offer=runtime.TakeOffer(0,0,n=>11);combat.KillPlayer();
        C(runtime.DeferOffer(offer,1)&&!session.Find(0,who,1).InitialGrantOffered&&!runtime.CompleteOffer(offer,new Token(),1),"death during pending choice defers without granting or retaining a stale offer");
        combat.Revive(true,1,false);hidden=true;C(runtime.PendingActors(2).Count==0,"revival while still suppressed does not offer HP");hidden=false;
        C(runtime.PendingActors(2).Count==1&&runtime.TakeOffer(0,2,n=>11)!=null,"unmasking after revival offers the single original opportunity");
        runtime.Reset();session=Cast(who,0);runtime.Register(session,0);combat.KillPlayer();runtime.Refresh(14400);combat.Revive(true,1,false);
        C(runtime.PendingActors(14400).Count==0&&runtime.TakeOffer(0,14400,n=>11)==null,"expired source never grants after revival");
        Console.WriteLine("PASS: casting lifetime, suppressed/declined grants, native HP revision ownership, exact expiry, source reuse, stale UI completion and reset");
    }
}
