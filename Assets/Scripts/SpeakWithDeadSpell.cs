using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string DeadSpeechSpell="Speak with Dead";
    const long DeadSpeechLock=144000;
    sealed class CorpseInterview
    {
        public int Actor,Questions;
        public long Generation,CastAt;
        public string Question="",Answer="";
        public bool SharedLanguage=true;
    }
    readonly Dictionary<int,CorpseInterview> interviews=new Dictionary<int,CorpseInterview>();
    int interviewTarget=-1;
    bool mouthPresent;

    bool InterviewBody(int actor)
    {
        if(actor!=-1&&actor!=BattleMap.RescueId)return false;
        return CurrentCorpse(actor).Dead&&map.BodyPresent(actor)&&!dustBodies.Contains(actor)&&
            map.SameScene(0,actor)&&map.SceneBody(actor,out _,out _);
    }
    bool InterviewRange(int actor)
    {
        if(!InterviewBody(actor)||!map.SceneBody(actor,out var cell,out int n))return false;
        if(map.IsContained(true)&&actor!=-1||actor==-1&&map.IsContained(false))return false;
        return BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,n)<=10&&!WallBetween(map.Player,map.PlayerSpaces,cell,n);
    }
    bool SameDeadBody(CorpseInterview talk)=>CurrentCorpse(talk.Actor).Dead&&
        CurrentCorpse(talk.Actor).Generation==talk.Generation&&map.BodyPresent(talk.Actor)&&!dustBodies.Contains(talk.Actor);
    bool RecentInterview(int actor)=>interviews.TryGetValue(actor,out var talk)&&SameDeadBody(talk)&&
        worldRounds-talk.CastAt<DeadSpeechLock;
    bool InterviewActive(CorpseInterview talk)=>SameDeadBody(talk)&&worldRounds-talk.CastAt<100&&talk.Questions<5;
    string DeadSpeechError()
    {
        if(!InterviewRange(interviewTarget))return "请选择10尺内有畅通路径的木桩或救援者遗体。";
        if(worldRounds>long.MaxValue-DeadSpeechLock)return "世界时间超出范围。";
        return "";
    }
    void DrawDeadSpeech()
    {
        foreach(int actor in new[]{-1,BattleMap.RescueId}){
            if(!InterviewBody(actor))continue;
            if(GUILayout.Button((interviewTarget==actor?"✓ ":"")+TransitActorName(actor)+"遗体",button)&&actor!=interviewTarget){
                interviewTarget=actor;mouthPresent=false;
            }
        }
        if(!InterviewBody(interviewTarget))return;
        var missing=regeneration.Missing(interviewTarget);
        if(missing!="")GUILayout.Label("缺失部位记录 · "+missing,small);
        mouthPresent=GUILayout.Toggle(mouthPresent,"确认遗体仍有嘴部",label);
        if(!mouthPresent||CurrentCorpse(interviewTarget).Type==13||RecentInterview(interviewTarget))
            GUILayout.Label("遗体无嘴、死亡时属于亡灵或10天内已接受本法术，施法会失败并消耗动作。",small);
    }
    void CastDeadSpeech(int actor,bool mouth,long generation)
    {
        if(!InterviewRange(actor)||CurrentCorpse(actor).Generation!=generation||!mouth||
            CurrentCorpse(actor).Type==13||RecentInterview(actor)){
            history.Insert(0,"死者交谈失败 · 遗体不符合条件或尚在10天间隔内。");
            return;
        }
        interviews[actor]=new CorpseInterview{Actor=actor,Generation=generation,CastAt=worldRounds};
        history.Insert(0,"死者交谈 · "+TransitActorName(actor)+"遗体可回答至多5个问题，持续10分钟。");
    }
    bool InterviewAudible(CorpseInterview talk)
    {
        if(!InterviewActive(talk)||!InterviewBody(talk.Actor)||!HidingObserverAwake(0)||ActorDeafened(0)||
            !map.SceneBody(talk.Actor,out var cell,out int n))return false;
        return !silence.BlocksSound(map.Player.x+(map.PlayerSpaces-1)*.5,map.Player.y+(map.PlayerSpaces-1)*.5,
            cell.x+(n-1)*.5,cell.y+(n-1)*.5,worldRounds);
    }
    bool CanAskCorpse(CorpseInterview talk)=>!rolling&&!reactionPending&&PlayerTurnAllowed&&!summonTurns.Active&&
        !string.IsNullOrWhiteSpace(talk.Question)&&InterviewAudible(talk)&&(talk.SharedLanguage||TonguesActive(0));
    void AskCorpse(CorpseInterview talk)
    {
        if(!CanAskCorpse(talk))return;
        SpeakAloud(0);
        talk.Questions++;
        history.Insert(0,"死者交谈 · 第"+talk.Questions+"问「"+talk.Question.Trim()+"」 · "+
            (string.IsNullOrWhiteSpace(talk.Answer)?"未作答":talk.Answer.Trim()));
        talk.Question=talk.Answer="";
    }
    void DrawInterviews()
    {
        foreach(var talk in interviews.Values){
            if(!InterviewActive(talk))continue;
            GUILayout.Label(TransitActorName(talk.Actor)+"遗体 · 剩余"+(5-talk.Questions)+"问 · "+
                (100-(worldRounds-talk.CastAt))+"轮",small);
            GUILayout.Label("遗体只知生前经历。代填简短回答，敌对者可以说谎，留空表示未作答。",small);
            talk.SharedLanguage=GUILayout.Toggle(talk.SharedLanguage,"与死者生前有共同语言",label);
            GUILayout.Label("提问",small);talk.Question=GUILayout.TextField(talk.Question,160,fieldStyle);
            GUILayout.Label("回答",small);talk.Answer=GUILayout.TextField(talk.Answer,160,fieldStyle);
            if(!InterviewAudible(talk))GUILayout.Label("双方当前不能听见彼此。",small);
            else if(!talk.SharedLanguage&&!TonguesActive(0))GUILayout.Label("语言不通。",small);
            bool old=GUI.enabled;GUI.enabled=old&&CanAskCorpse(talk);
            if(GUILayout.Button("提问并记录",button))AskCorpse(talk);
            GUI.enabled=old;
        }
    }
}
