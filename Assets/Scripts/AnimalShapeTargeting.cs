using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    string AnimalInitialTargetError(int actor)
    {
        Vector2Int cell;int spaces;string name;
        if(!AnimalInitialGrantAllowed(actor)||!HealingHandsTarget(actor,out cell,out spaces,out name))return "目标必须是仍存活且在场的生物。";
        if(!map.SameScene(0,actor))return "目标与施法者不在同一场景。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)>30)return name+"超出30尺施法距离。";
        if(!(actor==0?CanSeeOwnBody():actor==-1?PlayerSeesMonster:VisibilityAt(true,cell,spaces)<2))return "施法者必须能看见"+name+"。";
        if(MoonbeamShapeBlocked(actor))return name+"受到月华之光影响，目前不能变形。";
        return "";
    }
    string AnimalInitialTargetsError(IReadOnlyList<AnimalShapesSession.Target> targets)
    {
        if(targets==null||targets.Count==0)return "请选择至少一名自愿变形的生物。";
        foreach(var target in targets){if(target==null)return "目标资料已失效。";string error=AnimalInitialTargetError(target.Actor);if(error!="")return error;}
        return "";
    }
    string AnimalLaterActionError(AnimalShapesSession session)
    {
        if(page!="battle"||!map.Locked)return "部署完成后才能使用。";
        if(!animalShapeCasterTurns.CanChange(session,0,FriendsIdentity(0),terrainActor,terrainTurn,worldRounds))return "须由原施法者在施法之后自己的回合中使用。";
        if(!(combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable))return "当前不能使用魔法动作。";
        return "";
    }
    string AnimalLaterTargetsError(IReadOnlyList<AnimalShapesSession.Change> changes)
    {
        if(changes==null||changes.Count==0)return "请选择原法术仍连接的自愿目标。";
        // The original 30-foot casting range and initial sight requirement do not limit an ongoing spell.
        foreach(var change in changes)if(change==null||MoonbeamShapeBlocked(change.Actor))return "目标资料失效，或月华之光阻止再次变形。";
        return "";
    }
}
