using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string AuguryName="Augury",DivinationName="Divination",CommuneName="Commune",ContactName="Contact Other Plane";
    static readonly string[] omens={"吉","凶","吉凶参半","平平"};
    sealed class OracleQuery
    {
        public string Text;
        public int Minutes;
    }
    sealed class OracleSession
    {
        public string Name,Title,Question="",Answer="";
        public int Remaining;
        public long Until;
    }
    readonly Dictionary<string,int> oracleUses=new Dictionary<string,int>();
    readonly List<OracleSession> oracleSessions=new List<OracleSession>();
    string oracleText="",oracleMinutes="0";
    bool contactIncapacitated;

    void RestoreOracleUses()
    {
        oracleUses.Clear();contactIncapacitated=false;
    }
    void ResetOracles()
    {
        RestoreOracleUses();oracleSessions.Clear();legendSubject=legendClues="";legendary=false;legendKind=0;oracleText="";oracleMinutes="0";
    }
    static bool OracleInstantReply(string name)=>name==AuguryName||name==DivinationName||name==LegendName;
    int SilenceQuarters(string name)=>oracleUses.TryGetValue(name,out int count)?count:0;
    OracleQuery CaptureOracle()
    {
        int.TryParse(oracleMinutes,out int minutes);
        return new OracleQuery{Text=oracleText.Trim(),Minutes=minutes};
    }
    string OracleError(string name)
    {
        if(worldRounds>long.MaxValue-20)return "世界时间超出范围。";
        if(minuteCast?.Name==name)return "正在施法，请继续或取消。";
        if(!OracleInstantReply(name))return "";
        if(string.IsNullOrWhiteSpace(oracleText))return name==AuguryName?"请填写计划采取的行动。":"请填写一个具体问题。";
        int limit=name==AuguryName?30:10080;
        if(!int.TryParse(oracleMinutes,out int minutes)||minutes<0||minutes>limit)
            return "预计时间须为0至"+limit+"之间的整数分钟。";
        return "";
    }
    void DrawOracle(string name)
    {
        if(OracleInstantReply(name)){
            GUILayout.Label(name==AuguryName?"未来30分钟内计划采取的行动":"未来7天内的目标、事件或活动（一个问题）",small);
            oracleText=GUILayout.TextField(oracleText,fieldStyle);
            GUILayout.Label("预计在法术完成后多少分钟发生",small);
            oracleMinutes=IntegerField(oracleMinutes,false);
        }
        if(name!=ContactName)GUILayout.Label("本次无回应概率 "+(SilenceQuarters(name)*25)+"%，玩家完成长休后重置。",small);
        else GUILayout.Label("智力豁免失败将受6d6心灵伤害，并失能至长休结束或接受高等复原术。",small);
        GUILayout.Label("在法术面板记录裁定的征兆或答复。游戏不会预测剧情。",small);
    }
    void BeginOracle(string name,OracleQuery query)
    {
        StartMinuteCasting(name,()=>ResolveOracle(name,query));
    }
    IEnumerator ResolveOracle(string name,OracleQuery query)
    {
        string title=DirectSpell.Find(name).Chinese;
        if(name==ContactName){
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(0,0,15,failed,title,4);
            if(failed.Contains(0)){
                contactIncapacitated=true;
                history.Insert(0,"异界探知失败，玩家失能，完成长休或接受高等复原术可解除。");
                yield return NightmareDamage(title,new[]{0},failed,6,6,showSave:false);
                if(PendingDamageEffects)yield return DrainDamageEffects();
                yield break;
            }
        }else{
            // Each spell keeps a separate count. Four prior uses already imply certain silence.
            int quarters=SilenceQuarters(name);
            oracleUses[name]=Mathf.Min(4,quarters+1);
            if(quarters>0){
                int die=quarters==4?0:Random.Range(1,5);
                if(die!=0){
                    dice=title+" · 无回应概率 "+(25*quarters)+"%";
                    yield return PresentRoll(4,new[]{die},"1d4 = "+die+" · "+(die<=quarters?"无回应":"获得回应"));
                }
                if(die<=quarters){
                    history.Insert(0,title+"未得到回应（概率"+(25*quarters)+"%）。");yield break;
                }
            }
        }
        if(OracleInstantReply(name)){
            string question=query.Text+"（"+query.Minutes+"分钟后）";
            history.Insert(0,title+" · "+question+"，已获回应，请记录裁定。");
            oracleSessions.Add(new OracleSession{Name=name,Title=title,Question=question,Remaining=1,Until=long.MaxValue});
        }else{
            int count=name==CommuneName?3:5;
            oracleSessions.Add(new OracleSession{Name=name,Title=title,Remaining=count,Until=worldRounds+10});
            history.Insert(0,title+" · 接触成功，1分钟内可在法术面板提问"+count+"次。");
        }
    }
    bool RecordOracleAnswer(OracleSession session,string answer)
    {
        if(!oracleSessions.Contains(session)||session.Remaining<=0||worldRounds>=session.Until||
            string.IsNullOrWhiteSpace(session.Question)||string.IsNullOrWhiteSpace(answer))return false;
        if(!OracleInstantReply(session.Name)&&(!PlayerCanSustainCast||!PlayerTurnAllowed))return false;
        history.Insert(0,session.Title+" · "+session.Question.Trim()+" → "+answer.Trim());
        session.Question=session.Answer="";
        if(--session.Remaining==0)oracleSessions.Remove(session);
        return true;
    }
    void DrawOracleSessions()
    {
        if(contactIncapacitated)GUILayout.Label("异界探知 · 失能，须完成长休或接受高等复原术。",small);
        oracleSessions.RemoveAll(s=>worldRounds>=s.Until);
        if(oracleSessions.Count==0)return;
        foreach(var session in oracleSessions.ToArray()){
            bool immediate=OracleInstantReply(session.Name);
            if(immediate)GUILayout.Label(session.Title+" · "+session.Question,small);
            else{
                GUILayout.Label(session.Title+" · 剩余"+session.Remaining+"问 · "+(session.Until-worldRounds)*6+"秒",small);
                GUILayout.Label(session.Name==CommuneName?"填写可以用是或否回答的问题":"填写向异界实体提出的问题",small);
                session.Question=GUILayout.TextField(session.Question,fieldStyle);
            }
            if(session.Name==AuguryName){
                GUILayout.BeginHorizontal();
                foreach(string omen in omens)
                    if(GUILayout.Button(omen,button))RecordOracleAnswer(session,omen);
                GUILayout.EndHorizontal();
            }else{
                GUILayout.Label(session.Name==LegendName?"填写与已知线索相符的传说":session.Name==DivinationName?"真实答复或隐语":"答复一个词，必要时可用短语，也可填“不清楚”",small);
                session.Answer=GUILayout.TextField(session.Answer,fieldStyle);
                if(GUILayout.Button("记录本次问答",button))RecordOracleAnswer(session,session.Answer);
            }
            if(GUILayout.Button(immediate?"略过记录":"结束问答",button))oracleSessions.Remove(session);
        }
    }
}
