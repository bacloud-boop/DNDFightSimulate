using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool animalRestoreRunning;
    string animalRestoreError="";
    void ApplyRestoredAnimalBodies(IReadOnlyList<int> actors)
    {
        foreach(int actor in actors)
        {
            if(actor==0)
            {
                combat.SetPlayerArmorOverride(PlayerBeast==null?(int?)null:PlayerBeast.armor);
                fighter.CancelAttackAction();actionWeapon=null;RefreshShillelagh();RefreshFlameBlade();
            }
            else if(actor==-1)combat.MonsterFormArmor=MonsterBeast==null?(int?)null:MonsterBeast.armor;
        }
        SyncTimedBuffs();ObserveWaterBreathing();
    }
    void NoteAnimalRestoreFailure(string error)
    {if(error==animalRestoreError)return;animalRestoreError=error;history.Insert(0,"动物形态结束，正在等待合法复原："+error);}
    IEnumerator RestoreEndedAnimalShapes()
    {
        if(animalRestoreRunning||endedAnimalShapeCasts.Count==0)yield break;
        animalRestoreRunning=true;bool wasRolling=rolling;rolling=true;int viewed=map.Scene;long revision=endedAnimalShapeCasts.Revision;
        try
        {
            var scenes=new Dictionary<int,List<AnimalShapesLifetime.TargetIdentity>>();
            foreach(var target in endedAnimalShapeCasts.Pending())
            {
                if(!object.ReferenceEquals(FriendsIdentity(target.Actor),target.Identity)||map.SceneOf(target.Actor)<0)
                {endedAnimalShapeCasts.Complete(target.Actor,target.Identity);continue;}
                int scene=map.SceneOf(target.Actor);map.ViewScene(scene);Vector2Int cell;int spaces;
                if(!map.TryGetShapeBody(target.Actor,out cell,out spaces)){endedAnimalShapeCasts.Complete(target.Actor,target.Identity);continue;}
                List<AnimalShapesLifetime.TargetIdentity> group;if(!scenes.TryGetValue(scene,out group)){group=new List<AnimalShapesLifetime.TargetIdentity>();scenes.Add(scene,group);}group.Add(target);
            }
            foreach(var scene in scenes)
            {
                map.ViewScene(scene.Key);var actors=new List<int>();foreach(var target in scene.Value)actors.Add(target.Actor);
                BattleMap.ShapeGroupPlan plan;int? release;string error;
                if(!TryPrepareEndedAnimalBodies(actors,out plan,out release,out error)){NoteAnimalRestoreFailure(error);yield break;}
                var changed=new List<int>();foreach(var placement in plan.Placements)changed.Add(placement.Actor);
                BattleMap.ShapeNotificationBatch notifications;
                if(!map.RestoreShapeGroupDeferred(plan.Placements,release,()=>ApplyRestoredAnimalBodies(changed),out notifications))
                {NoteAnimalRestoreFailure("恢复占地或搬运关系已变化。");yield break;}
                // A previously suppressed remaining spell may now grant its first pool, before terrain-entry damage.
                yield return GrantPendingAnimalShapesTemporaryHp();
                if(endedAnimalShapeCasts.Revision!=revision)yield break;
                notifications.Dispatch();
                foreach(var target in scene.Value)endedAnimalShapeCasts.Complete(target.Actor,target.Identity);
            }
            animalRestoreError="";
        }
        finally{if(endedAnimalShapeCasts.Revision==revision){map.ViewScene(viewed);rolling=wasRolling;}animalRestoreRunning=false;}
    }
}
