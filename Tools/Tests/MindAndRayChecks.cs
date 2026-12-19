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
    static void CheckHolyAndGuard()
    {
        var g=MindGame();
        g.CastHolyAura(new System.Collections.Generic.List<int>{0},1);
        AssertHide(g.HolyAura(0)&&!g.HolyAura(-1)&&g.EvilGoodAttackPenalty(-1,0)&&!g.EvilGoodAttackPenalty(0,0),"selected ally and external attackers only");
        g.results.Enqueue(3);g.results.Enqueue(19);
        AssertHide(g.RollD20Test(true,ability:4).Value==19,"Holy Aura also enhances Intelligence saves");
        g.RunHide(g.HolyMeleeHit(-1,0));
        AssertHide(!g.ActorBlinded(-1),"humanoid unaffected");
        g.monsterProfile.TryApply(13,2);
        g.terrainActor=-1;
        g.results.Enqueue(1);
        g.RunHide(g.HolyMeleeHit(-1,0));
        g.EndConcentration("test");
        g.ApplySharedTurnEnd(-1);
        AssertHide(g.ActorBlinded(-1)&&!g.HolyAura(0),"blind through current turn despite focus loss");
        g.ApplySharedTurnEnd(-1);
        AssertHide(!g.ActorBlinded(-1),"ends after next turn");
        g.monsterProfile.TryApply(7,2);
        g.CastHolyAura(new System.Collections.Generic.List<int>{0},1);
        g.terrainActor=0;
        g.results.Enqueue(1);
        g.RunHide(g.HolyMeleeHit(-1,0));
        AssertHide(g.ActorBlinded(-1),"Fiend opportunity attack");
        g.ApplySharedTurnEnd(-1);
        AssertHide(!g.ActorBlinded(-1),"off-turn blindness ends after one turn");
        g=WallGame();
        var cell=new Vector2Int(5,0);
        AssertHide(g.GuardError(g.map.Player)!=""&&g.GuardError(cell)=="","visible empty footprint");
        g.CastFaithGuard(cell,1);
        AssertHide(!g.map.CanPlaceSummon(cell,1)&&!g.map.CanMoveMonsterTo(new Vector2Int(4,0))&&
            g.startStatuses.Count==0&&!g.IsConcentrating,"occupied, no immediate damage or focus");
        AssertHide(g.MonsterWallRoute(5,true).Count>0,"detour around guard");
        int before=g.combat.Hp;
        g.combat.MonsterEnergyResistance=11;
        g.GuardTurnStart(-1);
        g.results.Enqueue(1);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.combat.Hp==before-10&&g.faithGuards[0].Dealt==10,"post resistance budget");
        g.combat.MonsterEnergyResistance=-1;
        AssertHide(g.map.MoveMonster(new Vector2Int(7,0))&&g.map.MoveMonster(new Vector2Int(7,1))&&g.startStatuses.Count==1,"first move separate from start and once per turn");
        g.results.Enqueue(20);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.combat.Hp==before-20,"saved half damage");
        for(int i=0;i<2;i++)
        {
            g.terrainTurn++;
            g.GuardTurnStart(-1);
            g.results.Enqueue(1);
            g.RunHide(g.DrainGreaseEntries());
        }
        AssertHide(g.combat.Hp==before-60&&g.faithGuards.Count==0&&g.map.CanPlaceSummon(cell,2),"threshold releases cells");
        g.CastFaithGuard(cell,1);
        g.worldRounds=4800;
        AssertHide(g.map.CanPlaceSummon(cell,2),"guard expiry");
        Console.WriteLine("PASS: Holy Aura selection, saves and melee blindness, Guardian of Faith occupancy, pathfinding, triggers, damage budget and expiry");
    }
    static void CheckMindAndRays()
    {
        CheckHolyAndGuard();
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
