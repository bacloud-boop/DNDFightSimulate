using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckMeteors()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(8,0)) && g.map.Lock(),"meteor placement");
        AssertHide(MeteorCovers(Vector2Int.zero,new Vector2Int(8,0),1) && !MeteorCovers(Vector2Int.zero,new Vector2Int(9,0),1),"meteor radius");
        AssertHide(!SanctuaryPrimaryDamage(DirectSpell.Find("Meteor Swarm")) && MonsterSpellSequence.BaseLevel("Meteor Swarm")==9,"area and level");
        g.meteorPoints.AddRange(new[]{Vector2Int.zero,new Vector2Int(1,0),new Vector2Int(2,0),Vector2Int.zero});
        AssertHide(g.MeteorError()!="","unique impacts");
        g.meteorPoints[3]=new Vector2Int(3,0);
        AssertHide(g.MeteorError()=="" && g.MeteorTargets(0,g.meteorPoints).Count==2,"four visible points and overlapping targets");
        g.vision.BaseLight=2;
        AssertHide(g.MeteorError()!="" && !g.PlanMonsterMeteors(out _),"visibility required");
        g.vision.BaseLight=0;
        AssertHide(g.PlanMonsterMeteors(out var plan) && plan.Count==4 && new HashSet<Vector2Int>(plan).Count==4,"safe distinct monster centers");
        var hits=g.MeteorTargets(-1,plan);
        AssertHide(hits.Count==1 && hits.Contains(0),"avoid caster");
        g.combat.GrantPlayerTemporaryHp(50);
        int before=g.combat.Hp;
        g.results.Enqueue(20);g.results.Enqueue(1);
        for(int i=0;i<40;i++)g.results.Enqueue(i%20==0?2:1);
        g.RunHide(g.ResolveMeteors(true,1,g.meteorPoints));
        AssertHide(g.results.Count==0 && g.combat.PlayerTemporaryHp==30 && g.combat.Hp==before-42,"single save per creature, shared damage, round each type down");
        System.Console.WriteLine("PASS: Meteor Swarm four visible points, monster planning, overlap and mixed damage");
    }
}
