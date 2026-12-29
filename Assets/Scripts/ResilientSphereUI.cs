using UnityEngine;
public sealed partial class TrainingGame
{
    int orbKind,orbActor=-1,orbItem;
    bool orbWilling;
    readonly GridInput orbGoal=new GridInput();
    OrbPlan CopyOrb()=>new OrbPlan{Actor=orbKind==0?orbActor:int.MaxValue,
        Item=orbKind==0?null:equipmentObjects.Find(orbItem),Willing=orbWilling};
    void DrawOrb()
    {
        orbKind=GUILayout.SelectionGrid(orbKind,new[]{"生物","落地物件"},2,button);
        if(orbKind==0){
            DrawMotionTargets(ref orbActor,OrbCreature);
            orbWilling=GUILayout.Toggle(orbWilling,"目标自愿 · 免敏捷豁免",button);
        }else{
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)if(OrbError(new OrbPlan{Item=item})==""&&
                GUILayout.Button((orbItem==item.Id?"✓ ":"")+item.Name,button))orbItem=item.Id;
        }
    }
    void DrawOrbControl(int id)
    {
        if(orb==null||orb.Scene!=map.Scene)return;
        GUILayout.Label("弹力法球 · "+(orb.Item?.Name??TransportName(orb.Actor))+" · 剩余"+(orb.Until-worldRounds)+"回合",heading);
        if(id==0&&!combat.Aftermath&&!InOrb(-1)&&(!orb.Carrier.HasValue||orb.Carrier==-1)&&
            GUILayout.Button(orb.MonsterOrder?"取消木桩搬运预约":orb.Carrier==-1?"木桩下回合放下球体":"木桩下回合拿起球体",button))orb.MonsterOrder=!orb.MonsterOrder;
        if(orb.Carrier.HasValue){
            if(orb.Carrier==id&&GUILayout.Button("免费放下弹力法球",button)&&!DropOrb())history.Insert(0,"附近没有合法空位。");
        }else if(InOrb(id)){
            DrawGridInput(orbGoal,"滚动终点 · 最多"+OrbBudget(id)+"尺");
            if(GUILayout.Button("推动球壁 · 1动作",button))StartCoroutine(RollOrb(id,orbGoal.Cell));
        }else if(GUILayout.Button("拿起弹力法球 · 1动作 · 0磅",button)&&!LiftOrb(id))
            history.Insert(0,"需要位于球体5尺内并有可用动作。");
    }
}
