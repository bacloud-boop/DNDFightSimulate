using UnityEngine;
public sealed partial class TrainingGame
{
    bool ActorDeafened(int actor)=>TempestDeaf(actor)||InRadianceStorm(actor)||DivineDeaf(actor)||(actor==0||actor==-1)&&sensory.Deafened(actor==0,worldRounds);
    bool NativeToTraining(int actor)=>actor==0?attributes.NativeToTraining:actor==-1?monsterProfile.NativeToTraining:actor==BattleMap.RescueId?rescueCarrier.NativeToTraining:FindSummon(actor)?.NativeToTraining??true;
    bool OnNativePlane(int actor)=>NativeToTraining(actor)&&map.SceneOf(actor)==0;
    void DrawNativePlaneConfiguration(bool player)
    {
        bool old=GUI.enabled;GUI.enabled=old&&!combat.BattleStarted;
        GUILayout.Label("具体种类（可选，如红龙或地精，留空按形态或种族判定）",small);
        if(player)playerKind=GUILayout.TextField(playerKind,40);
        else monsterProfile.KindTag=GUILayout.TextField(monsterProfile.KindTag,40);
        if(player)attributes.NativeToTraining=GUILayout.Toggle(attributes.NativeToTraining,"原生于训练场位面",label);
        else monsterProfile.NativeToTraining=GUILayout.Toggle(monsterProfile.NativeToTraining,"原生于训练场位面",label);
        GUI.enabled=old;
    }
}
