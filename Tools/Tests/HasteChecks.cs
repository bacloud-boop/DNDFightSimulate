using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    static void CheckHaste()
    {
        var g = new TrainingGame();
        g.page="battle";
        g.map.EnemyEligible=g.MonsterLocatedEnemy;
        g.InitializeHaste();
        AssertHide(g.map.Lock(),"haste map");
        int armor=g.combat.PlayerArmorClass;
        AssertHide(g.HasteError()!="","willing required");
        g.hasteWilling=true;
        AssertHide(g.HasteError()=="","visible self");
        g.ApplyHaste(0);
        AssertHide(g.combat.PlayerArmorClass==armor+2 && g.map.PlayerSpeed==60,"haste AC/speed");
        g.results.Enqueue(4);g.results.Enqueue(17);
        AssertHide(g.RollD20Test(true,ability:1).Value==17,"dexterity advantage");
        g.results.Enqueue(3);
        AssertHide(g.RollD20Test(true,disadvantage:true,ability:1).Value==3,"advantage cancels");
        g.results.Enqueue(7);
        AssertHide(g.RollD20Test(true,ability:2).Value==7,"no con advantage");
        AssertHide(g.SpendHaste(0,true) && !g.SpendHaste(0) && g.combat.ActionAvailable,"one distinct action");
        g.haste.StartTurn(-1);
        AssertHide(!g.haste.Available(0),"other turn cannot refresh");
        g.EndConcentration("test");
        AssertHide(g.haste.Disengaged && g.combat.PlayerArmorClass==armor && g.map.PlayerSpeed==0,"cancel does not undo disengage");
        AssertHide(!g.combat.PlayerReactionAvailable && !g.combat.TryUseAction(),"lethargy blocks actions");
        g.ApplySharedTurnEnd(0);
        g.haste.StartTurn(-1);g.ApplySharedTurnEnd(-1);
        AssertHide(!g.haste.Disengaged && g.haste.Exhausted(0),"current end and other end do not clear");
        g.haste.StartTurn(0);
        AssertHide(g.haste.Exhausted(0),"next turn still incapacitated");
        g.ApplySharedTurnEnd(0);
        AssertHide(g.combat.PlayerCanAct && g.map.PlayerSpeed==30,"next turn end restores speed");
        g.ApplyHaste(0);
        AssertHide(g.weaponGrip.TryInteract(1,0,g.PayEquipmentAction) && g.haste.Available(0),"free interaction first");
        AssertHide(g.weaponGrip.TryInteract(1,0,g.PayEquipmentAction) && !g.haste.Available(0) && g.combat.ActionAvailable,"haste utilize");
        g.haste.StartTurn(0);
        AssertHide(g.combat.TryUseAction() && g.SpendHaste(0),"ordinary first");
        g.EndConcentration("test");
        g.haste.StartTurn(0);g.ApplySharedTurnEnd(0);

        int ac=g.combat.MonsterArmorClass;
        g.ApplyHaste(-1);
        AssertHide(g.combat.MonsterArmorClass==ac+2 && g.combat.MonsterSpeed==60,"monster AC and speed");
        g.map.StartMonsterMovementTurn(60);
        g.map.SpendMonsterMovement(60);
        var chase=g.RunHasteMonster();
        AssertHide(chase.MoveNext() && chase.Current.GetType().Name.Contains("ChasePlayer") &&
            !g.haste.Available(-1) && g.map.MonsterMovementRemaining==60,"dash after movement");
        g.map.Unlock();g.map.Select(0);
        AssertHide(g.map.Place(false,new Vector2Int(1,0)) && g.map.Lock(),"adjacent monster");
        g.haste.StartTurn(-1);
        g.monsterActions.Configure(g.monsterActions.Order,new[]{true,true,true,false});
        AssertHide(!g.RunHasteMonster().MoveNext() && g.haste.Available(-1),"custom attack disabled");
        g.monsterActions.Configure(g.monsterActions.Order,new[]{true,true,true,true});
        var attack=g.RunHasteMonster();
        AssertHide(attack.MoveNext() && attack.Current.GetType().Name.Contains("ResolveCustomMonsterAttack") &&
            !g.haste.Available(-1) && g.combat.MonsterActionAvailable,"one independent monster attack");
        g.haste.StartTurn(-1);
        g.worldRounds=9;g.RefreshConcentration();
        AssertHide(g.haste.Available(-1),"before expiry");
        g.worldRounds=10;g.RefreshConcentration();
        AssertHide(!g.combat.MonsterCanAct && g.combat.MonsterSpeed==0,"monster timed expiry");
        g.haste.StartTurn(-1);g.ApplySharedTurnEnd(-1);
        AssertHide(g.combat.MonsterCanAct && g.combat.MonsterArmorClass==ac,"monster restored");
        var unit=new SummonedUnit(71,"test",10,14,25,2,3);
        g.map.SummonAdded(unit);
        g.haste.Begin(unit.Id);
        AssertHide(unit.EffectiveSpeed==50 && unit.Armor==16,"summon AC and speed");
        g.haste.End();
        AssertHide(unit.EffectiveSpeed==0 && unit.ConditionIncapacitated,"summon lethargy");
        g.haste.Begin(BattleMap.RescueId);
        AssertHide(g.rescueCarrier.EffectiveSpeed==60 && g.rescueCarrier.ArmorClass==12,"rescuer haste");
        g.haste.Clear();
        AssertHide(!unit.ConditionIncapacitated && g.rescueCarrier.EffectiveSpeed==30,"reset");
        Console.WriteLine("PASS: Haste actions, equipment, saves, AC, speed, expiry and actor-specific lethargy");
    }
}
