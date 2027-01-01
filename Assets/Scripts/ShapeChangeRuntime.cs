using System;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    readonly HashSet<int> suppressedShapes=new HashSet<int>();
    AnimalShapesLayers animalShapeLayers;

    AnimalShapesLayers AnimalShapeLayers=>animalShapeLayers ?? (animalShapeLayers=new AnimalShapesLayers(name=>
    {
        var beast=FindBeast(name);
        return beast==null?-1:(int)Math.Round(beast.challenge*8);
    }));

    ShapeChangeLayer CurrentTransformation(int actor,long beforeOrder=long.MaxValue,bool includePolymorph=true)
        =>suppressedShapes.Contains(actor)?null:ResolveTransformationWithAnimal(actor,animalShapeLayers?.Candidate(actor,FriendsIdentity(actor),worldRounds),beforeOrder,includePolymorph);

    ShapeChangeLayer ResolveTransformationWithAnimal(int actor,ShapeChangeLayer animal,long beforeOrder=long.MaxValue,bool includePolymorph=true)
    {
        object identity=FriendsIdentity(actor);
        var candidates=new List<ShapeChangeLayer>();
        candidates.Add(animal);
        if(actor==0 && wildForm!=null && wildShapeAppliedOrder>0)
            candidates.Add(new ShapeChangeLayer(actor,identity,druid,ShapeChangeKind.WildShape,
                wildForm.name,wildShapeAppliedOrder,wildShapeAppliedAt,wildShapeEndsAt));
        if(includePolymorph && polymorph.Active && (polymorph.TargetPlayer?0:-1)==actor)
            candidates.Add(new ShapeChangeLayer(actor,identity,polymorph,ShapeChangeKind.Polymorph,
                polymorph.Form,polymorph.AppliedOrder,polymorph.AppliedAt,polymorph.Expires));
        return ShapeChangeOrder.Resolve(actor,identity,worldRounds,candidates,beforeOrder);
    }

    bool AnimalShapeVisible(int actor)
    {
        var layer=CurrentTransformation(actor);
        return layer!=null && layer.Kind==ShapeChangeKind.AnimalShapes;
    }

    bool PlayerFormReplacesStatistics=>FormReplacesStatistics(0);

    int UntransformedAbility(int actor,int ability)
    {
        if(ability==4&&AwakenedIntelligence(actor))return 10;
        if(actor==0)return attributes[ability];
        if(actor==-1)return monsterAttributes[ability];
        if(actor==BattleMap.RescueId)return rescueCarrier.Ability(ability);
        var unit=FindSummon(actor);
        if(unit==null)throw new InvalidOperationException("Missing transformation target");
        return SummonBaseAbility(unit,ability);
    }

    int TransformationAbility(int actor,int ability,long beforeOrder=long.MaxValue)=>
        actor==0&&ability==0&&WishWeak?3:DrinkerAbility(actor,ability,ShapeAbility(actor,ability,beforeOrder));
    int ShapeAbility(int actor,int ability,long beforeOrder)
    {
        if(ability<0 || ability>=6)throw new ArgumentOutOfRangeException(nameof(ability));
        var layer=CurrentTransformation(actor,beforeOrder);
        if(layer==null)return UntransformedAbility(actor,ability);
        if(layer.Kind==ShapeChangeKind.Polymorph)return ((PolymorphEffect)layer.Source).Ability(ability);
        // Wild Shape and Animal Shapes keep the currently effective underlying mental scores.
        // Re-querying the lower layer makes its expiry, removal and base-score changes immediate.
        if(ability>=3)return TransformationAbility(actor,ability,layer.AppliedOrder);
        return FindBeast(layer.Form).abilities[ability];
    }

    AnimalShapeStats CurrentAnimalShapeStats(int actor)
    {
        var layer=CurrentTransformation(actor);
        if(layer==null || layer.Kind!=ShapeChangeKind.AnimalShapes)return null;
        var beast=FindBeast(layer.Form);
        var retained=(int[])beast.abilities.Clone();
        for(int ability=3;ability<6;ability++)
            retained[ability]=TransformationAbility(actor,ability,layer.AppliedOrder);
        return new AnimalShapeStats(beast.abilities,beast.saves,beast.skillModifiers,retained);
    }

    bool TakeCurrentAnimalShapeGrant(int actor,out int amount)
    {
        amount=0;
        var layer=CurrentTransformation(actor);
        if(layer==null || layer.Kind!=ShapeChangeKind.AnimalShapes)return false;
        return AnimalShapeLayers.TakeVisibleGrant((AnimalShapesSession)layer.Source,actor,
            FriendsIdentity(actor),worldRounds,name=>FindBeast(name).hp,out amount);
    }
}
