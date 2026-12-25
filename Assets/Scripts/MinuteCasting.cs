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

    void StartMinuteCasting(string spell,Func<IEnumerator> resolve,string subject="",int minutes=1,Func<string> contact=null)
    {
        int required=minutes*10;
        if(!PlayerCanSustainCast||minutes<1||worldRounds>long.MaxValue-required-1)return;
        var title=DirectSpell.Find(spell).Chinese;
        minuteCast=new MinuteCasting{Name=spell,Title=title,Subject=subject,Resolve=resolve,ContactError=contact,
            Required=required,Clock=new AnimateDeadCasting(combat.Round,worldRounds,required)};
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
        playerResurrectionCaster.CanCast&&minuteCast.Clock.CanContinue(combat.Round,worldRounds)&&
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
        GUI.enabled=old&&!rolling;
        if(GUILayout.Button("中止"+cast.Title,button))EndConcentration("主动取消施法");
        GUI.enabled=old;
    }
    IEnumerator ContinueMinute()
    {
        CheckMinuteContact();
        if(!CanContinueMinute()||!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))yield break;
        var cast=minuteCast;
        cast.Clock.Continue(combat.Round,worldRounds);
        rolling=true;
        try{
            PlayerCastWhileSubmerged(cast.Name);
            var stopped=new SpellInterruption();
            yield return TryInterruptSpell(true,cast.Name,stopped);
            if(stopped.Cancelled&&cast==minuteCast)EndConcentration(cast.Title+"被反制");
        }finally{rolling=false;}
    }
    void EndMinuteCastingTurn()
    {
        CheckMinuteContact();
        if(minuteCast!=null&&!minuteCast.Clock.EndTurn(combat.Round))EndConcentration("本回合未继续"+minuteCast.Title);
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
