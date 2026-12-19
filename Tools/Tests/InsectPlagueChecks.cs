using UnityEngine;

public sealed partial class TrainingGame
{
    static void CheckInsects()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.InitializeGrease();
        g.InitializeSurfaceHazards();
        g.InitializeEntangle();
        g.map.Select(2);
        var p=new Vector2Int(7,0);
        AssertHide(g.map.Place(false,p) && g.map.SetWater(p,true) && g.map.Lock(),"swarm placement");
        g.map.StartMonsterMovementTurn(30);
        AssertHide(g.map.SwitchWaterState(false,true),"dive");
        g.RunHide(g.CastInsects(p,1,6));
        int hp=g.combat.Hp;
        AssertHide(g.startStatuses.Count==0 && !g.InSurfaceHazard(-1) && g.Visibility(true,false)==0,"diver not obscured or exposed");
        AssertHide(g.map.DifficultTerrainCost(new Vector2Int(6,0),p,1,-1)==0,"no submerged penalty");
        AssertHide(g.map.DifficultTerrainCost(p,new Vector2Int(6,0),1,-1)==5,"shore step immediately pays");
        AssertHide(g.map.SwitchWaterState(false,false) && g.startStatuses.Count==1 && g.Visibility(true,false)==1,"surfacing counts as entry, lightly obscured");
        AssertHide(g.map.DifficultTerrainCost(new Vector2Int(6,0),p,1,-1)==5,"surface pays");
        AssertHide(g.map.DifficultTerrainCost(new Vector2Int(2,0),new Vector2Int(3,0),2,-1)==0 &&
            g.map.DifficultTerrainCost(new Vector2Int(3,0),new Vector2Int(4,0),2,-1)==5,"full footprint needed");
        g.results.Enqueue(1);
        for(int i=0;i<5;i++)g.results.Enqueue(3);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.combat.Hp==hp-15 && !g.SurfaceEndAvailable(-1),"upcast entry");
        AssertHide(g.map.SwitchWaterState(false,true) && g.map.SwitchWaterState(false,false) && g.startStatuses.Count==0,"no duplicate on resurfacing");
        g.RunHide(g.EndDaggersTurn(-1));
        g.terrainTurn++;
        g.results.Enqueue(20);
        for(int i=0;i<5;i++)g.results.Enqueue(3);
        g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(g.combat.Hp==hp-22 && g.results.Count==0,"next turn end half damage");
        g.terrainTurn++;
        AssertHide(g.map.TeleportPlayer(new Vector2Int(3,0),30) && g.startStatuses.Count==1,"teleport entry");
        g.EndConcentration("test");
        AssertHide(g.startStatuses.Count==0 && g.Visibility(true,false)==0 && g.map.DifficultTerrainCost(new Vector2Int(6,0),p,1,-1)==0,"cleanup");
        g.results.Enqueue(1);
        for(int i=0;i<4;i++)g.results.Enqueue(2);
        g.RunHide(g.CastInsects(new Vector2Int(10,0),1,5));
        AssertHide(g.combat.Hp==hp-30 && !g.SurfaceEndAvailable(-1),"cast damage and turn limit");
        g.worldRounds=100;
        g.RefreshConcentration();
        AssertHide(!g.IsConcentrating && g.surfaceHazard==null,"ten minute expiry");
        System.Console.WriteLine("PASS: Insect Plague dive, surfacing, light obscurement, terrain, turns, upcasting and expiry");
    }
}
