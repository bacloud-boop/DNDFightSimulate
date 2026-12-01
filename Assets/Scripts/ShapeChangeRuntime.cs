using System;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    AnimalShapesLayers animalShapeLayers;

    AnimalShapesLayers AnimalShapeLayers=>animalShapeLayers ?? (animalShapeLayers=new AnimalShapesLayers(name=>
    {
        var beast=FindBeast(name);
        return beast==null?-1:(int)Math.Round(beast.challenge*8);
    }));

    ShapeChangeLayer CurrentTransformation(int actor,long beforeOrder=long.MaxValue)
    {
        object identity=FriendsIdentity(actor);
        var candidates=new List<ShapeChangeLayer>();
        if(animalShapeLayers!=null)candidates.Add(animalShapeLayers.Candidate(actor,identity,worldRounds));
        if(actor==0 && wildForm!=null && wildShapeAppliedOrder>0)
            candidates.Add(new ShapeChangeLayer(actor,identity,druid,ShapeChangeKind.WildShape,
                wildForm.name,wildShapeAppliedOrder,wildShapeAppliedAt,wildShapeEndsAt));
        if(polymorph.Active && (polymorph.TargetPlayer?0:-1)==actor)
            candidates.Add(new ShapeChangeLayer(actor,identity,polymorph,ShapeChangeKind.Polymorph,
                polymorph.Form,polymorph.AppliedOrder,polymorph.AppliedAt,polymorph.Expires));
        return ShapeChangeOrder.Resolve(actor,identity,worldRounds,candidates,beforeOrder);
    }

    bool AnimalShapeVisible(int actor)
    {
        var layer=CurrentTransformation(actor);
        return layer!=null && layer.Kind==ShapeChangeKind.AnimalShapes;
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
