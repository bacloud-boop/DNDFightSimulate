using System;

public sealed partial class TrainingGame
{
    void InitializeShapeCarrying()
    {
        map.ShapeCurrentCarryProfile=CurrentShapeCarryProfile;
        map.ShapeCargoWeightCommitted=(actor,ounces)=>
        {
            if(rescueCarrier.Load.TargetId==actor)rescueCarrier.Load.RefreshWeightOunces(ounces);
        };
    }

    ShapeCarryProfile CurrentShapeCarryProfile(int actor)
    {
        var remains=map.Remains.Find(actor);
        if(remains!=null)return new ShapeCarryProfile(10,remains.BodySize,remains.Weight);
        var layer=CurrentTransformation(actor);
        BodyWeight weight;int strength,size;
        if(layer!=null)
        {
            var beast=FindBeast(layer.Form);
            weight=new BodyWeight(BeastWeight(beast.name).Weight.BodyPounds,0);
            strength=TransformationAbility(actor,0);size=BeastSizeIndex(beast);
        }
        else if(actor==BattleMap.RescueId)
            return new ShapeCarryProfile(rescueCarrier.Strength,rescueCarrier.Species.CapacitySize(rescueCarrier.Size),rescueCarrier.Weight);
        else if(actor==0||actor==-1)
        {
            weight=actor==0?playerWeight.Weight:monsterWeight.Weight;
            strength=TransformationAbility(actor,0);size=CarryingCreatureSize(actor==0);
        }
        else return null;
        long? mass=weight.Known?(long?)((long)weight.BodyPounds.Value*16):null;
        if((actor==0||actor==-1)&&sizeChange.Applies(actor==0))
        {
            if(layer!=null)size=SizeChangeEffect.ChangedSize(size,sizeChange.Delta);
            if(mass.HasValue)mass=sizeChange.Delta>0?mass.Value*8:Math.Max(1,mass.Value/8);
        }
        return new ShapeCarryProfile(strength,size,weight,mass);
    }
}
