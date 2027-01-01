using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly EquipmentObjectCatalog equipmentObjects=new EquipmentObjectCatalog();
    sealed class EquipmentPose
    {
        public int Scene;public double X,Y;
        public int? Carrier,ScaleActor,InternalContainer;
        public bool Submerged,Melded,Hidden;
        public string Location;
    }
    static void EquipmentCenter(EquipmentPose pose,Vector2Int cell,int spaces){pose.X=(cell.x+(spaces-1)*.5)*5;pose.Y=(cell.y+(spaces-1)*.5)*5;}
    void SyncEquipmentObjects()
    {
        bool preparing=!combat.BattleStarted;
        foreach(var item in carriedWeapons.Items)equipmentObjects.Weapon(0,item.Key,item.Key,NaturalPlayerSize,preparing);
        equipmentObjects.Weapon(-1,"custom","木桩手持武器",monsterProfile.SizeIndex,preparing);
        foreach(int actor in new[]{0,-1}){
            if(!map.BodyPresent(actor))continue;
            var armor=actor==0?playerArmor:monsterArmor;int size=actor==0?NaturalPlayerSize:monsterProfile.SizeIndex;
            equipmentObjects.Slot(actor,EquipmentObjectKind.Armor,armor.ArmorIndex,armor.Armor.Name,!armor.Custom&&armor.ArmorIndex>0,size,preparing);
            equipmentObjects.Slot(actor,EquipmentObjectKind.Shield,0,"盾牌",armor.HasPhysicalShield,size,preparing);
        }
        foreach(var body in map.Remains.Bodies)if(body.NonWeaponGearRecovered)equipmentObjects.Recover(body.Id,0);
    }
    bool EquipmentOnActor(int actor,out EquipmentPose pose)
    {
        pose=new EquipmentPose();
        if(!map.BodyPresent(actor))return false;
        if(actor>0){var u=FindSummon(actor);if(u==null)return false;EquipmentCenter(pose,new Vector2Int(u.X,u.Y),u.Spaces);pose.Carrier=actor;pose.Submerged=u.Aquatic.Submerged;pose.Location=u.Name+"携带／穿戴";return true;}
        if(actor==BattleMap.RescueId){if(!map.RescuePosition.HasValue)return false;EquipmentCenter(pose,map.RescuePosition.Value,map.RescueSpaces);pose.Carrier=rescueCarrier.Dead?(int?)null:actor;pose.Submerged=map.RescueAquatic.Submerged;pose.Location="救援者携带";return true;}
        if(actor!=0&&actor!=-1)return false;
        bool player=actor==0;var cell=player?map.Player:map.Monster;int spaces=player?map.PlayerSpaces:map.MonsterSpaces;
        if(map.IsCarried(player)){EquipmentCenter(pose,map.RescuePosition.Value,map.RescueSpaces);pose.Carrier=BattleMap.RescueId;pose.Submerged=map.RescueAquatic.Submerged;pose.Location="救援者肩扛的遗体装备";}
        else {EquipmentCenter(pose,cell,spaces);pose.Carrier=(player?!combat.PlayerDead:combat.Hp>0)?(int?)actor:null;pose.Submerged=player?map.PlayerAquatic.Submerged:map.MonsterAquatic.Submerged;pose.Location=pose.Carrier.HasValue?(player?"玩家携带／穿戴":"木桩携带／穿戴"):"现身体遗体上的装备";}
        pose.ScaleActor=actor;pose.Melded=player?PlayerArmorMelded:MonsterInBeastForm;pose.Hidden=map.IsContained(player);return true;
    }
    bool EquipmentOnRemains(int id,out EquipmentPose pose)
    {
        pose=new EquipmentPose();var body=map.Remains.Find(id);if(body==null||!map.BodyPresent(id))return false;
        if(map.RescueCargoId==id&&!map.RescueCargoDragging&&map.RescuePosition.HasValue){EquipmentCenter(pose,map.RescuePosition.Value,map.RescueSpaces);pose.Carrier=BattleMap.RescueId;pose.Submerged=map.RescueAquatic.Submerged;pose.Location="救援者肩扛的旧躯体装备";}
        else {EquipmentCenter(pose,new Vector2Int(body.X,body.Y),body.Spaces);pose.Submerged=WeaponFallsInWater(new Vector2Int(body.X,body.Y),body.Spaces);pose.Location=body.Name+"上的装备";}
        return true;
    }
    int EquipmentScene(EquipmentObjectRecord item)
    {
        foreach(var effect in exchanges)if(effect.Item==item&&effect.Unit==null)return effect.Position.Scene;
        if(soulJar!=null&&soulJar.Item==item)return soulJar.Position.Scene;
        if(item!=null&&looseArmor.TryGetValue(item,out var free))return free.Scene;
        if(item==null)return -1;if(item.AnimatedActor.HasValue)return map.SceneOf(item.AnimatedActor.Value);if(item.Follower.HasValue)return map.SceneOf(item.Follower.Value);
        if(item.Kind==EquipmentObjectKind.Weapon){if(item.Owner==-1&&monsterGroundWeapon.Dropped)return monsterGroundWeapon.Scene;
            if(item.Owner==0){var weapon=carriedWeapons.Find(item.InventoryKey);if(weapon!=null){if(weapon.Location==WeaponLocation.Ground)return weapon.Ground.Scene;if(weapon.Location==WeaponLocation.Remains)return map.SceneOf(weapon.RemainsId);}}}
        if(item.Place==EquipmentObjectPlace.Remains)return map.SceneOf(item.RemainsId);
        return map.SceneOf(item.Place==EquipmentObjectPlace.Carried?item.Carrier:item.Owner);
    }
    bool EquipmentObjectPose(EquipmentObjectRecord item,out EquipmentPose pose){bool found=EquipmentObjectPoseCore(item,out pose);if(found)pose.Scene=EquipmentScene(item);return found;}
    bool EquipmentObjectPoseCore(EquipmentObjectRecord item,out EquipmentPose pose)
    {
        pose=null;if(item==null||item.Place==EquipmentObjectPlace.Unavailable)return false;
        foreach(var effect in exchanges)if(effect.Item==item){
            if(effect.Unit!=null)return false;
            var pos=effect.Position;
            pose=new EquipmentPose{X=pos.Cell.x*5,Y=pos.Cell.y*5,Carrier=pos.Holder,Submerged=pos.Holder.HasValue?ActorDiving(pos.Holder.Value):WeaponFallsInWater(pos.Cell,1),Location="完全变形术"};return true;
        }
        if(soulJar!=null&&soulJar.Item==item){
            var g=soulJar.Position;
            pose=new EquipmentPose{X=g.Cell.x*5,Y=g.Cell.y*5,Carrier=g.Holder,Submerged=g.Holder.HasValue?ActorDiving(g.Holder.Value):WeaponFallsInWater(g.Cell,1),Location="魔魂壶容器"};return true;
        }
        if(item.AnimatedActor.HasValue){AnimatedEquipment a;if(animatedObjects.TryGetValue(item.AnimatedActor.Value,out a)){pose=new EquipmentPose{Scene=map.SceneOf(a.Unit.Id),Location="活化物件",Submerged=a.Unit.Aquatic.Submerged};EquipmentCenter(pose,new Vector2Int(a.Unit.X,a.Unit.Y),a.Unit.Spaces);return true;}return false;}
        if(item.Follower.HasValue)return UndeadEquipmentPose(item,out pose);
        if(item.Kind==EquipmentObjectKind.Weapon){
            GroundWeaponState ground;
            if(item.Owner==0){var weapon=carriedWeapons.Find(item.InventoryKey);if(weapon==null||weapon.Location==WeaponLocation.Stored)return false;
                if(weapon.Location==WeaponLocation.Carried)return EquipmentOnActor(0,out pose);
                if(weapon.Location==WeaponLocation.Remains)return EquipmentOnRemains(weapon.RemainsId,out pose);ground=weapon.Ground;
            }else {if(!monsterGroundWeapon.Dropped){if(!combat.MonsterWeaponIsHeld)return false;return EquipmentOnActor(-1,out pose);}ground=monsterGroundWeapon;}
            if(!ground.Dropped)return false;pose=new EquipmentPose{X=(ground.CenterX2-1)*2.5,Y=(ground.CenterY2-1)*2.5,InternalContainer=ground.ContainedBy,Hidden=ground.ContainedBy.HasValue,Submerged=ground.Submerged,Location=ground.ContainedBy.HasValue?"吞咽体内掉落武器":ground.Submerged?"水下落地武器":"落地武器"};return true;
        }
        if(looseArmor.TryGetValue(item,out var loose)){
            pose=new EquipmentPose{X=(loose.CenterX2-1)*2.5,Y=(loose.CenterY2-1)*2.5,Submerged=loose.Submerged,Location=loose.Submerged?"沉水装备":"落地装备"};
            return loose.Dropped;
        }
        if(item.Place==EquipmentObjectPlace.Unavailable)return false;
        if(item.Place==EquipmentObjectPlace.Remains)return EquipmentOnRemains(item.RemainsId,out pose);
        if(item.Place==EquipmentObjectPlace.Carried){bool found=EquipmentOnActor(item.Carrier,out pose);if(found)pose.Location="回收后未穿戴携带的装备";return found;}
        return EquipmentOnActor(item.Owner,out pose);
    }
    int EffectiveObjectSize(EquipmentObjectRecord item,EquipmentPose pose)
    {
        int delta=pose!=null&&pose.ScaleActor.HasValue&&sizeChange.Applies(pose.ScaleActor.Value==0)?sizeChange.Delta:0;
        return Math.Max(0,Math.Min(5,item.Size+delta));
    }
    bool EquipmentInTouch(EquipmentPose pose)
    {
        if(pose==null||pose.Scene<0||pose.Scene!=map.SceneOf(0)||pose.Melded)return false;
        if(pose.Carrier==0)return true;
        if(pose.InternalContainer.HasValue)return map.IsContained(true)&&pose.InternalContainer.Value==-1;
        if(map.IsContained(true))return false;
        if(pose.Hidden||pose.Submerged&&!map.PlayerAquatic.Submerged)return false;
        double x=Math.Max(map.Player.x,Math.Min(map.Player.x+map.PlayerSpaces-1,pose.X/5)),y=Math.Max(map.Player.y,Math.Min(map.Player.y+map.PlayerSpaces-1,pose.Y/5));
        return Math.Round(VisionState.Distance(x*5,y*5,pose.X,pose.Y),MidpointRounding.ToEven)<=5;
    }
    string EquipmentHandleError(EquipmentObjectRecord item)
    {
        if(page!="battle"||!map.Locked||rolling||spellTargeting||reactionPending||draggingToken>=0)return "请先完成当前操作。";
        if(combat.ConditionIncapacitated(true)||!PlayerTurnAllowed||combat.PlayerFeignDeath||combat.PlayerHp<=0||combat.PlayerDead||combat.PlayerParalyzed||PlayerInBeastForm||summonTurns.Active)return "玩家当前无法进行物件交互。";
        EquipmentPose pose;if(!EquipmentObjectPose(item,out pose)||!EquipmentInTouch(pose))return "装备不在可接触的5尺范围，或已融入／位于水下。";
        if(pose.Carrier.HasValue&&pose.Carrier!=0)return "不能直接操作其他角色穿戴或携带的装备。";
        if(!PlayerFreeHand)return "请先腾出一只手进行遮盖／揭开。";
        return "";
    }
    void ToggleEquipmentCover(EquipmentObjectRecord item)
    {
        if(!combat.BattleStarted){equipmentObjects.Configure(item.Id,item.Size,!item.Covered);RefreshLightSpell();return;}
        RefreshLightSpell();if(EquipmentHandleError(item)!="")return;
        if(equipmentObjects.Cover(item.Id,!item.Covered,()=>weaponGrip.TryInteract(combat.PlayerRound,worldRounds,PayEquipmentAction))){combat.MarkBattleStarted();history.Insert(0,(item.Covered?"完全遮盖":"揭开")+item.Name+"；使用本回合物件交互，额外交互消耗动作。");RefreshLightSpell();}
    }
}
