using System;
using System.Collections.Generic;

// Geometry and physical profiles are prepared by the runtime. This commits their validated snapshot once.
public static class AnimalShapesTransaction
{
    public static bool TryBegin(AnimalShapesLifetime lifetime,BattleMap map,
        IReadOnlyList<AnimalShapesSession.Target> targets,IReadOnlyList<BattleMap.ShapePlacement> placements,long now,
        Func<IReadOnlyList<AnimalShapesSession.Target>,IReadOnlyList<BattleMap.ShapePlacement>,bool> validate,
        Func<bool> spendAction,Action<AnimalShapesSession> applyProfiles,
        out AnimalShapesLifetime.Casting casting,out BattleMap.ShapeNotificationBatch notifications)
    {
        casting=null;notifications=null;
        if(lifetime==null||map==null||targets==null||placements==null||validate==null||spendAction==null||applyProfiles==null||targets.Count!=placements.Count)return false;
        var targetCopy=new List<AnimalShapesSession.Target>();var placementCopy=new List<BattleMap.ShapePlacement>();
        var actors=new HashSet<int>();
        foreach(var target in targets)
        {
            if(target==null||!actors.Add(target.Actor))return false;
            targetCopy.Add(new AnimalShapesSession.Target(target.Actor,target.Identity,target.InitialForm,target.InitialTemporaryHp));
        }
        foreach(var placement in placements){if(placement==null||!actors.Remove(placement.Actor))return false;placementCopy.Add(placement);}
        var selected=targetCopy.AsReadOnly();var body=placementCopy.AsReadOnly();
        if(actors.Count!=0||!lifetime.CanBegin(selected,now)||!validate(selected,body))return false;
        var session=new AnimalShapesSession();AnimalShapesLifetime.Casting installed=null;
        bool committed=map.TransformGroupDeferred(body,spendAction,()=>
        {
            // All fallible target/form/geometry checks precede the single action payment.
            if(!session.Begin(selected,now))throw new InvalidOperationException("Validated Animal Shapes snapshot changed");
            installed=lifetime.Register(session,now);
            if(installed==null)throw new InvalidOperationException("Validated Animal Shapes registration failed");
            applyProfiles(session);
        },out notifications);
        if(committed)casting=installed;
        return committed;
    }
}
