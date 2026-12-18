using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckKiller()
    {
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
