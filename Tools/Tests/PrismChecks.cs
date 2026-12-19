using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static TrainingGame PrismGame()
    {
        var g=WallGame();g.wallDraftName="Prismatic Wall";var plan=g.PlanWall(g.wallDraftName);
        AssertHide(plan.Error=="","valid prismatic wall");g.CastPrism(plan,1);
        AssertHide(!g.IsConcentrating&&g.WallSight(0,0,40,0)&&g.WallSpellBlocked(0,-1,"Fire Bolt"),"non-focus wall, opacity and indigo");
        return g;
    }
    static void CheckPrisms()
    {
        var g=WallGame();
        g.results.Enqueue(20);
        g.RunHide(g.CastStoneCurse(-1,1));
        AssertHide(g.FleshStopped(-1)&&!g.FleshRestrained(-1),"stone save slows until caster turn");
        g.QueuePrismStart(0);
        AssertHide(!g.FleshStopped(-1)&&!g.IsConcentrating,"speed restored");
        long baseWeight=g.monsterWeight.Weight.TotalOunces;
        for(int i=0;i<4;i++)g.results.Enqueue(1);
        g.RunHide(g.CastStoneCurse(-1,1));
        AssertHide(g.FleshRestrained(-1)&&!g.Petrified(-1),"stone initial failed save");
        for(int i=0;i<3;i++)g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(g.Petrified(-1)&&g.monsterWeight.Weight.TotalOunces==10*baseWeight,"three repeat failures petrify and multiply body weight");
        g.EndConcentration("interruption");AssertHide(!g.Petrified(-1),"short concentration reverts");
        for(int i=0;i<4;i++)g.results.Enqueue(1);
        g.RunHide(g.CastStoneCurse(-1,1));
        for(int i=0;i<3;i++)g.RunHide(g.EndDaggersTurn(-1));
        g.worldRounds=10;g.RefreshConcentration();
        AssertHide(g.Petrified(-1)&&!g.IsConcentrating&&g.RestoreStone(-1)&&!g.Petrified(-1),"sustained stone until cured");
        Console.WriteLine("PASS: Flesh to Stone speed, restraint, repeated saves, interrupted and persistent petrification");
        g=PrismGame();var w=g.walls[0];
        g.ObservePrismMove(0,g.map.Player,new Vector2Int(6,0),1,1,false);
        AssertHide(g.startStatuses.Count==0,"caster protected");
        for(int i=0;i<5;i++)
        {
            g.results.Enqueue(1);
            for(int j=0;j<12;j++)g.results.Enqueue(1);
        }
        g.results.Enqueue(1);g.results.Enqueue(1);g.results.Enqueue(1); // Indigo restraint causes disadvantage on the violet save.
        int hp=g.combat.Hp;
        g.RunHide(g.ResolvePrism(new StartStatus{Kind=PrismPass,Actor=-1,Revision=w.Revision}));
        AssertHide(g.results.Count==0&&g.combat.Hp==hp-60&&g.IndigoBound(-1)&&g.PrismBlind(-1),"all seven saves");
        for(int j=0;j<3;j++)
        {
            g.results.Enqueue(1);
            g.RunHide(g.EndDaggersTurn(-1));
        }
        AssertHide(g.Petrified(-1)&&!g.IndigoBound(-1)&&g.ActorStunned(-1),"three failures petrify");
        g.results.Enqueue(1);g.QueuePrismStart(0);g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.map.SceneOf(-1)<0&&g.combat.MonsterDeparted&&g.combat.Hp>0,"violet departure, not death");
        g=PrismGame();w=g.walls[0];
        var damage=new long[13];damage[4]=24;
        AssertHide(!PrismThreshold(0,damage)&&!PrismThreshold(0,damage),"no accumulation");
        damage[4]=25;damage[6]=59;damage[5]=25;
        AssertHide(PrismThreshold(0,damage)&&!PrismThreshold(2,damage)&&PrismThreshold(4,damage),"typed limits");
        damage[6]=60;AssertHide(PrismThreshold(2,damage),"yellow threshold");
        g.BreakLayer(w,2);AssertHide(w.Layer==0,"cannot skip layers");
        for(int i=0;i<5;i++)g.BreakLayer(w,i);
        g.vision.AddZone(false,0,0,3,0);g.CheckAllPrismElements();
        AssertHide(w.Layer==6&&!g.WallSpellBlocked(0,-1,"Fire Bolt"),"daylight removes indigo");
        g.BreakLayer(w,6);
        AssertHide(!g.LiveWall(w)&&!g.WallSight(0,0,40,0),"all layers removed");
        Console.WriteLine("PASS: Prismatic Wall saves, individual damage thresholds, protected actor, ordered removal, petrification and permanent violet departure");
    }
}
