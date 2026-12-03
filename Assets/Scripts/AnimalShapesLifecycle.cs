using System.Collections.Generic;

public sealed partial class TrainingGame
{
    AnimalShapesLifetime animalShapesLifetime;
    readonly Queue<AnimalShapesLifetime.Casting> endedAnimalShapeCasts=new Queue<AnimalShapesLifetime.Casting>();
    AnimalShapesLifetime AnimalShapesLifetimeState=>animalShapesLifetime??(animalShapesLifetime=new AnimalShapesLifetime(
        AnimalShapeLayers,FriendsIdentity,(actor,now)=>CurrentTransformation(actor),
        (actor,identity,token)=>ClearOwnedTemporaryHp(token as TemporaryHpLease)));

    AnimalShapesLifetime.Casting RegisterAnimalShapesCast(AnimalShapesSession session)
        =>AnimalShapesLifetimeState.Register(session,worldRounds);

    void RefreshAnimalShapesLifecycle()
    {
        if(animalShapesLifetime==null)return;
        foreach(var ended in animalShapesLifetime.Refresh(worldRounds))endedAnimalShapeCasts.Enqueue(ended);
    }

    void ResetAnimalShapesLifecycle()
    {
        animalShapesLifetime?.Reset();endedAnimalShapeCasts.Clear();animalShapeLayers?.Clear();
    }
}
