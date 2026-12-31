using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string PolarityName="Antipathy/Sympathy",SympathyTitle="关怀术";
    const int PolaritySave=101;
    sealed class Influence
    {
        public int Serial,Anchor,Type;
        public int Level=8;
        public string Kind;
        public EquipmentObjectRecord Item;
        public object Identity;
        public bool Attract;
        public long Until,Dc;
        public string Title=>Attract?SympathyTitle:"嫌恶术";
        public readonly Dictionary<int,InfluenceState> Targets=new Dictionary<int,InfluenceState>();
    }
    sealed class InfluenceState
    {
        public object Identity;
        public bool Inside,Pending,Affected;
        public long ImmuneUntil;
        public CharmEffects.Entry Charm;
    }
    readonly List<Influence> influences=new List<Influence>();
    int polarityMode,polarityTarget,polarityFilter,polarityType=9,polaritySerial;
    EquipmentObjectRecord polarityItem;
    string polarityKind="",playerKind="",rescueKind="";
    string SpecificKind(int actor)
    {
        var beast=CurrentBeastBody(actor);
        if(beast!=null)return beast.name;
        string tag=actor==0?playerKind:actor==-1?monsterProfile.KindTag:actor==BattleMap.RescueId?rescueKind:"";
        return string.IsNullOrWhiteSpace(tag)?ObservedForm(actor):tag.Trim();
    }
    Influence ChosenInfluence()=>new Influence{Attract=polarityMode==1,Type=polarityFilter==0?polarityType:-1,
        Kind=polarityKind.Trim(),Anchor=polarityTarget,Identity=FriendsIdentity(polarityTarget),Item=polarityItem};
    bool InfluenceOrigin(Influence e,out Vector2Int p,out int size,out int scene)
    {
        p=default(Vector2Int);size=1;scene=-1;
        if(e.Item==null){
            scene=map.SceneOf(e.Anchor);
            return scene>=0&&ReferenceEquals(e.Identity,FriendsIdentity(e.Anchor))&&LaughterAlive(e.Anchor)&&
                !InsideActor(map,e.Anchor).HasValue&&(map.OnScene(e.Anchor)?map.MovementBody(e.Anchor,out p,out size):map.SceneBody(e.Anchor,out p,out size));
        }
        if(e.Item.Destroyed||!EquipmentObjectPose(e.Item,out var pose)||pose.Melded||pose.Hidden||pose.InternalContainer.HasValue)return false;
        scene=pose.Scene;
        p=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));
        return scene>=0;
    }
    string InfluenceError(Influence e)
    {
        if(worldRounds>long.MaxValue-144601)return "世界时间超出范围。";
        if(e.Type<0&&e.Kind.Length==0)return "请指定具体生物种类。";
        if(!InfluenceOrigin(e,out var p,out int n,out int scene)||scene!=map.SceneOf(0)||!InSpellPath(p,n,60,false))
            return "请选择60尺内路径畅通的生物或物件。";
        if(e.Item==null?EnsnareSize(e.Anchor)>4:!EquipmentObjectPose(e.Item,out var pose)||EffectiveObjectSize(e.Item,pose)>4)
            return "目标不能大于巨型。";
        return "";
    }
    void DrawInfluence()
    {
        polarityMode=GUILayout.SelectionGrid(polarityMode,new[]{"嫌恶 · 远离","关怀 · 接近"},2,button);
        GUILayout.Label("选择效应源（巨型及以下，60尺内）",small);
        foreach(int id in BreathActors())
            if(GUILayout.Button((polarityItem==null&&polarityTarget==id?"✓ ":"")+TransitActorName(id)+" · "+SpecificKind(id),button)){
                polarityTarget=id;polarityItem=null;
            }
        SyncEquipmentObjects();
        foreach(var item in equipmentObjects.Objects)
            if(!item.Destroyed&&EquipmentObjectPose(item,out var pose)&&pose.Scene==map.Scene&&EffectiveObjectSize(item,pose)<=4&&
                GUILayout.Button((item==polarityItem?"✓ ":"")+item.Name+" · "+pose.Location,button))polarityItem=item;
        GUILayout.Label("指定受影响的生物",small);
        polarityFilter=GUILayout.SelectionGrid(polarityFilter,new[]{"生物大类","具体种类"},2,button);
        if(polarityFilter==0)polarityType=GUILayout.SelectionGrid(polarityType,CreatureProfile.TypeNames,3,button);
        else{
            polarityKind=GUILayout.TextField(polarityKind,40);
            var seen=new HashSet<string>();
            foreach(int id in BreathActors()){
                string k=SpecificKind(id);
                if(seen.Add(k)&&GUILayout.Button("选用 "+k,button))polarityKind=k;
            }
        }
    }
    void BeginInfluence(Influence e,int caster,int slot=8)
    {
        e.Level=slot;
        e.Dc=RouteSaveDc(caster);
        StartMinuteCasting(PolarityName,()=>FinishInfluence(e),e.Title,60,()=>InfluenceError(e));
    }
    IEnumerator FinishInfluence(Influence e)
    {
        if(InfluenceError(e)!="")yield break;
        e.Serial=++polaritySerial;e.Until=worldRounds+144000;influences.Add(e);
        history.Insert(0,e.Title+" · 持续10天，感知豁免 DC "+e.Dc+"。");
        ScanInfluences();
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
    }
    bool InfluenceMatches(Influence e,int id)=>e.Type>=0?MagicalType(id)==e.Type:
        string.Equals(SpecificKind(id),e.Kind,StringComparison.OrdinalIgnoreCase);
    bool InfluenceNear(Influence e,int id)
    {
        return InfluenceOrigin(e,out var p,out int n,out int scene)&&scene==map.SceneOf(id)&&
            !InsideActor(map,id).HasValue&&map.MovementBody(id,out var cell,out int size)&&
            BattleMap.BodyDistance(p,n,cell,size)<=120&&!WallBetween(p,n,cell,size);
    }
    void ClearInfluence(InfluenceState s,string reason)
    {
        s.Affected=false;
        if(s.Charm!=null){EndCharm(s.Charm,reason);s.Charm=null;}
    }
    void QueueInfluence(Influence e,int actor,int reason)
    {
        var s=e.Targets[actor];
        if(reason==0){if(s.Pending)return;s.Pending=true;}
        startStatuses.Add(new StartStatus{Kind=PolaritySave,Revision=e.Serial,Actor=actor,Group=reason});
    }
    void ScanInfluences()
    {
        if(influences.Count==0)return;
        var actors=BreathActors();
        for(int index=influences.Count-1;index>=0;index--){
            var e=influences[index];
            if(worldRounds>=e.Until||e.Item?.Destroyed==true||
                e.Item==null&&(!LaughterAlive(e.Anchor)||!ReferenceEquals(e.Identity,FriendsIdentity(e.Anchor)))){
                foreach(var state in e.Targets.Values)ClearInfluence(state,"效应源失效");
                influences.RemoveAt(index);continue;
            }
            foreach(var pair in e.Targets){
                var s=pair.Value;
                if(map.SceneOf(pair.Key)==map.Scene&&(!actors.Contains(pair.Key)||!InfluenceNear(e,pair.Key)||!InfluenceMatches(e,pair.Key)))s.Inside=false;
                if(s.Affected&&(!LaughterAlive(pair.Key)||s.Charm!=null&&!charms.Contains(s.Charm)))ClearInfluence(s,"状态解除");
            }
            foreach(int id in actors){
                if(e.Item==null&&e.Anchor==id||!InfluenceMatches(e,id)||!InfluenceNear(e,id))continue;
                object identity=FriendsIdentity(id);
                if(!e.Targets.TryGetValue(id,out var s)||!ReferenceEquals(s.Identity,identity)){
                    if(s!=null)ClearInfluence(s,"生物改变");
                    e.Targets[id]=s=new InfluenceState{Identity=identity};
                }
                if(!s.Affected&&worldRounds>=s.ImmuneUntil&&(!s.Inside||s.ImmuneUntil>0)){
                    s.ImmuneUntil=0;QueueInfluence(e,id,0);
                }
                s.Inside=true;
            }
        }
    }
    bool Influenced(Influence e,int id)
    {
        if(worldRounds>=e.Until||!e.Targets.TryGetValue(id,out var s)||!s.Affected)return false;
        return e.Attract?charms.Contains(s.Charm)&&!CharmConditionImmune(id):!FearConditionImmune(id);
    }
    bool HasInfluence(int id)=>influences.Exists(e=>Influenced(e,id));
    IEnumerator ResolveInfluence(StartStatus entry)
    {
        int id=entry.Actor;
        var e=influences.Find(x=>x.Serial==entry.Revision);
        if(e==null||!e.Targets.TryGetValue(id,out var s))yield break;
        if(entry.Group==0)s.Pending=false;
        if(worldRounds>=e.Until||!LaughterAlive(id)||!ReferenceEquals(s.Identity,FriendsIdentity(id))||
            (entry.Group==0?s.Affected||worldRounds<s.ImmuneUntil:!s.Affected))yield break;
        int source=e.Item==null?e.Anchor:0;
        var failed=new HashSet<int>();
        bool immune=e.Attract?NewCharmImmune(id,source):NewFearImmune(id,source);
        if(!immune)yield return RollMappedAbilitySave(id,0,e.Dc,failed,e.Title,3,avoidsFrightened:!e.Attract,avoidsCharmed:e.Attract);
        if(!failed.Contains(id)){
            ClearInfluence(s,"豁免成功");s.ImmuneUntil=worldRounds+10;
            history.Insert(0,TransitActorName(id)+"抵抗"+e.Title+"，对本次施法免疫1分钟。");
        }else if(!s.Affected){
            s.Affected=true;
            if(e.Attract)s.Charm=charms.Add(SympathyTitle,e.Item==null?e.Anchor:int.MinValue+e.Serial,id,worldRounds,e.Until-worldRounds,false,false);
            history.Insert(0,TransitActorName(id)+(e.Attract?"陷入魅惑，回合开始时接近效应源。":"陷入恐慌，回合开始时远离效应源。"));
        }
    }
    void InfluenceHarm(int target,int? source)
    {
        if(!source.HasValue)return;
        foreach(var e in influences)if(e.Attract&&e.Item==null&&e.Anchor==source.Value&&Influenced(e,target))
            QueueInfluence(e,target,1);
    }
    IEnumerator InfluenceTurnEnd(int actor)
    {
        foreach(var e in influences.ToArray()){
            if(!Influenced(e,actor)||!InfluenceOrigin(e,out var p,out int n,out int scene)||!map.MovementBody(actor,out var pos,out int size))continue;
            if(map.SceneOf(actor)!=scene||BattleMap.BodyDistance(pos,size,p,n)>120)
                yield return ResolveInfluence(new StartStatus{Actor=actor,Revision=e.Serial,Group=2});
        }
    }
    void DrawActiveInfluences()
    {
        foreach(var e in influences){
            string source=e.Item==null?TransitActorName(e.Anchor):e.Item.Name;
            string kind=e.Type<0?e.Kind:CreatureProfile.TypeNames[e.Type];
            GUILayout.Label(e.Title+" · "+source+" · "+kind+" · DC "+e.Dc+" · 剩余"+Math.Max(0,e.Until-worldRounds)+"回合",small);
            foreach(var pair in e.Targets){
                var s=pair.Value;
                if(Influenced(e,pair.Key))GUILayout.Label(TransitActorName(pair.Key)+(e.Attract?" · 魅惑":" · 恐慌"),small);
                else if(s.ImmuneUntil>worldRounds)GUILayout.Label(TransitActorName(pair.Key)+" · 免疫剩余"+(s.ImmuneUntil-worldRounds)+"回合",small);
            }
        }
    }
    void ResetInfluences()
    {
        influences.Clear();polaritySerial=polarityMode=polarityTarget=polarityFilter=0;polarityType=9;polarityKind="";polarityItem=null;
    }
}
