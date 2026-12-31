using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string InstantName="Drawmij’s Instant Summons",InstantTitle="卓姆吉瞬间召唤";
    // Material costs are disabled in this campaign. Each sapphire is still a unique, single-use link.
    sealed class SummonsLink
    {
        public long Serial;
        public EquipmentObjectRecord Item;
        public string Name;
    }
    readonly List<SummonsLink> sapphires=new List<SummonsLink>();
    EquipmentObjectRecord instantTarget;
    long instantSerial;
    bool instantLength;
    string instantResult="";
    void ResetInstantSummons()
    {
        sapphires.Clear();instantSerial=0;instantTarget=null;instantLength=false;instantResult="";
    }
    bool MarkedForRecall(EquipmentObjectRecord item)=>sapphires.Exists(m=>m.Item==item);
    int RecallOunces(EquipmentObjectRecord item)
    {
        if(item.ProductOunces>0)return item.ProductOunces;
        if(item.Kind==EquipmentObjectKind.Shield)return 96;
        if(item.Kind==EquipmentObjectKind.Armor)return ArmorDefinition.All[item.Definition].Weight*16;
        return item.Owner==0?carriedWeapons.Find(item.InventoryKey)?.WeightOunces??int.MaxValue:combat.MonsterWeaponOunces;
    }
    string TouchEquipmentError(EquipmentObjectRecord item)
    {
        if(item==null||item.AnimatedActor.HasValue||item.Destroyed||equipmentObjects.Find(item.Id)!=item)
            return "请选择一件现有的武器、护甲或盾牌。";
        if(!EquipmentObjectPose(item,out var pose)||!EquipmentInTouch(pose))return "需要触碰物件，水下物件须先潜水。";
        if(pose.Carrier!=0&&!pose.InternalContainer.HasValue&&
           (WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(pose.X/5+.5,pose.Y/5+.5))||
            pose.Carrier.HasValue&&!ShellTouchAllowed(0,pose.Carrier.Value)))return "触碰路径被阻挡。";
        return "";
    }
    string MarkError(EquipmentObjectRecord item,bool confirmed)
    {
        string error=TouchEquipmentError(item);
        if(error!="")return error;
        if(RecallOunces(item)>160)return "物件不能超过10磅。";
        if(!confirmed)return "请确认物件最长边不超过6尺。";
        return instantSerial==long.MaxValue?"蓝宝石编号已用尽。":"";
    }
    void MarkForRecall(EquipmentObjectRecord item)
    {
        string error=MarkError(item,true);
        if(error!=""){history.Insert(0,error);return;}
        var mark=new SummonsLink{Item=item,Name=item.Name,Serial=++instantSerial};
        sapphires.Add(mark);
        history.Insert(0,InstantTitle+" · "+item.Name+" #"+item.Id+" 已关联蓝宝石 "+mark.Serial+"。");
        instantLength=false;
    }
    int? RecallHolder(EquipmentObjectRecord item,EquipmentPose pose)
    {
        // A follower may be carrying a stowed weapon even when it is not the equipped attack.
        if(item.Follower.HasValue&&GearFollower(item.Follower.Value,out var follower)&&follower.Unit.Alive){
            var weapon=follower.Items.Find(i=>i.Object==item);
            if(weapon==null||!weapon.Ground.Dropped)return item.Follower;
        }
        return pose.Carrier;
    }
    string RecallError(SummonsLink link)
    {
        if(link==null||!sapphires.Contains(link))return "这颗蓝宝石已使用。";
        if(rolling||summonTurns.Active||!PlayerTurnAllowed||reactionPending||spellTargeting||draggingToken>=0||
            !(combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable))return "需要在自己的回合使用魔法动作。";
        if(!PlayerFreeHand||PlayerInBeastForm)return "请腾出一只手捏碎蓝宝石。";
        if(!CanSpeakPassword(0,map.Player,map.PlayerSpaces))return "必须能说出物件的名称。";
        if(EquipmentObjectPose(link.Item,out var pose)&&!RecallHolder(link.Item,pose).HasValue&&!RecallFits(link.Item))
            return "负重不足，请先腾出携带空间。";
        return "";
    }
    void CrushSapphire(SummonsLink link)
    {
        if(RecallError(link)!=""||!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))return;
        sapphires.Remove(link);
        SpeakAloud(0);
        SyncWeaponInventory();SyncEquipmentObjects();
        var item=link.Item;
        string result;
        if(equipmentObjects.Find(item.Id)!=item||item.Destroyed||item.AnimatedActor.HasValue||!EquipmentObjectPose(item,out var pose))
            result="目标已不存在或当前并非物件，未能召回。";
        else if(RecallHolder(item,pose) is int holder&&holder!=0){
            string plane=pose.Scene==0?"训练场":pose.Scene<0?"场外":"半位面 #"+pose.Scene;
            result=TransitActorName(holder)+"正在携带，位于"+plane+"，列 "+(pose.X/5+1)+" 行 "+(pose.Y/5+1)+"。物件未移动。";
        }else if(pose.Carrier==0&&item.Kind!=EquipmentObjectKind.Weapon)result="物件已在身上，穿戴状态不变。";
        else if(item.Kind==EquipmentObjectKind.Weapon)result=RecallWeapon(item);
        else result=RecallArmor(item);
        instantResult="蓝宝石 "+link.Serial+" · "+link.Name+" · "+result;
        history.Insert(0,instantResult);
        SyncWeaponInventory();RefreshLightSpell();
    }
    void DrawInstantSummons()
    {
        SyncEquipmentObjects();
        GUILayout.Label("选择可触碰的装备。每次施法各有独立蓝宝石，不扣材料。",small);
        foreach(var item in equipmentObjects.Objects){
            if(item.Destroyed||item.AnimatedActor.HasValue||!EquipmentObjectPose(item,out var pose)||!EquipmentInTouch(pose))continue;
            if(GUILayout.Button((instantTarget==item?"✓ ":"")+item.Name+" #"+item.Id+" · "+WeightUnits.Format(RecallOunces(item))+" · "+pose.Location,button)
                &&instantTarget!=item){instantTarget=item;instantLength=false;}
        }
        instantLength=GUILayout.Toggle(instantLength,"确认该物件最长边不超过6尺",label);
        if(sapphires.Count>0)GUILayout.Label("念名召回 · 消耗1魔法动作和对应宝石。若被他人携带，只显示持有者与位置。",small);
        foreach(var link in sapphires.ToArray()){
            string error=RecallError(link);
            bool old=GUI.enabled;GUI.enabled=old&&error=="";
            if(GUILayout.Button("捏碎蓝宝石 "+link.Serial+" · "+link.Name+" #"+link.Item.Id,button))CrushSapphire(link);
            GUI.enabled=old;
            if(error!="")GUILayout.Label(error,small);
        }
        if(instantResult!="")GUILayout.Label(instantResult,small);
    }
}
