using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckLifeAura()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        g.map.Place(false,new Vector2Int(0,1));
        g.map.Lock();
        g.InitializeLifeAura();
        g.CastPurity();
        var poison=new long[13];poison[9]=11;
        AssertHide(g.combat.ResolveIncomingPacket(true,poison)[9]==5&&g.combat.ResolveIncomingPacket(false,poison)[9]==11,"purity allies only");
        g.results.Enqueue(2);g.results.Enqueue(18);
        var failed=new System.Collections.Generic.HashSet<int>();
        g.RunHide(g.RollMappedAbilitySave(0,-1,12,failed,"poison",2,avoidsPoisoned:true));
        AssertHide(!failed.Contains(0)&&g.results.Count==0,"purity poison save advantage");
        g.results.Enqueue(2);
        g.RunHide(g.RollMappedAbilitySave(0,-1,12,failed,"ordinary",2));
        AssertHide(failed.Contains(0),"ordinary saves unaffected");
        g.worldRounds=100;
        AssertHide(!g.PurityBenefits(0),"purity duration");
        g.worldRounds=0;g.EndConcentration("test");
        g.CastLifeAura();
        var raw=new long[13];raw[8]=11;raw[10]=7;
        AssertHide(g.combat.ResolveIncomingPacket(true,raw)[8]==5 && g.combat.ResolveIncomingPacket(true,raw)[10]==7,"life resistance only necrotic");
        AssertHide(g.combat.ResolveIncomingPacket(false,raw)[8]==11,"enemy never benefits");
        AssertHide(g.combat.ReduceMaxHp(true,2)==0 && g.combat.ReduceMaxHp(false,2)==2,"max HP protection");
        g.steedRules=new OtherworldlySteedRules(5,SteedKind.Fey);
        var unit=g.steed=g.steedRules.CreateUnit(63);int initial=unit.Hp;
        AssertHide(g.map.AddSummon(unit,new Vector2Int(6,0)),"place ally");
        AssertHide(g.ApplyMappedDamagePacket(63,-1,raw)==12 && unit.Hp==initial-12,"summon damage packet at edge");
        AssertHide(g.map.DeployRescue(new Vector2Int(3,0),1,true),"deploy");
        AssertHide(g.rescueCarrier.TakeDamage(9,damageType:8)==4,"rescue resistance");
        g.combat.Aftermath=true;
        g.rescueCarrier.TakeDamage(6);
        AssertHide(g.rescueCarrier.NeedsDeathSave,"downed rescue");
        g.RunHide(g.EndAftermathTurn());
        AssertHide(g.rescueCarrier.Hp==1&&!g.rescueCarrier.NeedsDeathSave&&g.rescueCarrier.TurnActive&&
            g.rescueCarrier.ActionsRemaining==1 && g.rescueCarrier.Prone,"rescue wakes before death save, can act, stays prone");
        g.QueueLifeAuraStart(BattleMap.RescueId,g.terrainTurn);
        AssertHide(g.startStatuses.Count==0,"no extra healing");
        g.worldRounds=100;
        AssertHide(!unit.ResistsType(8)&&!g.rescueCarrier.ResistsType(8)&&g.combat.ReduceMaxHp(true,2)==2,"expiry");
        g.EndConcentration("test");
        g.CastPurity();
        AssertHide(unit.ResistsType(9)&&g.rescueCarrier.ResistsType(9)&&!unit.ResistsType(8),"purity follows allies");
        g.EndConcentration("test");
        g.CastLifeAura();g.rescueCarrier.Kill();
        g.QueueLifeAuraStart(BattleMap.RescueId,100);
        AssertHide(g.startStatuses.Count==0&&!g.LifeAuraBenefits(BattleMap.RescueId),"no resurrection");
        g.EndConcentration("test");
        AssertHide(!unit.ResistsType(8),"concentration lost");
        Console.WriteLine("PASS: Aura of Life allies, typed resistance, HP cap, zero HP turn timing, death and expiry");
    }
}
