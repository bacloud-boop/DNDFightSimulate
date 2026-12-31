using System;
using System.Collections;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    IReadOnlyList<int> AnimalChangedActors(BattleMap.ShapeGroupPlan geometry)
    {var actors=new List<int>();foreach(var placement in geometry.Placements)actors.Add(placement.Actor);return actors.AsReadOnly();}

    // The casting pipeline may supply an already-paid action after counterspell resolution.
    IEnumerator CommitAnimalBegin(PreparedAnimalShape prepared,Func<bool> spendAction,int slot=8)
    {
        string error;if(prepared==null||prepared.Targets==null||spendAction==null||!ValidatePreparedAnimalShape(prepared,out error)||AnimalInitialTargetsError(prepared.Targets)!="")yield break;
        AnimalShapesLifetime.Casting cast;BattleMap.ShapeNotificationBatch notices;
        if(!AnimalShapesTransaction.TryBegin(AnimalShapesLifetimeState,map,prepared.Targets,prepared.Geometry.Placements,worldRounds,
            (targets,bodies)=>ValidatePreparedAnimalShape(prepared,out error)&&AnimalInitialTargetsError(targets)=="",spendAction,session=>
            {
                if(!animalShapeCasterTurns.Register(session,0,FriendsIdentity(0),terrainTurn,worldRounds))throw new InvalidOperationException("Animal Shapes caster turn registration failed");
                ApplyRestoredAnimalBodies(AnimalChangedActors(prepared.Geometry));
            },out cast,out notices))yield break;
        cast.Slot=slot;
        yield return GrantPendingAnimalShapesTemporaryHp();if(!notices.Dispatch())yield break;
        history.Insert(0,"动物形态："+prepared.Targets.Count+"名自愿目标完成变形，持续24小时且无需专注；原施法者之后回合可用魔法动作再次转形。");
    }
    IEnumerator UseAnimalLater(PreparedAnimalShape prepared)
    {
        string error;if(prepared==null||prepared.Changes==null||AnimalLaterActionError(prepared.Session)!=""||AnimalLaterTargetsError(prepared.Changes)!=""||!ValidatePreparedAnimalShape(prepared,out error))yield break;
        bool busy=rolling;rolling=true;
        try
        {
            BattleMap.ShapeNotificationBatch notices;
            if(!AnimalShapesTransaction.TryTransform(AnimalShapesLifetimeState,prepared.Session,map,prepared.Changes,prepared.Geometry.Placements,worldRounds,
                (changes,bodies)=>AnimalLaterActionError(prepared.Session)==""&&AnimalLaterTargetsError(changes)==""&&ValidatePreparedAnimalShape(prepared,out error),
                combat.TryUseAftermathMagicAction,()=>ApplyRestoredAnimalBodies(AnimalChangedActors(prepared.Geometry)),out notices))yield break;
            yield return GrantPendingAnimalShapesTemporaryHp();if(!notices.Dispatch())yield break;
            history.Insert(0,"动物形态：消耗1魔法动作，再次变形"+prepared.Changes.Count+"名原目标；未重新施法，原持续时间与首次临时生命记录保留。");
        }
        finally{rolling=busy;}
    }
    IEnumerator UseAnimalRevert(int actor,PreparedAnimalShape prepared,Func<bool> spendBonus)
    {
        string error;if(prepared==null||prepared.RevertActor!=actor||spendBonus==null||!ValidatePreparedAnimalShape(prepared,out error))yield break;
        bool busy=rolling;rolling=true;
        try
        {
            BattleMap.ShapeNotificationBatch notices;
            if(!AnimalShapesTransaction.TryRevert(AnimalShapeLayers,map,actor,FriendsIdentity(actor),prepared.Geometry.Placements[0],worldRounds,
                ()=>ValidatePreparedAnimalShape(prepared,out error),spendBonus,()=>ApplyRestoredAnimalBodies(AnimalChangedActors(prepared.Geometry)),out notices))yield break;
            yield return GrantPendingAnimalShapesTemporaryHp();if(!notices.Dispatch())yield break;
            history.Insert(0,TransitActorName(actor)+"以1附赠动作退出所有动物形态；原法术连接、持续时间与已用资源保留。");
        }
        finally{rolling=busy;}
    }
}
