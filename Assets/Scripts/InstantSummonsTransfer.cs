using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool RecallFits(EquipmentObjectRecord item)
    {
        if(item.Kind==EquipmentObjectKind.Weapon){
            if(item.Owner!=0||carriedWeapons.Carried(item.InventoryKey))return true;
            return PlayerWeaponLoadFits(carriedWeapons.CarriedOunces+RecallOunces(item));
        }
        return CarryingRules.CanCarryOunces(EffectivePlayerAbility(0),CarryingCreatureSize(true),
            playerWeight.Weight.GearOunces,RecallOunces(item));
    }
    void ReleaseFollowerWeapon(EquipmentObjectRecord item)
    {
        if(!item.Follower.HasValue)return;
        if(undeadFollowers.TryGetValue(item.Follower.Value,out var follower)){
            if(follower.Equipped?.Object==item){follower.Grip.DropHeld();follower.Equipped=null;}
            follower.Items.RemoveAll(w=>w.Object==item);
        }
        item.Follower=null;
        if(item.Owner==0)carriedWeapons.Find(item.InventoryKey).FollowerId=0;
    }
    string RecallWeapon(EquipmentObjectRecord item)
    {
        var entry=item.Owner==0?carriedWeapons.Find(item.InventoryKey):null;
        var ground=entry?.Ground??monsterGroundWeapon;
        if(spectralHand?.Load==ground)HandCargo(true);
        ReleaseForceWeapon(ground);
        if(ground.Unavailable)return "物件已消失，无法取回。";
        if(item.Owner!=0){
            if(!ground.Dropped)return "没有可转移的武器。";
            ReleaseFollowerWeapon(item);
            // Only the owner can keep this weapon in their inventory.
            ground.RecallToGround(map.Player.x,map.Player.y,map.PlayerSpaces,map.SceneOf(0),
                WeaponFallsInWater(map.Player,map.PlayerSpaces),WeaponContainer(true));
            return "武器已到手，因归属他人放在玩家所在位置。";
        }
        if(entry==null||entry.Location==WeaponLocation.Stored)return "物件已离开训练场。";
        if(entry.Location==WeaponLocation.Ground){
            ReleaseFollowerWeapon(item);
            if(!carriedWeapons.PickUp(entry.Key,PlayerWeaponLoadFits,()=>true,true,ground.ContainedBy))
                return "武器无法收取。";
        }else if(entry.Location==WeaponLocation.Remains){
            var body=map.Remains.Find(entry.RemainsId);
            if(body==null||body.GearMelded||!carriedWeapons.PickUpFromRemains(entry.Key,body.Id,PlayerWeaponLoadFits,()=>true))
                return "旧躯体上的装备暂时无法分离。";
            RefreshRemainsWeight(body);
        }
        if(entry.Location!=WeaponLocation.Carried)return "物件无法取回。";
        if((weaponGrip.Stowed||!PlayerOrdinaryWeaponHeld)&&fighter.AttacksRemaining==0){
            if(selectedWeapon.InventoryKey!=entry.Key)selectedWeapon=Weapon.Available.First(w=>w.InventoryKey==entry.Key);
            weaponGrip.TrySetStowed(false,combat.Round,worldRounds,()=>true,true);
            RefreshShillelagh();
        }
        return PlayerOrdinaryWeaponHeld&&selectedWeapon.InventoryKey==entry.Key?"武器已回到手中。":"武器已收回随身装备，当前武器未切换。";
    }
    string RecallArmor(EquipmentObjectRecord item)
    {
        int ounces=RecallOunces(item);
        bool shield=item.Kind==EquipmentObjectKind.Shield;
        if(item.Place==EquipmentObjectPlace.Remains){
            var body=map.Remains.Find(item.RemainsId);
            if(body==null||!body.RemoveGearPiece(shield,item.Definition,ounces/16,item.StoredBeforeArchive))
                return "旧躯体上的装备暂时无法分离。";
            RefreshRemainsWeight(body);
        }else if(item.Place==EquipmentObjectPlace.Equipped&&item.Owner==-1&&combat.Hp==0){
            bool armorBroken=monsterArmor.ArmorBroken,shieldBroken=monsterArmor.ShieldBroken;
            monsterArmor.Apply(shield?monsterArmor.ArmorIndex:0,!shield&&monsterArmor.HasPhysicalShield,
                monsterArmor.Custom,monsterArmor.CustomAc);
            monsterArmor.ArmorBroken=shield&&armorBroken;
            monsterArmor.ShieldBroken=!shield&&shieldBroken;
            monsterArmorDraft=monsterArmor.ArmorIndex;monsterShieldDraft=monsterArmor.HasPhysicalShield;
            monsterWeight.Weight.SetArmorWeight(monsterArmor.Weight);
        }else if(item.Place==EquipmentObjectPlace.Carried&&item.Carrier!=0){
            var old=CurrentBodyWeight(item.Carrier);
            if(old==null||old.StoredGearOunces<ounces)return "物件无法分离。";
            old.SetStoredGear(old.StoredGearOunces-ounces);
        }else return "物件无法分离。";
        equipmentObjects.StowDetached(item,0);
        var recipient=playerWeight.Weight;
        recipient.SetStoredGear(recipient.StoredGearOunces+ounces);
        SyncEquipmentObjects();SyncArmorEquipment();
        return "装备已收回背包，没有改变玩家当前穿戴。";
    }
}
