using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    static TrainingGame MindGame()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.InitializeGrease();
        g.InitializeEntangle();
        g.InitializeWalls();
        g.InitializeHaste();
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(1,0))&&g.map.Lock(),"adjacent target");
        return g;
    }
    static void CheckMindAndRays()
    {
        var g=MindGame();
        g.CastMindBlank(-1);
        AssertHide(!g.MindBlank(-1),"consent required");
        g.mindWilling=true;
        g.CastMindBlank(-1);
        g.CastMindBlank(0);
        AssertHide(g.MindBlank(0)&&g.MindBlank(-1)&&!g.IsConcentrating,"independent wards");
        AssertHide(g.combat.AdjustIncomingTypedDamage(false,12,10)==0 &&
            g.combat.AdjustIncomingTypedDamage(true,12,9)==12 && g.NewCharmImmune(-1,0),"psychic and charm only");
        g.RunHide(g.CastDance(-1,1));
        AssertHide(!g.IsConcentrating,"ward blocks mind control");
        g.worldRounds=14400;
        AssertHide(!g.MindBlank(-1)&&g.combat.AdjustIncomingTypedDamage(false,12,10)==12,"ward exact expiry");
        g=MindGame();
        g.results.Enqueue(20);
        g.RunHide(g.CastDance(-1,1));
        AssertHide(g.DanceActive(-1)&&!g.DancePenalty(-1)&&g.combat.MonsterSpeed==0,"successful save still dances");
        g.ApplySharedTurnEnd(0);
        AssertHide(g.DanceActive(-1),"caster turn does not clear target");
        g.ApplySharedTurnEnd(-1);
        AssertHide(!g.IsConcentrating&&g.combat.MonsterSpeed>0,"ends on target turn");
        g.results.Enqueue(1);
        g.RunHide(g.CastDance(-1,1));
        g.NoteCharmDamage(-1,0,2);
        AssertHide(g.CharmedBy(-1,0)&&g.FaerieAdvantage(-1,true)&&!g.FaerieAdvantage(-1,true,-1)
            &&g.EvilGoodAttackPenalty(-1,0),"charm persists after damage, attack modifiers");
        g.results.Enqueue(16);g.results.Enqueue(3);
        AssertHide(g.RollD20Test(false,ability:1).Value==3,"Dex disadvantage");
        g.combat.StartMonsterTurn();
        g.results.Enqueue(20);
        g.RunHide(g.EscapeDance(-1));
        AssertHide(!g.IsConcentrating&&!g.CharmedBy(-1,0)&&!g.combat.MonsterActionAvailable,"save costs action");
        g=MindGame();
        g.results.Enqueue(20);
        g.RunHide(g.CastDance(0,1));
        g.ApplySharedTurnEnd(0);
        AssertHide(g.DanceActive(0),"successful self save through next turn");
        g.ApplySharedTurnEnd(0);
        AssertHide(!g.DanceActive(0),"self cleared");
        Console.WriteLine("PASS: Mind Blank consent, allies, immunity and expiration, Dance save branches, attacks, escape and turn timing");

        g=WallGame();
        AssertHide(g.PlayerBurningTemplate(out var cone,60)&&g.SprayTargets(cone).Count==1,"60ft spray");
        foreach(int die in new[]{1,8,8,6,7})g.results.Enqueue(die);
        g.RunHide(g.CastPrismaticSpray(cone,1));
        AssertHide(g.IndigoBound(-1)&&g.PrismBlind(-1)&&g.results.Count==0,"reroll eight, two effects on same save");
        g.results.Enqueue(20);
        g.QueuePrismStart(0);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(!g.PrismBlind(-1)&&g.IndigoBound(-1),"violet cleared independently");
        g=WallGame();
        int before=g.combat.Hp;
        g.results.Enqueue(20);g.results.Enqueue(2);
        for(int i=0;i<12;i++)g.results.Enqueue(1);
        g.RunHide(g.CastPrismaticSpray(cone,1));
        AssertHide(g.combat.Hp==before-6&&g.results.Count==0,"acid half damage");
        Console.WriteLine("PASS: Prismatic Spray cone, double rays, repeats, separate conditions and saved damage");
    }
}
