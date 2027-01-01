using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class FamiliarTarget
    {
        public int Id;
        public bool Item;
        public object Identity;
        public string Name,Form;
    }
    struct SearchChoice
    {
        public FamiliarTarget Target;
        public bool ByKind;
    }
    // Keep observations after a creature changes shape or an object leaves sight.
    readonly List<FamiliarTarget> observations=new List<FamiliarTarget>();
    readonly HashSet<string> knownGear=new HashSet<string>();
    bool knownMonster,knownMonsterDraft,surveyStarted;
    long surveyTurn=-1;
    float nextSurvey;
    void RefreshSurvey()
    {
        if(!map.Locked||!map.OnScene(0))return;
        if(combat.BattleStarted&&surveyStarted&&surveyTurn==terrainTurn&&Time.unscaledTime<nextSurvey)return;
        if(!combat.BattleStarted&&!surveyStarted)return;
        if(!surveyStarted||surveyTurn!=terrainTurn)SyncEquipmentObjects();
        surveyStarted=combat.BattleStarted;
        surveyTurn=terrainTurn;
        nextSurvey=Time.unscaledTime+.25f;
        ObserveNearby();
        ObserveBeasts();
    }
    void PrepareSurvey()
    {
        SyncEquipmentObjects();
        if(!combat.BattleStarted)observations.Clear();
        ObserveNearby();
        ObserveBeasts();
    }
    SearchChoice creatureSearch,objectSearch,tracking;
    int lastMover=int.MinValue;
    long lastMotionTurn;
    string lastMotion;
    static string Direction(double x,double y)
    {
        if(x==0&&y==0)return "原位";
        int angle=((int)Math.Round(Math.Atan2(y,x)*4/Math.PI)+8)%8;
        return new[]{"右","右下","下","左下","左","左上","上","右上"}[angle];
    }
    string ObservedForm(int actor)
    {
        if(Petrified(actor))return "石化";
        var beast=CurrentBeastBody(actor);
        if(beast!=null)return beast.name;
        if(RealType(actor)==9){
            var kind=actor==0?playerSpecies.Kind:actor==-1?monsterSpecies.Kind:actor==BattleMap.RescueId?rescueCarrier.Species.Kind:Species2024.None;
            if(kind!=Species2024.None)return SpeciesProfile.Names[(int)kind];
        }
        return actor>0&&actor!=BattleMap.RescueId?TransitActorName(actor):CreatureProfile.TypeNames[RealType(actor)];
    }
    void Remember(int id,bool item,object identity,string name,string form)
    {
        if(identity==null||observations.Exists(t=>t.Id==id&&t.Item==item&&ReferenceEquals(t.Identity,identity)&&t.Form==form))return;
        observations.Add(new FamiliarTarget{Id=id,Item=item,Name=name,Form=form,Identity=identity});
    }
    bool ItemVisible(EquipmentObjectRecord item,EquipmentPose pose)
    {
        if(item.Covered||pose.Hidden||pose.Melded||pose.Scene!=map.SceneOf(0)||pose.Scene!=map.Scene)return false;
        if(pose.Carrier.HasValue&&pose.Carrier!=0&&ActorInvisible(pose.Carrier.Value))return false;
        var cell=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));
        if(Sequestered(item))return PlayerBlindsight>=ItemDistance(pose)&&PlayerBlindsight>0&&
            VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,cell.x,cell.y,1,false,false,false)<2;
        if(Signature(item.Id,true)?.ProtectedUntil>worldRounds&&SensorReady)
            return VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,cell.x,cell.y,1,false,false,false)<2;
        return VisibilityAt(true,cell,1)<2;
    }
    double ItemDistance(EquipmentPose pose)
    {
        double x=Math.Max(map.Player.x,Math.Min(map.Player.x+map.PlayerSpaces-1,pose.X/5));
        double y=Math.Max(map.Player.y,Math.Min(map.Player.y+map.PlayerSpaces-1,pose.Y/5));
        return VisionState.Distance(x*5,y*5,pose.X,pose.Y);
    }
    void ObserveNearby()
    {
        foreach(int actor in BreathActors())ObserveGreaterBody(actor);
        if(!map.Locked||!map.OnScene(0)||combat.PlayerDead||combat.PlayerHp==0||combat.ConditionIncapacitated(true))return;
        ObservePlaces();ObserveCrafts();
        foreach(int id in BreathActors()){
            if(!map.SceneBody(id,out var p,out int n)||Petrified(id))continue;
            if(id==0||knownMonster&&id==-1&&(!combat.BattleStarted||CurrentBeastBody(-1)==null)||
                BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)<=30&&LocationKnown(0,id)&&
                (id==-1?PlayerSeesMonster:VisibilityAt(true,p,n)<2))
                Remember(id,false,FriendsIdentity(id),TransitActorName(id),ObservedForm(id));
        }
        foreach(var item in equipmentObjects.Objects)
            if(!item.Destroyed&&EquipmentObjectPose(item,out var pose)&&(knownGear.Contains(item.Key)||
                ItemDistance(pose)<=30&&ItemVisible(item,pose)))
                Remember(item.Id,true,item,item.Name+" #"+item.Id,item.Name);
    }
    void ObserveSurveyMovement(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(oldN>0&&from!=to&&tracking.Target!=null){
            lastMotionTurn=terrainTurn;lastMover=actor;lastMotion=Direction(to.x-from.x,to.y-from.y);
        }
        if(combat.BattleStarted){ObserveNearby();ObserveBeasts();}
    }
    void ResetSurvey()
    {
        ResetScrying();ResetNatureSurvey();
        observations.Clear();tracking=creatureSearch=objectSearch=default;
        lastMover=int.MinValue;knownGear.Clear();knownMonster=knownMonsterDraft=surveyStarted=false;surveyTurn=-1;
    }
    void DrawSearch(bool item)
    {
        PrepareSurvey();
        var draft=item?objectSearch:creatureSearch;
        draft.ByKind=GUILayout.SelectionGrid(draft.ByKind?1:0,new[]{"特定目标","最近同类"},2,button)==1;
        GUILayout.Label("本场30尺内见过或准备阶段补录的目标",small);
        var seen=new HashSet<string>();
        foreach(var t in observations){
            if(t.Item!=item||draft.ByKind&&!seen.Add(t.Form))continue;
            if(GUILayout.Button((draft.Target==t?"✓ ":"")+(draft.ByKind?t.Form:t.Name+" · "+t.Form),button))draft.Target=t;
        }
        if(item)objectSearch=draft;else creatureSearch=draft;
    }
    void StartSurvey(string title,int duration,SearchChoice search=default)
    {
        concentrationSpell=title;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+duration;
        SyncEquipmentObjects();tracking=search;lastMover=int.MinValue;
        history.Insert(0,title+" · "+SurveyReport());
    }
    string SurveyError(int duration)=>worldRounds>long.MaxValue-duration?"世界时间超出范围。":"";
    string SearchError(SearchChoice search)=>search.Target==null?"请从观察记录中选择目标。":SurveyError(search.Target.Item?100:600);
    string LocateReport()
    {
        var t=tracking.Target;
        double best=double.MaxValue,x=0,y=0;
        int moving=int.MinValue;
        if(t.Item){
            foreach(var item in equipmentObjects.Objects){
                if(item.Destroyed||item.AnimatedActor.HasValue||item.Name!=t.Form||!tracking.ByKind&&!ReferenceEquals(t.Identity,item)||
                    Sequestered(item)||Signature(item.Id,true)?.ProtectedUntil>worldRounds||!EquipmentObjectPose(item,out var pose)||pose.Scene!=map.SceneOf(0)||pose.Melded)continue;
                double distance=ItemDistance(pose);
                if(distance>1000||distance>=best)continue;
                best=distance;x=pose.X/5;y=pose.Y/5;moving=pose.Carrier??int.MinValue;
            }
        }else{
            foreach(int id in BreathActors()){
                if(tracking.ByKind&&id==0&&t.Id!=0||!tracking.ByKind&&(id!=t.Id||!ReferenceEquals(t.Identity,FriendsIdentity(id)))||
                    !map.SameScene(0,id)||ConcealedFromSensor(id)||ObservedForm(id)!=t.Form||
                    !map.SceneBody(id,out var p,out int n))continue;
                double distance=BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n);
                if(distance>1000||distance>=best)continue;
                best=distance;x=p.x+(n-1)*.5;y=p.y+(n-1)*.5;moving=id;
            }
        }
        if(best==double.MaxValue)return "未感知到目标。";
        return (tracking.ByKind?"最近的"+t.Form:t.Name)+" · 方位 "+Direction(x-map.Player.x-(map.PlayerSpaces-1)*.5,y-map.Player.y-(map.PlayerSpaces-1)*.5)
            +(moving!=int.MinValue&&moving==lastMover&&lastMotionTurn==terrainTurn?" · 最近移动方向 "+lastMotion:"");
    }
    string SurveyReport()=>tracking.Target!=null?LocateReport():concentrationSpell=="侦测魔法"?
        (ReadAuras(null)?"感知到魔法。":"未感知到魔法。"):PoisonReport();
    void DrawSurveyReport()
    {
        if(worldRounds>=concentrationExpiresWorld||!map.OnScene(0))return;
        if(concentrationSpell=="侦测魔法"){
            bool any=ReadAuras(null);
            GUILayout.Label(any?"30尺内感知到魔法。":"30尺内未感知到魔法。",small);
            if(any&&GUILayout.Button("观察可见灵光（魔法动作）",button))InspectAuras();
        }
        if(tracking.Target!=null||concentrationSpell=="侦测毒性和疾病")GUILayout.Label(concentrationSpell+" · "+SurveyReport(),small);
    }
    void RegisterSurvey(SpellRouteTable routes)
    {
        routes.Instant("Beast Sense",DrawBeastSense,q=>BeastSenseError(sharedBeast,sharedWilling),()=>sharedBeast,
            (q,id)=>ShareSenses(id),aftermath:true,startFocus:true);
        routes.Instant("Commune with Nature",DrawNatureCommune,q=>NatureError(),CaptureNature,
            (q,query)=>StartMinuteCasting(NatureCommune,()=>ResolveNature(query)),aftermath:true,startFocus:true);
        routes.Instant("Find Traps",()=>DrawSelfSpell("感知120尺内视线所及的刻纹、警戒箭阵、禁制和伪装荆棘。只报告危险类别。"),
            q=>map.OnScene(0)?"":"请切回玩家所在位面。",q=>history.Insert(0,"寻找陷阱 · "+TrapReport()),aftermath:true);
        routes.Instant("Locate Animals or Plants",DrawNatureSearch,q=>string.IsNullOrWhiteSpace(soughtNature)?"请指定种类。":"",
            ()=>soughtNature.Trim(),(q,kind)=>history.Insert(0,"动植物定位术 · "+NatureReport(kind)),aftermath:true);
        routes.Instant("Detect Magic",()=>DrawSelfSpell("感知魔法后，可另用魔法动作查看可见目标的灵光。"),
            q=>SurveyError(100),q=>StartSurvey("侦测魔法",100),aftermath:true,startFocus:true);
        routes.Instant("Locate Creature",()=>DrawSearch(false),q=>SearchError(creatureSearch),()=>creatureSearch,
            (q,s)=>StartSurvey("生物定位术",600,s),aftermath:true,startFocus:true);
        routes.Instant("Locate Object",()=>DrawSearch(true),q=>SearchError(objectSearch),()=>objectSearch,
            (q,s)=>StartSurvey("物件定位术",100,s),aftermath:true,startFocus:true);
        routes.Instant("Detect Poison and Disease",()=>DrawSelfSpell("持续感知30尺内的毒素、毒性生物和魔法疫病。"),
            q=>SurveyError(100),q=>StartSurvey("侦测毒性和疾病",100),aftermath:true,startFocus:true);
    }
}
