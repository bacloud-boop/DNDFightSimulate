using System.Collections.Generic;

public sealed partial class TrainingGame
{
    BeastRecord RestorationBeastBody(int actor,bool includePolymorph)
    {var layer=CurrentTransformation(actor,includePolymorph:includePolymorph);return layer==null?null:FindBeast(layer.Form);}
    // Sources must already have ended, or Polymorph must be explicitly excluded for a read-only retirement preview. Corpse and downed bodies still need their exact physical restoration.
    bool TryPrepareEndedAnimalBodies(IReadOnlyList<int> actors,out BattleMap.ShapeGroupPlan plan,out int? releaseCargo,out string error,bool includePolymorph=true)
    {
        plan=null;releaseCargo=null;error="";var visible=new Dictionary<int,BeastRecord>();
        if(actors==null||actors.Count==0){error="没有需要恢复的目标。";return false;}
        foreach(int actor in actors)
        {
            if(visible.ContainsKey(actor)||FriendsIdentity(actor)==null){error="恢复目标资料已失效。";return false;}
            visible.Add(actor,RestorationBeastBody(actor,includePolymorph));
        }
        if(map.RescueCargoId.HasValue&&(visible.ContainsKey(BattleMap.RescueId)||visible.ContainsKey(map.RescueCargoId.Value)))
        {
            int cargo=map.RescueCargoId.Value;
            // Archived bodies have a separate retained-body restoration transaction.
            if(cargo==0||cargo==-1)
            {
                var carrierBody=RestorationBeastBody(BattleMap.RescueId,includePolymorph);var targetBody=RestorationBeastBody(cargo,includePolymorph);
                var carrier=PreviewAnimalCarryProfile(BattleMap.RescueId,carrierBody);var target=PreviewAnimalCarryProfile(cargo,targetBody);
                if(carrier==null||!carrier.CanHold(target,map.RescueCargoDragging))
                {
                    releaseCargo=cargo;
                    visible[BattleMap.RescueId]=carrierBody;visible[cargo]=targetBody;
                }
            }
        }
        return TryPrepareAnimalGeometry(visible,null,null,null,false,null,out plan,out error,true,releaseCargo,includePolymorph);
    }
    bool TryPreparePolymorphRetirement(out BattleMap.ShapeGroupPlan plan,out int? releaseCargo,out string error)
    {
        plan=null;releaseCargo=null;error="";
        if(!polymorph.Active){error="变形术来源已结束。";return false;}
        return TryPrepareEndedAnimalBodies(new[]{polymorph.TargetPlayer?0:-1},out plan,out releaseCargo,out error,includePolymorph:false);
    }
}
