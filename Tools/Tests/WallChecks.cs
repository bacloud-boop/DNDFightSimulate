using System;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    static TrainingGame WallGame(bool water=false)
    {
        var g=new TrainingGame();g.page="battle";
        g.InitializeGrease();g.InitializeEntangle();g.InitializeWalls();
        g.map.EnemyEligible=g.MonsterLocatedEnemy;
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(8,0))&&(!water||g.map.SetWater(new Vector2Int(4,1),true))&&g.map.Lock(),"wall map");
        g.wallVertices.Add(new P(4.5,.5));g.wallVertices.Add(new P(4.5,4.5));
        return g;
    }
    static void CheckWalls()
    {
        var g=WallGame(true);
        foreach(string title in new[]{"Wall of Stone","Wall of Ice","Wall of Thorns","Wall of Fire"}){
            g.wallDraftName=title;
            AssertHide(g.PlanWall(title).Error!=""&&g.combat.ActionAvailable,"no water support, no payment");
        }
        g.wallDraftName="Wall of Force";
        var plan=g.PlanWall(g.wallDraftName);
        AssertHide(plan.Error=="","force over water: "+plan.Error);
        g.RunHide(g.CastWall(plan,1,5));
        AssertHide(g.WallAttackBlocked(0,-1)&&!g.WallSight(0,0,40,0)&&g.WallSpellBlocked(0,-1,"Fire Bolt")
            &&!g.WallSpellBlocked(0,-1,"Misty Step"),"force separates sight from clear path");
        AssertHide(!g.map.PhysicalPathClear(0,g.map.Player,new Vector2Int(5,0),1),"physical crossing");
        var route=g.MonsterWallRoute(5,true);
        AssertHide(route!=null&&route.Count>0&&route.Exists(p=>p.y>=5)&&g.monsterWallTarget==null,"walk around before striking");
        AssertHide(g.map.CanTeleportPlayer(new Vector2Int(5,0),30)&&!g.map.CanTeleportPlayer(new Vector2Int(4,0),30),"teleport across but not onto a force wall");
        AssertHide(!g.BurstReaches(new Vector2Int(1,0),false,60)&&g.BurstReaches(new Vector2Int(1,0),true,60),"burst stops at wall");
        g.EndWall();
        AssertHide(!g.WallAttackBlocked(0,-1)&&g.map.PhysicalPathClear(0,g.map.Player,new Vector2Int(5,0),1),"remove wall");
        g=WallGame();
        var ice=new WallGeometry("Wall of Ice"){Scene=g.map.Scene,Slot=6,Dc=13,Expires=100};
        ice.Line(new P(4,0),new P(4,20));
        g.walls.Add(ice);g.focusWall=ice;
        AssertHide(ice.Cuts(new Vector2Int(3,2),1)&&ice.Cuts(new Vector2Int(4,2),1)&&!ice.Cuts(new Vector2Int(2,2),1),"thin grid line clips both sides");
        AssertHide(g.WallSight(0,0,40,0)&&g.NearestMonsterShellVictim(g.map.Monster,100)==-2,"opaque physical wall");
        route=g.MonsterWallRoute(5,true);
        AssertHide(route.Count>0&&g.monsterWallTarget!=null&&g.monsterWallTarget.Panel==ice.Panels[0],"breach the wall when no route exists");
        long[] raw=new long[13];raw[4]=40;raw[5]=15;raw[9]=10;raw[10]=11;
        AssertHide(DamagePanel(g.monsterWallTarget,raw)==30&&ice.Panels[0].Broken&&!ice.Panels[1].Broken,"fire and immunity per section");
        AssertHide(!g.WallSight(0,0,40,0)&&g.map.PhysicalPathClear(0,g.map.Player,g.map.Monster,1)&&g.WallSight(0,20,40,20),"breach local only");
        g.ObserveWallMovement(-1,new Vector2Int(5,0),new Vector2Int(4,0),1,1,false);
        AssertHide(g.startStatuses.Count==1,"frigid air");
        g.results.Enqueue(1);for(int i=0;i<5;i++)g.results.Enqueue(2);
        int hp=g.combat.Hp;g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.combat.Hp==hp-10&&g.results.Count==0,"frigid air Con damage");
        g.EndWall();
        var blade=new WallGeometry("Blade Barrier"){Scene=g.map.Scene,Expires=100};
        blade.Line(new P(4,0),new P(4,6));g.walls.Add(blade);
        AssertHide(g.map.CreatureCoverBonus(0,-1)==5,"blade barrier +5 even if four corners blocked");
        g.GrowPlants(new Vector2Int(4,0),new HashSet<Vector2Int>{new Vector2Int(2,0)});
        AssertHide(g.map.PlayerMovementCost(new Vector2Int(1,0))==20,"fourfold growth");
        AssertHide(g.map.WaterMovementCost(new Vector2Int(1,0),new Vector2Int(2,0),1,0,false,0)==5,"excluded cell");
        var thorn=new WallGeometry("Wall of Thorns"){Scene=g.map.Scene,Expires=100};
        thorn.Line(new P(4,0),new P(4,6));g.walls.Add(thorn);
        AssertHide(g.map.WaterMovementCost(new Vector2Int(2,0),new Vector2Int(3,0),1,0,false,0)==25,"quadruple once plus difficult terrain");
        g.ResetWalls();
        var wind=new WallGeometry("Wind Wall"){Scene=g.map.Scene,Expires=10};
        wind.Line(new P(4,0),new P(4,6));g.walls.Add(wind);
        g.combat.MonsterAttackIsMelee=false;
        AssertHide(g.MonsterWindMiss(0,null)&&g.WallAttackBlocked(0,-1,wind:true)&&!g.WallAttackBlocked(0,-1),"projectiles blocked only");
        g.combat.OrdinaryProjectile=false;
        AssertHide(!g.MonsterWindMiss(0,null),"nonprojectile exception");
        g=WallGame();g.wallDraftName="Wall of Ice";g.wallVertices.Clear();
        g.wallVertices.Add(new P(8.5,.5));g.wallVertices.Add(new P(8.5,5.5));
        g.wallSides[-1]=1;var left=g.PlanWall(g.wallDraftName);g.wallSides[-1]=-1;var right=g.PlanWall(g.wallDraftName);
        AssertHide(left.Error==""&&right.Error==""&&left.Moves[-1].x<8&&right.Moves[-1].x>8,"both legal push directions");
        g=WallGame();
        g.wallDraftName="Wall of Stone";g.RunHide(g.CastWall(g.PlanWall(g.wallDraftName),1,5));
        var stone=g.focusWall;
        AssertHide(stone!=null&&stone.Panels[0].Hp==180&&!stone.Permanent,"stone concentration");
        g.worldRounds=100;g.EndWall();
        AssertHide(stone.Permanent&&g.WallAttackBlocked(0,-1),"permanent when maintained");
        g.ResetWalls();
        AssertHide(!g.HasSolidWalls,"permanent walls removed on reset");
        var ring=new WallGeometry("Wall of Fire");ring.Circle(new P(5.5,5.5),2);
        AssertHide(ring.Hot(new Vector2Int(5,5),1)&&!ring.Hot(new Vector2Int(8,5),1),"inward fire");
        ring.HotPositive=false;
        AssertHide(!ring.Hot(new Vector2Int(5,5),1)&&ring.Hot(new Vector2Int(8,5),1),"outward fire");
        g=WallGame();g.wallDraftName="Wall of Fire";
        g.wallVertices.Clear();g.wallVertices.Add(new P(8.5,.5));g.wallVertices.Add(new P(8.5,6.5));
        hp=g.combat.Hp;g.results.Enqueue(1);for(int i=0;i<10;i++)g.results.Enqueue(2);
        g.RunHide(g.CastWall(g.PlanWall(g.wallDraftName),1,4));
        AssertHide(g.combat.Hp==hp-10&&g.WallEndAvailable(-1),"initial fire save");
        g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(g.combat.Hp==hp-20&&!g.WallEndAvailable(-1)&&g.results.Count==0,"fire end once without save");
        Console.WriteLine("PASS: wall support, displacement, sight, crossing, detour, breach, cold, cover, projectiles and movement cost");
    }
}
