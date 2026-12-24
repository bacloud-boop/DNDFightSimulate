using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    void GlobeDice(int count,int result=1)
    {
        for(int i=0;i<count;i++)results.Enqueue(result);
    }
    static TrainingGame LakeGame()
    {
        var g=new TrainingGame();g.page="battle";
        g.InitializeGrease();g.InitializeEntangle();g.InitializeWalls();g.InitializeHaste();
        g.map.Select(2);
        for(int y=0;y<10;y++)for(int x=0;x<14;x++)g.map.SetWater(new Vector2Int(x,y),true);
        AssertHide(g.map.Place(false,new Vector2Int(7,3))&&g.map.Lock()&&g.map.RestoreMonsterFootprint(2),"lake setup");
        return g;
    }
    static void CheckGlobes()
    {
        var g=WallGame();
        g.terrainActor=0;g.visionColumn="9";g.visionRow="1";
        var cast=new SpellInput(false,5,8);
        var route=g.SpellRoutes.Find(DelayedName);
        AssertHide(route.StartFocus&&route.Error(cast)=="","delayed fireball route");
        var shot=route.Prepare(cast);g.visionColumn="1";
        g.RunHide(shot(cast));
        AssertHide(g.bead.Cell==g.map.Monster&&g.bead.Dice==13&&g.combat.Hp==1000,"snapshot upcast fireball");
        g.ApplySharedTurnEnd(-1);g.ApplySharedTurnEnd(0);g.ApplySharedTurnEnd(0);
        AssertHide(g.bead.Dice==14&&g.IsConcentrating,"only caster end adds damage");
        g.EndConcentration("test");
        g.EndConcentration("repeat");
        AssertHide(g.globeBursts.Count==1&&g.bead==null,"one queued blast");
        g.GlobeDice(15);g.RunHide(g.DrainGlobes());
        AssertHide(g.results.Count==0&&g.combat.Hp==986&&g.combat.PlayerHp==10,"shared fire damage and range");

        g=WallGame();g.terrainActor=0;
        g.RunHide(g.CastGlobe(true,new Vector2Int(1,0),false,0,5,7));
        var bead=g.bead;
        g.results.Enqueue(20);
        g.RunHide(g.ActOnGlobe(bead,0,GlobeAction.Throw,new Vector2Int(3,0)));
        AssertHide(g.bead==bead&&bead.Cell.x==3&&g.combat.ActionAvailable&&g.results.Count==0,"touch and immediate throw share interaction");
        AssertHide(g.GlobeActionError(bead,0,GlobeAction.Touch,Vector2Int.zero)!="","touch only within five feet");
        g.worldRounds=10;g.results.Enqueue(20);g.GlobeDice(12);
        g.RunHide(g.AdvanceGlobes());
        AssertHide(g.combat.PlayerHp==4&&!g.IsConcentrating&&g.bead==null&&g.results.Count==0,"timed fireball success halves");
        g=WallGame();g.terrainActor=0;
        g.RunHide(g.CastGlobe(true,g.map.Player,false,0,5,7));
        g.results.Enqueue(20);g.results.Enqueue(1);g.GlobeDice(12);
        g.RunHide(g.ActOnGlobe(g.bead,0,GlobeAction.Throw,g.map.Monster));
        AssertHide(g.bead==null&&g.combat.Hp==988&&g.combat.PlayerHp==10,"collision with creature");
        g=WallGame();g.terrainActor=0;
        g.RunHide(g.CastGlobe(true,g.map.Player,false,0,5,7));
        g.results.Enqueue(1);g.results.Enqueue(20);g.GlobeDice(12);
        g.RunHide(g.ActOnGlobe(g.bead,0,GlobeAction.Throw,g.map.Monster));
        AssertHide(g.bead==null&&g.combat.Hp==1000&&g.combat.PlayerHp==4,"failed touch explodes in place");

        g=WallGame();g.terrainActor=0;
        g.RunHide(g.CastGlobe(true,g.map.Monster,false,0,5,7));
        g.results.Enqueue(20);g.results.Enqueue(20);g.GlobeDice(12);
        g.RunHide(g.ActOnGlobe(g.bead,-1,GlobeAction.Touch,Vector2Int.zero,forced:true));
        AssertHide(g.bead==null&&g.combat.Hp==1000&&g.combat.PlayerHp==4&&g.combat.MonsterActionAvailable,"forced contact chooses a safe throw without using the monster action");
        g=LakeGame();
        AssertHide(g.map.SwitchWaterState(true,true),"dive before ice");
        var center=new Vector2Int(4,4);
        g.FreezeSurface(new SpellGlobe{Cell=center,Corner=3,Dc=10});
        AssertHide(g.iceSheets[0].Cells.Count==36&&g.FrozenCell(new Vector2Int(7,7))&&!g.FrozenCell(new Vector2Int(8,7)),"choose southeast intersection");
        AssertHide(g.BindingIce(-1)!=null&&g.combat.MonsterRestrained,"partial overlap of swimming large target");
        g.results.Enqueue(20);g.RunHide(g.BreakIce(-1));
        AssertHide(!g.Entangled(false)&&!g.combat.MonsterActionAvailable&&g.FrozenCell(center),"escape does not end ice");
        g.FreezeSurface(new SpellGlobe{Cell=new Vector2Int(2,2),Corner=0,Dc=10});
        int move=g.map.MovementRemaining;
        AssertHide(g.map.PlayerAquatic.Submerged&&!g.Entangled(true)&&!g.map.SwitchWaterState(true,false)&&g.map.MovementRemaining==move,"diver not trapped or charged for blocked surfacing");
        AssertHide(g.map.WaterMovementCost(Vector2Int.zero,new Vector2Int(1,0),1,0,false,0)==10&&
            g.map.WaterMovementCost(new Vector2Int(2,2),new Vector2Int(3,2),1,0,false,-1)==5,"ice walking and underwater swim");
        g.map.ViewScene(1);
        AssertHide(g.map.ActorWaterCells(-1,new Vector2Int(3,3),1)==0&&g.map.ActorWaterCells(0,Vector2Int.zero,1)==1,"ice and underwater state survive a change of viewed plane");
        g.map.ViewScene(0);
        g.worldRounds=4;
        g.FreezeSurface(new SpellGlobe{Cell=center,Corner=3,Dc=10});
        g.worldRounds=10;g.RunHide(g.AdvanceGlobes());
        AssertHide(g.iceSheets.Count==1&&g.FrozenCell(center)&&!g.FrozenCell(Vector2Int.zero),"only expired sheets thaw");
        g.worldRounds=14;g.RunHide(g.AdvanceGlobes());
        AssertHide(g.iceSheets.Count==0&&g.map.SwitchWaterState(true,false),"can surface after thaw");

        g=WallGame();g.terrainActor=0;
        g.RunHide(g.CastGlobe(false,Vector2Int.zero,true,2,5,6));
        AssertHide(g.globes.Count==1&&!g.PlayerFreeHand&&!g.IsConcentrating,"cold sphere uses one hand");
        var held=g.globes[0];
        g.RunHide(g.ActOnGlobe(held,0,GlobeAction.SetDown,new Vector2Int(1,0),2));
        AssertHide(!held.Holder.HasValue&&g.PlayerFreeHand&&g.combat.ActionAvailable,"put down safely");
        g.RunHide(g.ActOnGlobe(held,0,GlobeAction.PickUp,Vector2Int.zero));
        AssertHide(held.Holder==0&&!g.combat.ActionAvailable&&held.Until==10,"pick up with action after free interaction");
        g.worldRounds=10;g.results.Enqueue(20);g.results.Enqueue(1);g.GlobeDice(10);
        g.RunHide(g.AdvanceGlobes());
        AssertHide(g.globes.Count==0&&g.PlayerFreeHand&&g.combat.PlayerHp==5&&g.combat.Hp==990&&g.results.Count==0,"one shared cold damage roll");
        Console.WriteLine("PASS: delayed fireball and freezing sphere");
    }
}
