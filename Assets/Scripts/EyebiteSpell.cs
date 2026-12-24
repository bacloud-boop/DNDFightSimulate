using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string GazeTitle="摄心目光";
    static readonly string[] gazeModes={"昏睡","恐慌","中毒"};
    readonly Dictionary<int,object> gazeSaved=new Dictionary<int,object>();
    int gazeTarget=-1,gazeMode;
    long gazeTurn=-1;

    bool GazeActive=>concentrationSpell==GazeTitle&&worldRounds<concentrationExpiresWorld;
    bool GazeAura(int actor)=>GazeActive&&(actor==0||FearSpellActive(actor)||turnConditions.From(GazeTitle,actor,worldRounds)||
        (actor==-1?combat.MonsterSleepStage==2:FindSummon(actor)?.SleepStage==2));
    bool GazePassed(int actor)=>gazeSaved.TryGetValue(actor,out var who)&&ReferenceEquals(who,FriendsIdentity(actor));
    string GazeError(int actor,bool repeat)
    {
        if(repeat&&GazePassed(actor))return "目标已抵抗本次施法。";
        if(!repeat&&worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(!SanctuaryLegal(0,actor,60,sight:true,harmful:false)||WallAttackBlocked(0,actor,spell:true))
            return "请选择60尺内可见、施法路径畅通的生物。";
        if(!repeat&&(bestialSpirit.Active&&actor==bestialSpirit.Unit.Id||actor>0&&Animated(FindSummon(actor))!=null))
            return "切换专注将使该召唤物消失。";
        return "";
    }
    bool CanRepeatGaze=>GazeActive&&!rolling&&!reactionPending&&!spellTargeting&&terrainActor==0&&
        !summonTurns.Active&&PlayerTurnAllowed&&gazeTurn!=terrainTurn&&combat.MagicActionAvailable;
    void DrawGazeChoices(bool repeat)
    {
        GUILayout.Label(repeat?"摄心目光 · 维持专注，选择下一次凝视":"摄心目光 · 初次凝视",small);
        gazeMode=GUILayout.SelectionGrid(gazeMode,gazeModes,3,button);
        foreach(int actor in BreathActors()){
            if(repeat&&GazePassed(actor)){GUILayout.Label(TransitActorName(actor)+" · 已抵抗",small);continue;}
            if(GazeError(actor,repeat)==""&&GUILayout.Button((actor==gazeTarget?"✓ ":"")+TransitActorName(actor),button))
                gazeTarget=actor;
        }
        if(!repeat)return;
        string error=GazeError(gazeTarget,true);
        if(error!="")GUILayout.Label(error,small);
        else if(CanRepeatGaze&&GUILayout.Button("再度凝视（魔法动作）",button))StartCoroutine(RepeatGaze(gazeTarget,gazeMode));
    }
    void EndEyebite()
    {
        gazeSaved.Clear();
        gazeTurn=-1;
        turnConditions.Release(GazeTitle,0);
    }
    IEnumerator CastEyebite(int actor,int mode,int caster)
    {
        if(GazeError(actor,false)!=""||!fearSpell.Begin(worldRounds,RouteSaveDc(caster)))yield break;
        EndEyebite();
        concentrationSpell=GazeTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=fearSpell.Expires;
        fearSpell.Panic=true;
        yield return ResolveGaze(actor,mode);
    }
    IEnumerator RepeatGaze(int actor,int mode)
    {
        if(!CanRepeatGaze||GazeError(actor,true)!=""||!combat.TryUseMagicAction())yield break;
        gazeTurn=terrainTurn;
        rolling=true;
        try{yield return ResolveGaze(actor,mode);}finally{rolling=false;}
    }
    IEnumerator ResolveGaze(int actor,int mode)
    {
        long revision=fearSpell.Revision;
        // No attack roll or damage, so Sanctuary does not require a separate save.
        if(!GazeActive||GazeError(actor,true)!="")yield break;
        var body=FriendsIdentity(actor);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,fearSpell.Dc,failed,GazeTitle+" · "+gazeModes[mode],3,
            avoidsFrightened:mode==1,avoidsPoisoned:mode==2);
        if(!GazeActive||revision!=fearSpell.Revision||!ReferenceEquals(body,FriendsIdentity(actor)))yield break;
        string name=TransitActorName(actor);
        if(!failed.Contains(actor)){
            gazeSaved[actor]=body;
            history.Insert(0,name+"通过感知豁免，本次摄心目光不能再次选择该目标。");
            yield break;
        }
        var unit=actor>0?FindSummon(actor):null;
        if(mode==0&&(unit==null?EffectiveNoSleep(actor==0):CurrentBeastBody(actor)?.noSleep??unit.NoSleep)
            ||mode==1&&NewFearImmune(actor,0)||mode==2&&ResistsPoison(actor)){
            history.Insert(0,name+"免疫摄心目光的"+gazeModes[mode]+"效果。");
            yield break;
        }
        // Replace this casting's previous mode on this target only.
        fearSpell.Remove(actor);
        turnConditions.Release(GazeTitle,0,actor);
        if(actor==-1)combat.MonsterSleepStage=0;
        if(unit!=null)unit.SleepStage=0;
        history.Insert(0,name+"未通过摄心目光感知豁免，陷入"+gazeModes[mode]+"。");
        if(mode==2)turnConditions.Sustain(GazeTitle,0,actor,3,worldRounds,concentrationExpiresWorld);
        else if(mode==1)fearSpell.Add(actor);
        else if(actor==0){
            combat.PlayerProne=true;
            CommandDrop(0);
            EndWildShape("摄心目光导致昏迷");
            EndConcentration("施法者昏迷");
        }else if(actor==-1){
            combat.MonsterSleepStage=2;
            combat.MonsterProne=true;
            DropSleepingMonsterWeapon();
        }else if(unit!=null){
            unit.SleepStage=2;
            unit.Prone=true;
            var follower=Undead(unit);
            if(follower?.Equipped!=null)DropUndeadItem(follower,follower.Equipped);
        }
        SyncTimedBuffs();
    }
    void ObservePanicEscape(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(!fearSpell.Panic||oldN<1||n<1||from==to||!FearSpellActive(actor)||!map.SameScene(0,actor))return;
        if(BattleMap.BodyDistance(to,n,map.Player,map.PlayerSpaces)<60||FearSourceSeen(actor))return;
        fearSpell.Remove(actor);
        history.Insert(0,TransitActorName(actor)+"已远离至少60尺且看不到施法者，摆脱摄心目光的恐慌。");
    }
}
