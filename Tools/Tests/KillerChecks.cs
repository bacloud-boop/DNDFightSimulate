using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckPhantasm()
    {
        var g=WallGame();g.visionColumn="7";g.visionRow="1";g.dangerousPhantasm=true;
        g.phantasmDescription="热浪与火墙";g.opaquePhantasm=true;g.apparentDamage="火焰";
        AssertHide(g.PhantasmError()=="","visible phantasm target");
        var image=g.CapturePhantasm();
        g.results.Enqueue(20);
        g.RunHide(g.CastPhantasm(image,5));
        AssertHide(!g.IsConcentrating,"initial intelligence save");
        g.results.Enqueue(1);
        g.RunHide(g.CastPhantasm(image,5));
        AssertHide(g.BelievesPhantasm(-1)&&!g.MonsterSeesPlayer&&g.PlayerSeesMonster&&g.PhantasmCanHurt(),"target-only and five-foot edge");
        g.ObserveImageContact(-1,new Vector2Int(8,0),new Vector2Int(5,0),1,false);
        AssertHide(g.BelievesPhantasm(-1),"physical contact cannot disprove the mental image");
        int hp=g.combat.Hp;
        g.results.Enqueue(2);g.results.Enqueue(8);
        g.RunHide(g.HarmWithPhantasm());g.RunHide(g.HarmWithPhantasm());
        AssertHide(g.combat.Hp==hp-10&&g.combat.ActionAvailable&&!g.PhantasmCanHurt(),"one free 2d8 per player turn");
        g.worldRounds++;
        AssertHide(g.PhantasmCanHurt(),"new player turn");
        image.Origin=new Vector2Int(5,0);
        AssertHide(!g.PhantasmCanHurt(),"out of range");
        g.results.Enqueue(1);
        g.RunHide(g.InvestigatePhantasm(-1));
        AssertHide(g.IsConcentrating&&!g.combat.MonsterActionAvailable,"failed study consumes action");
        g.combat.StartMonsterTurn(false);g.results.Enqueue(20);
        g.RunHide(g.InvestigatePhantasm(-1));
        AssertHide(g.phantasm==null&&!g.IsConcentrating&&g.MonsterSeesPlayer&&g.results.Count==0,"successful study");
    }
    static void CheckWeird()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(6,0))&&g.map.Lock(),"Weird placement");
        g.combat.GrantPlayerTemporaryHp(50);
        g.weirdTargets.Add(-1);g.weirdTargets.Add(0);
        AssertHide(g.WeirdError()==""&&g.WeirdCovered(Vector2Int.zero).Count==2,"30 foot boundary");
        g.visionColumn="20";g.visionRow="20";
        AssertHide(g.WeirdError()!="","out of range");
        g.visionColumn="1";g.visionRow="1";
        AssertHide(!SanctuaryPrimaryDamage(DirectSpell.Find("Weird")),"area spell bypasses sanctuary");
        g.results.Enqueue(1);g.results.Enqueue(1);
        for(int i=0;i<10;i++)g.results.Enqueue(1);
        g.results.Enqueue(20); // concentration after self damage
        int before=g.combat.Hp;
        g.RunHide(g.CastWeird(Vector2Int.zero,new System.Collections.Generic.List<int>{0,-1},1));
        AssertHide(g.combat.Hp==before-10 && g.WeirdFear(-1) && g.WeirdFear(0) && !g.KillerPenalty(-1),"shared dice, separate fear");
        AssertHide(!g.FearAllowsMovement(-1,new Vector2Int(5,0))&&g.FearAllowsMovement(-1,new Vector2Int(7,0)),"fear source is caster");
        AssertHide(g.MentalDisadvantage(-1) && !g.FearSpellActive(-1),"visible fear without forced flight");
        g.vision.BaseLight=2;
        AssertHide(!g.MentalDisadvantage(-1) && !g.FearAllowsMovement(-1,new Vector2Int(5,0)),"unseen source retains movement limit");
        g.vision.BaseLight=0;
        g.results.Enqueue(20);g.QueueKillerSave(0);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.ActorFrightened(0)&&g.ActorFrightened(-1)&&g.IsConcentrating,"individual end");
        g.results.Enqueue(1);for(int i=0;i<5;i++)g.results.Enqueue(3);
        g.QueueKillerSave(-1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==before-25&&g.results.Count==0,"recurring 5d10");
        g.QueueKillerSave(-1);
        g.ClearPowerHealConditions(-1);
        AssertHide(!g.IsConcentrating && !g.ActorFrightened(-1) && g.startStatuses.Count==0,"heal removes last fear");
        g.steedRules=new OtherworldlySteedRules(5,SteedKind.Fey);
        var unit=g.steed=g.steedRules.CreateUnit(58);unit.FearImmune=true;int initial=unit.Hp;
        AssertHide(g.map.AddSummon(unit,new Vector2Int(3,1)),"immune summon placement");
        g.results.Enqueue(20);g.results.Enqueue(1);
        for(int i=0;i<10;i++)g.results.Enqueue(2);
        g.RunHide(g.CastWeird(Vector2Int.zero,new System.Collections.Generic.List<int>{-1,unit.Id},1));
        AssertHide(g.combat.Hp==before-35 && unit.Hp==initial-20 && !g.IsConcentrating && !g.WeirdFear(unit.Id),"initial half and immune full damage");
        Console.WriteLine("PASS: Weird area, caster fear, light, concentration, per-target saves, immunity and removal");
    }
    static void CheckKiller()
    {
        CheckWeird();
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Lock() && g.KillerError()!="","too far");
        g.map.Unlock();g.map.Select(0);g.map.Lock();
        g.vision.BaseLight=2;
        AssertHide(g.KillerError()!="","target must be visible");
        g.vision.BaseLight=0;
        AssertHide(g.KillerError()=="","visible in range");
        int hp=g.combat.Hp;
        var ward=g.sanctuaryEffects.Add(-1,-1,30,g.worldRounds);
        g.results.Enqueue(1);
        var interrupted=g.CastKiller(-1,1,4);
        AssertHide(interrupted.MoveNext(),"sanctuary gate before initial save");
        var check=(System.Collections.IEnumerator)interrupted.Current;
        while(check.MoveNext()){
            if(check.Current is System.Collections.IEnumerator nested)g.RunHide(nested);
            if(g.sanctuaryChoosing)g.sanctuaryDecision=0;
        }
        AssertHide(!interrupted.MoveNext() && !g.IsConcentrating && g.combat.Hp==hp,"failed sanctuary prevents effect");
        g.sanctuaryEffects.Clear();
        g.results.Enqueue(20);
        foreach(int die in new[]{1,2,3,5})g.results.Enqueue(die);
        g.RunHide(g.CastKiller(-1,1,4));
        AssertHide(g.combat.Hp==hp-5 && !g.IsConcentrating && !g.MentalDisadvantage(-1),"save halves and ends");
        g.results.Enqueue(1);
        for(int i=0;i<5;i++)g.results.Enqueue(6);
        g.RunHide(g.CastKiller(-1,1,5));
        AssertHide(g.combat.Hp==hp-35 && g.MentalDisadvantage(false) && !g.MentalDisadvantage(true)
            && !g.FearDisadvantage(-1) && g.IsConcentrating,"upcast and independent check/attack penalty");
        g.QueueKillerSave(0);
        AssertHide(g.startStatuses.Count==0,"wrong turn");
        g.results.Enqueue(1);
        for(int i=0;i<5;i++)g.results.Enqueue(2);
        g.QueueKillerSave(-1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==hp-45 && g.NightmareActive(-1),"repeat failure rerolls upcast dice");
        g.results.Enqueue(20);
        g.QueueKillerSave(-1);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.IsConcentrating&&!g.NightmareActive(-1)&&g.combat.Hp==hp-45,"repeat save ends without damage");
        g.results.Enqueue(1);
        for(int i=0;i<4;i++)g.results.Enqueue(1);
        g.RunHide(g.CastKiller(-1,1,4));
        g.QueueKillerSave(-1);g.EndConcentration("test");
        AssertHide(g.startStatuses.Count==0 && !g.MentalDisadvantage(false) && g.results.Count==0,"queued effects cleared");
        Console.WriteLine("PASS: Phantasmal Killer range, sight, save, scaling, check penalty, repeat damage and concentration");
    }
}
