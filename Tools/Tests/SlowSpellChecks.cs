using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    static void CheckSlow()
    {
        var g = new TrainingGame();
        g.page = "battle";
        g.InitializeHaste();
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(7,0)) && g.map.Lock(),"slow placement");
        g.steedRules = new OtherworldlySteedRules(5,SteedKind.Fey);
        var unit = g.steed = g.steedRules.CreateUnit(58);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(3,1)),"steed placement");
        AssertHide(g.SlowError()!="","selection required");
        g.slowTargets.UnionWith(new[]{0,-1,unit.Id});
        AssertHide(g.SlowError()=="" && g.SlowCovered(Vector2Int.zero).Count==3,"cube includes edge");
        AssertHide(!g.SlowCovered(new Vector2Int(0,1)).Contains(-1),"cube excludes outside");
        int armor=g.combat.PlayerArmorClass, dex=g.PlayerSavingThrowModifier(1), con=g.PlayerSavingThrowModifier(2);
        int monsterDex=g.MonsterSavingThrowModifier(1), mountDex=g.SummonSaveModifier(unit,1);
        AssertHide(g.combat.TryUseMagicAction(),"cast on self");
        foreach(int die in new[]{1,1,1})g.results.Enqueue(die);
        g.RunHide(g.CastSlow(Vector2Int.zero,new List<int>(g.slowTargets),1));
        AssertHide(!g.combat.BonusActionAvailable && !g.combat.PlayerReactionAvailable && !g.combat.MonsterReactionAvailable,"no reaction or second action");
        AssertHide(g.combat.PlayerArmorClass==armor-2 && g.map.PlayerSpeed==15 && g.combat.MonsterSpeed==15,"slow stats");
        AssertHide(g.PlayerSavingThrowModifier(1)==dex-2 && g.PlayerSavingThrowModifier(2)==con &&
            g.MonsterSavingThrowModifier(1)==monsterDex-2 && g.SummonSaveModifier(unit,1)==mountDex-2,"dex saves only");
        g.combat.EndRound(false);
        g.fighter.UseSurge();
        g.combat.AddSurgeAction();
        AssertHide(!g.fighter.CanSurge(20) && g.fighter.ActionSurgeUsed==0 && g.fighter.AttacksPerAction(20)==1,"cannot surge or multiattack");
        AssertHide(g.combat.TryUseBonusAction() && !g.combat.TryUseAction() && !g.combat.MagicActionAvailable,"bonus first");
        g.combat.EndRound(false);
        AssertHide(g.combat.TryUseAction() && !g.combat.TryUseBonusAction(),"action first");
        g.combat.StartMonsterTurn(false);
        AssertHide(g.combat.TryUseMonsterBonusAction() && !g.combat.TryUseMonsterAction(),"monster bonus first");
        AssertHide(unit.BeginTurn(1,false) && unit.AttacksPerAction==1 && !unit.ReactionAvailable && unit.TryUseAction() && !unit.TryUseBonus(),"summon restrictions");
        var check=new SpellInterruption();
        g.results.Enqueue(1);
        g.RunHide(g.CheckSlowCasting(true,new[]{"声音"},check));
        AssertHide(!check.Cancelled && g.results.Count==1,"no somatic roll");
        g.RunHide(g.CheckSlowCasting(true,new[]{"声音","姿势"},check));
        AssertHide(check.Cancelled,"one stops cast");
        g.results.Enqueue(2);
        g.RunHide(g.CheckSlowCasting(true,new[]{"姿势"},check));
        AssertHide(!check.Cancelled,"two continues cast");
        g.results.Enqueue(1);
        g.QueueSlowSave(-1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.Slowed(-1),"failed repeat");
        g.results.Enqueue(20);
        g.QueueSlowSave(0);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.Slowed(0) && g.Slowed(-1) && g.combat.PlayerReactionAvailable && g.map.PlayerSpeed==30 && g.combat.BonusActionAvailable,"independent end preserves unspent resources");
        g.freedomMovement.Begin(new[]{-1},4,0);
        AssertHide(g.combat.MonsterSpeed==30 && !g.combat.MonsterReactionAvailable,"freedom protects speed only");
        var levels=new string[12];
        for(int i=0;i<levels.Length;i++)levels[i]="0";
        levels[1]="5";
        AssertHide(g.classes.TryApply(levels,1),"counterspell class");
        g.spellMetadata=new SpellMetadataSet{spells=new[]{new SpellMetadata{name="Fireball",chineseName="火球术",components=new[]{"声音","姿势"}}}};
        foreach(int die in new[]{1,2,3,4})
        {
            g.combat.StartMonsterTurn(false);
            AssertHide(g.combat.TryUseMonsterAction(),"pay for spell");
            var stopped=new SpellInterruption();
            g.results.Enqueue(die);
            var cast=g.TryInterruptSpell(false,"Fireball",stopped);
            int prompts=0;
            while(cast.MoveNext())
            {
                if(cast.Current is System.Collections.IEnumerator child)g.RunHide(child);
                if(g.counterspellPending){prompts++;g.counterspellDecision=2;}
            }
            AssertHide(prompts==(die==1?0:1) && stopped.Cancelled==(die==1) && !g.combat.MonsterBonusActionAvailable,"gesture roll before counterspell");
        }
        g.worldRounds=10;g.RefreshConcentration();
        AssertHide(!g.IsConcentrating && !unit.Slowed && g.combat.MonsterReactionAvailable && g.combat.MonsterBonusActionAvailable,"expiry");
        System.Console.WriteLine("PASS: Slow cube, per-target expiry, AC, speed, saves, action limits and casting before Counterspell");
    }
}
