using System.Collections;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    AnimalShapesLifetime animalShapesLifetime;
    readonly AnimalShapeCasterTurns animalShapeCasterTurns=new AnimalShapeCasterTurns();
    bool animalGrantRunning;
    bool AnimalInitialGrantAllowed(int actor)=>actor==0?!combat.PlayerDead:actor==-1?combat.Hp>0:actor==BattleMap.RescueId?!rescueCarrier.Dead:FindSummon(actor)?.Alive==true;
    readonly AnimalShapeEndQueue endedAnimalShapeCasts=new AnimalShapeEndQueue();
    AnimalShapesLifetime AnimalShapesLifetimeState=>animalShapesLifetime??(animalShapesLifetime=new AnimalShapesLifetime(
        AnimalShapeLayers,FriendsIdentity,(actor,now)=>CurrentTransformation(actor),
        (actor,identity,token)=>ClearOwnedTemporaryHp(token as TemporaryHpLease),AnimalInitialGrantAllowed));

    AnimalShapesLifetime.Casting RegisterAnimalShapesCast(AnimalShapesSession session)
        =>AnimalShapesLifetimeState.Register(session,worldRounds);

    void RefreshAnimalShapesLifecycle()
    {
        if(animalShapesLifetime==null)return;
        animalShapeCasterTurns.Refresh(worldRounds);
        foreach(var ended in animalShapesLifetime.Refresh(worldRounds))endedAnimalShapeCasts.Enqueue(ended);
        if(page=="battle"&&map.Locked&&!animalRestoreRunning&&!animalGrantRunning&&!rolling&&!spellTargeting&&!temporaryHpPending&&draggingToken<0&&panel=="")
        {
            if(endedAnimalShapeCasts.Count>0){StartCoroutine(RestoreEndedAnimalShapes());return;}
            if(animalShapesLifetime.PendingActors(worldRounds).Count>0)
            StartCoroutine(GrantPendingAnimalShapesTemporaryHp());
        }
    }

    IEnumerator GrantPendingAnimalShapesTemporaryHp()
    {
        if(animalGrantRunning||animalShapesLifetime==null)yield break;
        animalGrantRunning=true;bool wasRolling=rolling;rolling=true;
        try
        {
            foreach(int actor in animalShapesLifetime.PendingActors(worldRounds))
            {
                var offer=animalShapesLifetime.TakeOffer(actor,worldRounds,name=>FindBeast(name).hp);
                if(offer==null)continue;
                TemporaryHpLease lease=null;bool cancelled=false;
                yield return OfferActorTemporaryHp(actor,offer.Amount,"动物形态 · 首次临时生命",takeNew=>{if(takeNew)lease=CaptureTemporaryHp(actor);},()=>
                {
                    cancelled=!AnimalInitialGrantAllowed(actor)||offer.Cast.Generation!=offer.Cast.Session.Generation||
                        offer.Cast.Session.Find(actor,offer.Identity,worldRounds)==null||!object.ReferenceEquals(FriendsIdentity(actor),offer.Identity);
                    return !cancelled;
                });
                if(cancelled)animalShapesLifetime.DeferOffer(offer,worldRounds);
                else animalShapesLifetime.CompleteOffer(offer,lease,worldRounds);
            }
        }
        finally{rolling=wasRolling;animalGrantRunning=false;}
    }

    void ResetAnimalShapesLifecycle()
    {
        haste.Clear();hasteIdentity=null;hasteTarget=0;hasteWilling=false;hiding.Clear();EndAntilifeShell();glibness.Clear();glibnessPending=false;glibnessDecision=0;divineWord.Clear();divineTargets.Clear();divineTargets.Add(-1);divineOrderPending=false;divineOrderChoice=0;ResetPowerWordStun();animalShapesLifetime?.Reset();endedAnimalShapeCasts.Clear();animalShapeLayers?.Clear();animalShapeCasterTurns.Clear();animalRestoreError="";ResetAnimalDraft();
    }
}
