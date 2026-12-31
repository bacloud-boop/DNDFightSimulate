using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string CloneName="Clone";
    const long CloneGrowth=120L*14400;
    sealed class Vessel
    {
        public int Owner,Source,Scene,Spaces;
        public Vector2Int Cell;
        public bool Young;
        public long Ready,Generation;
        public string Position=>"第"+(Cell.x+1)+"列、第"+(Cell.y+1)+"行";
    }
    readonly List<Vessel> vessels=new List<Vessel>();
    readonly Dictionary<int,long> cloneDecisions=new Dictionary<int,long>();
    Vessel openingVessel;
    int cloneSource;
    bool cloneYoung;
    Vector2 cloneScroll;
    string cloneDays="120";
    long dayWaitUntil;
    bool stopDayWait;
    void ResetClones()
    {
        vessels.Clear();cloneDecisions.Clear();openingVessel=null;cloneSource=0;cloneYoung=false;
        dayWaitUntil=0;stopDayWait=false;
    }
    bool VesselObstructs(Vector2Int cell,int n)=>vessels.Exists(v=>v!=openingVessel&&v.Scene==map.Scene&&BattleMap.Overlap(cell,n,v.Cell,v.Spaces));
    bool CrossVessel(Vector2Int a,Vector2Int b,int n)=>vessels.Exists(v=>v!=openingVessel&&v.Scene==map.Scene&&BattleMap.SegmentCrossesBody(a,b,n,v.Cell,v.Spaces));
    Vessel CaptureVessel()
    {
        int id=map.Remains.Find(cloneSource)?.Owner??cloneSource;
        return new Vessel{Owner=id,Source=cloneSource,Scene=map.SceneOf(0),Cell=VisionPoint(out var picked)?picked:new Vector2Int(-1,-1),
            Young=cloneYoung,Spaces=CreatureProfile.SpacesForSize(CorpseSize(cloneSource)),Generation=CurrentCorpse(id)?.Generation??0};
    }
    string VesselError(Vessel v)
    {
        if(worldRounds>long.MaxValue-CloneGrowth-601)return "时间超出范围。";
        if(v.Cell.x<0||v.Cell.y<0)return "请填写地图内的列和行。";
        if(v.Scene!=map.SceneOf(0)||map.IsContained(true)||!map.SameScene(0,v.Source)||
            (!map.SceneBody(v.Source,out var cell,out int n)&&!AnimateBodyInfo(v.Source,out cell,out n,out _))||n!=v.Spaces||
            CurrentCorpse(v.Owner)?.Generation!=v.Generation||!map.BodyPresent(v.Source)||!CurrentBodyWeight(v.Owner).Known||
            FleshPetrified(v.Source)||dustBodies.Contains(v.Source)||RealType(v.Owner)==3)
            return "请选取有血肉且体重已知的身体或遗体。";
        if(!InSpellPath(cell,n,5,false)||!InSpellPath(v.Cell,v.Spaces,5,false))
            return "施法时须能触及取样对象和容器位置。";
        if(!map.CanPlaceSummon(v.Cell,v.Spaces))return "容器需要独立的同体型空位。";
        vessels.Add(v);
        try{return map.RecoveryStillPossible()?"":"容器会阻挡变形复原。";}
        finally{vessels.Remove(v);}
    }
    void DrawVesselChoices()
    {
        foreach(int id in new[]{0,-1,BattleMap.RescueId})
            if(map.OnScene(id)&&map.SceneBody(id,out _,out _)&&GUILayout.Toggle(cloneSource==id,ActorName(id)+(CurrentCorpse(id).Dead?"遗体":""),label))cloneSource=id;
        foreach(var body in map.Remains.Bodies)
            if(map.OnScene(body.Id)&&GUILayout.Toggle(cloneSource==body.Id,body.Name+" #"+body.Id,label))cloneSource=body.Id;
        cloneYoung=GUILayout.Toggle(cloneYoung,"生成较年轻的身体（不改变战斗数值）",label);
        GUILayout.Label("容器起始列、行 · 触及范围内的同体型空位",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
    }
    IEnumerator GrowClone(Vessel v)
    {
        string error=VesselError(v);
        if(error!=""){history.Insert(0,error);yield break;}
        v.Ready=worldRounds+CloneGrowth;vessels.Add(v);
        history.Insert(0,"克隆术 · "+ActorName(v.Owner)+"的容器位于"+v.Position+"，120天后成熟。");
    }
    void DrawVessels(Rect board)
    {
        foreach(var v in vessels)if(v.Scene==map.Scene){
            Rect rect=BodyRect(board,v.Cell,v.Spaces);
            Fill(rect,worldRounds>=v.Ready?new Color(.14f,.72f,.5f,.78f):new Color(.3f,.44f,.76f,.72f));
            GUI.Label(rect,"克隆",small);
        }
    }
    void DrawCloneControls()
    {
        foreach(var v in vessels.ToArray()){
            if(v.Scene!=map.Scene)continue;
            GUILayout.Label(ActorName(v.Owner)+" · 克隆容器 · "+v.Position+
                (v.Ready<=worldRounds?" · 已成熟":" · 还需"+((v.Ready-worldRounds+14399)/14400)+"天"),small);
            if(!rolling&&PlayerTurnAllowed&&InSpellPath(v.Cell,v.Spaces,5,false)&&
               GUILayout.Button("破坏此容器（动作）",button)&&combat.TryUseObjectAction()){
                vessels.Remove(v);history.Insert(0,"已破坏"+v.Position+"的克隆容器。");
            }
        }
    }
    int? PendingClone()
    {
        foreach(var v in vessels){
            var body=CurrentCorpse(v.Owner);
            if(body!=null&&body.Dead&&body.DeathAt>=v.Ready&&
                (!cloneDecisions.TryGetValue(v.Owner,out long seen)||seen!=body.Generation))return v.Owner;
        }
        return null;
    }
    bool CanEnterVessel(Vessel v)
    {
        var dead=CurrentCorpse(v.Owner);
        if(!vessels.Contains(v)||dead==null||!dead.Dead||dead.DeathAt<v.Ready||map.SceneOf(v.Owner)!=v.Scene||
           v.Owner==BattleMap.RescueId&&rescueCarrier.Load.Loaded)return false;
        openingVessel=v;
        try{return map.BodyPresent(v.Owner)?map.CanReincarnateAt(v.Owner,v.Cell,v.Spaces,clone:true):map.CanRestoreBodyAt(v.Owner,v.Cell,v.Spaces);}
        finally{openingVessel=null;}
    }
    bool EnterVessel(Vessel v)
    {
        if(!CanEnterVessel(v))return false;
        int id=v.Owner;
        openingVessel=v;
        try{
            if(map.BodyPresent(id)){
                if(!CompleteReincarnation(id,ActorSpecies(id),v.Cell,true))return false;
            }else{
                if(!map.RestoreBodyAt(id,v.Cell,v.Spaces))return false;
                dustBodies.Remove(id);
                if(id==BattleMap.RescueId){rescueCarrier.Revive(rescueCarrier.MaxHp,false);RestoreRescueBreathingAfterRevival();}
                else{combat.Revive(id==0,id==0?combat.PlayerMaxHp:combat.MaxHp,false);RestoreBreathingAfterRevival(id==0);}
                regeneration.RestoreBody(id);CurrentCorpse(id).Clear();ObserveDeaths();
            }
            vessels.Remove(v);stopDayWait=true;
            history.Insert(0,ActorName(id)+"已转入"+v.Position+"的"+(v.Young?"年轻":"")+"克隆体，恢复至生命上限。");
            return true;
        }finally{openingVessel=null;}
    }
    void DrawCloneChoice(int actor)
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.93f));
        GUILayout.BeginArea(new Rect(420,180,760,550));
        GUILayout.Label("克隆术 · "+ActorName(actor)+"死亡",heading);
        GUILayout.Label("灵魂自由且自愿时，选择一具成熟身体。原身体及装备保留在原处，已用次数不恢复。",small);
        cloneScroll=GUILayout.BeginScrollView(cloneScroll);
        foreach(var v in vessels.ToArray()){
            if(v.Owner!=actor||v.Ready>CurrentCorpse(actor).DeathAt)continue;
            if(!CanEnterVessel(v)){GUILayout.Label(v.Position+" · 身体暂不可转移",small);continue;}
            if(GUILayout.Button("同意转入 · "+v.Position+(v.Young?" · 年轻身体":""),button)&&EnterVessel(v))break;
        }
        GUILayout.EndScrollView();
        if(GUILayout.Button("本次不转移（拒绝或灵魂不自由）",button))cloneDecisions[actor]=CurrentCorpse(actor).Generation;
        GUILayout.EndArea();
    }
    void DrawDayWait()
    {
        bool enabled=GUI.enabled;
        GUILayout.Label("按天等待 · 逐轮处理持续效果、死亡与选择",small);
        cloneDays=IntegerField(cloneDays,false);
        int days;
        GUI.enabled=enabled&&int.TryParse(cloneDays,out days)&&days>0&&days<=(int.MaxValue-combat.Round)/14400;
        if(GUILayout.Button("等待上述天数",button))StartCoroutine(WaitDays(int.Parse(cloneDays)));
        GUI.enabled=enabled;
    }
    IEnumerator WaitDays(int days)
    {
        if(days<1||!combat.Aftermath||rolling||days>(int.MaxValue-combat.Round)/14400||worldRounds>long.MaxValue-days*14400L)yield break;
        panel="";dayWaitUntil=worldRounds+days*14400L;stopDayWait=false;
        try{
            yield return AdvanceAftermathRounds(days*14400L,()=>!stopDayWait&&!PendingClone().HasValue);
            aftermathMessage=aftermathAdvanceCompleted?"按天等待完成。":"已暂停等待，保留实际经过的时间。";
        }finally{dayWaitUntil=0;}
    }
}
