using System;
using UnityEngine;

public sealed partial class BattleMap
{
    public Func<int,int> NativeLeapRange,NativeLeapMovementRemaining;
    public Func<int,bool> NativeLeapEnvironmentAllowed;
    public int NativeLeapCost(int actor,Vector2Int target)
    {
        Vector2Int from;int spaces;
        if(!OnScene(actor)||!MovementBody(actor,out from,out spaces)||!Inside(target,spaces))return int.MaxValue;
        int distance=FeetBetween(from,target),range=NativeLeapRange?.Invoke(actor)??0;
        return distance<=0||distance>range?int.MaxValue:distance+WindMovementCost(actor,from,target,spaces,distance);
    }
    public bool CanNativeLeap(int actor,Vector2Int target,bool tactical=false)
    {
        Vector2Int from;int spaces;
        if(shapeNotificationPending||!Locked||!OnScene(actor)||!MovementBody(actor,out from,out spaces)||!VoluntaryMovementAllowed(actor,target)||OrdinaryStepAllowed?.Invoke(actor,target)==false||
            !PhysicalPathClear(actor,from,target,spaces)||NativeLeapEnvironmentAllowed?.Invoke(actor)==false||ActorAquatic(actor)?.Submerged==true)return false;
        int cost=NativeLeapCost(actor,target);if(cost==int.MaxValue)return false;
        if(actor==0||actor==-1)
        {
            bool player=actor==0;
            return !(player&&Riding)&&!IsContained(player)&&!ActorRestrained(player)&&!(player?PlayerCrawling:MonsterCrawling)&&
                (player?MovementBudget(tactical):MonsterMovementRemaining)>=cost&&CanPlace(player,target)&&RecoverySafe(player?target:Player,player?Monster:target);
        }
        if(tactical)return false;
        if(actor==RescueId)
            return !RescueCargoDragging&&!RescueCrawling&&(NativeLeapMovementRemaining?.Invoke(actor)??0)>=cost&&CanPlaceSummon(target,RescueSpaces,RescueId)&&PreviewRescueRecovery(target,RescueSpaces);
        foreach(var unit in summons)if(unit.Id==actor&&unit.Alive&&unit.ControllerReady&&!unit.Prone&&!unit.Restrained&&!unit.Banished)
        {
            if(!unit.CanSpendMovement(cost)||!CanPlaceSummon(target,unit.Spaces,actor))return false;
            int x=unit.X,y=unit.Y;var oldPlayer=Player;
            try{unit.X=target.x;unit.Y=target.y;SyncRiderToMount(unit);return RecoverySafe(Player,Monster);}
            finally{unit.X=x;unit.Y=y;Player=oldPlayer;}
        }
        return false;
    }
    public bool NativeLeap(int actor,Vector2Int target,bool tactical=false,Func<int,bool> spendRescueMovement=null)
    {
        if(!CanNativeLeap(actor,target,tactical))return false;
        Vector2Int from;int spaces;if(!MovementBody(actor,out from,out spaces))return false;int cost=NativeLeapCost(actor,target);bool mounted=actor==riderMountId&&Riding;
        if(actor==0){if(tactical)TacticalMovementRemaining-=cost;else if(!SpendPlayerMovement(cost))return false;Player=target;SyncContainedPosition();}
        else if(actor==-1){SpendMonsterMovement(cost);Monster=target;SyncContainedPosition();}
        else if(actor==RescueId)
        {if(spendRescueMovement==null||!spendRescueMovement(cost))return false;RescuePosition=target;SyncRescueCargo();}
        else
        {
            SummonedUnit found=null;foreach(var unit in summons)if(unit.Id==actor){found=unit;break;}
            if(found==null||!found.SpendMovement(cost))return false;found.X=target.x;found.Y=target.y;SyncRiderToMount(found);
        }
        bool oldJump=MovementIsJump;MovementIsJump=true;
        try
        {
            ApplyWaterWalkFall(actor,from,target,spaces,true);if(mounted)ApplyWaterWalkFall(0,from,target,PlayerSpaces,true);SyncWaterPositions();
            MovementObserved?.Invoke(actor,from,target,spaces,spaces,true);
            if(mounted&&riderMountId==actor)MovementObserved?.Invoke(0,from,target,spaces,spaces,true);
        }
        finally{MovementIsJump=oldJump;}
        return true;
    }
}
