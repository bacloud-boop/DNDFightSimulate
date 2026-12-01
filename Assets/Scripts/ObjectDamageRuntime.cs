using System;
using UnityEngine;
public sealed partial class TrainingGame
{
 bool ObjectWeaponDestroyed(int owner,string key){foreach(var item in equipmentObjects.Objects)if(item.Owner==owner&&item.Kind==EquipmentObjectKind.Weapon&&item.InventoryKey==key)return item.Destroyed;return false;}
 void SyncObjectBreakage(){SyncEquipmentObjects();foreach(int actor in new[]{0,-1}){var armor=actor==0?playerArmor:monsterArmor;armor.ArmorBroken=armor.ShieldBroken=false;foreach(var item in equipmentObjects.Objects)if(item.Owner==actor&&item.Place==EquipmentObjectPlace.Equipped){if(item.Kind==EquipmentObjectKind.Armor&&item.Definition==armor.ArmorIndex)armor.ArmorBroken=item.Destroyed;else if(item.Kind==EquipmentObjectKind.Shield)armor.ShieldBroken=item.Destroyed;}}}
 void DrawObjectIntegrity(EquipmentObjectRecord item){var state=item.Integrity;GUILayout.Label("物件 AC "+state.Armor+" · HP "+state.Hp+" / "+state.MaxHp+(state.Destroyed?" · 毁坏":""),label);for(int i=0;i<state.Sections.Count;i++){var s=state.Sections[i];GUILayout.Label("分区"+(i+1)+" · 偏移("+s.X+","+s.Y+") · "+s.Width+"×"+s.Height+"格 · HP "+s.Hp+" / "+s.MaxHp,small);}GUILayout.Label("毒素与心灵免疫；没有属性值，物件豁免自动失败。巨型以上全部分区归零才整体毁坏。毁坏残件保留原重量，重置战斗时恢复准备资料。",small);}
}
