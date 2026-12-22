using UnityEngine;

public sealed partial class TrainingGame
{
    const string MisleadName="Mislead",ProjectName="Project Image";
    string doubleGesture="",doubleSpeech="";
    bool recordingProjectionDamage;

    void DrawDoubleChoices(bool mislead)
    {
        if(mislead)DrawSelfSpell("替身出现在你的位置。隐形结束后，只要仍维持专注，替身及其视听仍然有效。");
        else DrawSurveyPoint("本位面见过的地点 · 投影左上角");
        GUILayout.Label("替身不占格。可在法术面板用魔法动作控制移动、动作和说话。",small);
    }
    string DoubleError(bool mislead)
    {
        if(worldRounds>long.MaxValue-(mislead?600:14400))return "世界时间超出范围。";
        if(!map.OnScene(0))return "请切回施法者所在位面。";
        if(mislead)return "";
        if(!VisionPoint(out var p)||!map.Inside(p,map.PlayerSpaces))return "投影必须完整落在地图内。";
        return SeenScryPlace(p)||CanRecordPlace()&&VisibilityAt(true,p,1)<2?"":"请选择本场见过的地点。";
    }
    Projection CaptureDouble(bool mislead)=>new Projection{
        Scene=map.SceneOf(0),Name=mislead?MisleadName:ProjectName,Size=map.PlayerSpaces,
        Cell=mislead?map.Player:SelectedSpellPoint(),Description="施法者的替身",Sound=""
    };
    void CastDouble(Projection image,int caster)
    {
        if(!map.Inside(image.Cell,image.Size)||image.Scene!=map.SceneOf(0))return;
        bool mislead=image.Name==MisleadName;
        image.Expires=worldRounds+(mislead?600:14400);
        image.Dc=RouteSaveDc(caster);
        focusedImage=image;
        projections.Add(image);
        concentrationSpell=image.Title;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=image.Expires;
        sensor=new RemoteSensor{Fixed=true,Scene=image.Scene,Cell=image.Cell,Double=image};
        doubleGesture=doubleSpeech="";recordingProjectionDamage=false;
        if(mislead)senses.NormalInvisibility(true,worldRounds);
        else RevealImageContact(image);
        history.Insert(0,image.Title+" · 替身出现于"+ImagePosition(image)+"，可通过替身观察和聆听。");
    }
    int DoubleRange(Projection image)=>image.Name==MisleadName?(int)System.Math.Min(int.MaxValue,2L*map.PlayerSpeed):60;
    string DoubleMoveError(Projection image,Vector2Int p)
    {
        if(!map.Inside(p,image.Size))return "替身超出地图。";
        return BattleMap.FeetBetween(image.Cell,p)>DoubleRange(image)?"超出本次移动距离。":"";
    }
    bool ActThroughDouble(Projection image,Vector2Int p,string gesture,string speech)
    {
        if(image==null||!image.IsDouble||image!=focusedImage||!CanControlImage(image)||DoubleMoveError(image,p)!=""||
            !combat.TryUseAftermathMagicAction())return false;
        if(image.Name==ProjectName){
            foreach(var next in BattleMap.MovementAnchors(image.Cell,p)){
                image.Cell=next;
                RevealImageContact(image);
            }
        }
        image.Cell=p;
        if(sensor?.Double==image)sensor.Cell=p;
        if(image.Name==ProjectName)RevealImageContact(image);
        image.Sound=speech.Trim();
        history.Insert(0,image.Title+" · "+ImagePosition(image)+(gesture.Trim()==""?"":" · "+gesture.Trim()));
        if(image.Sound!="")EmitImageSound(image);
        image.Sound="";
        return true;
    }
    bool DamageProjection(Projection image)
    {
        if(image==null||image!=focusedImage||image.Name!=ProjectName||image.Expires<=worldRounds||rolling)return false;
        EndConcentration("投影受到伤害");
        return true;
    }
    void DrawDoubleReport(Projection image)
    {
        GUILayout.Label(image.Title+" · 共享视听 · "+ImagePosition(image),small);
        foreach(int id in BreathActors()){
            if(id==0||!map.SceneBody(id,out var p,out int n))continue;
            bool sight=SensorSight(p.x,p.y,n,ActorInvisible(id),id)<2,heard=SensorHears(id);
            if(sight||heard)GUILayout.Label((sight?heard?"看见并听见":"看见":"听见")+TransitActorName(id)+(sight?" · "+GridName(p):""),small);
        }
    }
    void DrawDoubleActions(Projection image)
    {
        GUILayout.Label("目标列／行 · 每次至多"+DoubleRange(image)+"尺",small);
        GUILayout.BeginHorizontal();visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);GUILayout.EndHorizontal();
        GUILayout.Label("手势或行为",small);doubleGesture=GUILayout.TextField(doubleGesture,100,fieldStyle);
        GUILayout.Label("替身说话（可留空）",small);doubleSpeech=GUILayout.TextField(doubleSpeech,100,fieldStyle);
        bool old=GUI.enabled;
        string error=VisionPoint(out var p)?DoubleMoveError(image,p):"目标格无效。";
        GUI.enabled=old&&CanControlImage(image)&&(combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
        GUILayout.BeginHorizontal();
        bool stay=GUILayout.Button("原地表演",button);
        GUI.enabled&=error=="";
        bool move=GUILayout.Button("移动并表演",button);
        GUILayout.EndHorizontal();
        if((stay||move)&&ActThroughDouble(image,stay?image.Cell:p,doubleGesture,doubleSpeech))doubleGesture=doubleSpeech="";
        GUI.enabled=old;
        if(error!="")GUILayout.Label(error,small);
        GUILayout.Label("每次表演消耗一个魔法动作。",small);
        if(image.Name==MisleadName){
            GUILayout.Label(senses.NormalInvisible(true,worldRounds)?"本体仍隐形 · 替身不受伤害":"本体已显形 · 替身不受伤害",small);
        }else if(recordingProjectionDamage){
            if(GUILayout.Button("确认投影确实受伤，结束法术",button))DamageProjection(image);
            if(GUILayout.Button("取消",button))recordingProjectionDamage=false;
        }else if(GUILayout.Button("记录投影受到伤害",button))recordingProjectionDamage=true;
    }
}
