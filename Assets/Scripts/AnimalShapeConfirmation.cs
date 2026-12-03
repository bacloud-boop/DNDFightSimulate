using System.Collections.Generic;

public sealed partial class TrainingGame
{
    static bool SameAnimalCarryLeaf(ShapeCarryProfile a,ShapeCarryProfile b)=>a.Strength==b.Strength&&a.CapacitySize==b.CapacitySize&&a.BodySize==b.BodySize&&a.TotalOunces==b.TotalOunces&&a.Weight.GearOunces==b.Weight.GearOunces;
    static bool SameAnimalCarrySet(ShapeCarryProfile a,ShapeCarryProfile b)
    {
        if(a==null||b==null)return a==b;
        foreach(var left in a.Possibilities){bool found=false;foreach(var right in b.Possibilities)if(SameAnimalCarryLeaf(left,right)){found=true;break;}if(!found)return false;}
        foreach(var right in b.Possibilities){bool found=false;foreach(var left in a.Possibilities)if(SameAnimalCarryLeaf(left,right)){found=true;break;}if(!found)return false;}
        return true;
    }
    static bool SameAnimalGeometry(BattleMap.ShapeGroupPlan a,BattleMap.ShapeGroupPlan b)
    {
        if(a==null||b==null||a.Placements.Count!=b.Placements.Count||a.Projections.Count!=b.Projections.Count)return false;
        foreach(var old in a.Placements)
        {
            BattleMap.ShapePlacement current=null;foreach(var body in b.Placements)if(body.Actor==old.Actor){current=body;break;}
            if(current==null||!old.Anchor.Equals(current.Anchor)||old.SizeIndex!=current.SizeIndex||old.RecoverySizeIndex!=current.RecoverySizeIndex||old.RecoverySizeMask!=current.RecoverySizeMask||!SameAnimalCarrySet(old.CarryProfile,current.CarryProfile)||!SameAnimalCarrySet(old.RecoveryCarryProfile,current.RecoveryCarryProfile))return false;
        }
        foreach(var old in a.Projections)
        {
            BattleMap.ShapeProjection current=null;foreach(var body in b.Projections)if(body.Actor==old.Actor){current=body;break;}
            if(current==null||!old.Anchor.Equals(current.Anchor)||old.BodySpaces!=current.BodySpaces||old.OccupiedSpaces!=current.OccupiedSpaces)return false;
        }
        return true;
    }
    // Confirmation always rebuilds from live rules and exact selected inputs before a transaction can spend anything.
    // Caster turn/range/sight gates remain the caller's responsibility.
    bool ValidatePreparedAnimalShape(PreparedAnimalShape prepared,out string error)
    {
        error="";
        if(prepared==null||prepared.At!=worldRounds||prepared.Session!=null&&prepared.Session.Generation!=prepared.Generation)
        {error="变形预览已失效，请重新选择；未消耗动作。";return false;}
        PreparedAnimalShape fresh;bool valid;
        if(prepared.Targets!=null)valid=TryPrepareAnimalBegin(prepared.Targets,prepared.Anchors,out fresh,out error);
        else if(prepared.Changes!=null)valid=TryPrepareAnimalLater(prepared.Session,prepared.Changes,prepared.Anchors,out fresh,out error);
        else if(prepared.RevertActor.HasValue)valid=TryPrepareAnimalRevert(prepared.RevertActor.Value,prepared.Anchors,out fresh,out error);
        else {error="缺少变形操作资料。";return false;}
        if(!valid)return false;
        if(!SameAnimalGeometry(prepared.Geometry,fresh.Geometry)){error="形态、负重或落位预览已经变化，请重新确认；未消耗动作。";return false;}
        return true;
    }
}
