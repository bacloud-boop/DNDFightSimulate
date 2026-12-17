using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckSunburst()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(6,0))&&g.map.Lock(),"sunburst placement");
        g.InitializeHadar();
        var island=new VisionZone{Dark=true};
        foreach(var point in new[]{new Vector2Int(65,0),new Vector2Int(-65,0),new Vector2Int(0,65),new Vector2Int(0,-65)})
            island.Cut(point.x,point.y,60);
        AssertHide(island.Overlaps(0,0,15) && !island.ClearedAt(0,0),"four cuts leave a central island");
        g.vision.AddZone(true,60,0,9,0);
        g.DispelSunburstDarkness(0,Vector2Int.zero);
        AssertHide(g.vision.Light(60,0,0)==0 && g.vision.Light(65,0,0)==2,"partial dispel boundary");
        AssertHide(g.vision.Quality(0,0,60,0,120,0)==0 && g.vision.Quality(0,0,90,0,120,0)==2,"rays across residual darkness");
        g.vision.BaseLight=2;
        AssertHide(g.vision.Quality(0,0,60,0,120,0)==1,"ambient darkness remains");
        g.vision.BaseLight=0;
        g.DispelSunburstDarkness(0,new Vector2Int(12,0));
        AssertHide(!g.vision.HasDarkness(0),"complete dispel");
        g.vision.AddZone(true,60,0,3,0);
        AssertHide(g.vision.Light(55,0,0)==2,"new cast does not inherit holes");
        g.vision.EndDarkness();
        g.hadar.Begin(12,0,0,5,14,true,0);
        g.DispelSunburstDarkness(0,Vector2Int.zero);
        AssertHide(!g.hadar.Fully(12,0,1,0) && g.hadar.Fully(13,0,1,0) && !g.hadar.Fully(12,0,2,0),"partial Hadar blindness");
        AssertHide(!g.hadar.Blocks(0,0,60,0,0) && g.hadar.Blocks(0,0,85,0,0),"Hadar sight lines");
        AssertHide(g.hadar.Intersects(12,0,1,0) && g.HadarCell(12,0) && g.hadar.Claim(0,1,true,0) && g.hadar.Claim(0,1,false,0),"Hadar terrain and both ticks remain");
        g.hadar.Clear();
        AssertHide(g.SunburstTargets(0,Vector2Int.zero).Count==2,"includes caster");
        g.results.Enqueue(20);g.results.Enqueue(1);
        for(int i=0;i<12;i++)g.results.Enqueue(1);
        int before=g.combat.Hp;
        g.RunHide(g.ResolveSunburst(true,1,Vector2Int.zero));
        AssertHide(g.combat.PlayerHp==4 && g.combat.Hp==before-12 && g.results.Count==0,"shared damage, half on success");
        AssertHide(g.ActorBlinded(-1)&&!g.ActorBlinded(0),"blind only on failure");
        g.QueueSunburstSaves(-1);
        AssertHide(g.startStatuses.Count==1,"one repeat");
        g.results.Enqueue(1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.ActorBlinded(-1),"failed repeat");
        g.results.Enqueue(20);g.QueueSunburstSaves(-1);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.ActorBlinded(-1),"successful repeat");
        g.map.Unlock();g.map.Select(2);g.map.Lock();
        var spell=MonsterSpellCatalog.Find("Sunburst");
        AssertHide(g.TryPlanMonsterArea(spell,out var center) && g.SunburstTargets(-1,center).Count==1 &&
            g.SunburstTargets(-1,center)[0]==0,"monster picks safe center");
        g.results.Enqueue(1);for(int i=0;i<12;i++)g.results.Enqueue(1);
        g.RunHide(g.ResolveSunburst(false,0,center));
        AssertHide(g.ActorBlinded(0),"monster cast");
        g.worldRounds=10;AssertHide(!g.ActorBlinded(0),"expiry");
        Console.WriteLine("PASS: Sunburst partial darkness, Hadar, saves, damage, blindness and expiry");
    }
}
