using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string MemoryName="Modify Memory",MemoryTitle="篡改记忆";
    static readonly string[] memoryChanges={"消除记忆","清晰回忆","改变细节","创造记忆"};
    sealed class MemoryEdit
    {
        public int Actor,Slot,Mode;
        public object Identity;
        public CharmEffects.Entry Charm;
        public bool Fighting,Finished;
        public string Event,Description;
        public long Age,Duration;
    }
    readonly List<MemoryEdit> alteredMemories=new List<MemoryEdit>();
    MemoryEdit narration;
    int memoryTarget=-1,memoryMode;
    string memoryEvent="",memoryDescription="",memoryAge="0",memoryLength="1";
    static long MemoryDays(int slot)=>slot==5?1:slot==6?7:slot==7?30:slot==8?365:long.MaxValue;
    bool CanModifyMemory(int id)=>id!=0&&CanAddress(SingleSuggestion,id)&&
        (id==-1||HidingRawVisibility(0,id)<2);
    string MemoryError(int slot)
    {
        if(slot<5||slot>9||!charms.CanAdd(worldRounds,1,10))return "环阶或持续时间无效。";
        return CanModifyMemory(memoryTarget)?"":"请选择30尺内另一名可见且施法路径畅通的生物。";
    }
    MemoryEdit CaptureMemory()=>new MemoryEdit{Actor=memoryTarget,Identity=FriendsIdentity(memoryTarget),Fighting=combat.BattleStarted};
    bool MemoryFixated(int actor)=>narration!=null&&narration.Actor==actor&&charms.Contains(narration.Charm)&&
        worldRounds<narration.Charm.Expires&&!CharmConditionImmune(actor)&&ReferenceEquals(FriendsIdentity(actor),narration.Identity);
    IEnumerator BeginMemory(SpellInput q,MemoryEdit request)
    {
        if(!ReferenceEquals(request.Identity,FriendsIdentity(request.Actor))||!CanModifyMemory(request.Actor))yield break;
        var plan=new SanctuaryPlan(request.Actor,MemoryTitle);
        yield return CheckSanctuary(0,plan,(id,index)=>CanModifyMemory(id));
        if(!plan.Accepted)yield break;
        int id=plan.Targets[0];
        if(NewCharmImmune(id,0)){history.Insert(0,TransitActorName(id)+"免疫魅惑，篡改记忆无效。");yield break;}
        object body=FriendsIdentity(id);
        bool advantage=request.Fighting&&CharmEngagementTarget(id);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,0,RouteSaveDc(q.Caster),failed,
            MemoryTitle+(advantage?"（交战优势）":""),3,advantage:advantage,avoidsCharmed:true);
        if(!failed.Contains(id)||!LaughterAlive(id)||!ReferenceEquals(body,FriendsIdentity(id))||NewCharmImmune(id,0))yield break;
        var entry=charms.Add(MemoryTitle,0,id,worldRounds,10,false,false);
        if(entry==null)yield break;
        narration=new MemoryEdit{Actor=id,Slot=q.Slot,Identity=body,Charm=entry};
        concentrationSpell=MemoryTitle;concentrationExpiresWorld=entry.Expires;concentrationExpiresRound=int.MaxValue;
        memoryEvent=memoryDescription="";memoryAge="0";memoryLength="1";memoryMode=0;
        history.Insert(0,TransitActorName(id)+"受到魅惑并失能。请在法术列表中完成口述，专注结束时才会修改记忆。");
    }
    string NarrationError()
    {
        var edit=narration;
        if(edit==null||edit.Finished||!MemoryFixated(edit.Actor))return "当前不能口述。";
        if(!PlayerTurnAllowed||rolling||reactionPending||summonTurns.Active||!CanSpeakPassword(0,map.Player,map.PlayerSpaces))
            return "需要在自己的回合能够开口。";
        if(!HearsOrder(edit.Actor,ListenerLanguage(edit.Actor)))return "目标必须能听见并听懂你的描述。";
        if(!long.TryParse(memoryAge,out long age)||age<0||edit.Slot<9&&age>MemoryDays(edit.Slot)*1440)
            return "事件距今的分钟数超过本环阶范围或不是非负整数。";
        if(!long.TryParse(memoryLength,out long length)||length<1||length>600)return "事件持续时间须为1至600秒。";
        if(memoryEvent.Trim()=="")return "请描述目标曾经历的事件。";
        if(memoryMode>=2&&memoryDescription.Trim()=="")return "请填写改变后的内容。";
        return "";
    }
    void CompleteNarration()
    {
        if(NarrationError()!="")return;
        var edit=narration;
        SpeakAloud(0);
        if(edit!=narration)return;
        edit.Mode=memoryMode;edit.Event=memoryEvent.Trim();
        edit.Description=memoryMode>=2?memoryDescription.Trim():"";
        edit.Age=long.Parse(memoryAge);edit.Duration=long.Parse(memoryLength);
        edit.Finished=true;
        history.Insert(0,"已完成口述。可结束专注使修改生效，若目标先受伤或成为其他法术目标则作废。");
    }
    void FinishMemory()
    {
        var edit=narration;
        if(edit==null)return;
        narration=null;
        if(charms.Contains(edit.Charm))EndCharm(edit.Charm,"篡改记忆结束");
        if(!edit.Finished||!ReferenceEquals(edit.Identity,FriendsIdentity(edit.Actor))||!LaughterAlive(edit.Actor)){
            history.Insert(0,"原记忆未改变。");return;
        }
        alteredMemories.Add(edit);
        history.Insert(0,MemorySummary(edit));
    }
    void BreakMemory(int actor,string cause)
    {
        if(narration==null||narration.Actor!=actor)return;
        narration.Finished=false;
        EndConcentration(cause);
    }
    partial void ObserveOtherSpellTargets(IEnumerable<int> targets)
    {
        if(stoppedTime!=null)foreach(int id in targets)if(id!=0){ObserveStoppedTarget(0,id);break;}
        if(narration==null)return;
        foreach(int id in targets)if(narration.Actor==id){BreakMemory(id,"被另一法术选中");return;}
    }
    partial void ObserveOtherSpellCircle(Vector2Int center,int spaces,int radius)
    {
        if(stoppedTime!=null)foreach(int id in BreathActors())
            if(id!=0&&DuelCovers(id,(x,y,n)=>BattleMap.BodyDistance(center,spaces,new Vector2Int(x,y),n)<=radius)){
                ObserveStoppedTarget(0,id);break;
            }
        if(narration!=null&&DuelCovers(narration.Actor,(x,y,n)=>BattleMap.BodyDistance(center,spaces,new Vector2Int(x,y),n)<=radius))
            BreakMemory(narration.Actor,"成为其他区域法术的目标");
    }
    void NoteMemoryTarget(DirectSpell spell,bool self,int slot)
    {
        if(narration==null)return;
        int id=narration.Actor;
        if(MemoryTargeted(spell,self,slot,id))BreakMemory(id,"被另一法术选中");
    }
    // Ignore the stale player/dummy toggle when a route has its own object, point or creature selector.
    bool MemoryTargeted(DirectSpell spell,bool self,int slot,int id)
    {
        switch(spell.Name){
            case DreamName:return dreamTarget==id||dreamMessenger==id;
            case MemoryName:return memoryTarget==id;
            case SequesterName:return seclusionMode==0&&seclusionActor==id;
            case "Identify":return identifyChoice?.IsCreature==true&&identifyChoice.Actor==id;
            case "Nondetection":case MaskSpell:return wardDraft.Mode==0&&wardDraft.Actor==id;
            case "Power Word Stun":return powerStunTarget==id;
            case "Power Word Heal":return powerHealTarget==id;
            case "Dragon’s Breath":return dragonBreathTarget==id;
            case "Contagion":return contagionTarget==id;
            case "Regenerate":return regenerateTarget==id;
            case "Mind Blank":return mindTarget==id;
            case "Haste":return hasteTarget==id;
            case "Sleep":return id==-1?sleepTargetMonster:sleepSelectedSummons.Contains(id);
            case "Prayer of Healing":return prayerTargets.Contains(id);
            case "Crown of Madness":return crownTarget==id;
            case "Planar Binding":return bindingChoice==id;
            case "Awaken":return awakenKind==0&&awakenActor==id;
            case "Beast Sense":return sharedBeast==id;
            case TonguesSpell:return tonguesTarget==id;
            case HypnoticName:return HypnoticTargets(SelectedSpellPoint(),map.IsContained(true)).Contains(id);
            case "Maze":return mazeTarget==id;
            case "Otto’s Irresistible Dance":return danceTarget==id;
            case "Flesh to Stone":return fleshTarget==id;
            case "Dominate Beast":case "Dominate Person":case "Dominate Monster":return dominationTarget==id;
            case "Disintegrate":return dustChoice!=null&&dustChoice.Force==null&&dustChoice.Item==null&&dustChoice.Wall==null&&dustChoice.Actor==id;
            case "Vampiric Touch":return vampiricTarget==id;
            case "Heroism":return heroismTargets.Contains(id);
            case "Banishment":return banishTargets.Contains(id);
            case "Compulsion":return compulsionTargets.Contains(id);
            case "Divine Word":return divineTargets.Contains(id);
            case "Steel Wind Strike":return steelTargets.Contains(id);
            case "Beacon of Hope":return beaconTargets.Contains(id);
            case "Pass without Trace":return passTraceTargets.Contains(id);
            case LaughterEffect.Name:return laughterTargets.Contains(id);
            case "Bless":case "Bane":case "Enhance Ability":case "Invisibility":
                return id==-1&&(!self||directBothTargets);
        }
        return DuelCastTouches(spell,self,slot,id,SpellRoutes.Find(spell.Name)==null&&spell.Range>0);
    }
    void RestoreMemory(int actor,string spell)
    {
        BreakMemory(actor,spell);
        if(alteredMemories.RemoveAll(m=>m.Actor==actor&&ReferenceEquals(m.Identity,FriendsIdentity(actor)))>0)
            history.Insert(0,spell+"使"+TransitActorName(actor)+"恢复真实记忆。");
    }
    string MemorySummary(MemoryEdit m)=>TransitActorName(m.Actor)+" · "+memoryChanges[m.Mode]+" · "+m.Event+
        "（"+m.Age+"分钟前，历时"+m.Duration+"秒）"+(m.Description==""?"":" → "+m.Description);
    void RefreshMemory()
    {
        if(narration==null)return;
        if(!ReferenceEquals(narration.Identity,FriendsIdentity(narration.Actor))||!LaughterAlive(narration.Actor))
            BreakMemory(narration.Actor,"目标离场或死亡");
        else if(!MemoryFixated(narration.Actor))EndConcentration("篡改记忆的魅惑结束");
    }
    void DrawMemoryChoice()
    {
        foreach(int id in BreathActors())if(CanModifyMemory(id)&&
            GUILayout.Button((memoryTarget==id?"✓ ":"")+TransitActorName(id),button))memoryTarget=id;
        GUILayout.Label("目标未通过豁免后，在法术列表中口述事件。只修改记忆，不自动强制改变战斗行为。",small);
    }
    void DrawMemories()
    {
        foreach(var m in alteredMemories)if(ReferenceEquals(m.Identity,FriendsIdentity(m.Actor)))GUILayout.Label(MemorySummary(m),small);
        var edit=narration;
        if(edit==null)return;
        GUILayout.Label("篡改记忆 · "+TransitActorName(edit.Actor)+" · 剩余"+(edit.Charm.Expires-worldRounds)+"回合",heading);
        if(edit.Finished){
            GUILayout.Label("待生效 · "+MemorySummary(edit),small);
            if(!rolling&&GUILayout.Button("结束专注，写入记忆",button))EndConcentration("主动结束篡改记忆");
            return;
        }
        GUILayout.Label(edit.Slot==9?"可修改任意过去事件":"可追溯至"+MemoryDays(edit.Slot)+"天前",small);
        orderLanguage[edit.Actor]=GUILayout.SelectionGrid(ListenerLanguage(edit.Actor),orderLanguages,3,button);
        GUILayout.Label("原事件",small);memoryEvent=GUILayout.TextField(memoryEvent,fieldStyle);
        GUILayout.Label("距今分钟数 ／ 事件持续秒数（最多600秒）",small);
        GUILayout.BeginHorizontal();memoryAge=IntegerField(memoryAge,false);memoryLength=IntegerField(memoryLength,false);GUILayout.EndHorizontal();
        memoryMode=GUILayout.SelectionGrid(memoryMode,memoryChanges,2,button);
        if(memoryMode>=2){GUILayout.Label("修改后的内容",small);memoryDescription=GUILayout.TextField(memoryDescription,fieldStyle);}
        string error=NarrationError();
        if(error!="")GUILayout.Label(error,small);
        else if(GUILayout.Button("向目标口述完毕",button))CompleteNarration();
    }
}
