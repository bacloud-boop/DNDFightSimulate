using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Production action coroutines + native map/transactions/sessions/turn budgets. Scene/UI adapters are captured below.
public sealed partial class TrainingGame
{
    sealed class PreparedAnimalShape
    {
        public AnimalShapesSession Session;public IReadOnlyList<AnimalShapesSession.Target> Targets;
        public IReadOnlyList<AnimalShapesSession.Change> Changes;public int? RevertActor;public BattleMap.ShapeGroupPlan Geometry;
    }
    readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();
    readonly AnimalShapesLayers AnimalShapeLayers=new AnimalShapesLayers(form=>1);
    readonly AnimalShapeCasterTurns animalShapeCasterTurns=new AnimalShapeCasterTurns();
    readonly MonsterActionPolicy monsterActions=new MonsterActionPolicy();
    readonly AnimalShapesLifetime AnimalShapesLifetimeState;
    readonly List<string> history=new List<string>();
    bool rolling,valid=true,targetsValid=true,moonBlocked;string page="battle";long worldRounds=0,terrainTurn=4;int terrainActor=0,installed,grants,events;
    object FriendsIdentity(int actor)=>combat;
    TrainingGame(Vector2Int? monsterCell=null)
    {
        AnimalShapesLifetimeState=new AnimalShapesLifetime(AnimalShapeLayers,FriendsIdentity,(actor,now)=>AnimalShapeLayers.Candidate(actor,combat,now),(a,b,c)=>{},actor=>actor==0?!combat.PlayerDead:combat.Hp>0);
        C(map.Place(true,new Vector2Int(0,0))&&map.Place(false,monsterCell??new Vector2Int(9,9)),"action test deployment");map.Lock();
        map.MovementObserved=(actor,a,b,c,d,e)=>{C(installed>0&&grants>0,"physical profiles and initial HP choice precede native terrain observer");events++;};
    }
    bool ValidatePreparedAnimalShape(PreparedAnimalShape prepared,out string error){error=valid?"":"stale";return valid;}
    bool AnimalInitialGrantAllowed(int actor)=>actor==0?!combat.PlayerDead:combat.Hp>0;
    bool HealingHandsTarget(int actor,out Vector2Int cell,out int spaces,out string name){name=TransitActorName(actor);cell=Vector2Int.zero;spaces=0;return AnimalInitialGrantAllowed(actor)&&map.TryGetShapeBody(actor,out cell,out spaces);}
    bool CanSeeOwnBody()=>targetsValid;bool PlayerSeesMonster=>targetsValid;int VisibilityAt(bool player,Vector2Int cell,int spaces)=>targetsValid?0:2;
    bool MoonbeamShapeBlocked(int actor)=>moonBlocked;
    void ApplyRestoredAnimalBodies(IReadOnlyList<int> actors){C(AnimalShapeLayers.Resolve(0,combat,worldRounds)!=null||!AnimalShapeLayers.CanRevertAll(0,combat,worldRounds),"source already installed/reverted before physical profile adapter");installed++;}
    string TransitActorName(int actor)=>actor==0?"player":"monster";
    IEnumerator GrantPendingAnimalShapesTemporaryHp()
    {
        foreach(int actor in AnimalShapesLifetimeState.PendingActors(worldRounds))
        {
            var offer=AnimalShapesLifetimeState.TakeOffer(actor,worldRounds,name=>name=="Camel"?17:11);
            if(offer==null)continue;combat.ChooseTemporaryHp(actor==0,offer.Amount,true);grants++;AnimalShapesLifetimeState.CompleteOffer(offer,new object(),worldRounds);
        }
        yield break;
    }
    static void C(bool result,string error){if(!result)throw new Exception(error);}
    static void Run(IEnumerator routine){while(routine.MoveNext()){var nested=routine.Current as IEnumerator;if(nested!=null)Run(nested);}}
    bool AnimalShapeVisible(int actor)=>AnimalShapeLayers.Candidate(actor,combat,worldRounds)!=null;
    bool TryPrepareAnimalRevert(int actor,IReadOnlyDictionary<int,Vector2Int> anchors,out PreparedAnimalShape prepared,out string error)
    {error="";prepared=new PreparedAnimalShape{RevertActor=actor,Geometry=Geometry(actor)};return valid;}
    BattleMap.ShapeGroupPlan Geometry(int actor=0)
    {
        BattleMap.ShapeGroupPlan result;C(map.TryFindShapeGroup(new[]{new BattleMap.ShapePlacement(actor,actor==0?map.Player:map.Monster,2,2)},out result),"prepare native body geometry");return result;
    }
    public static void CheckActions()
    {
        var g=new TrainingGame();var begin=new PreparedAnimalShape{Targets=new[]{new AnimalShapesSession.Target(0,g.combat,"Wolf",11)},Geometry=g.Geometry()};
        C(g.AnimalInitialTargetError(-1).Contains("30")&&g.AnimalInitialTargetError(0)=="","native out-of-range target rejected while visible caster can select itself");
        var edge=new TrainingGame(new Vector2Int(6,0));C(edge.AnimalInitialTargetError(-1)=="","initial range includes exactly30 feet");edge.targetsValid=false;C(edge.AnimalInitialTargetError(-1)!="","initial visible-target requirement enforced");edge.targetsValid=true;edge.map.SetActorScene(-1,1);C(edge.AnimalInitialTargetError(-1)!="","other-scene target cannot be selected");
        g.valid=false;Run(g.CommitAnimalBegin(begin,g.combat.TryUseMagicAction));C(g.combat.MagicActionAvailable&&g.AnimalShapesLifetimeState.Casts.Count==0&&g.events==0,"stale preview rejects initial cast before action/source/observers");g.valid=true;
        g.targetsValid=false;Run(g.CommitAnimalBegin(begin,g.combat.TryUseMagicAction));C(g.combat.MagicActionAvailable&&g.installed==0,"invalid initial target spends nothing");g.targetsValid=true;
        Run(g.CommitAnimalBegin(begin,()=>false));C(g.AnimalShapesLifetimeState.Casts.Count==0&&g.events==0,"failed initial payment creates no source or notifications");
        Run(g.CommitAnimalBegin(begin,g.combat.TryUseMagicAction));
        var cast=g.AnimalShapesLifetimeState.Casts[0];var session=cast.Session;var target=session.Find(0,g.combat,0);long expires=session.Expires;
        C(!g.combat.MagicActionAvailable&&g.combat.BonusActionAvailable&&g.installed==1&&g.grants==1&&g.events==1&&g.combat.PlayerTemporaryHp==11&&target.FirstForm=="Wolf","native cast spends exactly one action and grants first HP before one body observation");
        g.combat.EndRound(false);
        var later=new PreparedAnimalShape{Session=session,Changes=new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},Geometry=g.Geometry()};
        Run(g.UseAnimalLater(later));C(g.combat.MagicActionAvailable&&target.Form=="Wolf","initial caster turn cannot spend refreshed action to bypass later-turn restriction");
        g.terrainTurn=5;g.terrainActor=-1;Run(g.UseAnimalLater(later));C(g.combat.MagicActionAvailable&&target.Form=="Wolf","opponent turn cannot change form");
        g.terrainTurn=6;g.terrainActor=0;g.moonBlocked=true;Run(g.UseAnimalLater(later));C(g.combat.MagicActionAvailable&&target.Form=="Wolf","active Moonbeam transformation block rejects later change without spending Magic action");g.moonBlocked=false;Run(g.UseAnimalLater(later));
        C(!g.combat.MagicActionAvailable&&g.combat.BonusActionAvailable&&target.Form=="Camel"&&session.Expires==expires&&target.FirstForm=="Wolf"&&g.grants==1&&g.events==2&&!g.rolling,"later Magic changes only form and operation order without renewing time, HP or first-form record");
        var revert=new PreparedAnimalShape{RevertActor=0,Geometry=g.Geometry()};
        Run(g.UseAnimalRevert(0,revert,()=>false));C(target.Transformed&&g.combat.BonusActionAvailable&&g.events==2,"failed BA payment does not exit form");
        Run(g.UseAnimalRevert(0,revert,g.combat.TryUseBonusAction));
        C(!target.Transformed&&!g.combat.BonusActionAvailable&&session.Active(0)&&session.Expires==expires&&g.grants==1&&g.combat.PlayerTemporaryHp==11&&g.events==3,"one BA exits shape but preserves original link, pool and spell clock");
        g.combat.EndRound(false);g.terrainTurn=8;later.Geometry=g.Geometry();Run(g.UseAnimalLater(later));
        C(target.Transformed&&target.Form=="Camel"&&g.grants==1&&g.AnimalShapesLifetimeState.Casts.Count==1&&g.events==4,"re-entry uses original source and never repeats first temporary HP grant");
        g=new TrainingGame(new Vector2Int(6,0));begin=new PreparedAnimalShape{Targets=new[]{new AnimalShapesSession.Target(-1,g.combat,"Wolf",11)},Geometry=g.Geometry(-1)};
        Run(g.CommitAnimalBegin(begin,g.combat.TryUseMagicAction));session=g.AnimalShapesLifetimeState.Casts[0].Session;target=session.Find(-1,g.combat,0);
        Run(g.TryMonsterAnimalExit());C(target.Transformed&&g.combat.MonsterBonusActionAvailable&&g.combat.MonsterActionAvailable,"default monster policy retains form and both native action budgets");
        g.monsterActions.SetAnimalFormExit(1);g.valid=false;Run(g.TryMonsterAnimalExit());C(target.Transformed&&g.combat.MonsterBonusActionAvailable,"unavailable original landing does not spend monster bonus");g.valid=true;
        Run(g.TryMonsterAnimalExit());C(!target.Transformed&&!g.combat.MonsterBonusActionAvailable&&g.combat.MonsterActionAvailable&&session.Active(0)&&g.grants==1,"configured monster exit uses only bonus action and keeps ordinary priority action, original link and used HP record");
        Console.WriteLine("PASS: actual Animal Shapes initial/later/revert coroutines with native action budgets, atomic source/body ordering, first-HP-before-observer, caster turns, failed payment and unchanged re-entry resources");
        Console.WriteLine("PASS: actual configured monster auto-exit, default keep-form, blocked landing free rejection and native action versus bonus isolation");
    }
}
class AnimalShapeActionsChecks {static void Main(){TrainingGame.CheckActions();}}
