using System;
using System.Collections.Generic;

// Run the production TrainingGame selector against native effect and combat models.
public sealed partial class TrainingGame
{
    sealed class Beast { public string name; public float challenge; public int hp; }
    readonly Dictionary<string,Beast> beasts=new Dictionary<string,Beast>
    {
        {"Rat",new Beast{name="Rat",challenge=0,hp=1}},
        {"Wolf",new Beast{name="Wolf",challenge=.25f,hp=11}},
        {"Camel",new Beast{name="Camel",challenge=.125f,hp=17}},
        {"Bear",new Beast{name="Bear",challenge=1,hp=34}}
    };
    readonly CombatState combat=new CombatState();
    readonly PolymorphEffect polymorph=new PolymorphEffect();
    readonly object druid=new object(),rescue=new object();
    Beast wildForm;
    long worldRounds,wildShapeAppliedOrder,wildShapeAppliedAt,wildShapeEndsAt;
    object FriendsIdentity(int actor)=>actor==0||actor==-1?(object)combat:actor==7?rescue:null;
    Beast FindBeast(string form){Beast beast;return beasts.TryGetValue(form,out beast)?beast:null;}
    static void C(bool value,string message){if(!value)throw new Exception(message);}
    void Wild(string form,long now,long expires)
    {
        worldRounds=now;wildForm=FindBeast(form);wildShapeAppliedAt=now;
        wildShapeEndsAt=expires;wildShapeAppliedOrder=ShapeChangeOrder.Next();
    }
    void Poly(bool player,string form,long now)
    {
        worldRounds=now;
        polymorph.Begin(player,form,now,10,30,0,0,1,new[]{10,10,10,10,10,10},new int[6],new int[18]);
    }
    AnimalShapesSession Animal(int actor,string form,long now)
    {
        worldRounds=now;var cast=new AnimalShapesSession();
        C(cast.Begin(new[]{new AnimalShapesSession.Target(actor,FriendsIdentity(actor),form,FindBeast(form).hp)},now),"animal cast");
        C(AnimalShapeLayers.Register(cast,now),"register animal cast");return cast;
    }
    void Top(ShapeChangeKind kind,string form,string message)
    {
        var top=CurrentTransformation(0);
        C(top!=null&&top.Kind==kind&&top.Form==form,message);
    }
    public static void CheckShapeChanges()
    {
        var g=new TrainingGame();g.Wild("Wolf",0,6000);
        g.Top(ShapeChangeKind.WildShape,"Wolf","wild shape initially visible");
        var cast=g.Animal(0,"Bear",0);long animalStamp=cast.Find(0,g.combat,0).AppliedOrder;
        g.Top(ShapeChangeKind.AnimalShapes,"Bear","animal shape covers earlier wild shape in same round");
        int hp;C(g.TakeCurrentAnimalShapeGrant(0,out hp)&&hp==34,"first visible form grants HP once");
        g.Poly(true,"Rat",0);g.Top(ShapeChangeKind.Polymorph,"Rat","later polymorph covers animal shape in same round");
        C(g.CurrentTransformation(0).AppliedOrder>animalStamp&&!g.AnimalShapeVisible(0)&&!g.TakeCurrentAnimalShapeGrant(0,out hp),"query does not reorder sources or grant hidden HP");
        C(cast.Expires==14400&&g.polymorph.Expires==600&&g.wildShapeEndsAt==6000,"covered effects keep original expiry clocks");
        var bodies=new AnimalShapeBody(g.AnimalShapeLayers,name=>new AnimalShapeBody.Form(3,400));
        C(!bodies.ResolveVisible(0,g.combat,0,g.CurrentTransformation(0),()=>new AnimalShapeBody.View(0,new BodyWeight(2))).Shaped,"animal body projection respects newer polymorph");
        g.worldRounds=600;g.Top(ShapeChangeKind.AnimalShapes,"Bear","polymorph expiry reveals unexpired animal shape");
        C(bodies.ResolveVisible(0,g.combat,600,g.CurrentTransformation(0),()=>new AnimalShapeBody.View(2,new BodyWeight(150,10))).Shaped,"reactivated animal body projects merged equipment");
        C(!g.TakeCurrentAnimalShapeGrant(0,out hp),"uncovering previous form never grants fresh temporary HP");
        g.worldRounds=14400;C(g.CurrentTransformation(0)==null,"expired hidden wild shape cannot reappear when animal shape ends");

        g=new TrainingGame();g.Wild("Wolf",0,6000);cast=g.Animal(0,"Bear",0);g.Poly(true,"Rat",0);
        var target=cast.Find(0,g.combat,0);long oldOrder=target.AppliedOrder;
        C(!cast.TransformBatch(new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},0,b=>false,g.combat.TryUseMagicAction)&&target.AppliedOrder==oldOrder&&g.combat.MagicActionAvailable,"rejected geometry changes neither order nor action");
        C(!cast.TransformBatch(new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},0,b=>true,()=>false)&&target.AppliedOrder==oldOrder,"failed action payment never raises covered effect");
        C(cast.TransformBatch(new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},0,b=>true,g.combat.TryUseMagicAction),"successful later magic action");
        g.Top(ShapeChangeKind.AnimalShapes,"Camel","later magic action raises animal shape above polymorph");
        C(target.AppliedOrder>oldOrder&&cast.Started==0&&cast.Expires==14400,"retransformation updates operation order without changing original casting age or duration");
        var top=g.CurrentTransformation(0);
        C(g.CurrentTransformation(0,top.AppliedOrder).Kind==ShapeChangeKind.Polymorph,"underlying query excludes visible layer");
        C(g.AnimalShapeLayers.RevertAll(0,g.combat,0,()=>true,g.combat.TryUseBonusAction),"one native bonus action leaves all animal forms");
        g.Top(ShapeChangeKind.Polymorph,"Rat","voluntary exit uncovers still-active polymorph");
        g.polymorph.Clear();g.Top(ShapeChangeKind.WildShape,"Wolf","cleared polymorph uncovers still-active wild shape");
        C(cast.Active(0)&&cast.Expires==14400,"voluntary exit preserves animal spell link");

        g=new TrainingGame();var high=g.Animal(0,"Bear",0);g.Poly(true,"Rat",0);var low=g.Animal(0,"Camel",0);
        g.Top(ShapeChangeKind.Polymorph,"Rat","new lower-CR cast cannot replace winning animal cast to bypass polymorph order");
        C(g.AnimalShapeLayers.Resolve(0,g.combat,0).Session==high,"cross-type precedence never overrides same-name CR priority");
        high.Revert(0,g.combat,0);g.Top(ShapeChangeKind.AnimalShapes,"Camel","revealed winning animal source uses its own application order");
        C(low.TransformAgain(0,g.combat,"Camel",true,1),"successful same-form reapplication still counts as transformation");
        g.worldRounds=1;g.Top(ShapeChangeKind.AnimalShapes,"Camel","same-form re-entry updates order without granting HP twice");

        g=new TrainingGame();cast=g.Animal(0,"Bear",0);g.Poly(true,"Rat",0);
        C(!g.TakeCurrentAnimalShapeGrant(0,out hp)&&!cast.Find(0,g.combat,0).InitialGrantOffered,"cross-type suppression does not reserve first grant");
        g.polymorph.Clear();C(g.TakeCurrentAnimalShapeGrant(0,out hp)&&hp==34&&!g.TakeCurrentAnimalShapeGrant(0,out hp),"first actual activation after another type ends grants exactly once");
        g.combat.KillPlayer();C(g.AnimalShapeVisible(0),"confirmed animal corpse policy survives actual native death");
        C(g.combat.Revive(true,1,false)&&g.AnimalShapeVisible(0)&&!g.TakeCurrentAnimalShapeGrant(0,out hp),"native revival preserves remaining form and consumed grant");
        g.Poly(false,"Rat",0);C(g.CurrentTransformation(-1).Kind==ShapeChangeKind.Polymorph&&g.AnimalShapeVisible(0),"player and monster isolated even though identity object is shared");
        C(ShapeChangeOrder.Resolve(0,new object(),0,new[]{g.CurrentTransformation(0)})==null,"new actor identity cannot inherit old transformation");
        C(ShapeChangeOrder.Resolve(0,g.combat,0,new[]{g.CurrentTransformation(-1)})==null,"actor ID checked separately from reference identity");

        g=new TrainingGame();cast=new AnimalShapesSession();
        C(cast.Begin(new[]{new AnimalShapesSession.Target(0,g.combat,"Wolf",11),new AnimalShapesSession.Target(-1,g.combat,"Wolf",11)},0)&&g.AnimalShapeLayers.Register(cast,0),"multi-target source");
        long monsterOrder=cast.Find(-1,g.combat,0).AppliedOrder;
        C(cast.TransformAgain(0,g.combat,"Bear",true,0)&&cast.Find(-1,g.combat,0).AppliedOrder==monsterOrder,"changing one target never reorders another target");
        long successful=cast.Find(0,g.combat,0).AppliedOrder;
        C(!cast.TransformAgain(0,g.combat,"Bear",false,0)&&cast.Find(0,g.combat,0).AppliedOrder==successful,"unwilling attempt preserves order");
        cast.Clear();C(g.CurrentTransformation(0)==null&&g.CurrentTransformation(-1)==null,"clearing source removes all live candidates");
        Console.WriteLine("PASS: production cross-form selector, same-round ordering, CR priority, native resource atomicity, expiry/reversion, body visibility, first HP grant and actor isolation");
    }
}
class ShapeChangeOrderChecks { static void Main(){TrainingGame.CheckShapeChanges();} }
