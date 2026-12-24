using System;
using System.Collections.Generic;
using UnityEngine;
using ScreenRule=SiteWard.Screen;

public sealed partial class TrainingGame
{
    void FinishSiteTest(int rounds)
    {
        AssertHide(minuteCast!=null&&minuteCast.Required==rounds,"channel duration");
        for(int i=1;i<rounds;i++)AssertHide(minuteCast.Clock.Continue(i+1,i),"continue ward");
        worldRounds=rounds;RunHide(FinishMinuteCasting());
        AssertHide(!IsConcentrating&&siteWards.Count==1,"ward remains without concentration");
    }
    static void CheckSiteWards()
    {
        var g=WallGame();
        g.visionColumn="3";g.visionRow="1";
        var route=g.SpellRoutes.Find(CircleName);
        var q=new SpellInput(false,1,4);
        AssertHide(route.StartFocus&&route.Aftermath&&route.Prepare(q)==null,"must select a creature category");
        g.circleMask=1<<13;
        var cast=route.Prepare(q);
        AssertHide(cast!=null,"land in visible range: "+route.Error(q));
        g.circleReversed=true;g.circleMask=1<<2;g.visionColumn="1";cast(q);
        g.FinishSiteTest(10);
        var c=g.siteWards[0];
        AssertHide(c.Anchor.x==2&&!c.Reverse&&c.Affects(13)&&!c.Affects(2)&&c.Until==1210,"upcast and snapshot");
        AssertHide(!g.CircleProtects(0,-1),"humanoid not affected");
        g.monsterProfile.TryApply(13,2);
        AssertHide(g.EvilGoodAttackPenalty(-1,0)&&g.NewCharmImmune(0,-1)&&g.NewFearImmune(0,-1),"circle protection");
        g.map.StartMonsterMovementTurn(40);
        AssertHide(g.map.MoveMonster(new Vector2Int(5,0))&&!g.map.CanMoveMonsterTo(new Vector2Int(4,0)),"cannot voluntarily enter");
        AssertHide(!g.CircleWalkAllowed(-1,new Vector2Int(0,3)),"crossing even with both ends outside");
        var failed=new HashSet<int>();
        g.results.Enqueue(1);g.RunHide(g.CageEscape(-1,new Vector2Int(3,0),1,failed));
        AssertHide(failed.Contains(-1)&&g.results.Count==0,"charisma failure");
        failed.Clear();g.results.Enqueue(20);g.RunHide(g.CageEscape(-1,new Vector2Int(3,0),1,failed));
        AssertHide(failed.Count==0&&g.results.Count==0,"charisma success");
        AssertHide(g.map.ForceWindStep(-1,new Vector2Int(4,0)),"forced crossing permitted");
        AssertHide(g.map.CanMoveMonsterTo(new Vector2Int(5,0)),"exit permitted");
        c.Reverse=true;
        AssertHide(!g.map.CanMoveMonsterTo(new Vector2Int(5,0))&&!g.CircleProtects(0,-1),"inverted circle");
        g.worldRounds=1210;AssertHide(g.map.CanMoveMonsterTo(new Vector2Int(5,0)),"expiry");
        g=WallGame();
        g.visionColumn="3";g.visionRow="1";g.sanctumWidth="3";
        g.sanctumScreens=ScreenRule.Sound|ScreenRule.Sight|ScreenRule.Planes|ScreenRule.Sensors|ScreenRule.Teleport;
        q=new SpellInput(false,1,4);route=g.SpellRoutes.Find(SanctumName);
        cast=route.Prepare(q);
        AssertHide(cast!=null,"sanctum: "+route.Error(q));
        g.sanctumScreens=0;g.sanctumWidth="30";
        AssertHide(route.Prepare(q)==null,"size invalid");
        cast(q);g.FinishSiteTest(100);
        var w=g.siteWards[0];
        AssertHide(!w.Crosses(2,0,4,2)&&w.Crosses(0,0,2,0)&&w.Crosses(0,0,8,0)&&!w.Crosses(0,3,8,3),"square clipping");
        AssertHide(!g.PlayerSeesMonster&&!g.MonsterSeesPlayer&&!g.HidingCanHear(0,-1)&&!g.WallAttackBlocked(0,-1),"screens do not create solid walls");
        AssertHide(!g.map.CanTeleportPlayer(new Vector2Int(2,0),30)&&g.map.CanTeleportPlayer(new Vector2Int(5,0),30),"only crossing teleports blocked");
        g.visionColumn="3";g.visionRow="1";
        AssertHide(g.SensorError(true)!=""&&g.SensorError(false)!=""&&g.SensorCrossing(Vector2Int.zero,new Vector2Int(5,0)),"sensor creation and transit");
        g.map.StartMonsterMovementTurn(40);
        AssertHide(g.map.MoveMonster(new Vector2Int(3,0))&&g.PlanarWard(-1)&&g.BanishTargetError(-1)!="","walk through, block planar travel");
        AssertHide(g.DivinationTargetError("Guidance",false)=="","sensors and targeting independent");
        w.Screens|=ScreenRule.Divination;
        AssertHide(g.DivinationTargetError("Guidance",false)!=""&&!g.HiddenFromRemoteView(-1),"direct targeting only");
        AssertHide(g.map.SetActorScene(-1,1)&&g.map.RestoreSceneBody(-1,0,new Vector2Int(3,0),out _)&&!w.Covers(g.map.Monster),"return outside protected area");
        g.worldRounds=100+DayRounds;
        AssertHide(g.PlayerSeesMonster&&!g.silence.BlocksSound(0,0,8,0,g.worldRounds),"sound and sight expiry");
        for(int i=1;i<365;i++){
            g.worldRounds=100+i*DayRounds;
            g.RunHide(g.FinishSiteWard(new SiteWard{Scene=0,Side=3,Anchor=w.Anchor,Slot=4,Screens=ScreenRule.Sound}));
        }
        AssertHide(g.siteWards.Count==1&&g.siteWards[0].Until==long.MaxValue,"365 distinct days");
        g.ResetSiteWards();
        AssertHide(g.siteWards.Count==0&&g.sanctumDays.Count==0,"reset ward progress");
        Console.WriteLine("PASS: Magic Circle and Private Sanctum boundaries, options and timing");
    }
}
