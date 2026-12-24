using System.Collections;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string MendingName="Mending";
    EquipmentObjectRecord mendObject;
    ObjectIntegrity.Break mendBreak;
    bool mendConfirmed;
    void ResetMending(){mendObject=null;mendBreak=null;mendConfirmed=false;}
    string MendTargetError(EquipmentObjectRecord item,ObjectIntegrity.Break damage)
    {
        if(item==null||item.AnimatedActor.HasValue||!item.Integrity.CanMend(damage)||
            equipmentObjects.Find(item.Id)!=item)return "请选择仍保留残件的破损。";
        if(!EquipmentObjectPose(item,out var pose)||!EquipmentInTouch(pose))return "目标必须可触及，水下残件须先潜水。";
        if(pose.Carrier!=0&&!pose.InternalContainer.HasValue&&
            (WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(pose.X/5+.5,pose.Y/5+.5))||
            pose.Carrier.HasValue&&!ShellTouchAllowed(0,pose.Carrier.Value)))return "目标与施法者之间有阻隔。";
        return "";
    }
    string MendingError()
    {
        if(worldRounds>long.MaxValue-11)return "世界时间超出范围。";
        if(minuteCast?.Name==MendingName)return "正在持续施放修复术。";
        string error=MendTargetError(mendObject,mendBreak);
        return error!=""?error:mendConfirmed?"":"请确认选中的破损各方向均不超过1尺。";
    }
    void DrawMending()
    {
        SyncEquipmentObjects();
        GUILayout.Label("选择一处破损。恢复该次实际损失的HP，不恢复已消失的魔法。",small);
        foreach(var item in equipmentObjects.Objects){
            foreach(var damage in item.Integrity.Breaks){
                if(MendTargetError(item,damage)!="")continue;
                string title=item.Name+" #"+item.Id+" · 分区"+(damage.SectionIndex+1)+" · 恢复"+damage.LostHp+" HP";
                if(GUILayout.Button((damage==mendBreak?"✓ ":"")+title,button)){
                    mendObject=item;mendBreak=damage;mendConfirmed=false;
                }
            }
        }
        if(mendBreak!=null)mendConfirmed=GUILayout.Toggle(mendConfirmed,"该处裂口各方向均不超过1尺",label);
    }
    IEnumerator MendEquipment(EquipmentObjectRecord item,ObjectIntegrity.Break damage)
    {
        string error=MendTargetError(item,damage);
        if(error!=""){history.Insert(0,"修复术失败 · "+error);yield break;}
        if(!item.Integrity.Mend(damage))yield break;
        ResetMending();
        SyncObjectBreakage();
        SyncWeaponInventory();
        SyncTimedBuffs();
        history.Insert(0,"修复术 · "+item.Name+"分区"+(damage.SectionIndex+1)+"恢复"+damage.LostHp+" HP，当前"+
            item.Integrity.Hp+"/"+item.Integrity.MaxHp+" HP。");
        yield break;
    }
}
