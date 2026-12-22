using UnityEngine;

public sealed partial class TrainingGame
{
    void DrawPerformance(bool mouth)
    {
        if(mouth){
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects){
                if(!MouthAllowed(item))continue;
                if(GUILayout.Button((item.Id==mouthItem?"✓ ":"")+item.Name,button))mouthItem=item.Id;
            }
            GUILayout.Label("留言 · "+SendingWords(imageSound)+"/25词",small);
            imageSound=GUILayout.TextField(imageSound,fieldStyle);
            GUILayout.Label("说话音量",small);mouthVolume=GUILayout.TextField(mouthVolume,30,fieldStyle);
            mouthRepeats=GUILayout.Toggle(mouthRepeats,"说完后保留，允许再次触发",label);
        }else DrawImageChoices(ProgramName);
        GUILayout.Label("触发条件 · 物件或区域30尺内",small);
        cueMode=GUILayout.SelectionGrid(cueMode,cueLabels,2,button);
        if(cueMode>=2){
            GUILayout.Label("描述事件，发生时在法术面板指定事件格并确认。",small);
            cueCondition=GUILayout.TextField(cueCondition,120,fieldStyle);
        }
        GUILayout.Label("持续轮数 · 每轮6秒，最多"+(mouth?100:50)+"轮",small);
        cueRounds=IntegerField(cueRounds,false);
    }
    void DrawPerformances()
    {
        if(performances.Count==0)return;
        bool pointDrawn=false;
        foreach(var effect in performances){
            string state=worldRounds<effect.Ends?"进行中，剩余"+(effect.Ends-worldRounds)+"轮":
                worldRounds<effect.Ready?"休眠，剩余"+(effect.Ready-worldRounds)+"轮":"等待触发";
            GUILayout.Label(effect.Title+" · "+state+" · "+effect.Condition,small);
            if(worldRounds<effect.Ready||effect.Trigger==Cue.Movement||effect.Trigger==Cue.Speech)continue;
            if(!pointDrawn){DrawSurveyPoint("事件发生格");pointDrawn=true;}
            bool old=GUI.enabled;
            bool valid=VisionPoint(out var cell)&&CueReaches(effect,effect.Trigger,map.Scene,cell,1);
            GUI.enabled=old&&valid&&!rolling&&!reactionPending;
            if(GUILayout.Button(valid?"确认触发事件发生":"事件格不在可感知的30尺内",button))
                StartPerformance(effect,effect.Trigger,map.Scene,cell,1);
            GUI.enabled=old;
        }
    }
}
