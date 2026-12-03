using System;
using System.Collections.Generic;

public sealed class ShapeCarryProfile
{
    readonly BodyWeight weight;
    readonly IReadOnlyList<ShapeCarryProfile> alternatives;
    public int Strength{get;}public int CapacitySize{get;}public int BodySize{get;}
    public BodyWeight Weight=>weight.Copy();
    public long? TotalOunces{get;}
    public bool IsRecoverySet=>alternatives!=null;
    public IEnumerable<ShapeCarryProfile> Possibilities {get{if(alternatives==null)yield return this;else foreach(var profile in alternatives)yield return profile;}}
    public ShapeCarryProfile(int strength,int capacitySize,BodyWeight body,long? bodyOunces=null,int? bodySize=null)
    {
        if(strength<1||strength>30||capacitySize<0||capacitySize>5||body==null||bodySize.HasValue&&(bodySize.Value<0||bodySize.Value>5))throw new ArgumentException("Invalid shape carrying profile");
        Strength=strength;CapacitySize=capacitySize;BodySize=bodySize??capacitySize;weight=body.Copy();if(bodyOunces.HasValue&&bodyOunces.Value<1)throw new ArgumentOutOfRangeException(nameof(bodyOunces));TotalOunces=weight.Known?(long?)checked((bodyOunces??(long)weight.BodyPounds.Value*16)+weight.GearOunces):null;
    }
    ShapeCarryProfile(IReadOnlyList<ShapeCarryProfile> profiles)
    {
        var first=profiles[0];Strength=first.Strength;CapacitySize=first.CapacitySize;BodySize=first.BodySize;weight=first.Weight;alternatives=profiles;
        long maximum=0;foreach(var profile in profiles){if(!profile.TotalOunces.HasValue){TotalOunces=null;return;}maximum=Math.Max(maximum,profile.TotalOunces.Value);}TotalOunces=maximum;
    }
    public static ShapeCarryProfile ForRecovery(IEnumerable<ShapeCarryProfile> profiles)
    {
        if(profiles==null)throw new ArgumentNullException(nameof(profiles));var copy=new List<ShapeCarryProfile>();var seen=new HashSet<ShapeCarryProfile>();
        foreach(var profile in profiles)
        {
            if(profile==null)throw new ArgumentException("Missing recovery carrying profile");
            if(profile.alternatives==null){if(seen.Add(profile))copy.Add(profile);}
            else foreach(var item in profile.alternatives)if(seen.Add(item))copy.Add(item);
        }
        if(copy.Count==0)throw new ArgumentException("Empty recovery carrying profiles");
        return copy.Count==1?copy[0]:new ShapeCarryProfile(copy.AsReadOnly());
    }
    // Recovery-only aggregates require every future carrier/body pairing to be safe. Actual bodies use one concrete profile.
    public bool CanHold(ShapeCarryProfile target,bool dragging)
    {
        if(target==null)return false;
        if(alternatives!=null){foreach(var carrier in alternatives)if(!carrier.CanHold(target,dragging))return false;return true;}
        if(target.alternatives!=null){foreach(var cargo in target.alternatives)if(!CanHold(cargo,dragging))return false;return true;}
        return target.TotalOunces.HasValue&&CarryingRules.CanCarryOunces(Strength,CapacitySize,weight.GearOunces,0)&&
            (dragging?CarryingRules.CanDragOunces(Strength,CapacitySize,target.TotalOunces.Value):CarryingRules.CanCarryOunces(Strength,CapacitySize,weight.GearOunces,target.TotalOunces.Value));
    }
    public static bool AppendSizeVariants(ICollection<ShapeCarryProfile> profiles,int strength,int bodySize,BodyWeight body,int delta,Func<int,int> capacity=null)
    {
        if(profiles==null||body==null||strength<1||strength>30||bodySize<0||bodySize>5||delta< -1||delta>1)return false;
        int changed=bodySize+delta;if(changed<0||changed>5)return false;
        int originalCapacity=capacity==null?bodySize:capacity(bodySize),changedCapacity=capacity==null?changed:capacity(changed);
        if(originalCapacity<0||originalCapacity>5||changedCapacity<0||changedCapacity>5)return false;
        var snapshot=body.Copy();var original=new ShapeCarryProfile(strength,originalCapacity,snapshot,bodySize:bodySize);ShapeCarryProfile scaled=null;
        if(delta!=0){long? ounces=snapshot.Known?(long?)((long)snapshot.BodyPounds.Value*16):null;if(ounces.HasValue)ounces=delta>0?ounces.Value*8:Math.Max(1,ounces.Value/8);scaled=new ShapeCarryProfile(strength,changedCapacity,snapshot,ounces,changed);}
        profiles.Add(original);if(scaled!=null)profiles.Add(scaled);return true;
    }
}
