using System;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    int AnimalCarryDelta(int actor)=>(actor==0||actor==-1)&&sizeChange.Applies(actor==0)&&worldRounds<sizeChange.Expires?sizeChange.Delta:0;
    bool TryOriginalCarryData(int actor,out int strength,out int size,out BodyWeight weight,out Func<int,int> capacity)
    {
        size=OriginalShapeSize(actor);capacity=null;weight=null;strength=0;
        if(actor==0){strength=attributes[0];weight=playerWeight.Weight.CopyStored();capacity=playerSpecies.CapacitySize;}
        else if(actor==-1){strength=monsterAttributes[0];weight=monsterWeight.Weight.CopyStored();capacity=monsterSpecies.CapacitySize;}
        else if(actor==BattleMap.RescueId){strength=rescueCarrier.Ability(0);weight=rescueCarrier.Weight.CopyStored();capacity=rescueCarrier.Species.CapacitySize;}
        else
        {
            var unit=FindSummon(actor);if(unit==null)return false;
            strength=SummonBaseAbility(unit,0);weight=Undead(unit)?.Weight.CopyStored()??new BodyWeight(null,0);
        }
        return size>=0&&size<=5;
    }
    ShapeCarryProfile PreviewAnimalCarryProfile(int actor,BeastRecord visibleBody)
    {
        int strength,size;BodyWeight weight;Func<int,int> capacity;
        if(visibleBody!=null)
        {
            strength=visibleBody.abilities[0];size=BeastSizeIndex(visibleBody);weight=new BodyWeight(BeastWeight(visibleBody.name).Weight.BodyPounds,0);capacity=null;
        }
        else
        {
            if(!TryOriginalCarryData(actor,out strength,out size,out weight,out capacity))return null;
            var appearance=actor==0?alterSelf.AppearanceWeight(false,worldRounds):null;
            if(appearance.HasValue)weight=weight.CopyWithBody(appearance);
        }
        var profiles=new List<ShapeCarryProfile>();
        return ShapeCarryProfile.AppendSizeVariants(profiles,strength,size,weight,AnimalCarryDelta(actor),capacity)?profiles[profiles.Count-1]:null;
    }
    ShapeCarryProfile AnimalRecoveryCarryProfile(int actor,AnimalShapesSession session=null,IReadOnlyList<AnimalShapesSession.Change> changes=null,BeastRecord initial=null,bool revertAll=false,bool includePolymorph=true)
    {
        int strength,size;BodyWeight weight;Func<int,int> capacity;
        if(!TryOriginalCarryData(actor,out strength,out size,out weight,out capacity))return null;
        int delta=AnimalCarryDelta(actor);var profiles=new List<ShapeCarryProfile>();
        if(!ShapeCarryProfile.AppendSizeVariants(profiles,strength,size,weight,delta,capacity))return null;
        var appearance=actor==0?alterSelf.AppearanceWeight(false,worldRounds):null;
        if(appearance.HasValue&&appearance!=weight.BodyPounds&&!ShapeCarryProfile.AppendSizeVariants(profiles,strength,size,weight.CopyWithBody(appearance),delta,capacity))return null;
        var names=new HashSet<string>(PossibleBeastForms(actor,includePolymorph:includePolymorph,projected:session,changes:changes,includeAnimal:!revertAll));
        if(initial!=null)names.Add(initial.name);
        foreach(var name in names)
        {
            var form=FindBeast(name);if(form==null)return null;
            if(!ShapeCarryProfile.AppendSizeVariants(profiles,form.abilities[0],BeastSizeIndex(form),new BodyWeight(BeastWeight(name).Weight.BodyPounds,0),delta))return null;
        }
        return ShapeCarryProfile.ForRecovery(profiles);
    }
}
