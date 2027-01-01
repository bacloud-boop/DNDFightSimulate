using System;
using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    // The normal spell dispatcher has already paid for and resolved the first Magic action.
    sealed class MinuteCasting
    {
        public string Name,Title,Subject;
        public int Required;
        public Func<IEnumerator> Resolve;
        public Func<string> ContactError;
        public AnimateDeadCasting Clock;
    }
    MinuteCasting minuteCast;
    bool advancingMinute,pauseMinute;

    bool CanAdvanceMinute()=>combat.Aftermath&&PlayerTurnAllowed&&!rolling&&!advancingMinute&&
        minuteCast!=null&&PendingTerrainCount==0&&
        (minuteCast.Clock.PaidRound==combat.PlayerRound||CanContinueMinute());

    void DrawAutoChannel()
    {
        if(!advancingMinute||minuteCast==null)return;
        bool old=GUI.enabled;
        GUI.enabled=true;
        if(GUI.Button(new Rect(585,16,430,44),minuteCast.Title+" · "+minuteCast.Clock.Actions+
            " / "+minuteCast.Required+(pauseMinute?" · 正在暂停":" · 暂停自动推进"),button))pauseMinute=true;
        GUI.enabled=old;
    }
    IEnumerator AdvanceMinuteCasting()
    {
        if(!CanAdvanceMinute())yield break;
        var cast=minuteCast;
        string savedPanel=panel;
        bool previous=automaticAftermathAdvance;
        panel="";advancingMinute=automaticAftermathAdvance=true;pauseMinute=false;
        try{
            while(combat.Aftermath&&minuteCast==cast&&!pauseMinute){
                CheckMinuteContact();
                if(minuteCast!=cast||PendingTerrainCount>0)yield break;
                if(PlayerTurnAllowed&&cast.Clock.PaidRound!=combat.PlayerRound){
                    if(!CanContinueMinute())yield break;
                    yield return ContinueMinute();
                    if(minuteCast!=cast||cast.Clock.PaidRound!=combat.PlayerRound||pauseMinute)yield break;
                }
                // Preserve all turn boundaries, including a deployed rescuer's turn.
                yield return EndAftermathTurn();
                if((worldRounds&15)==0){
                    rolling=true;
                    yield return null;
                    rolling=false;
                }
            }
        }finally{
            rolling=false;automaticAftermathAdvance=previous;advancingMinute=pauseMinute=false;
            if(combat.Aftermath)panel=savedPanel;
        }
    }

    void StartMinuteCasting(string spell,Func<IEnumerator> resolve,string subject="",int minutes=1,Func<string> contact=null)
    {
        if(wishCasting){instantMinute=resolve;return;}
        int required=minutes*10;
        if(!PlayerCanSustainCast||minutes<1||worldRounds>long.MaxValue-required-1)return;
        var title=DirectSpell.Find(spell).Chinese;
        minuteCast=new MinuteCasting{Name=spell,Title=title,Subject=subject,Resolve=resolve,ContactError=contact,
            Required=required,Clock=new AnimateDeadCasting(combat.PlayerRound,worldRounds,required)};
        concentrationSpell=title+"（施法中）";
        concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=minuteCast.Clock.Finish+1;
        history.Insert(0,"开始"+title+"，每回合须消耗魔法动作继续施法，持续"+minutes+"分钟。");
    }
    void CheckMinuteContact()
    {
        var cast=minuteCast;
        if(cast?.ContactError==null)return;
        string error=cast.ContactError();
        if(error!="")EndConcentration(cast.Title+"中断 · "+error);
    }
    bool CanContinueMinute()=>minuteCast!=null&&!rolling&&PlayerTurnAllowed&&PlayerCanSustainCast&&
        playerResurrectionCaster.CanCast&&minuteCast.Clock.CanContinue(combat.PlayerRound,worldRounds)&&
        SpellVoiceAllowed(true,minuteCast.Name)&&ArmorSpellAllowed(minuteCast.Name)&&
        (combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
    void DrawMinuteCasting()
    {
        var cast=minuteCast;
        if(cast==null)return;
        GUILayout.Label(cast.Title+cast.Subject+" · 已施法"+cast.Clock.Actions+"/"+cast.Required+"回合",small);
        bool old=GUI.enabled;
        GUI.enabled=old&&CanContinueMinute();
        if(GUILayout.Button("继续"+cast.Title+"（魔法动作）",button))StartCoroutine(ContinueMinute());
        if(combat.Aftermath){
            GUI.enabled=old&&CanAdvanceMinute();
            if(GUILayout.Button("自动继续施法并结束双方回合",button))StartCoroutine(AdvanceMinuteCasting());
        }
        GUI.enabled=old&&!rolling;
        if(GUILayout.Button("中止"+cast.Title,button))EndConcentration("主动取消施法");
        GUI.enabled=old;
    }
    IEnumerator ContinueMinute()
    {
        CheckMinuteContact();
        if(!CanContinueMinute()||!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))yield break;
        var cast=minuteCast;
        cast.Clock.Continue(combat.PlayerRound,worldRounds);
        rolling=true;
        try{
            PlayerCastWhileSubmerged(cast.Name);
            var stopped=new SpellInterruption();
            yield return TryInterruptSpell(true,cast.Name,stopped,castLevel:0);
            if(stopped.Cancelled&&cast==minuteCast)EndConcentration(cast.Title+"被反制");
        }finally{rolling=false;}
    }
    void EndMinuteCastingTurn()
    {
        CheckMinuteContact();
        if(minuteCast!=null&&!minuteCast.Clock.EndTurn(combat.PlayerRound))EndConcentration("本回合未继续"+minuteCast.Title);
    }
    IEnumerator FinishMinuteCasting()
    {
        CheckMinuteContact();
        var cast=minuteCast;
        if(cast==null||worldRounds<cast.Clock.Finish)yield break;
        bool busy=rolling;
        rolling=true;
        try{
            minuteCast=null;
            bool complete=cast.Clock.Ready(worldRounds)&&PlayerCanSustainCast;
            EndConcentration(cast.Title+(complete?"施法完成":"未完成连续施法"));
            if(complete)yield return cast.Resolve();
        }finally{rolling=busy;}
    }
}
