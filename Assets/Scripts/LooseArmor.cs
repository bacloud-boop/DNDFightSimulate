using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly Dictionary<EquipmentObjectRecord,GroundWeaponState> looseArmor=new Dictionary<EquipmentObjectRecord,GroundWeaponState>();
    readonly Dictionary<int,ArmorEquipment> beforeDisarm=new Dictionary<int,ArmorEquipment>();
    GroundWeaponState LooseGround(EquipmentObjectRecord item)
    {
        if(item==null)return null;
        return looseArmor.TryGetValue(item,out var g)?g:AnimationGround(item);
    }
    void ResetDisarmedGear()
    {
        foreach(var entry in beforeDisarm){
            var gear=entry.Key==0?playerArmor:monsterArmor;
            var original=entry.Value;
            gear.Apply(original.ArmorIndex,original.HasPhysicalShield,original.Custom,original.CustomAc);
        }
        beforeDisarm.Clear();looseArmor.Clear();
    }
    bool DropArmorItem(EquipmentObjectRecord item,Vector2Int cell)
    {
        int id=item.Owner;
        if((id!=0&&id!=-1)||item.Kind==EquipmentObjectKind.Weapon||looseArmor.ContainsKey(item))return false;
        if(item.Place==EquipmentObjectPlace.Equipped){
            var armor=id==0?playerArmor:monsterArmor;
            bool shield=item.Kind==EquipmentObjectKind.Shield;
            if(shield?!armor.HasPhysicalShield:armor.ArmorIndex==0||item.Definition!=armor.ArmorIndex)return false;
            if(!beforeDisarm.ContainsKey(id)){
                var original=new ArmorEquipment();
                original.Apply(armor.ArmorIndex,armor.HasPhysicalShield,armor.Custom,armor.CustomAc);
                beforeDisarm.Add(id,original);
            }
            armor.Apply(shield?armor.ArmorIndex:0,!shield&&armor.HasPhysicalShield,armor.Custom,armor.CustomAc);
        }else if(item.Place==EquipmentObjectPlace.Carried){
            var old=CurrentBodyWeight(item.Carrier);int weight=RecallOunces(item);
            if(old==null||old.StoredGearOunces<weight)return false;
            old.SetStoredGear(old.StoredGearOunces-weight);
        }else return false;
        equipmentObjects.StowDetached(item,id);
        item.Place=EquipmentObjectPlace.Ground;item.Covered=false;
        var ground=new GroundWeaponState(id){SceneProvider=()=>map.Scene};
        ground.Drop(cell.x,cell.y,1,WeaponFallsInWater(cell,1));looseArmor.Add(item,ground);
        SyncEquipmentObjects();SyncArmorEquipment();SyncTimedBuffs();
        return true;
    }
    bool PickLooseArmor(EquipmentObjectRecord item,int actor)
    {
        if(!looseArmor.TryGetValue(item,out var ground)||ground.Scene!=map.Scene||actor!=item.Owner||
            !MotionTarget(actor,out var p,out int n)||CurrentBeastBody(actor)!=null||
            WallBetween(p,n,new Vector2Int((ground.CenterX2-1)/2,(ground.CenterY2-1)/2),1))return false;
        var weight=CurrentBodyWeight(actor);
        int ounces=RecallOunces(item);
        if(weight==null||!ground.PickUp(actor,p.x,p.y,n,actor==0?MotionReady:combat.MonsterCanAct,true,
            ()=>CarryingRules.CanCarryOunces(actor==0?EffectivePlayerAbility(0):EffectiveMonsterAbility(0),
                CarryingCreatureSize(actor==0),weight.GearOunces,ounces),
            ()=>SpendGlobeInteraction(actor),ActorDiving(actor)))return false;
        looseArmor.Remove(item);equipmentObjects.StowDetached(item,actor);
        weight.SetStoredGear(weight.StoredGearOunces+ounces);
        history.Insert(0,TransportName(actor)+"拾回"+item.Name+"，已收进背包，本场不能重新穿戴。");
        SyncTimedBuffs();return true;
    }
    void RecoverLooseMonsterGear()
    {
        if(looseArmor.Count==0||!combat.MonsterCanAct)return;
        foreach(var item in new List<EquipmentObjectRecord>(looseArmor.Keys))
            if(item.Owner==-1&&PickLooseArmor(item,-1))break;
    }
    void DrawLooseGear(Rect board)
    {
        foreach(var kv in looseArmor){
            var ground=kv.Value;
            if(ground.Scene!=map.Scene||!ground.AccessibleFrom(null))continue;
            var p=new Vector2Int((ground.CenterX2-1)/2,(ground.CenterY2-1)/2);
            GUI.Label(CellRect(board,p),kv.Key.Kind==EquipmentObjectKind.Generic?"物":kv.Key.Kind==EquipmentObjectKind.Shield?"盾":"甲",centered);
        }
    }
    void DrawLoosePickup()
    {
        if(looseArmor.Count==0)return;
        foreach(var item in new List<EquipmentObjectRecord>(looseArmor.Keys)){
            var g=looseArmor[item];
            if(item.Owner!=0||!g.AccessibleFrom(null)||g.Scene!=map.Scene)continue;
            GUILayout.Label(item.Name+" · "+(g.CenterX2/2+1)+"列"+(g.CenterY2/2+1)+"行"+(g.Submerged?" · 须潜水":""),small);
            if(GUILayout.Button("拾回背包 · 物件交互",button)&&!PickLooseArmor(item,0))
                history.Insert(0,"拾取需要距离5尺内、可触及、足够负重和可用物件交互。");
        }
    }
}
