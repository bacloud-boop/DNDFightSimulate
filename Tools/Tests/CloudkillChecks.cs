using UnityEngine;

public sealed partial class TrainingGame
{
    static void CheckCloudkill()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.InitializeGrease();
        g.InitializeSurfaceHazards();
        g.map.Select(2);
        var cell=new Vector2Int(11,0);
        AssertHide(g.map.Place(false,cell) && g.map.SetWater(cell,true) && g.map.Lock(),"cloud map");
        g.RunHide(g.CastSurfaceHazard(new Vector2Int(6,0),1,5,SurfaceKind.Cloudkill));
        AssertHide(!g.WhispersSafeCell(-1,new Vector2Int(6,0),1),"forced escape avoids clouds");
        AssertHide(g.CloudActive && g.Visibility(true,false)==2 && !g.InSurfaceHazard(-1),"poison fog blocks sight");
        AssertHide(g.map.DifficultTerrainCost(new Vector2Int(4,0),new Vector2Int(5,0),1,0)==0,"no difficult terrain");
        int before=g.combat.Hp;
        g.results.Enqueue(1);
        for(int i=0;i<5;i++)g.results.Enqueue(3);
        g.StartTerrainTurn(0,false);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.surfaceHazard.X==8 && g.combat.Hp==before-15 && !g.SurfaceEndAvailable(-1),"drift entry and turn limit");
        g.StartTerrainTurn(-1,false);
        g.map.StartMonsterMovementTurn(30);
        AssertHide(g.map.SwitchWaterState(false,true) && !g.SurfaceEndAvailable(-1) && g.Visibility(false,true)==0,"diving skips gas");
        AssertHide(g.map.SwitchWaterState(false,false),"resurface");
        g.results.Enqueue(20);
        for(int i=0;i<5;i++)g.results.Enqueue(3);
        g.RunHide(g.DrainGreaseEntries());
        g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(g.combat.Hp==before-22 && g.results.Count==0,"half damage only once after surfacing");
        g.surfaceHazard.X=18;
        g.RunHide(g.DriftCloud(g.surfaceHazard.Revision));
        AssertHide(g.surfaceHazard.X==20 && g.surfaceHazard.Covers(new Vector2Int(19,0),1),"keep overlapping part off board");
        g.RunHide(g.DriftCloud(g.surfaceHazard.Revision));
        g.RunHide(g.DriftCloud(g.surfaceHazard.Revision));
        AssertHide(!g.CloudActive && !g.IsConcentrating,"fully outside");
        g.RunHide(g.CastSurfaceHazard(new Vector2Int(6,0),1,7,SurfaceKind.Cloudkill));
        g.surfaceHazard.X=0;
        var move=g.DriftCloud(g.surfaceHazard.Revision);
        AssertHide(g.surfaceHazard.Dice==7 && move.MoveNext() && g.cloudDirectionPending,"overlap direction requested");
        g.cloudDirection=2;
        g.RunHide(move);
        AssertHide(!g.cloudDirectionPending && System.Math.Abs(g.surfaceHazard.Y-2)<.0001,"move south");
        AssertHide(CloudTouches(0,0,2,0,1,4) && !CloudTouches(0,0,2,0,1,4.01),"swept area");
        g.EndConcentration("test");
        AssertHide(g.Visibility(true,false)==0 && g.startStatuses.Count==0,"cleanup");
        for(int i=0;i<10;i++)g.results.Enqueue(i==0?20:1);
        g.results.Enqueue(1);
        g.RunHide(g.CastSurfaceHazard(cell,1,9,SurfaceKind.Incendiary));
        AssertHide(g.combat.Hp==before-27 && g.surfaceHazard.Dice==10 && g.concentrationExpiresWorld==10,"fixed 10d8 fire, half on dex save");
        AssertHide(g.CloudDirectionAllowed(0) && !g.CloudDirectionAllowed(4),"cannot drift toward caster");
        move=g.DriftCloud(g.surfaceHazard.Revision);
        AssertHide(move.MoveNext() && g.cloudDirectionPending,"fire cloud picks direction even away from player");
        g.cloudDirection=0;
        g.RunHide(move);
        AssertHide(g.surfaceHazard.X==13 && g.results.Count==0,"overlap during drift does not retrigger");
        g.EndConcentration("test");
        System.Console.WriteLine("PASS: Incendiary Cloud damage, duration and mandatory direction");
        System.Console.WriteLine("PASS: Cloudkill drift, chosen direction, overlap, water, visibility and exit");
    }
}
