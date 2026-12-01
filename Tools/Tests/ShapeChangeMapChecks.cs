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
        C(map.CanTransformGroup(new[]{S(BattleMap.RescueId,3,4,0)}),"legal carried relationship remains available");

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
        GroupChecks();
        Console.WriteLine("PASS: native paired transformation geometry, resource and observer atomicity, joint live/archive recovery, wild resize and rescue guards");
    }
}
