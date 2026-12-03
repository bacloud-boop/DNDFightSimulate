using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    int NativeLeapDistance(int actor)=>BeastLeapRules.Distance(CurrentBeastBody(actor)?.name);
    void InitializeNativeLeap()
    {map.NativeLeapRange=NativeLeapDistance;map.NativeLeapEnvironmentAllowed=NativeLeapEnvironment;map.NativeLeapMovementRemaining=actor=>actor==BattleMap.RescueId?rescueCarrier.MovementRemaining:0;}
    bool NativeLeapEnvironment(int actor)
    {
        if(actor==0||actor==-1)
            return JumpEnvironmentAllowed(actor==0)&&(actor==0?combat.PlayerMovementReady&&PlayerTurnAllowed:combat.MonsterCanMove&&!combat.Aftermath);
        if(actor==BattleMap.RescueId)
            return RescueTurnAllowed&&rescueCarrier.Conscious&&rescueCarrier.TurnActive&&!rescueCarrier.Restrained&&
                JumpEffect.EnvironmentAllowed(map.RescueAquatic.Submerged,rescueCarrier.Load.Dragging,
                    rescueCarrier.Load.FitsFormOunces(rescueCarrier.Strength,rescueCarrier.CarryingSize,rescueCarrier.EquipmentOunces,CurrentBeastBody(actor)!=null),rescueCarrier.Prone);
        var unit=FindSummon(actor);
        return unit!=null&&unit.Alive&&unit.ControllerReady&&unit.TurnActive&&!unit.Restrained&&!unit.Prone&&!unit.Aquatic.Submerged&&!unit.FeignDeath&&unit.SleepStage!=2&&!combat.Aftermath;
    }
    bool CanUseNativeLeap(int actor,Vector2Int target,bool tactical=false)=>NativeLeapDistance(actor)>0&&NativeLeapEnvironment(actor)&&map.CanNativeLeap(actor,target,tactical);
    IEnumerator ResolveRescueNativeLeap(Vector2Int target)
    {
        if(rolling||!CanUseNativeLeap(BattleMap.RescueId,target))yield break;
        bool busy=rolling;rolling=true;
        try
        {
            int cost=map.NativeLeapCost(BattleMap.RescueId,target);
            if(map.NativeLeap(BattleMap.RescueId,target,spendRescueMovement:rescueCarrier.Move))
            {history.Insert(0,"救援者原生跳跃，消耗 "+cost+"尺移动力；动作与附赠动作保留。");ObserveWaterBreathing();}
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        }
        finally{rolling=busy;}
    }
}
