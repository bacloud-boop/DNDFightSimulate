using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string DreamName="Dream",DreamTitle="托梦术";
    sealed class DreamVisit
    {
        public Correspondent Target,Messenger;
        public bool Familiar,Willing,Terrifying,Entered,Failed,Released,Interactive;
        public long Until,Dc;
        public string Message,Landscape,Reply="";
    }
    readonly List<DreamVisit> dreams=new List<DreamVisit>();
    int dreamTarget=-1,dreamMessenger;
    string dreamText="",dreamScene="";
    bool dreamFamiliar,dreamWilling,dreamScare,dreamProcessing,dreamInteractive;
    DreamVisit dreamPrompt;
    int? sleepingInRest;
    Vector2 dreamScroll;
    Correspondent DreamContact(int id)=>new Correspondent{Id=id,Identity=FriendsIdentity(id)};
    DreamVisit CaptureDream()=>new DreamVisit{
        Target=DreamContact(dreamTarget),Messenger=DreamContact(dreamMessenger),Familiar=dreamFamiliar||FamiliarContact(dreamTarget),
        Willing=dreamWilling||dreamMessenger==0,Terrifying=dreamScare,Interactive=dreamInteractive,Message=dreamText.Trim(),Landscape=dreamScene.Trim()
    };
    bool DreamingMessenger(int id)=>dreams.Count>0&&dreams.Exists(d=>!d.Released&&worldRounds<d.Until&&
        d.Messenger.Id==id&&SameContact(d.Messenger)&&SameContact(d.Target));
    bool DreamSleeping(int id)=>sleepingInRest==id||(id==-1?combat.MonsterSleepStage==2:FindSummon(id)?.SleepStage==2);
    bool SleepsDuringRest(int id)
    {
        if(Sequestered(id)||DreamingMessenger(id))return false;
        if(id==0||id==-1)return !EffectiveNoSleep(id==0);
        var beast=CurrentBeastBody(id);if(beast!=null)return !beast.noSleep;
        if(id==BattleMap.RescueId)return !rescueCarrier.SpeciesTraitsAvailable||!rescueCarrier.Species.NoSleep;
        return FindSummon(id)?.NoSleep==false;
    }
    string DreamError(DreamVisit visit)
    {
        int target=visit.Target.Id,agent=visit.Messenger.Id;
        if(!SameContact(visit.Target)||!map.SameScene(0,target)||!visit.Familiar)return "请选择同一位面中你认识的生物。";
        if(!visit.Willing||!SameContact(visit.Messenger)||!HealingHandsCanTouch(0,agent)||
            WallAttackBlocked(0,agent,spell:true))return "使者须为自己或可触碰的自愿生物。";
        if(visit.Terrifying&&CharmBlocksHarm(0,target))return CharmTargetError;
        if(visit.Terrifying&&SendingWords(visit.Message)>10)return "恐怖形象最多传递10词。";
        if(worldRounds>long.MaxValue-4810)return "世界时间超出范围。";
        return "";
    }
    void BeginDream(SpellInput q,DreamVisit visit)
    {
        if(DreamError(visit)!="")return;
        visit.Dc=RouteSaveDc(q.Caster);
        StartMinuteCasting(DreamName,()=>FinishDream(visit)," · "+TransitActorName(visit.Target.Id),contact:()=>DreamError(visit));
    }
    IEnumerator FinishDream(DreamVisit d)
    {
        string error=DreamError(d);
        if(error!=""){history.Insert(0,"托梦术中止 · "+error);yield break;}
        if(d.Terrifying){
            var plan=new SanctuaryPlan(d.Target.Id,DreamTitle);
            yield return CheckSanctuary(0,plan,(id,i)=>ContactAlive(id)&&map.SameScene(0,id)&&
                (id==d.Target.Id||FamiliarContact(id))&&!CharmBlocksHarm(0,id));
            if(!plan.Accepted)yield break;
            d.Target=DreamContact(plan.Targets[0]);
        }
        d.Until=worldRounds+4800;
        dreams.Add(d);
        history.Insert(0,"托梦术 · "+TransitActorName(d.Messenger.Id)+"陷入恍惚，失能且速度为0。"+
            (DreamSleeping(d.Target.Id)?"目标正在睡眠。":"目标清醒，可等候入睡或退出。"));
        if(d.Messenger.Id==0)EndWildShape("托梦术使者失能");
        SyncTimedBuffs();
        yield return ResolveDreams();
    }
    void LeaveDream(DreamVisit d,string reason)
    {
        if(d.Released)return;
        d.Released=true;
        history.Insert(0,"托梦术 · 使者结束恍惚（"+reason+"）。");
        // A failed nightmare save is a promise of damage on waking, even if its messenger has left.
        if(!d.Entered)dreams.Remove(d);
        if(d==dreamPrompt)dreamPrompt=null;
    }
    bool DreamLive(DreamVisit d)=>worldRounds<d.Until&&SameContact(d.Messenger)&&SameContact(d.Target)&&
        map.SameScene(d.Target.Id,d.Messenger.Id);
    bool DreamUpdateDue()=>!dreamProcessing&&dreams.Count>0&&dreams.Exists(d=>!SameContact(d.Target)||
        !d.Released&&!DreamLive(d)||d.Entered!=DreamSleeping(d.Target.Id));
    IEnumerator ResolveDreams()
    {
        if(dreamProcessing||dreams.Count==0)yield break;
        bool busy=rolling;rolling=dreamProcessing=true;
        try{
            var wounded=new HashSet<int>();
            foreach(var d in dreams.ToArray()){
                if(!SameContact(d.Target)){dreams.Remove(d);continue;}
                int id=d.Target.Id;
                if(!DreamLive(d))LeaveDream(d,"持续结束或失去联系");
                if(!DreamSleeping(id)){
                    if(!d.Entered)continue;
                    history.Insert(0,TransitActorName(id)+"醒来，清楚记得梦境。");
                    dreams.Remove(d);
                    if(d.Failed&&wounded.Add(id))yield return NightmareDamage(DreamTitle,new[]{id},new HashSet<int>{id},3,6,false);
                    continue;
                }
                if(d.Released||d.Entered)continue;
                d.Entered=true;
                history.Insert(0,"托梦术 · "+TransitActorName(id)+"入梦 · "+d.Landscape+" · "+d.Message);
                if(!d.Terrifying){
                    if(sleepingInRest==id&&d.Interactive){
                        dreamPrompt=d;
                        try{while(dreamPrompt==d)yield return null;}finally{dreamPrompt=null;}
                    }
                    continue;
                }
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(id,0,d.Dc,failed,DreamTitle,3);
                d.Failed=failed.Contains(id);
                if(d.Failed)history.Insert(0,"噩梦豁免失败，本次休息无收益，醒来时受到3d6心灵伤害。");
            }
        }finally{rolling=busy;dreamProcessing=false;}
    }
    IEnumerator AdvanceRestWithDreams(int id,bool longRest,long duration,Func<bool> canContinue)
    {
        if(!longRest||!dreams.Exists(d=>d.Target.Id==id)||!SleepsDuringRest(id)){
            yield return AdvanceAftermathRounds(duration,canContinue);
            yield break;
        }
        bool busy=rolling;rolling=true;
        bool failed=false;
        try{
            sleepingInRest=id;
            yield return ResolveDreams();
            failed=dreams.Exists(d=>d.Target.Id==id&&d.Entered&&d.Failed);
            yield return AdvanceAftermathRounds(duration,canContinue);
        }finally{sleepingInRest=null;rolling=busy;}
        yield return ResolveDreams();
        if(failed)aftermathAdvanceCompleted=false;
    }
    void DrawDreamChoices()
    {
        GUILayout.Label("同位面目标 · 无距离限制",small);
        foreach(int id in Correspondents())if(map.SameScene(0,id)&&
            GUILayout.Button((id==dreamTarget?"✓ ":"")+TransitActorName(id),button)&&id!=dreamTarget){
            dreamTarget=id;dreamFamiliar=false;
        }
        if(!FamiliarContact(dreamTarget))dreamFamiliar=GUILayout.Toggle(dreamFamiliar,"确认施法者认识目标",label);
        GUILayout.Label("选择触碰范围内的梦境使者",small);
        foreach(int id in BreathActors())if(HealingHandsCanTouch(0,id)&&
            GUILayout.Button((id==dreamMessenger?"✓ ":"")+TransitActorName(id),button)&&id!=dreamMessenger){
            dreamMessenger=id;dreamWilling=false;
        }
        if(dreamMessenger!=0)dreamWilling=GUILayout.Toggle(dreamWilling,"使者自愿进入恍惚",label);
        GUILayout.Label("梦境场景与形象",small);dreamScene=GUILayout.TextField(dreamScene,fieldStyle);
        dreamScare=GUILayout.Toggle(dreamScare,"恐怖形象 · 感知豁免",label);
        if(!dreamScare)dreamInteractive=GUILayout.Toggle(dreamInteractive,"长休入梦时暂停计时，手动记录对话",label);
        GUILayout.Label(dreamScare?"噩梦传言 · "+SendingWords(dreamText)+"/10词":"梦中对话 · 初始消息",small);
        dreamText=GUILayout.TextField(dreamText,fieldStyle);
        GUILayout.Label("正常长休或魔法睡眠时入梦。可在战场顶部查看和结束托梦。",small);
    }
    void DrawDreamTalk(DreamVisit d)
    {
        GUILayout.Label("梦境场景、对话或回应",small);
        d.Reply=GUILayout.TextField(d.Reply,fieldStyle);
        if(d.Reply.Trim()!=""&&GUILayout.Button("记录梦中交流",button)){
            history.Insert(0,"梦中交流 · "+d.Reply.Trim());d.Reply="";
        }
    }
    void DrawDreamPrompt()
    {
        var d=dreamPrompt;
        Surface(new Rect(425,155,750,560),paperTexture);
        GUILayout.BeginArea(new Rect(455,190,690,485));
        dreamScroll=GUILayout.BeginScrollView(dreamScroll);
        GUILayout.Label("长休入梦 · "+TransitActorName(d.Messenger.Id)+" → "+TransitActorName(d.Target.Id),heading);
        GUILayout.Label(d.Landscape+" · "+d.Message,small);
        DrawDreamTalk(d);
        if(GUILayout.Button("继续长休",button))dreamPrompt=null;
        if(GUILayout.Button("使者退出恍惚并继续长休",button))LeaveDream(d,"自愿退出");
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    void DrawDreamPanel()
    {
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));dreamScroll=GUILayout.BeginScrollView(dreamScroll);
        foreach(var d in dreams.ToArray()){
            if(d.Released)continue;
            GUILayout.Label(TransitActorName(d.Messenger.Id)+" → "+TransitActorName(d.Target.Id),heading);
            GUILayout.Label((d.Entered?"梦中":"等待入睡")+" · 剩余"+Math.Max(0,d.Until-worldRounds)+"回合",small);
            GUILayout.Label(d.Landscape+" · "+d.Message,small);
            if(d.Entered&&!d.Terrifying)DrawDreamTalk(d);
            if(GUILayout.Button("使者退出恍惚",button))LeaveDream(d,"自愿退出");
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    void ResetDreams()
    {
        dreams.Clear();dreamTarget=-1;dreamMessenger=0;dreamText=dreamScene="";
        dreamWilling=dreamFamiliar=dreamScare=dreamProcessing=dreamInteractive=false;sleepingInRest=null;dreamPrompt=null;
    }
}
