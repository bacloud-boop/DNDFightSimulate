using System;
using UnityEngine;

class ShapeChangeMapChecks
{
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static BattleMap.FormPlacement F(int x,int y,int n,int recovery=1)=>new BattleMap.FormPlacement(V(x,y),n,recovery);
    static void C(bool result,string message){if(!result)throw new Exception(message);}
    static BattleMap Map(Vector2Int player,Vector2Int monster,int playerSize=1,int monsterSize=1)
    {
        var map=new BattleMap();
        C(map.TrySetFootprint(true,playerSize)&&map.TrySetFootprint(false,monsterSize),"set initial bodies");
        C(map.Place(false,monster)&&map.Place(true,player),"place initial bodies");map.Lock();return map;
    }
    static BattleMap.ShapePlacement S(int actor,int x,int y,int size,int recovery=2)=>new BattleMap.ShapePlacement(actor,V(x,y),size,recovery);
    static void GroupChecks()
    {
        var map=Map(V(0,0),V(9,9),2,1);C(map.DeployRescue(V(4,4),1,false),"deploy rescue");
        var a=new SummonedUnit(5,"first",10,10,30,2,1);a.ShapeSizeOverride=3;
        var b=new SummonedUnit(6,"second",10,10,30,2,1);
        C(map.AddSummon(a,V(2,0))&&map.AddSummon(b,V(6,6)),"group followers");
        var group=new[]{S(0,1,0,3),S(-1,8,8,3),S(BattleMap.RescueId,4,4,3),S(5,3,0,2),S(6,6,6,3)};
        int events=0,payments=0;bool installed=false,complete=true;
        map.MovementObserved=(id,from,to,oldSize,newSize,forced)=>{events++;complete&=installed&&map.Player==V(1,0)&&map.Monster==V(8,8)&&map.RescueSpaces==2&&a.Spaces==1&&b.Spaces==2;};
        C(map.CanTransformGroup(group)&&map.Player==V(0,0)&&map.Monster==V(9,9)&&map.RescueSpaces==1&&a.ShapeSizeOverride==3&&!b.ShapeSizeOverride.HasValue&&events==0,"all actor previews restore complete original layouts/overrides and emit no observers");
        C(!map.TransformGroup(new[]{group[0],S(6,9,9,3)},()=>{payments++;return true;})&&payments==0&&a.Spaces==2&&b.Spaces==1,"bad final member is free and atomic");
        C(!map.CanTransformGroup(new[]{group[0],group[0]})&&!map.CanTransformGroup(new BattleMap.ShapePlacement[]{null}),"duplicate/missing members rejected");
        C(!map.TransformGroup(group,()=>{payments++;return false;},()=>installed=true)&&payments==1&&!installed&&events==0&&map.Player==V(0,0)&&map.MonsterSpaces==1&&map.RescueSpaces==1&&a.ShapeSizeOverride==3&&!b.ShapeSizeOverride.HasValue,"failed payment restores group and never installs forms");
        var combat=new CombatState();C(map.TransformGroup(group,combat.TryUseMagicAction,()=>installed=true)&&!combat.MagicActionAvailable&&events==5&&complete,"one native action installs every form before complete-layout movement observers");

        map=Map(V(8,8),V(9,9));a=new SummonedUnit(5,"large root",10,10,30,5,1);a.ShapeSizeOverride=0;C(map.AddSummon(a,V(0,0)),"tiny current unit");
        C(map.TransformGroup(new[]{S(5,0,0,0,5)},()=>true),"reserve original gargantuan summon body");
        C(!map.CanTeleportPlayer(V(3,0),100)&&!map.CanDeployRescue(V(2,0),1,false)&&!map.AddSummon(new SummonedUnit(6,"blocker",10,10,30,2,1),V(2,0)),"player/rescue/summon placement preserves auxiliary restoration");
        C(map.TeleportSummon(5,V(9,0),100)&&map.CanTeleportPlayer(V(1,0),100)&&!map.CanTeleportPlayer(V(7,0),100),"summon teleport carries restoration constraint to new location");
        map.RemoveSummon(5);C(map.CanTeleportPlayer(V(7,0),100),"removed summon releases its reservation");

        map=Map(V(8,8),V(9,9));C(map.DeployRescue(V(0,0),1,false)&&map.TransformGroup(new[]{S(BattleMap.RescueId,0,0,0,3)},()=>true),"rescue shape/root");
        C(!map.CanTeleportPlayer(V(1,0),100)&&map.MoveRescue(V(9,0),cost=>true)&&map.CanTeleportPlayer(V(1,0),100)&&!map.CanTeleportPlayer(V(8,0),100),"rescue movement follows its own original-body reservation");
        C(map.RemoveRescue()&&map.CanTeleportPlayer(V(8,0),100),"rescue departure releases reservation");

        map=Map(V(8,8),V(9,9));var cargo=map.Remains.Add(0,4,4,1,"dragged body",new BodyWeight(50),0,false);
        C(map.DeployRescue(V(3,4),1,false)&&map.AttachRescueRemains(cargo.Id,true),"dragging before shape change");payments=0;
        C(!map.TransformGroup(new[]{S(BattleMap.RescueId,3,3,3)},()=>{payments++;return true;})&&payments==0&&map.RescuePosition.Value==V(3,4)&&cargo.X==4&&cargo.Y==4&&map.RescueCargoId==cargo.Id,"carrier growth cannot overlap dragged body; complete cargo layout rolls back before payment");
        map.ShapeCurrentCarryProfile=id=>new ShapeCarryProfile(10,2,new BodyWeight(50));C(map.CanTransformGroup(new[]{new BattleMap.ShapePlacement(BattleMap.RescueId,V(3,4),0,2,new ShapeCarryProfile(10,0,new BodyWeight(5)))}),"legal carried relationship remains available");

        map=Map(V(0,0),V(9,9));a=new SummonedUnit(5,"mount",10,10,30,3,1);C(map.AddSummon(a,V(1,0))&&map.MountSummon(5),"mount before transformation");
        map.CreatureSizeIndex=id=>id==0?1:3;
        var mountedGroup=new[]{S(0,1,0,1,1),S(5,1,0,2,3)};
        C(map.CanTransformGroup(mountedGroup)&&map.Riding&&a.Size==3,"mounted preview rollback");
        C(map.TransformGroup(mountedGroup,()=>true)&&map.Riding&&a.Size==2&&map.Player==V(a.X,a.Y),"Small rider stays on Medium mount despite both occupying one cell");
        int budget=map.MovementRemaining;C(map.TransformGroup(new[]{S(5,a.X,a.Y,1,3)},()=>true)&&!map.Riding&&map.Player!=V(a.X,a.Y)&&map.MovementRemaining==budget,"same-size rider/mount immediately forces nearest legal dismount without movement cost");

        map=Map(V(4,5),V(9,9));a=new SummonedUnit(5,"future smaller mount",10,10,30,2,1);a.ShapeSizeOverride=3;C(map.AddSummon(a,V(5,5))&&map.MountSummon(5),"mounted larger temporary form");
        int next=100;for(int y=0;y<10;y++)for(int x=0;x<10;x++){if(x>=5&&x<7&&y>=5&&y<7||x==9&&y==9)continue;C(map.AddSummon(new SummonedUnit(next++,"fill",1,10,0,2,1),V(x,y)),"fill map around mount");}
        C(map.TransformGroup(new[]{S(5,5,5,3,2)},()=>true)&&map.Riding,"joint future recovery reserves rider and smaller mount within old shared footprint even on full map");
        C(map.TransformGroup(new[]{S(5,5,5,2,2)},()=>true)&&!map.Riding&&!BattleMap.Overlap(map.Player,1,V(a.X,a.Y),a.Spaces),"actual smaller mount restores and dismounts rider into vacated legal space");
        Console.WriteLine("PASS: all-actor atomic shape geometry, original recovery constraints, source-before-observer commit, precision mounted sizes and full-map future dismount");
    }
    static void CarryShapeChecks()
    {
        var map=Map(V(8,8),V(3,3));C(map.DeployRescue(V(3,4),1,false)&&map.AttachRescueCorpse(false,false),"shoulder living target geometry");
        map.ShapeCurrentCarryProfile=id=>id==BattleMap.RescueId?new ShapeCarryProfile(3,2,new BodyWeight(150)):new ShapeCarryProfile(10,2,new BodyWeight(20));
        var overweight=new BattleMap.ShapePlacement(-1,V(3,4),3,2,new ShapeCarryProfile(10,3,new BodyWeight(46)));
        int paid=0,installed=0,observed=0;map.MovementObserved=(a,b,c,d,e,f)=>observed++;
        C(!map.TransformGroup(new[]{S(0,8,8,0),overweight},()=>{paid++;return true;},()=>installed++)&&paid==0&&installed==0&&observed==0&&map.PlayerSpaces==1&&map.MonsterSpaces==1&&map.RescueCargoId==-1&&map.ShapeLoadError.Contains("先放下"),"overweight carried target blocks complete batch before action/source/geometry mutation");
        C(!map.CanTransformGroup(new[]{S(-1,3,4,3)})&&map.ShapeLoadError!="","missing prospective weight fails closed");
        var unknown=new BattleMap.ShapePlacement(-1,V(3,4),3,2,new ShapeCarryProfile(10,3,new BodyWeight(null)));
        C(!map.CanTransformGroup(new[]{unknown}),"unknown new body mass cannot bypass carrying validation");
        var stronger=new BattleMap.ShapePlacement(BattleMap.RescueId,V(3,4),2,2,new ShapeCarryProfile(4,2,new BodyWeight(150)));
        C(map.CanTransformGroup(new[]{overweight,stronger})&&map.MonsterSpaces==1,"simultaneous carrier/target transformations use both prospective profiles instead of old strength");
        long committed=0;map.ShapeCargoWeightCommitted=(id,ounces)=>{C(id==-1,"correct cargo");committed=ounces;};
        var fits=new BattleMap.ShapePlacement(-1,V(3,4),3,2,new ShapeCarryProfile(10,3,new BodyWeight(45)));
        C(map.CanTransformGroup(new[]{fits})&&map.MonsterSpaces==1&&committed==0,"exact capacity preview preserves original body/load");
        C(!map.TransformGroup(new[]{fits},()=>false)&&committed==0&&map.MonsterSpaces==1,"failed payment does not refresh cargo weight");
        var combat=new CombatState();C(map.TransformGroup(new[]{fits},combat.TryUseMagicAction,()=>installed++)&&!combat.MagicActionAvailable&&map.MonsterSpaces==2&&map.OccupiedSpaces(false)==0&&map.RescueCargoId==-1&&committed==45*16,"fitting target transforms while remaining carried with zero ground occupancy and updated load");
        var carrier=new ShapeCarryProfile(3,2,new BodyWeight(150,1));
        C(!carrier.CanHold(new ShapeCarryProfile(10,2,new BodyWeight(45)),false),"carrier equipment reduces shoulder capacity");
        C(carrier.CanHold(new ShapeCarryProfile(10,2,new BodyWeight(90)),true)&&!carrier.CanHold(new ShapeCarryProfile(10,2,new BodyWeight(91)),true),"dragging uses its own doubled capacity");
        C(new ShapeCarryProfile(3,0,new BodyWeight(1)).CanHold(new ShapeCarryProfile(10,2,new BodyWeight(23),360),false)&&!new ShapeCarryProfile(3,0,new BodyWeight(1)).CanHold(new ShapeCarryProfile(10,2,new BodyWeight(23),361),false),"ounce precision preserves Tiny half-pound boundary");
        map=Map(V(8,8),V(3,3));C(map.DeployRescue(V(3,4),1,false)&&map.AttachRescueCorpse(false,true),"dragging target");map.ShapeCurrentCarryProfile=id=>new ShapeCarryProfile(3,2,new BodyWeight(20));
        var dragTooHeavy=new BattleMap.ShapePlacement(-1,V(3,3),2,2,new ShapeCarryProfile(10,2,new BodyWeight(91)));
        C(!map.TransformGroup(new[]{dragTooHeavy},()=>{paid++;return true;})&&paid==0&&map.RescueCargoDragging&&map.Monster==V(3,3),"overweight dragging preserves target/carrier relationship and action");
        var original=new BodyWeight(45);var snap=new ShapeCarryProfile(10,2,original);original.TryApply("999","0");
        C(new ShapeCarryProfile(3,2,new BodyWeight(150)).CanHold(snap,false),"weight snapshots cannot change under preflight");
        Console.WriteLine("PASS: whole-batch carrying preflight, held target geometry, known/unknown mass, exact ounce limits, equipment/dragging and atomic load updates");
    }
    static void HeldRecoveryChecks()
    {
        var map=Map(V(8,8),V(0,2));C(map.DeployRescue(V(0,1),1,false)&&map.AttachRescueCorpse(false,false),"held recovery setup");
        var carrier=new ShapeCarryProfile(3,2,new BodyWeight(150));
        map.ShapeCurrentCarryProfile=id=>carrier;
        map.CarriedActorNeedsGroundOnRestore=id=>map.HasShapeRecoveryProfile(id)&&!carrier.CanHold(map.ShapeRecoveryCarryProfile(id),false);
        var root=new ShapeCarryProfile(10,5,new BodyWeight(300));
        var change=new BattleMap.ShapePlacement(-1,V(0,1),0,5,new ShapeCarryProfile(10,0,new BodyWeight(20)),root);
        int paid=0,released=0;bool installed=false;
        C(map.CanTransformGroup(new[]{change})&&!map.HasShapeRecoveryProfile(-1),"preview of mandatory drop reservation rolls back future profile");
        C(map.TransformGroup(new[]{change},()=>{paid++;return true;})&&paid==1&&map.IsCarried(false),"light current form remains carried with heavy restoration reserved");
        map.ShapeCargoReleased=id=>{C(id==-1,"correct released actor");released++;};
        map.MovementObserved=(id,from,to,a,b,forced)=>{C(installed&&released==1&&forced&&b==4,"source/load state restored before body observers");};
        C(map.RestoreCarriedRecoveryBody(-1,()=>installed=true)&&paid==1&&!map.RescueCargoId.HasValue&&map.MonsterSpaces==4&&released==1&&!map.HasShapeRecoveryProfile(-1),"mandatory restoration drops original body without another action");
        C(!BattleMap.Overlap(map.Monster,4,map.RescuePosition.Value,map.RescueSpaces)&&!BattleMap.Overlap(map.Monster,4,map.Player,map.PlayerSpaces),"reserved original footprint is fully legal");
        C(!map.RestoreCarriedRecoveryBody(-1)&&released==1,"restoration cannot duplicate release");

        map=Map(V(8,8),V(0,2));C(map.DeployRescue(V(0,1),1,false)&&map.AttachRescueCorpse(false,false),"blocked map setup");
        int next=100;for(int y=0;y<10;y++)for(int x=0;x<10;x++){if(x==8&&y==8||x==9&&y==9||x==0&&y==1)continue;C(map.AddSummon(new SummonedUnit(next++,"block",1,10,0,2,1),V(x,y)),"fill free cells");}
        map.ShapeCurrentCarryProfile=id=>carrier;map.CarriedActorNeedsGroundOnRestore=id=>map.HasShapeRecoveryProfile(id);
        paid=0;C(!map.TransformGroup(new[]{change},()=>{paid++;return true;})&&paid==0&&map.IsCarried(false)&&map.MonsterSpaces==1&&!map.HasShapeRecoveryProfile(-1),"no future full-body landing rejects initial batch before payment and restores metadata");
        map=Map(V(8,8),V(1,0));C(map.DeployRescue(V(0,0),1,false)&&map.AttachRescueCorpse(false,true),"dragging recovery setup");
        map.ShapeCurrentCarryProfile=id=>carrier;map.CarriedActorNeedsGroundOnRestore=id=>map.HasShapeRecoveryProfile(id)&&!carrier.CanHold(map.ShapeRecoveryCarryProfile(id),true);
        change=new BattleMap.ShapePlacement(-1,V(1,0),0,3,new ShapeCarryProfile(10,0,new BodyWeight(20)),root);
        C(map.TransformGroup(new[]{change},()=>true),"dragged form reserves original ground body");
        int oldExtent=-1;map.MovementObserved=(id,from,to,a,b,forced)=>oldExtent=a;
        C(map.RestoreCarriedRecoveryBody(-1)&&!map.RescueCargoId.HasValue&&map.MonsterSpaces==2&&oldExtent==1,"overweight original dragged body restores and detaches with correct old ground footprint");
        Console.WriteLine("PASS: carried original-body landing reservation, full-map atomic rejection and mandatory no-action restoration/release");
    }
    static void DeferredShapeChecks()
    {
        var map=Map(V(0,0),V(9,9));var combat=new CombatState();int hp=combat.PlayerHp,events=0;bool installed=false;
        map.MovementObserved=(id,from,to,a,b,forced)=>{C(installed&&combat.PlayerTemporaryHp==11,"form and initial HP installed before terrain observer");events++;combat.ApplyPlayerDamage(7);};
        BattleMap.ShapeNotificationBatch batch;
        C(map.TransformGroupDeferred(new[]{S(0,0,0,3)},combat.TryUseMagicAction,()=>installed=true,out batch)&&batch!=null&&events==0&&map.PlayerSpaces==2&&!combat.MagicActionAvailable,"deferred transaction commits form/action without entry damage");
        C(!map.CanTransformGroup(new[]{S(0,0,0,3)}),"second shape transaction waits for first HP/observer sequence");
        C(!map.CanTransformAt(true,2,V(0,0),1)&&!map.CanResizePlayerAt(1,V(0,0))&&!map.CanTeleportPlayer(V(4,0),100),"legacy transforms and voluntary movement wait until HP choice finishes");
        combat.ChooseTemporaryHp(true,11,true);
        C(batch.Dispatch()&&events==1&&combat.PlayerHp==hp&&combat.PlayerTemporaryHp==4,"entry damage consumes newly granted HP before actual HP");
        C(!batch.Dispatch()&&events==1,"observers dispatched exactly once");
        map=Map(V(0,0),V(9,9));events=0;map.MovementObserved=(a,b,c,d,e,f)=>events++;
        C(map.TransformGroupDeferred(new[]{S(0,0,0,3)},()=>true,null,out batch),"defer before reset");
        map.Unlock();C(!batch.Dispatch()&&events==0,"reset invalidates stale deferred observers");
        map=Map(V(0,0),V(9,9));C(!map.TransformGroupDeferred(new[]{S(0,0,0,3)},()=>false,null,out batch)&&batch==null&&map.PlayerSpaces==1,"failed payment creates no notification token or body mutation");
        Console.WriteLine("PASS: native deferred shape observers, first-HP-before-terrain damage, one action, duplicate/reset protection and failed-payment rollback");
    }
    static void CastTransactionChecks()
    {
        var map=Map(V(0,0),V(9,9));var combat=new CombatState();var layers=new AnimalShapesLayers(form=>form=="Camel"?1:-1);
        var life=new AnimalShapesLifetime(layers,id=>combat,(id,now)=>layers.Candidate(id,combat,now),(a,b,c)=>{},id=>!combat.PlayerDead);
        var targets=new System.Collections.Generic.List<AnimalShapesSession.Target>{new AnimalShapesSession.Target(0,combat,"Camel",17)};
        var bodies=new System.Collections.Generic.List<BattleMap.ShapePlacement>{S(0,0,0,3)};
        AnimalShapesLifetime.Casting cast;BattleMap.ShapeNotificationBatch notices;int applied=0;
        C(!AnimalShapesTransaction.TryBegin(life,map,targets,bodies,0,(a,b)=>false,combat.TryUseMagicAction,s=>applied++,out cast,out notices)&&combat.MagicActionAvailable&&life.Casts.Count==0&&cast==null&&notices==null,"invalid prepared profiles spend no action and register no source");
        C(!AnimalShapesTransaction.TryBegin(life,map,targets,new[]{S(0,9,9,3)},0,(a,b)=>true,combat.TryUseMagicAction,s=>applied++,out cast,out notices)&&combat.MagicActionAvailable&&life.Casts.Count==0,"geometry failure cannot leave an active casting");
        C(!AnimalShapesTransaction.TryBegin(life,map,targets,bodies,0,(a,b)=>true,()=>false,s=>applied++,out cast,out notices)&&applied==0&&map.PlayerSpaces==1,"action failure cannot install source/profile/body");
        int events=0;map.MovementObserved=(a,b,c,d,e,f)=>{events++;C(applied==1&&layers.Resolve(0,combat,0)!=null&&combat.PlayerTemporaryHp==17,"source/profile/HP precede observers");};
        C(AnimalShapesTransaction.TryBegin(life,map,targets,bodies,0,(a,b)=>true,()=>{targets.Clear();bodies.Clear();return combat.TryUseMagicAction();},s=>applied++,out cast,out notices)&&cast!=null&&notices!=null&&!combat.MagicActionAvailable&&events==0&&life.Casts.Count==1,"immutable snapshot commits source/body once despite mutable caller collections");
        var offer=life.TakeOffer(0,0,n=>17);C(offer!=null&&offer.Amount==17,"committed source is eligible for first HP");combat.ChooseTemporaryHp(true,17,true);life.CompleteOffer(offer,null,0);
        C(notices.Dispatch()&&events==1&&map.PlayerSpaces==2&&cast.Targets.Count==1,"explicit HP then dispatch completes the prepared cast transaction");
        Console.WriteLine("PASS: native prepared cast transaction, target/profile/geometry/action rejection, immutable inputs, source/body atomicity and HP-before-observer sequencing");
    }
    static void LaterTransactionChecks()
    {
        var map=Map(V(0,0),V(9,9));var combat=new CombatState();int releases=0,profiles=0,events=0;
        var layers=new AnimalShapesLayers(form=>form=="Wolf"?2:form=="Camel"?1:-1);
        var life=new AnimalShapesLifetime(layers,id=>combat,(id,now)=>layers.Candidate(id,combat,now),(a,b,c)=>releases++,id=>!combat.PlayerDead);
        var source=new AnimalShapesSession();C(source.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11)},0)&&life.Register(source,0)!=null,"existing source ready");
        var offer=life.TakeOffer(0,0,n=>11);combat.ChooseTemporaryHp(true,11,true);C(life.CompleteOffer(offer,new object(),0),"first HP lease registered");
        long originalExpiry=source.Expires,oldOrder=source.Find(0,combat,0).AppliedOrder;
        var changes=new System.Collections.Generic.List<AnimalShapesSession.Change>{new AnimalShapesSession.Change(0,combat,"Camel",true)};
        var bodies=new System.Collections.Generic.List<BattleMap.ShapePlacement>{S(0,0,0,3)};
        BattleMap.ShapeNotificationBatch notices;
        C(!AnimalShapesTransaction.TryTransform(life,source,map,new[]{new AnimalShapesSession.Change(0,combat,"Camel",false)},bodies,1,(a,b)=>true,combat.TryUseMagicAction,()=>profiles++,out notices)&&combat.MagicActionAvailable,"unwilling later target rejects before native action");
        C(!AnimalShapesTransaction.TryTransform(life,source,map,new[]{new AnimalShapesSession.Change(0,new object(),"Camel",true)},bodies,1,(a,b)=>true,combat.TryUseMagicAction,()=>profiles++,out notices)&&combat.MagicActionAvailable,"stale actor identity rejects later transformation");
        C(!AnimalShapesTransaction.TryTransform(life,source,map,new[]{new AnimalShapesSession.Change(0,combat,"missing",true)},bodies,1,(a,b)=>true,combat.TryUseMagicAction,()=>profiles++,out notices)&&combat.MagicActionAvailable,"unsupported form rejected without changing source");
        C(!AnimalShapesTransaction.TryTransform(life,source,map,changes,bodies,1,(a,b)=>false,combat.TryUseMagicAction,()=>profiles++,out notices)&&combat.MagicActionAvailable,"later profile validation free");
        C(!AnimalShapesTransaction.TryTransform(life,source,map,changes,new[]{S(0,9,9,3)},1,(a,b)=>true,combat.TryUseMagicAction,()=>profiles++,out notices)&&combat.MagicActionAvailable,"later invalid geometry free");
        C(!AnimalShapesTransaction.TryTransform(life,source,map,changes,bodies,1,(a,b)=>true,()=>false,()=>profiles++,out notices)&&profiles==0&&map.PlayerSpaces==1&&source.Find(0,combat,1).AppliedOrder==oldOrder,"failed payment preserves body/profile/source ordering");
        map.MovementObserved=(a,b,c,d,e,f)=>events++;
        C(AnimalShapesTransaction.TryTransform(life,source,map,changes,bodies,1,(a,b)=>true,()=>{changes.Clear();bodies.Clear();return combat.TryUseMagicAction();},()=>profiles++,out notices)&&profiles==1&&events==0&&!combat.MagicActionAvailable&&map.PlayerSpaces==2,"one later Magic action atomically updates immutable batch before observers");
        var target=source.Find(0,combat,1);
        C(target.Form=="Camel"&&target.AppliedOrder>oldOrder&&source.Expires==originalExpiry&&source.Started==0&&target.FirstForm=="Wolf"&&target.InitialGrantOffered&&combat.PlayerTemporaryHp==11&&life.PendingActors(1).Count==0,"retransformation preserves cast age/expiry and first HP history without refresh");
        C(notices.Dispatch()&&events==1,"later notifications delivered once");
        var other=new AnimalShapesSession();C(other.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11)},1)&&life.Register(other,1)!=null,"second same-name source linked");
        C(!AnimalShapesTransaction.TryRevert(layers,map,0,combat,S(0,0,0,2),1,()=>false,combat.TryUseBonusAction,()=>profiles++,out notices)&&combat.BonusActionAvailable,"invalid restoration profile does not spend BA");
        C(!AnimalShapesTransaction.TryRevert(layers,map,0,combat,S(0,9,9,2),1,()=>true,combat.TryUseBonusAction,()=>profiles++,out notices)&&combat.BonusActionAvailable,"blocked restoration geometry is free");
        C(!AnimalShapesTransaction.TryRevert(layers,map,0,combat,S(0,0,0,2),1,()=>true,()=>false,()=>profiles++,out notices)&&layers.CanRevertAll(0,combat,1),"failed BA payment leaves all sources transformed");
        C(AnimalShapesTransaction.TryRevert(layers,map,0,combat,S(0,0,0,2),1,()=>true,combat.TryUseBonusAction,()=>profiles++,out notices)&&!combat.BonusActionAvailable&&!layers.CanRevertAll(0,combat,1)&&profiles==2&&events==1,"one BA exits every same-name form before deferred observers");
        C(life.Casts.Count==2&&source.Expires==originalExpiry&&other.Expires==1+AnimalShapesSession.Duration&&combat.PlayerTemporaryHp==11&&releases==0&&target.InitialGrantOffered&&!other.Find(0,combat,1).InitialGrantOffered,"reversion keeps links, independent clocks, HP leases and unused grant eligibility");
        C(notices.Dispatch()&&events==2,"restoration notifications delivered once");
        combat.EndRound(false);
        C(AnimalShapesTransaction.TryTransform(life,source,map,new[]{new AnimalShapesSession.Change(0,combat,"Camel",true)},new[]{S(0,0,0,3)},2,(a,b)=>true,combat.TryUseMagicAction,()=>profiles++,out notices)&&notices.Dispatch()&&target.Form=="Camel"&&target.Transformed&&source.Expires==originalExpiry&&life.PendingActors(2).Count==0,"linked original source can re-enter without renewing time or HP");
        source.Clear();combat.EndRound(false);
        C(!AnimalShapesTransaction.TryTransform(life,source,map,new[]{new AnimalShapesSession.Change(0,combat,"Wolf",true)},new[]{S(0,0,0,2)},3,(a,b)=>true,combat.TryUseMagicAction,()=>profiles++,out notices)&&combat.MagicActionAvailable,"cleared generation cannot reuse old registered cast");
        Console.WriteLine("PASS: native later-transform/revert transactions, exact action/BA budgets, source generations, immutable snapshots, all-source reversion and unchanged clocks/first-HP leases");
    }
    static void SummonPhysicalOverrides()
    {
        var unit=new SummonedUnit(8,"profile",30,12,30,2,2);int enchanted=15;int? armor=null,speed=null,swim=null,attacks=null;
        unit.BaseArmorOverride=()=>enchanted;unit.WardBonus=()=>2;
        unit.FormArmorOverride=()=>armor;unit.FormSpeedOverride=()=>speed;unit.FormSwimSpeedOverride=()=>swim;unit.FormAttacksPerActionOverride=()=>attacks;
        C(unit.Armor==17&&unit.Speed==30&&unit.SwimSpeed==0,"null body overlay preserves native summon/enchantment/ward profile");
        C(unit.BeginTurn(1)&&unit.SpendMovement(10),"spend movement before shape");
        armor=10;speed=50;swim=20;enchanted=18;attacks=1;
        C(unit.Armor==12&&unit.Speed==50&&unit.SwimSpeed==20&&unit.BaseSpeed==30&&unit.BaseSwimSpeed==0,"shape replaces native armor/walk/swim while independent ward applies once and original profile stays immutable");
        C(unit.MovementRemaining==40&&unit.Hp==30&&unit.ActionAvailable,"changing form preserves spent movement, HP and action resources");
        unit.SpeedTransform=n=>n/2;C(unit.EffectiveSpeed==25&&unit.MovementRemaining==15,"ongoing speed transform applies after new form base without refreshing movement");
        C(unit.BaseAttacksPerAction==2&&unit.AttacksPerAction==1&&unit.Attack()&&!unit.Attack(),"natural basic attack consumes one action without borrowing other attack resources");
        armor=speed=swim=attacks=null;
        C(unit.AttacksPerAction==2&&unit.Armor==20&&unit.Speed==30&&unit.SwimSpeed==0&&unit.MovementRemaining==5,"ending form dynamically restores current native enchantment and base speeds with expenditure preserved");
        Console.WriteLine("PASS: native summon body overlays, original/enchantment restoration, separate ward and speed modifiers, swim and spent-resource preservation");
    }
    static void SummonReplacedDefenses()
    {
        var unit=new SummonedUnit(8,"defenses",100,10,30,2,1);bool shaped=false;
        unit.FormStatisticsReplaced=()=>shaped;unit.FormDamageResistance=t=>shaped&&t==9;
        unit.IntrinsicImmunity=t=>t==9;unit.IntrinsicVulnerability=t=>t==0;
        unit.CharmImmune=unit.FearImmune=unit.ParalysisImmune=unit.PoisonImmune=true;
        C(unit.IsDamageImmune(9)&&unit.IsDamageVulnerable(0)&&unit.Damage(8,9)==0&&unit.Damage(3,0)==6,"original intrinsic immunity/vulnerability active");
        shaped=true;
        C(!unit.CharmImmune&&!unit.FearImmune&&!unit.ParalysisImmune&&!unit.PoisonImmune&&!unit.IsDamageImmune(9)&&!unit.IsDamageVulnerable(0),"replaced stat block suppresses original condition and damage defenses without deleting them");
        C(unit.Damage(8,9)==4&&unit.Damage(3,0)==3,"new beast poison resistance applies while old immunity/vulnerability do not");
        unit.WardBonus=()=>1;C(unit.Damage(8,2)==4,"ongoing magical ward remains alongside beast stat block");
        shaped=false;C(unit.CharmImmune&&unit.FearImmune&&unit.ParalysisImmune&&unit.PoisonImmune&&unit.IsDamageImmune(9)&&unit.IsDamageVulnerable(0)&&unit.Damage(8,9)==0,"reversion restores original defenses and keeps active spell ward");
        unit=new SummonedUnit(9,"fortitude",10,10,30,2,1);int guards=0;unit.LethalGuard=(d,t,c)=>{guards++;return true;};unit.FormStatisticsReplaced=()=>true;
        unit.Damage(20,0);C(!unit.Alive&&guards==0,"replaced intrinsic lethal trait cannot preserve transformed summon");
        unit=new SummonedUnit(10,"native fortitude",10,10,30,2,1);unit.LethalGuard=(d,t,c)=>{guards++;return true;};unit.Damage(20,0);C(unit.Hp==1&&guards==1,"ordinary intrinsic lethal guard remains unchanged");
        Console.WriteLine("PASS: native replaced intrinsic defenses and lethal trait, beast resistance, separate spell wards and restoration");
    }
    static void DeadLaterTargetChecks()
    {
        var map=Map(V(0,0),V(9,9));var combat=new CombatState();int profiles=0,events=0,validations=0,released=0;
        var layers=new AnimalShapesLayers(form=>form=="Wolf"?2:form=="Camel"?1:-1);
        var life=new AnimalShapesLifetime(layers,id=>combat,(id,now)=>layers.Candidate(id,combat,now),(a,b,c)=>released++,id=>id==0?!combat.PlayerDead:id==-1&&combat.Hp>0);
        var source=new AnimalShapesSession();C(source.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11),new AnimalShapesSession.Target(-1,combat,"Wolf",11)},0)&&life.Register(source,0)!=null,"multi-target life fixture");
        var offer=life.TakeOffer(-1,0,n=>11);combat.ChooseTemporaryHp(false,11,true);C(life.CompleteOffer(offer,new object(),0),"monster first HP completed before death");
        long order=source.Find(0,combat,0).AppliedOrder,expires=source.Expires;combat.KillMonster();combat.Aftermath=true;
        var changes=new[]{new AnimalShapesSession.Change(0,combat,"Camel",true),new AnimalShapesSession.Change(-1,combat,"Camel",true)};
        map.MovementObserved=(a,b,c,d,e,f)=>events++;BattleMap.ShapeNotificationBatch notices;
        C(!AnimalShapesTransaction.TryTransform(life,source,map,changes,new[]{S(0,0,0,3),S(-1,8,8,3)},1,(a,b)=>{validations++;return true;},combat.TryUseAftermathMagicAction,()=>profiles++,out notices),"dead member rejects whole later transformation");
        C(combat.AftermathMagicActionAvailable&&validations==0&&profiles==0&&events==0&&notices==null&&map.PlayerSpaces==1&&map.MonsterSpaces==1,"dead-target rejection happens before profile/map/action commit and observers");
        C(source.Find(0,combat,1).AppliedOrder==order&&source.Find(-1,combat,1).AppliedOrder==order&&source.Find(0,combat,1).Form=="Wolf"&&source.Find(-1,combat,1).Form=="Wolf"&&source.Expires==expires&&released==0,"death neither changes corpse form/link/clock nor consumes live member's pending transformation");
        C(AnimalShapesTransaction.TryTransform(life,source,map,new[]{changes[0]},new[]{S(0,0,0,3)},1,(a,b)=>true,combat.TryUseAftermathMagicAction,()=>profiles++,out notices)&&notices.Dispatch()&&source.Find(-1,combat,1).Form=="Wolf"&&combat.Hp==0,"omitting dead target allows other linked living target to transform");
        combat.EndRound(false);C(combat.Revive(false,1,false),"native monster revival");
        C(AnimalShapesTransaction.TryTransform(life,source,map,new[]{changes[1]},new[]{S(-1,8,8,3)},2,(a,b)=>true,combat.TryUseAftermathMagicAction,()=>profiles++,out notices)&&notices.Dispatch(),"revived target can rejoin original source's later transformation");
        C(source.Find(-1,combat,2).Form=="Camel"&&source.Expires==expires&&source.Find(-1,combat,2).InitialGrantOffered&&life.TakeOffer(-1,2,n=>17)==null&&combat.Hp==1&&combat.MonsterTemporaryHp==0,"revival/retransform does not renew duration, completed first HP or real HP");
        combat.ApplyPlayerDamage(combat.PlayerHp);C(combat.PlayerHp==0&&!combat.PlayerDead&&life.CanTransform(source,new[]{changes[0]},2),"living downed target is distinguished from a dead target");
        combat.KillPlayer();C(!life.CanTransform(source,new[]{changes[0]},2)&&source.Find(0,combat,2).Form=="Camel","dead player also retains body but cannot be retransformed");
        Console.WriteLine("PASS: confirmed dead-target whole-batch rejection, no payment/mutation, live subset, native revival eligibility, unchanged first HP/clocks and downed-versus-dead distinction");
    }
    static void RecoverySizeAlternatives()
    {
        var map=Map(V(1,3),V(9,9),2,1);var mount=new SummonedUnit(5,"huge mount",30,12,30,4,1);
        C(map.AddSummon(mount,V(3,3))&&map.MountSummon(5),"Large rider on Huge mount");
        var original=new ShapeCarryProfile(10,3,new BodyWeight(150));
        C(map.TransformGroup(new[]{new BattleMap.ShapePlacement(0,V(3,3),3,3,original,original)},()=>true),"rider original profile reserved");
        SummonedUnit mover=null;int removeId=0,next=100;
        for(int y=0;y<10;y++)for(int x=0;x<10;x++)
        {
            if(x>=3&&x<6&&y>=3&&y<6||x==9&&y==9)continue;
            var unit=new SummonedUnit(next++,"fill",1,10,x==0&&y==0?30:0,2,1);
            C(map.AddSummon(unit,V(x,y)),"fill outside shared Huge footprint");if(x==0&&y==0)mover=unit;if(x==0&&y==1)removeId=unit.Id;
        }
        for(int rider=0;rider<8;rider++)for(int futureMount=0;futureMount<16;futureMount++)
        {
            int rMask=(1<<3)|rider,mMask=(1<<4)|futureMount;
            bool exhaustive=map.CheckEveryMountedRecoveryPair(rMask,mMask);
            bool planned=map.CanTransformGroup(new[]{new BattleMap.ShapePlacement(0,V(3,3),3,3,original,original,rMask),new BattleMap.ShapePlacement(5,V(3,3),4,4,null,null,mMask)});
            C(planned==exhaustive,"optimized size scenarios agree with every actual rider/mount size pair on dense map");
        }
        int mask=(1<<1)|(1<<4),payments=0,events=0;map.MovementObserved=(a,b,c,d,e,f)=>events++;
        var valid=new[]{new BattleMap.ShapePlacement(5,V(3,3),4,4,null,null,mask)};
        C(map.CanTransformGroup(valid)&&!map.HasShapeRecoveryProfile(5)&&map.Riding&&events==0,"separate huge-mounted and small-mount/Large-ground-rider scenarios preview on full map without reserving impossible huge-plus-ground-Large combination");
        C(!map.TransformGroup(valid,()=>{payments++;return false;})&&payments==1&&!map.HasShapeRecoveryProfile(5)&&map.Riding&&events==0,"failed payment restores alternative-size metadata and original rider profile");
        C(map.TransformGroup(valid,()=>true)&&map.Riding&&events==1,"valid alternative recovery bodies commit without dismounting current compatible pair");
        var invalid=new[]{new BattleMap.ShapePlacement(5,V(3,3),4,4,null,null,mask|(1<<3))};
        C(!map.TransformGroup(invalid,()=>{payments++;return true;})&&payments==1&&map.Riding&&events==1,"intermediate Large mount requires two separate 2x2 bodies, impossible inside 3x3; reject free rather than checking only minimum/maximum");
        map.RemoveSummon(removeId);bool changed;mover.ReceiveVerbalOrders(SummonCommand.AssistCombat,out changed);
        C(mover.BeginTurn(1)&&map.MoveSummon(mover.Id,V(0,1)),"failed alternative preview cannot poison valid recovery masks and block unrelated movement");
        C(!map.TrySetRecoverySize(true,4)&&object.ReferenceEquals(map.ShapeRecoveryCarryProfile(0),original),"failed legacy root update preserves owned recovery carrying profile and size metadata");
        C(!map.TransformGroup(new[]{new BattleMap.ShapePlacement(5,V(3,3),4,4,null,null,1<<1)},()=>{payments++;return true;})&&payments==1,"recovery mask must contain its declared maximum root");
        C(!map.TransformGroup(new[]{new BattleMap.ShapePlacement(5,V(3,3),4,3,null,null,1<<4)},()=>{payments++;return true;})&&payments==1,"future size cannot exceed reserved recovery maximum");
        Console.WriteLine("PASS: mounted recovery alternative sizes, exact intermediate dismount case, full-map non-overreservation, free rejection, mask rollback and owned carrying-profile preservation");
    }
    static void RecoveryCarryingAlternatives()
    {
        var strong=new ShapeCarryProfile(20,2,new BodyWeight(150));var weak=new ShapeCarryProfile(3,2,new BodyWeight(150));var cargo=new ShapeCarryProfile(10,2,new BodyWeight(100));
        var inputs=new System.Collections.Generic.List<ShapeCarryProfile>{strong,weak};var recovery=ShapeCarryProfile.ForRecovery(inputs);inputs.Clear();
        C(recovery.IsRecoverySet&&!recovery.CanHold(cargo,false)&&strong.CanHold(cargo,false),"future weaker carrier is not lost behind a strong representative or mutated caller list");
        var uncertain=ShapeCarryProfile.ForRecovery(new[]{cargo,new ShapeCarryProfile(10,2,new BodyWeight(null))});
        C(!strong.CanHold(uncertain,false)&&!uncertain.TotalOunces.HasValue,"unknown future payload remains unknown and requires ground recovery");
        var withGear=new ShapeCarryProfile(10,2,new BodyWeight(150,60));var both=ShapeCarryProfile.ForRecovery(new[]{withGear,strong});
        C(!both.CanHold(cargo,false)&&both.CanHold(cargo,true),"each future carrier accounts for own gear and distinct shoulder/drag limits");
        C(!ShapeCarryProfile.ForRecovery(new[]{recovery,strong}).CanHold(cargo,false),"nested sets flatten without dropping weaker possibilities");
        var weight=new BodyWeight(1,2);weight.SetArmorWeight(3);weight.SetWeaponWeight(4);weight.SetStoredGear(8);weight.TemporaryBodyPounds=()=>9;
        var current=weight.Copy();var stored=weight.CopyStored();var appearance=weight.CopyWithBody(17);
        C(current.BodyPounds==9&&stored.BodyPounds==1&&appearance.BodyPounds==17&&current.GearOunces==92&&stored.GearOunces==92&&appearance.GearOunces==92&&weight.BodyPounds==9,"original/current/projected body snapshots preserve exact gear and do not mutate temporary appearance");
        var profiles=new System.Collections.Generic.List<ShapeCarryProfile>();
        C(ShapeCarryProfile.AppendSizeVariants(profiles,10,1,stored,-1)&&profiles.Count==2&&profiles[0].TotalOunces==108&&profiles[1].TotalOunces==94&&profiles[1].CapacitySize==0,"shrink keeps equipment weight and computes two-ounce body without rounding up to a pound");
        C(!ShapeCarryProfile.AppendSizeVariants(profiles,10,0,stored,-1)&&profiles.Count==2,"invalid size variants append nothing");
        var map=Map(V(3,3),V(9,9));C(map.DeployRescue(V(3,4),1,false)&&map.AttachRescueCorpse(true,false),"untransformed target carried by transformed rescuer");
        var carrierNow=strong;map.ShapeCurrentCarryProfile=id=>id==BattleMap.RescueId?carrierNow:cargo;
        map.CarriedActorNeedsGroundOnRestore=id=>
        {
            bool targetChanges=map.HasShapeRecoveryProfile(id),carrierChanges=map.HasShapeRecoveryProfile(BattleMap.RescueId);
            return (targetChanges||carrierChanges)&&!(carrierChanges?map.ShapeRecoveryCarryProfile(BattleMap.RescueId):map.ShapeCurrentCarryProfile(BattleMap.RescueId)).CanHold(targetChanges?map.ShapeRecoveryCarryProfile(id):map.ShapeCurrentCarryProfile(id),map.RescueCargoDragging);
        };
        C(map.TransformGroup(new[]{new BattleMap.ShapePlacement(BattleMap.RescueId,V(3,4),2,2,strong,recovery)},()=>true),"carrier-only recovery alternatives installed");
        int idNext=100;for(int y=0;y<10;y++)for(int x=0;x<10;x++){if(x==3&&(y==3||y==4)||x==9&&y==9)continue;C(map.AddSummon(new SummonedUnit(idNext++,"fill",1,10,0,2,1),V(x,y)),"fill except carrier and forced drop cell");}
        C(!map.HasShapeRecoveryProfile(0)&&!map.CanAddSummon(new SummonedUnit(idNext,"block landing",1,10,0,2,1),V(3,3)),"untransformed carried target also reserves a landing for future weaker carrier");
        int released=0;map.ShapeCargoReleased=id=>released++;
        C(map.RestoreCarriedRecoveryBody(0,()=>carrierNow=weak)&&map.RescueCargoId==null&&map.Player==V(3,3)&&released==1,"carrier-only mandatory expiry uses current target footprint and drops without requiring target's own shape root");
        map=Map(V(0,0),V(9,9));int paid=0;
        C(!map.TransformGroup(new[]{new BattleMap.ShapePlacement(0,V(0,0),2,2,recovery,recovery)},()=>{paid++;return true;})&&paid==0,"recovery aggregate cannot masquerade as an actual current body");
        Console.WriteLine("PASS: recovery carrying alternatives, weak/unknown future cases, exact scaled body versus gear, immutable mass snapshots and carrier-only forced-drop reservation");
    }
    static void EndedBodyQueueChecks()
    {
        var combat=new CombatState();var layers=new AnimalShapesLayers(form=>1);
        var life=new AnimalShapesLifetime(layers,id=>combat,(id,now)=>layers.Candidate(id,combat,now),(a,b,c)=>{},id=>true);
        var first=new AnimalShapesSession();C(first.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11),new AnimalShapesSession.Target(-1,combat,"Wolf",11)},0),"multi-target source ready");
        var cast=life.Register(first,0);C(cast!=null,"source registration");var queue=new AnimalShapeEndQueue();
        foreach(var ended in life.Refresh(14400))queue.Enqueue(ended);queue.Enqueue(cast);
        var snapshot=queue.Pending();C(queue.Count==1&&snapshot.Count==2,"one expired source schedules two bodies once despite duplicate enqueue");
        queue.Complete(0,new object());C(queue.Pending().Count==2,"replacement actor identity cannot acknowledge old body's restoration");
        queue.Complete(0,combat);C(queue.Count==1&&queue.Pending().Count==1&&queue.Pending()[0].Actor==-1&&snapshot.Count==2,"blocked second target retains source while completed first target is not replayed and prior snapshots stay immutable");
        var later=new AnimalShapesSession();C(later.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11)},2)&&life.Register(later,2)!=null,"another independently expiring source");
        foreach(var ended in life.Refresh(14402))queue.Enqueue(ended);
        C(queue.Count==2&&queue.Pending().Count==2,"new source arrival retains independently unfinished earlier body");queue.Complete(0,combat);queue.Complete(-1,combat);
        C(queue.Count==0&&queue.Pending().Count==0,"completed actor bodies retire every matching waiting source");
        queue.Enqueue(cast);long revision=queue.Revision;queue.Clear();C(queue.Count==0&&queue.Revision!=revision,"reset invalidates suspended restoration coroutine generation");
        var turns=new AnimalShapeCasterTurns();var controlled=new AnimalShapesSession();var identity=new object();
        C(controlled.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11)},0)&&turns.Register(controlled,0,identity,4,0)&&!turns.Register(controlled,0,identity,4,0),"original casting records caster identity, source generation and unique initial turn once");
        C(!turns.CanChange(controlled,0,identity,0,4,0)&&!turns.CanChange(controlled,0,identity,-1,5,0)&&turns.CanChange(controlled,0,identity,0,6,0),"same-turn extra Magic actions and opponent turns cannot retransform; new caster turn works even without world-time advance");
        C(!turns.CanChange(controlled,0,new object(),0,6,0)&&!turns.CanChange(controlled,-1,identity,-1,6,0),"source control belongs to original caster and exact identity");
        C(controlled.Revert(0,combat,0)&&turns.CanChange(controlled,0,identity,0,6,0)&&controlled.TransformAgain(0,combat,"Wolf",true,0)&&turns.CanChange(controlled,0,identity,0,6,0),"voluntary exit and same-tick re-entry retain original caster turn record without renewing it");
        turns.Refresh(14400);C(!turns.CanChange(controlled,0,identity,0,100,14400),"expired spell loses later-Magic control");
        C(controlled.Begin(new[]{new AnimalShapesSession.Target(0,combat,"Wolf",11)},14400)&&!turns.CanChange(controlled,0,identity,0,100,14400)&&turns.Register(controlled,0,identity,100,14400),"new generation cannot inherit previous casting turn record");turns.Clear();C(!turns.CanChange(controlled,0,identity,0,101,14400),"reset forgets caster control");
        Console.WriteLine("PASS: native expiry queue, identity isolation, immutable pending snapshots, per-target completion, partial retry, independent new source and reset revision");
        Console.WriteLine("PASS: original-caster later-turn control, action-surge and opponent-turn rejection, same-time new turns, re-entry, expiry, identity and generation isolation");
    }
    static void ConditionalHeldRecoveryChecks()
    {
        var map=Map(V(3,2),V(9,9));C(map.DeployRescue(V(3,3),3,false)&&map.AttachRescueCorpse(true,false),"huge carrier shoulder setup");
        var strong=new ShapeCarryProfile(20,4,new BodyWeight(500));var weak=new ShapeCarryProfile(3,2,new BodyWeight(150));var target=new ShapeCarryProfile(10,2,new BodyWeight(100));
        var future=ShapeCarryProfile.ForRecovery(new[]{strong,weak});map.CreatureSizeIndex=id=>id==BattleMap.RescueId?4:2;
        map.ShapeCurrentCarryProfile=id=>id==BattleMap.RescueId?strong:target;
        var oldGround=new Func<int,bool>(id=>id==0);map.CarriedActorNeedsGroundOnRestore=oldGround;
        var shape=new BattleMap.ShapePlacement(BattleMap.RescueId,V(3,3),4,4,strong,future,(1<<2)|(1<<4));
        C(map.TransformGroup(new[]{shape},()=>true),"install correlated strong-Huge and weak-Medium carrier futures");
        int next=100;for(int y=0;y<10;y++)for(int x=0;x<10;x++)
        {if(x>=3&&x<6&&y>=3&&y<6||x==9&&y==9)continue;C(map.AddSummon(new SummonedUnit(next++,"fill",1,10,0,2,1),V(x,y)),"future shoulder drop uses vacated space inside shrinking carrier's current footprint");}
        int events=0;map.MovementObserved=(a,b,c,d,e,f)=>events++;
        C(map.CanTransformGroup(new[]{shape})&&map.RescueSpaces==3&&map.IsCarried(true)&&map.Player==V(3,3)&&events==0&&ReferenceEquals(map.CarriedActorNeedsGroundOnRestore,oldGround)&&!map.HasShapeRecoveryProfile(0),"conditional futures preserve current shoulder relationship, callbacks, roots and observers on a full map");
        var tooWeak=new ShapeCarryProfile(1,4,new BodyWeight(500));var impossible=ShapeCarryProfile.ForRecovery(new[]{strong,tooWeak,weak});int paid=0;
        C(!map.TransformGroup(new[]{new BattleMap.ShapePlacement(BattleMap.RescueId,V(3,3),4,4,strong,impossible,(1<<2)|(1<<4))},()=>{paid++;return true;})&&paid==0&&ReferenceEquals(map.ShapeRecoveryCarryProfile(BattleMap.RescueId),future),"a genuinely weak Huge future still needs a ground target beside its full footprint and rejects whole batch free");
        C(map.CanTransformGroup(new[]{shape})&&ReferenceEquals(map.CarriedActorNeedsGroundOnRestore,oldGround),"failed exhaustive check does not leak temporary carrying predicate or hypothetical root");
        var actual=new[]{new BattleMap.ShapePlacement(BattleMap.RescueId,V(3,3),2,2,weak,weak),new BattleMap.ShapePlacement(0,V(3,3),2,2,target,target)};
        BattleMap.ShapeGroupPlan restored;
        C(!map.TryFindShapeGroup(actual,out restored)&&map.IsCarried(true),"voluntary weak form still requires player to put cargo down first");
        C(map.TryFindShapeRestoration(actual,0,out restored)&&restored.Projections.Count==2&&map.RescueSpaces==3&&map.IsCarried(true)&&events==0,"mandatory exact-body search reserves separate landing in vacated carrier footprint without mutating current bodies");
        C(!map.RestoreShapeGroupDeferred(new[]{actual[0]},0,()=>{},out var notices)&&notices==null&&map.IsCarried(true),"forced release must include the released body in the atomic batch");
        C(!map.RestoreShapeGroupDeferred(new[]{actual[0],new BattleMap.ShapePlacement(0,V(9,9),2,2,target,target)},0,()=>{throw new Exception("invalid restoration cannot install source");},out notices)&&notices==null&&map.IsCarried(true)&&map.RescueSpaces==3&&map.Player==V(3,3)&&ReferenceEquals(map.ShapeRecoveryCarryProfile(BattleMap.RescueId),future)&&events==0,"invalid forced landing rolls back detached relationship, exact bodies and original recovery profiles before source installation");
        var combat=new CombatState();bool installed=false;int released=0;map.ShapeCargoReleased=id=>{C(installed&&id==0&&!map.RescueCargoId.HasValue,"source/body committed before forced-release callback");released++;};
        map.MovementObserved=(a,b,c,d,e,f)=>{C(installed&&released==1&&f,"source and load committed before deferred restoration observers");events++;};
        C(map.RestoreShapeGroupDeferred(restored.Placements,0,()=>{installed=true;map.ShapeCurrentCarryProfile=id=>id==BattleMap.RescueId?weak:target;},out notices)&&notices!=null&&map.RescueSpaces==1&&!map.IsCarried(true)&&released==1&&events==0&&combat.MagicActionAvailable&&combat.BonusActionAvailable,"mandatory expiry applies exact weak body and releases cargo with no action payment, without borrowing maximum hypothetical footprint");
        C(!BattleMap.Overlap(map.Player,1,map.RescuePosition.Value,1)&&notices.Dispatch()&&events==2&&!notices.Dispatch(),"exact mandatory body restoration has legal separate bodies and once-only deferred observations");
        Console.WriteLine("PASS: correlated held-cargo recovery, mutually exclusive strong/weak footprints, vacated shrink space, genuine full-map failure and complete preview rollback");
    }
    static void PlacementSearchChecks()
    {
        var map=Map(V(0,0),V(2,0),2,2);int events=0;
        map.MovementObserved=(a,b,c,d,e,f)=>events++;
        var desired=new System.Collections.Generic.List<BattleMap.ShapePlacement>{S(0,1,0,3),S(-1,3,0,2)};
        var fixedAnchors=new System.Collections.Generic.HashSet<int>{0,-1};BattleMap.ShapeGroupPlan plan;
        C(!map.CanTransformGroup(new[]{desired[0]}),"individual growth blocked by current other body");
        C(map.TryFindShapeGroup(desired,fixedAnchors,out plan)&&plan.Placements[0].Anchor==V(1,0)&&plan.Placements[1].Anchor==V(3,0),"joint search preserves fixed overlapping-old-footprint anchors and evaluates final bodies together");
        C(map.TryFindShapeGroup(desired,new System.Collections.Generic.HashSet<int>{0},out plan)&&plan.Placements[1].Anchor==V(3,0),"search backtracks around selected final bodies and finds an unpinned shrink landing in its old footprint");
        desired.Clear();fixedAnchors.Clear();
        C(plan.Placements.Count==2&&plan.Projections.Count==2&&map.Player==V(0,0)&&map.Monster==V(2,0)&&map.MonsterSpaces==2&&events==0&&!map.HasShapeRecoveryProfile(0),"search snapshots mutable inputs and leaves positions, roots and observers untouched");
        C(!map.TryFindShapeGroup(plan.Placements,new System.Collections.Generic.HashSet<int>{99},out var invalid)&&invalid==null&&!map.TryFindShapeGroup(new[]{plan.Placements[0],plan.Placements[0]},out invalid),"unknown fixed IDs and duplicate selected actors fail without mutation");
        C(!map.TryFindShapeGroup(new[]{S(0,9,9,3)},new System.Collections.Generic.HashSet<int>{0},out invalid)&&events==0,"fixed illegal anchor is not silently moved");
        C(map.TransformGroup(plan.Placements,()=>true)&&events==2&&map.Player==V(1,0)&&map.Monster==V(3,0),"planned inputs commit exactly the previewed final layout");

        map=Map(V(0,0),V(9,9));var mount=new SummonedUnit(5,"mount",10,10,30,3,1);
        C(map.AddSummon(mount,V(1,0))&&map.MountSummon(5),"projection mount setup");map.CreatureSizeIndex=id=>id==0?1:3;
        C(map.TryFindShapeGroup(new[]{S(5,1,0,1,3)},out plan)&&plan.Placements.Count==1&&plan.Projections.Count==2&&map.Riding&&mount.Size==3,"preview includes automatically dismounted rider without turning it into a selected placement");
        BattleMap.ShapeProjection rider=null;foreach(var projection in plan.Projections)if(projection.Actor==0)rider=projection;
        C(rider!=null&&rider.OccupiedSpaces==1&&rider.Anchor!=V(1,0),"forced dismount displays actual separate rider footprint");
        C(map.TransformGroup(plan.Placements,()=>true)&&!map.Riding&&map.Player==rider.Anchor,"committable plan reproduces automatic projection");

        map=Map(V(8,8),V(3,3));C(map.DeployRescue(V(3,4),1,false)&&map.AttachRescueCorpse(false,true),"selected dragged target setup");
        var carry=new ShapeCarryProfile(20,2,new BodyWeight(20));map.ShapeCurrentCarryProfile=id=>carry;
        var dragged=new BattleMap.ShapePlacement(-1,V(2,2),3,2,carry,carry);
        C(map.TryFindShapeGroup(new[]{dragged},new System.Collections.Generic.HashSet<int>{-1},out plan)&&plan.Projections[0].Anchor==V(2,2)&&map.Monster==V(3,3),"selected dragged target uses its chosen overlapping anchor and previews without changing drag offset");
        C(map.TransformGroup(plan.Placements,()=>true)&&map.Monster==V(2,2)&&map.MoveRescue(V(4,4),cost=>true)&&map.Monster==V(3,2),"drag commit retains chosen offset during subsequent carrier movement");

        map=Map(V(8,8),V(3,3));C(map.DeployRescue(V(3,4),1,false)&&map.AttachRescueCorpse(false,false),"shoulder projection setup");map.ShapeCurrentCarryProfile=id=>carry;
        var held=new BattleMap.ShapePlacement(-1,V(3,4),3,2,carry,carry);
        C(!map.TryFindShapeGroup(new[]{held},new System.Collections.Generic.HashSet<int>{-1},out invalid),"cannot pin an automatically carried body to ground");
        C(map.TryFindShapeGroup(new[]{held},out plan)&&plan.Projections[0].BodySpaces==2&&plan.Projections[0].OccupiedSpaces==0&&plan.Projections[0].Anchor==map.RescuePosition.Value,"shoulder body projects its physical size with zero independent ground occupancy");
        Console.WriteLine("PASS: joint placement search, fixed anchors, immutable read-only previews, free rejection, automatic dismount projections and selected dragging offsets");
    }
    static void Main()
    {
        var map=Map(V(0,0),V(2,0),2,2);var player=F(1,0,2);var monster=F(3,0,1);
        C(!map.CanTransformAt(true,2,V(1,0),1),"individual placement blocked by monster's current body");
        int observed=0,payments=0;bool allCommitted=true;
        map.MovementObserved=(id,from,to,oldSize,newSize,forced)=>{observed++;allCommitted&=map.Player==V(1,0)&&map.Monster==V(3,0)&&map.PlayerSpaces==2&&map.MonsterSpaces==1;};
        C(map.CanTransformPair(player,monster)&&map.Player==V(0,0)&&map.Monster==V(2,0)&&map.PlayerSpaces==2&&map.MonsterSpaces==2&&observed==0,"joint prospective layout ignores replaced bodies and rolls back every preview");
        C(!map.TransformPair(player,F(9,0,2),()=>{payments++;return true;})&&payments==0&&map.Player==V(0,0)&&map.Monster==V(2,0),"invalid later member rejects whole batch before payment");
        C(!map.TransformPair(player,monster,()=>{payments++;return false;})&&payments==1&&map.PlayerSpaces==2&&map.MonsterSpaces==2&&observed==0,"failed payment rolls back all dimensions and positions without callbacks");
        var combat=new CombatState();
        C(map.TransformPair(player,monster,combat.TryUseMagicAction)&&!combat.MagicActionAvailable&&observed==2&&allCommitted,"one native magic action commits whole batch before any observer sees it");
        C(!map.TransformPair(F(1,0,2),F(1,0,1),()=>true)&&map.Player==V(1,0)&&map.Monster==V(3,0),"mutually overlapping final bodies cannot partially apply");

        map=Map(V(0,1),V(2,1));C(map.AddSummon(new SummonedUnit(5,"blocker",10,10,30,2,1),V(3,1)),"recovery blocker");
        C(map.TrySetRecoverySize(true,2),"player can independently recover");
        C(!map.TrySetRecoverySize(false,2),"both independently legal recovery areas cannot claim the same cells");
        C(!map.CanTransformPair(F(0,1,1,2),F(2,1,1,2)),"joint batch reserves distinct future recovery spaces");
        C(map.RestoreForm(true)&&map.PlayerSpaces==2,"rejected second recovery request does not corrupt first root");

        map=Map(V(4,0),V(9,9));var old=map.Remains.Add(0,0,0,1,"old body",new BodyWeight(20),0,false);
        C(old.ArchiveAnimalForm("Rat",0,new BodyWeight(20),5,new BodyWeight(150),10,t=>t<10),"archive root");
        C(!map.CanTransformAt(true,2,V(3,0),1)&&!map.CanResizePlayerAt(2,V(3,0)),"single transformation and wild-shape resize preserve old corpse recovery");
        C(map.CanTransformAt(true,2,V(4,0),1)&&map.Player==V(4,0)&&map.PlayerSpaces==1,"legal transformation preflight remains read-only");

        map=Map(V(0,0),V(9,9));C(map.TrySetRecoverySize(true,4),"large live recovery root");
        C(!map.CanDeployRescue(V(3,0),1,false)&&map.DeployRescue(V(5,0),1,false),"rescue placement respects live recovery even without archived corpses");
        C(!map.CanMoveRescue(V(3,0))&&map.RescuePosition.Value==V(5,0),"rescue path guards active live recovery roots");
        EndedBodyQueueChecks();ConditionalHeldRecoveryChecks();PlacementSearchChecks();RecoveryCarryingAlternatives();RecoverySizeAlternatives();DeadLaterTargetChecks();SummonReplacedDefenses();SummonPhysicalOverrides();GroupChecks();CarryShapeChecks();HeldRecoveryChecks();DeferredShapeChecks();CastTransactionChecks();LaterTransactionChecks();
        Console.WriteLine("PASS: native paired transformation geometry, resource and observer atomicity, joint live/archive recovery, wild resize and rescue guards");
    }
}

// Test-only exhaustive reference: invoke the native joint packer for every discrete pair, without dominance pruning.
public sealed partial class BattleMap
{
    public bool CheckEveryMountedRecoveryPair(int riderMask,int mountMask)
    {
        int oldPlayer=playerRecoverySpaces,riderIndex=0,mountIndex=0,mountRoot=0,id=RiderMountId;
        bool hadRider=recoverySizeIndices.TryGetValue(0,out riderIndex),hadMount=recoverySizeIndices.TryGetValue(id,out mountIndex),hadRoot=auxiliaryRecoverySpaces.TryGetValue(id,out mountRoot);
        try
        {
            for(int rider=0;rider<6;rider++)for(int mount=0;mount<6;mount++)
            {
                if((riderMask&(1<<rider))==0||(mountMask&(1<<mount))==0)continue;
                playerRecoverySpaces=CreatureProfile.SpacesForSize(rider);recoverySizeIndices[0]=rider;
                auxiliaryRecoverySpaces[id]=CreatureProfile.SpacesForSize(mount);recoverySizeIndices[id]=mount;
                System.Collections.Generic.Dictionary<int,Vector2Int> plan;if(!PlanRemainsRecoveryCore(Player,Monster,out plan))return false;
            }
            return true;
        }
        finally
        {
            playerRecoverySpaces=oldPlayer;if(hadRider)recoverySizeIndices[0]=riderIndex;else recoverySizeIndices.Remove(0);
            if(hadMount)recoverySizeIndices[id]=mountIndex;else recoverySizeIndices.Remove(id);
            if(hadRoot)auxiliaryRecoverySpaces[id]=mountRoot;else auxiliaryRecoverySpaces.Remove(id);
        }
    }
}
