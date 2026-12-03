using System;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    readonly CombatState combat=new CombatState();
    readonly List<string> history=new List<string>();
    bool temporaryHpPending;int temporaryHpActor,temporaryHpOld,temporaryHpNew,temporaryHpDecision;
    string temporaryHpSource;
    int ActorTemporaryHp(int actor)=>combat.PlayerTemporaryHp;
    void ChooseActorTemporaryHp(int actor,int amount,bool take)=>combat.ChooseTemporaryHp(true,amount,take);
    string TransitActorName(int actor)=>"player";
    static void C(bool value,string message){if(!value)throw new Exception(message);}
    public static void CheckAnimalHpChoice()
    {
        var g=new TrainingGame();g.combat.ChooseTemporaryHp(true,10,true);
        bool selected=true;int callbacks=0;
        var choice=g.OfferActorTemporaryHp(0,11,"animal",take=>{selected=take;callbacks++;},()=>!g.combat.PlayerDead);
        C(choice.MoveNext()&&g.temporaryHpPending,"existing pool opens actual production choice");
        g.combat.KillPlayer();g.temporaryHpDecision=2;
        C(!choice.MoveNext()&&!g.temporaryHpPending&&!selected&&callbacks==1&&g.combat.PlayerTemporaryHp==0&&g.history.Count==0,"death during choice prevents native player setter granting HP to a corpse");
        g=new TrainingGame();callbacks=0;
        choice=g.OfferActorTemporaryHp(0,11,"animal",take=>callbacks++,()=>false);
        C(!choice.MoveNext()&&!g.temporaryHpPending&&callbacks==1&&g.combat.PlayerTemporaryHp==0,"invalid before opening choice is free and silent");
        g=new TrainingGame();g.combat.ChooseTemporaryHp(true,30,true);long revision=g.combat.PlayerTemporaryHpRevision;
        choice=g.OfferActorTemporaryHp(0,11,"animal",take=>selected=take,()=>true);
        C(choice.MoveNext(),"valid old pool prompt");g.temporaryHpDecision=1;
        C(!choice.MoveNext()&&!selected&&g.combat.PlayerTemporaryHp==30&&g.combat.PlayerTemporaryHpRevision==revision,"retaining other source preserves pool ownership");
        g=new TrainingGame();g.combat.ApplyPlayerDamage(g.combat.PlayerHp);
        C(!g.combat.PlayerDead&&g.combat.PlayerHp==0,"living downed actor");
        choice=g.OfferActorTemporaryHp(0,11,"animal",take=>selected=take,()=>!g.combat.PlayerDead);
        C(!choice.MoveNext()&&selected&&g.combat.PlayerTemporaryHp==11&&g.combat.PlayerHp==0&&!g.combat.PlayerDead,"temporary HP grants do not heal or revive a living downed actor");
        Console.WriteLine("PASS: actual HP choice coroutine life revalidation, stale choice cancellation, pool retention and downed actor HP separation");
    }
}
