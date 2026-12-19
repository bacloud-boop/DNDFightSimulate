using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckDoors()
    {
        var g=WallGame();
        g.cageBars=true;g.cageSpan=2;g.visionColumn="1";g.visionRow="1";
        var plan=g.PlanCage();
        AssertHide(plan.Error==""&&plan.Hits.Contains(0)&&plan.Moves.Count==0,"cage includes edge cells");
        g.CastCage(plan,1);
        AssertHide(g.map.PhysicalPathClear(0,g.map.Player,new Vector2Int(1,0),1)&&!g.map.PhysicalPathClear(0,g.map.Player,new Vector2Int(2,0),1),"cannot cross bars");
        AssertHide(g.WallAttackBlocked(0,-1)&&!g.WallSpellBlocked(0,-1,"Fire Bolt")&&g.map.CreatureCoverBonus(0,-1)==5,"bar projectiles and cover");
        g.EndConcentration("test");g.cageBars=false;g.CastCage(g.PlanCage(),1);
        AssertHide(g.WallSpellBlocked(0,-1,"Fire Bolt")&&!g.WallSight(0,0,40,0),"solid prison blocks spells");
        g.EndConcentration("test");
        g.teleportColumn="9";g.teleportRow="1";var door=g.PlanDoor();
        AssertHide(door.Error==""&&g.DoorCollision(door,true),"allow occupied selection");
        int hp=g.combat.PlayerHp;
        for(int i=0;i<4;i++)g.results.Enqueue(1);
        g.RunHide(g.CastDoor(door));
        AssertHide(g.map.Player==Vector2Int.zero&&g.combat.PlayerHp==hp-4,"door collision damage, no teleport");
        g.teleportColumn="8";g.RunHide(g.CastDoor(g.PlanDoor()));
        AssertHide(g.map.Player==new Vector2Int(7,0),"unoccupied teleport");
        g.visionColumn="8";g.CastCage(g.PlanCage(),1);
        g.doorFriend=-1;g.doorX="4";g.doorY="1";g.teleportColumn="3";
        door=g.PlanDoor();
        AssertHide(door.Error==""&&door.Moves.Count==2,"two legal travelers: "+door.Error);
        g.results.Enqueue(1);g.results.Enqueue(20);
        g.RunHide(g.CastDoor(door));
        AssertHide(g.map.Player==new Vector2Int(7,0)&&g.map.Monster==new Vector2Int(3,0),"only successful traveler escapes");
        g=WallGame();
        g.SyncEquipmentObjects();
        var sword=g.equipmentObjects.Weapon(0,g.selectedWeapon.InventoryKey,g.selectedWeapon.Name,2,true);
        g.equipmentObjects.SetMagic(sword.Id,true);
        g.equipmentObjects.ResetBattle();g.SyncEquipmentObjects();
        sword=g.equipmentObjects.Weapon(0,g.selectedWeapon.InventoryKey,g.selectedWeapon.Name,2,true);
        AssertHide(g.DustProtected(sword),"permanent magic survives reset");
        var item=g.equipmentObjects.Weapon(-1,"custom","木桩武器",2,true);
        g.combat.MonsterWeaponIsHeld=true;
        g.combat.ApplyDamage(990);
        var choice=new DustChoice{Actor=-1};
        AssertHide(g.DisintegrationError(choice)=="","legal disintegration");
        g.results.Enqueue(1);for(int i=0;i<10;i++)g.results.Enqueue(2);
        g.RunHide(g.CastDisintegration(choice,1,6));
        AssertHide(!g.map.BodyPresent(-1)&&g.dustBodies.Contains(-1)&&item.Destroyed,"disintegrate creature and held weapon");
        AssertHide(g.MissingBodyError("Revivify",-1,true)!="","no ordinary revival");
        g.replacementColumns[1]="9";g.replacementRows[1]="1";
        AssertHide(g.RestoreMissingBody(-1,true)&&g.map.BodyPresent(-1)&&!g.dustBodies.Contains(-1),"new body without equipment duplication");
        g=WallGame();
        g.wallDraftName="Wall of Force";
        g.RunHide(g.CastWall(g.PlanWall(g.wallDraftName),1,5));
        var force=new DustChoice{Wall=g.focusWall};
        AssertHide(g.DisintegrationError(force)=="","known invisible wall is targetable");
        g.RunHide(g.CastDisintegration(force,1,6));
        AssertHide(g.focusWall==null&&!g.HasSolidWalls,"destroy whole force wall");
        Console.WriteLine("PASS: Disintegrate against creatures, gear and invisible wall, new body recovery");
        Console.WriteLine("PASS: cage, partial escape, terrain, cover, blind destination and collision");
    }
}
