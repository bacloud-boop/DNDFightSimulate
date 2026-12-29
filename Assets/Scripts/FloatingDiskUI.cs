using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    void DrawTransportWeight(int id)
    {
        var beast=CurrentBeastBody(id);
        if(beast!=null){
            var draft=BeastWeight(beast.name);
            if(!draft.Weight.Known){
                GUILayout.Label(TransportName(id)+" · 请填写兽形体重（磅）",small);
                draft.Body=IntegerField(draft.Body,false);
                if(GUILayout.Button("确认体重",button))draft.Weight.TryApply(draft.Body,"0");
            }
        }else if(id>0&&(TransportMass(id)<0||transportPounds.ContainsKey(id))){
            GUILayout.Label(TransportName(id)+" · 含装备总重（磅）",small);
            transportPounds.TryGetValue(id,out var value);
            transportPounds[id]=IntegerField(value??"",false);
        }
    }
    void DrawDiskPassenger(Disk disk,int id)
    {
        bool passenger=disk.Bodies.Contains(id);
        if(!passenger&&!Boardable(disk,id))return;
        if(!passenger)DrawTransportWeight(id);
        long mass=TransportMass(id);if(mass<0)return;
        string title=TransportName(id)+" · "+WeightUnits.Format(mass);
        if(!passenger){
            bool consent=GUILayout.Toggle(disk.Consent.Contains(id),title+" · 自愿搭乘",label);
            if(!consent){disk.Consent.Remove(id);return;}
            disk.Consent.Add(id);
        }
        bool old=GUI.enabled;
        bool over=!passenger&&DiskWeight(disk)+mass>DiskLimit;
        GUI.enabled=old&&!reactionPending&&(id!=0||ForceControlReady);
        string caption=over?"确认超载 · 浮碟消散":passenger?title+" · 下浮碟":"上浮碟";
        if(id==-1){
            if(GUILayout.Button(disk.MonsterOrder?"取消木桩指令":"木桩回合开始时"+caption+"（5尺）",button))
                disk.MonsterOrder=!disk.MonsterOrder;
        }else if(GUILayout.Button(caption+" · 5尺",button)){
            if(!(passenger?UnboardDisk(disk,id):BoardDisk(disk,id)))history.Insert(0,"本回合无法上下浮碟，请检查行动阶段和移动力。");
        }
        GUI.enabled=old;
    }
    void DrawDiskOrders(int actor=0)
    {
        foreach(var f in forceCarriers.ToArray()){
            if(!(f is Disk d)||d.Scene!=map.Scene||worldRounds>=d.Until)continue;
            GUILayout.Label("浮碟 #"+d.Serial+" · "+(d.Cell.x+1)+"列"+(d.Cell.y+1)+"行 · "+WeightUnits.Format(DiskWeight(d))+" / 500磅",heading);
            GUILayout.Label("距施法者20尺内静止 · 剩余"+(d.Until-worldRounds)+"回合",small);
            if(LaughterAlive(actor))DrawDiskPassenger(d,actor);
            if(actor==0&&LaughterAlive(-1)&&!combat.Aftermath)DrawDiskPassenger(d,-1);
            if(actor>0||!DiskWithinReach(d,actor))continue;
            var bodies=new List<int>{0,-1};
            if(map.RescuePosition.HasValue)bodies.Add(BattleMap.RescueId);
            foreach(var body in map.Remains.Bodies)bodies.Add(body.Id);
            foreach(int id in bodies)if(TransportCorpse(id)){
                if(d.Bodies.Contains(id)){
                    if(GUILayout.Button("免费卸下 · "+TransportName(id),button))UnboardDisk(d,id,actor);
                }else if(Boardable(d,id)){
                    DrawTransportWeight(id);long mass=TransportMass(id);
                    if(mass>=0&&GUILayout.Button("搬入遗体 · "+TransportName(id)+" · 1动作"+
                        (mass+DiskWeight(d)>DiskLimit?" · 超载会消散":""),button))BoardDisk(d,id,actor);
                }
            }
            foreach(var h in d.Gear.ToArray())if(GUILayout.Button("卸下 · "+h.Item.Name+" · 物件交互",button))DiskEquipment(d,h.Item,false,actor);
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)if(HandTarget(new HandPlan{Cell=d.Cell,Mode=1},item,int.MaxValue)&&
                GUILayout.Button("装入 · "+item.Name+" · 物件交互"+(DiskWeight(d)+HandWeight(item)>DiskLimit?" · 超载会消散":""),button))
                DiskEquipment(d,item,true,actor);
        }
    }
}
