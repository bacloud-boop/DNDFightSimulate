using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckRestoration()
    {
        var g=new TrainingGame();
        g.combat.MagicBlocked=()=>g.Befuddled(0);
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Lock() && g.GreaterError(-1)!="","requires touch");
        g.map.Unlock();g.map.Select(0);g.map.Place(false,new Vector2Int(1,0));g.map.Lock();
        AssertHide(g.GreaterError(-1)=="" && g.BefuddlementError()=="","legal visible adjacent target");
        int hp=g.combat.Hp;
        g.results.Enqueue(20);
        for(int i=0;i<10;i++)g.results.Enqueue(1);
        g.RunHide(g.ResolveBefuddlement(0,-1,1));
        AssertHide(g.combat.Hp==hp-5&&!g.Befuddled(-1),"success halves damage");
        g.results.Enqueue(1);
        for(int i=0;i<10;i++)g.results.Enqueue(3);
        g.RunHide(g.ResolveBefuddlement(0,-1,1));
        AssertHide(g.combat.Hp==hp-35 && g.Befuddled(-1) && !g.MonsterSpellReady && g.combat.MonsterCanAct,"failed save, monster can attack");
        g.worldRounds=BefuddlementInterval-1;
        g.RunHide(g.RepeatBefuddlementSaves());
        g.worldRounds++;g.results.Enqueue(1);g.RunHide(g.RepeatBefuddlementSaves());
        AssertHide(g.Befuddled(-1)&&g.results.Count==0,"first 30 days");
        g.worldRounds+=BefuddlementInterval;g.results.Enqueue(20);g.RunHide(g.RepeatBefuddlementSaves());
        AssertHide(!g.Befuddled(-1)&&g.combat.Hp==hp-35,"second 30 days, no recurring damage");

        g.combat.GrantPlayerTemporaryHp(40);
        g.results.Enqueue(1);
        for(int i=0;i<10;i++)g.results.Enqueue(1);
        g.RunHide(g.ResolveBefuddlement(-1,0,0));
        AssertHide(!g.combat.MagicActionAvailable && !g.ArmorSpellAllowed("Shield") && g.combat.ActionAvailable && g.combat.BonusActionAvailable,"casting blocked, normal actions preserved");
        g.ApplyGreaterRestoration(0,RestorationChoice.Befuddlement);
        AssertHide(g.combat.MagicActionAvailable&&!g.Befuddled(0),"restored magic");
        g.combat.ReduceMaxHp(true,4);
        g.charms.Add("Charm Person",-1,0,g.worldRounds);
        g.charms.Add("Charm Monster",-1,0,g.worldRounds);
        g.charms.Add("Charm Monster",0,-1,g.worldRounds);
        g.ApplyGreaterRestoration(0,RestorationChoice.Charm);
        AssertHide(g.charms.Entries.Count==1&&g.combat.PlayerMaxHp==6,"remove only selected actor and condition");
        g.ApplyGreaterRestoration(0,RestorationChoice.MaximumHp);
        AssertHide(g.combat.PlayerMaxHp==10&&g.combat.PlayerHp==6,"restoring max is not healing");
        g.concentrationSpell="脆弱诅咒";g.mark.Cast(true,false,0);
        g.ApplyGreaterRestoration(-1,RestorationChoice.Curse);
        AssertHide(!g.IsConcentrating&&!g.mark.Active,"curse removal");
        g.monsterBreathing.Observe(false,g.worldRounds,10,true);
        g.monsterBreathing.EndTurn(1,g.worldRounds);g.monsterBreathing.EndTurn(2,g.worldRounds);
        g.ApplyGreaterRestoration(-1,RestorationChoice.Exhaustion);
        AssertHide(g.monsterBreathing.SuffocationExhaustion==1&&!g.monsterBreathing.CanBreathe,"one level, not air");
        g.befuddlements.Add(new Befuddlement{Target=-1,Source=0,Identity=g.combat,Next=g.worldRounds+1});
        g.healTarget=-1;g.ApplyHealSpell(6);
        AssertHide(!g.Befuddled(-1),"Heal ends Befuddlement");
        Console.WriteLine("PASS: Befuddlement, magic restrictions, 30-day repeats, Heal and Greater Restoration");
    }
}
