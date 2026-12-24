using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    static void CheckBestowCurse()
    {
        var g=MindGame();
        var q=new SpellInput(false,5,3);
        var route=g.SpellRoutes.Find(BestowName);
        AssertHide(route.Error(q)==""&&route.Aftermath&&WallGame().BestowError(-1,3)!="","curse is touch only");
        g.bestowAbility=3;
        var cast=route.Prepare(q);
        g.bestowTarget=0;g.bestowAbility=2;
        g.results.Enqueue(1);g.RunHide(cast(q));
        AssertHide(g.CursedAbility(-1,3)&&!g.CursedAbility(-1,2)&&g.IsConcentrating&&g.HidePerceptionDisadvantage(-1),"curse snapshots ability and target");
        g.results.Enqueue(14);g.results.Enqueue(2);
        var save=g.RollD20Test(false,ability:3);
        AssertHide(save.Value==2&&save.Dice.Length==2,"selected save disadvantage");
        g.results.Enqueue(15);
        AssertHide(g.RollD20Test(false,true,ability:3).Value==15&&g.results.Count==0,"advantage cancels disadvantage");
        g.worldRounds=10;g.RefreshConcentration();
        AssertHide(!g.IsConcentrating&&g.LeadingCurse(-1)==null,"third-level expiry");
        AssertHide(BestowDuration(4)==100&&BestowDuration(5)==4800&&BestowDuration(6)==4800&&
            BestowDuration(7)==14400&&BestowDuration(8)==14400&&BestowDuration(9)==long.MaxValue,"slot durations");
        g=MindGame();
        g.results.Enqueue(20);g.RunHide(g.CastBestow(-1,CurseMode.Attacks,0,5,3));
        AssertHide(!g.IsConcentrating&&g.bestowEffects.Count==0,"successful save");
        g.results.Enqueue(1);g.RunHide(g.CastBestow(-1,CurseMode.Attacks,0,5,9));
        AssertHide(!g.IsConcentrating&&g.EvilGoodAttackPenalty(-1,0)&&!g.BestowAttackPenalty(-1,1),"attacks against caster only");
        g.results.Enqueue(1);g.RunHide(g.CastBestow(-1,CurseMode.Ability,0,5,4));
        AssertHide(g.CursedAbility(-1,0)&&!g.BestowAttackPenalty(-1,0),"same DC most recent wins");
        g.ApplyGreaterRestoration(-1,RestorationChoice.Bestow);
        AssertHide(!g.IsConcentrating&&g.BestowAttackPenalty(-1,0),"one removal restores the older curse");
        g.results.Enqueue(1);g.RunHide(g.CastBestow(-1,CurseMode.Damage,0,5,5));
        var source=new long[13];source[1]=4;
        g.results.Enqueue(3);g.results.Enqueue(6);
        int amount=g.ApplyMappedDamagePacket(-1,0,source,true);
        AssertHide(amount==13&&g.combat.Hp==987&&source[8]==0&&g.curseRolls.Count==1,"critical damage shared packet without mutating base");
        g.RunHide(g.DrainDamageEffects());
        g.results.Enqueue(4);
        AssertHide(g.ApplyMappedAreaDamage(-1,0,6,5,"test")==10&&g.combat.Hp==977,"one area spell rider");
        g.combat.DamageImmunity=(player,type)=>type==5;
        AssertHide(g.ApplyMappedAreaDamage(-1,0,6,5,"test")==0&&g.combat.Hp==977,"immune to original damage");
        AssertHide(g.ApplyMappedAreaDamage(-1,0,3,1,"breath",spellDamage:false)==3&&
            g.ApplyMappedDamagePacket(-1,1,source)==4&&g.results.Count==0,"other sources and nonspell breath");
        g.RemoveCreatureCurses(-1);
        AssertHide(g.LeadingCurse(-1)==null&&g.bestowEffects.Count==0,"remove curse clears all casts");
        g=MindGame();
        g.results.Enqueue(1);g.RunHide(g.CastBestow(-1,CurseMode.Dodge,0,5,5));
        g.combat.StartMonsterTurn(false);g.StartBestowTurn(-1);
        g.results.Enqueue(1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.MonsterDodgeActive&&!g.combat.MonsterActionAvailable,"curse forces dodge action");
        g.combat.StartMonsterTurn(false);g.StartBestowTurn(-1);
        g.results.Enqueue(20);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.combat.MonsterDodging&&g.combat.MonsterActionAvailable&&g.LeadingCurse(-1)!=null,"save applies for one turn only");
        g.results.Enqueue(1);g.RunHide(g.CastBestow(0,CurseMode.Dodge,0,5,5));
        g.StartBestowTurn(0);g.results.Enqueue(1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.PlayerDodgeActive&&!g.combat.ActionAvailable&&g.combat.BonusActionAvailable,"player dodge consumes only ordinary action");
        g.results.Enqueue(1);g.results.Enqueue(12);
        AssertHide(g.RollD20Test(true,ability:1).Value==12&&g.results.Count==0,"dodge gives dexterity save advantage");
        g.ResetBestow();
        AssertHide(!g.PlayerDodgeActive&&g.bestowEffects.Count==0,"clean reset");
        Console.WriteLine("PASS: Bestow Curse timing, saves, targets, dodge, damage, and removal");
    }
}
