using System.Collections;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string TimeStopName="Time Stop";
    sealed class TimeWindow
    {
        public int Total,Remaining,Scene,Spaces;
        public Vector2Int Origin;
    }
    TimeWindow stoppedTime;
    string StoppedTurnTitle=>stoppedTime==null?null:"时间停止 · "+
        (stoppedTime.Total==stoppedTime.Remaining?"待行动 "+stoppedTime.Remaining+" 回合":
            "额外回合 "+(stoppedTime.Total-stoppedTime.Remaining)+" / "+stoppedTime.Total);

    IEnumerator CastTimeStop()
    {
        int roll=Random.Range(1,5);
        dice="时间停止 · 额外回合数";
        yield return PresentRoll(4,new[]{roll},roll+"＋1＝"+(roll+1)+"个额外回合");
        stoppedTime=new TimeWindow{Total=roll+1,Remaining=roll+1,Scene=map.SceneOf(0),Origin=map.Player,Spaces=map.PlayerSpaces};
        combat.OthersFrozen=true;
        history.Insert(0,"时间停止 · 获得"+(roll+1)+"个额外回合，结束当前回合后开始。");
    }
    void ResetStoppedTime()
    {
        stoppedTime=null;
        combat.OthersFrozen=false;
    }
    void ResumeTime(string cause)
    {
        if(stoppedTime==null)return;
        ResetStoppedTime();
        history.Insert(0,"时间恢复流动 · "+cause+"。");
    }

    // Only called after the caster's end-of-turn effects. Leave the shared round,
    // world clock, initiative queue and all other creatures' resources untouched.
    bool TakeStoppedTurn()
    {
        if(stoppedTime==null)return false;
        if(combat.PlayerDead||combat.PlayerDeparted||(!combat.Aftermath&&combat.BattleFinished))
            ResumeTime("战斗结束或施法者离场");
        else if(stoppedTime.Remaining==0)ResumeTime("额外回合用尽");
        else {stoppedTime.Remaining--;return true;}
        return false;
    }
    IEnumerator StartStoppedTurn()
    {
        combat.BeginExtraPlayerTurn();
        fighter.EndRound();
        lightAttacksThisTurn.Clear();
        actionWeapon=null;
        tacticalMovement=false;
        map.RefreshMovement();
        panel="";
        dice=StoppedTurnTitle;
        history.Insert(0,dice+"，世界时间不推进。");
        StartWebTurn(0);
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        NoticeCastingInterruption();
        yield return PlayerDeathSave();
    }
    void ObserveStoppedMovement(int actor,Vector2Int to,int size)
    {
        if(stoppedTime==null)return;
        if(actor!=0){ResumeTime("其他生物发生移动");return;}
        if(BattleMap.BodyDistance(stoppedTime.Origin,stoppedTime.Spaces,to,size)>1000)
            ResumeTime("距施法位置超过1000尺");
    }
    void ObserveStoppedTarget(int source,int? target)
    {
        if(stoppedTime!=null&&source==0&&target.HasValue&&target.Value!=0)
            ResumeTime("影响了其他生物");
    }
    void ObserveStoppedObject(EquipmentObjectRecord item)
    {
        if(stoppedTime!=null&&item!=null&&EquipmentObjectPose(item,out var pose)&&pose.Carrier.HasValue&&pose.Carrier.Value!=0)
            ResumeTime("影响了其他生物穿戴或携带的物件");
    }
    // Check the final targets only after the cast succeeds. The effect that
    // ends stopped time resolves normally and never refunds its action.
    void ObserveStoppedSpell(DirectSpell spell,bool self,int slot)
    {
        if(stoppedTime==null||spell.Name==TimeStopName||spell.Name==DispelName)return;
        foreach(int id in BreathActors()){
            if(id!=0&&MemoryTargeted(spell,self,slot,id)&&!ExcludedTarget(id)){
                ObserveStoppedTarget(0,id);
                return;
            }
        }
        switch(spell.Name){
            case "Death Ward":case "Mage Armor":case "Lesser Restoration":case "Protection from Poison":
                ObserveStoppedTarget(0,bondTarget);break;
            case "True Seeing":case "Barkskin":case "Darkvision":
                ObserveStoppedTarget(0,self?0:-1);break;
            case PolarityName:
                if(polarityItem!=null)ObserveStoppedObject(polarityItem);else ObserveStoppedTarget(0,polarityTarget);
                break;
            case "Light":ObserveStoppedObject(equipmentObjects.Find(lightObjectId));break;
            case "Continual Flame":ObserveStoppedObject(equipmentObjects.Find(continualObject));break;
            case "Heat Metal":ObserveStoppedObject(equipmentObjects.Find(heatObject));break;
            case "Elemental Weapon":ObserveStoppedObject(equipmentObjects.Find(elementalObject));break;
            case "Disintegrate":ObserveStoppedObject(dustChoice?.Item);break;
            case "Identify":ObserveStoppedObject(identifyChoice?.Item);break;
            case "Mending":ObserveStoppedObject(mendObject);break;
            case SequesterName:if(seclusionMode!=0)ObserveStoppedObject(seclusionItem);break;
            case "Nondetection":case MaskSpell:
                if(wardDraft.Mode==1)ObserveStoppedObject(equipmentObjects.Find(wardDraft.Item));
                break;
        }
    }
}
