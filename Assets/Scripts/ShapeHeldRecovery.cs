using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    static bool ProfilesCoverSizes(ShapeCarryProfile profiles,int mask)
    {
        if(profiles==null)return false;int covered=0;foreach(var body in profiles.Possibilities)covered|=1<<body.BodySize;
        return (covered&mask)==mask;
    }
    // This validates possible futures only. Never use one hypothetical body's coordinates to restore another body.
    partial void CheckConditionalHeldRecovery(Vector2Int player,Vector2Int monster,ref bool handled,ref bool valid)
    {
        if(!RescuePosition.HasValue||!OnScene(RescueId)||RescueCargoDragging||!RescueCargoId.HasValue||(RescueCargoId!=0&&RescueCargoId!=-1))return;
        int cargo=RescueCargoId.Value;
        var carrier=HasShapeRecoveryProfile(RescueId)?ShapeRecoveryCarryProfile(RescueId):ShapeCurrentCarryProfile?.Invoke(RescueId);
        var target=HasShapeRecoveryProfile(cargo)?ShapeRecoveryCarryProfile(cargo):ShapeCurrentCarryProfile?.Invoke(cargo);
        if(carrier==null||target==null||!carrier.IsRecoverySet&&!target.IsRecoverySet||
            !ProfilesCoverSizes(carrier,RecoverySizeMask(RescueId))||!ProfilesCoverSizes(target,RecoverySizeMask(cargo)))return;
        handled=true;valid=false;
        int oldPlayer=playerRecoverySpaces,oldMonster=monsterRecoverySpaces,oldRoot=0,oldIndex=0,oldCargoIndex=0;
        bool hadRoot=auxiliaryRecoverySpaces.TryGetValue(RescueId,out oldRoot),hadIndex=recoverySizeIndices.TryGetValue(RescueId,out oldIndex),hadCargoIndex=recoverySizeIndices.TryGetValue(cargo,out oldCargoIndex),oldIgnore=recoveryIgnoreCarrierFootprint;
        var oldNeedsGround=CarriedActorNeedsGroundOnRestore;
        try
        {
            recoveryIgnoreCarrierFootprint=true;
            // Body size and strength/mass stay correlated within each concrete possibility.
            foreach(var carrierBody in carrier.Possibilities)foreach(var targetBody in target.Possibilities)
            {
                auxiliaryRecoverySpaces[RescueId]=CreatureProfile.SpacesForSize(carrierBody.BodySize);recoverySizeIndices[RescueId]=carrierBody.BodySize;
                if(cargo==0)playerRecoverySpaces=CreatureProfile.SpacesForSize(targetBody.BodySize);else monsterRecoverySpaces=CreatureProfile.SpacesForSize(targetBody.BodySize);
                recoverySizeIndices[cargo]=targetBody.BodySize;
                bool drop=!carrierBody.CanHold(targetBody,false);
                CarriedActorNeedsGroundOnRestore=actor=>actor==cargo?drop:oldNeedsGround?.Invoke(actor)==true;
                Dictionary<int,Vector2Int> ignored;if(!PlanRemainsRecovery(player,monster,out ignored))return;
            }
            valid=true;
        }
        finally
        {
            playerRecoverySpaces=oldPlayer;monsterRecoverySpaces=oldMonster;CarriedActorNeedsGroundOnRestore=oldNeedsGround;recoveryIgnoreCarrierFootprint=oldIgnore;
            if(hadRoot)auxiliaryRecoverySpaces[RescueId]=oldRoot;else auxiliaryRecoverySpaces.Remove(RescueId);
            if(hadIndex)recoverySizeIndices[RescueId]=oldIndex;else recoverySizeIndices.Remove(RescueId);
            if(hadCargoIndex)recoverySizeIndices[cargo]=oldCargoIndex;else recoverySizeIndices.Remove(cargo);
        }
    }
}
