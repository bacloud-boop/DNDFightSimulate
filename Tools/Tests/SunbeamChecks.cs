using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckSunbeam()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(12,0)) && g.map.Lock(),"sunbeam placement");
        g.vision.BaseLight=2;
        var line=g.SunbeamTemplate();
        AssertHide(line.Valid && line.LengthFeet==60 && line.Intersects(12,0,1) && !line.Intersects(13,0,1),"sunbeam length");
        AssertHide(g.PlayerLightningTemplate(out var bolt) && bolt.LengthFeet==100,"lightning length unchanged");
        AssertHide(g.combat.TryUseMagicAction(),"pay initial action");
        g.results.Enqueue(1);
        for(int i=0;i<6;i++)g.results.Enqueue(3);
        int hp=g.combat.Hp;
        g.RunHide(g.CastSunbeam(line,1,6));
        AssertHide(g.SunbeamActive && g.ActorBlinded(-1) && g.combat.Hp==hp-18 && g.results.Count==0,"failed save and shared radiant damage");
        AssertHide(g.vision.Zones.Exists(z=>z.Sunlight && z.LightGroup==SunbeamGroup) &&
            g.vision.Light(30,0,0)==0 && g.vision.Light(60,0,0)==1 && g.vision.Light(65,0,0)==2,"sunlight edges");
        AssertHide(g.SunbeamRepeatError(line)!="","no unpaid use");
        g.StartTerrainTurn(-1,false);
        AssertHide(g.ActorBlinded(-1),"blind during monster turn");
        g.combat.EndRound(false);
        g.StartTerrainTurn(0,false);
        AssertHide(!g.ActorBlinded(-1) && g.SunbeamRepeatError(line)=="","next turn clears blindness");
        g.results.Enqueue(20);
        for(int i=0;i<6;i++)g.results.Enqueue(3);
        g.RunHide(g.RepeatSunbeam(line));
        AssertHide(g.combat.Hp==hp-27 && !g.ActorBlinded(-1) && !g.combat.ActionAvailable && g.concentrationExpiresWorld==10,"repeat pays, saves and does not extend");
        g.sunbeamBlind[-1]=g.FriendsIdentity(-1);
        AssertHide(g.EndAuxiliaryCondition(-1,0,0)>0 && !g.ActorBlinded(-1),"restoration clears blindness");
        g.EndConcentration("test");
        AssertHide(!g.SunbeamActive && g.vision.Light(30,0,0)==2,"light ends with focus");
        System.Console.WriteLine("PASS: Sunbeam line length, sunlight, turn boundary, repeat action and restoration");
    }
}
