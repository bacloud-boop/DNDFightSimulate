using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int TruthSaveKind=31;
    sealed class TruthZone
    {
        public Vector2Int Center;
        public int Scene,Slot=2;
        public FixedGlobe Exclusion;
        public long End,Dc,Id;
        public readonly Dictionary<int,object> Bound=new Dictionary<int,object>();
        public readonly Dictionary<int,long> Entered=new Dictionary<int,long>();
        public readonly Dictionary<int,long> Started=new Dictionary<int,long>();
    }
    readonly List<TruthZone> truthZones=new List<TruthZone>();
    long truthSerial;
    bool InTruthZone(TruthZone zone,Vector2Int p,int n)=>zone.Scene==map.Scene&&worldRounds<zone.End&&
        (zone.Exclusion==null||worldRounds>=zone.Exclusion.Until||zone.Exclusion!=fixedGlobe||!zone.Exclusion.Covers(p,n))&&
        BattleMap.BodyDistance(zone.Center,1,p,n)<=15&&!WallBetween(zone.Center,1,p,n);
    bool TruthSubject(TruthZone zone,int actor)=>LaughterAlive(actor)&&map.SceneOf(actor)==zone.Scene&&
        ((actor!=0&&actor!=-1)||!map.IsContained(actor==0));
    bool TruthRequired(int actor)
    {
        if(!map.SceneBody(actor,out var cell,out int n))return false;
        foreach(var zone in truthZones)if(TruthSubject(zone,actor)&&InTruthZone(zone,cell,n)&&
            zone.Bound.TryGetValue(actor,out var body)&&ReferenceEquals(body,FriendsIdentity(actor)))return true;
        return false;
    }
    void DrawMindArea(string title,int range,int radius)
    {
        DrawSurveyPoint(title+" · 射程"+range+"尺，半径"+radius+"尺");
        if(VisionPoint(out var center))GUILayout.Label("覆盖 "+string.Join("、",SphereActors(0,center,radius).ConvertAll(TransitActorName)),small);
    }
    string MindAreaError(int range,int duration,bool inside=false)
    {
        if(!VisionPoint(out var center)||map.DistanceToCell(true,center)>range)return "请选择射程内的格子。";
        if(map.IsContained(true)&&(!inside||!BattleMap.Overlap(center,1,map.Player,map.MonsterSpaces)))
            return inside?"被吞咽时只能选择体内中心。":"请先脱离吞咽者再选择场地。";
        if(WallBetween(map.Player,map.PlayerSpaces,center,1))return "施法路径被阻挡。";
        return worldRounds>long.MaxValue-duration?"世界时间超出范围。":"";
    }
    void PlaceTruthZone(Vector2Int p,int caster,int slot=2)
    {
        truthZones.RemoveAll(z=>worldRounds>=z.End);
        truthZones.Add(new TruthZone{Slot=slot,Center=p,Exclusion=spellExclusion?.Area,Scene=map.Scene,End=worldRounds+100,Dc=RouteSaveDc(caster),Id=++truthSerial});
        history.Insert(0,"诚实之域 · "+GridName(p)+"，半径15尺，持续10分钟。进入或回合开始时进行魅力豁免。");
    }
    void QueueTruth(TruthZone zone,int actor,bool start)
    {
        if(!TruthSubject(zone,actor))return;
        var stamps=start?zone.Started:zone.Entered;
        if(stamps.TryGetValue(actor,out var stamp)&&stamp==terrainTurn)return;
        stamps[actor]=terrainTurn;
        startStatuses.Add(new StartStatus{Kind=TruthSaveKind,Actor=actor,Revision=zone.Id,Group=start?1:0});
    }
    void StartTruth(int actor)
    {
        if(truthZones.Count==0||!map.SceneBody(actor,out var p,out int n))return;
        truthZones.RemoveAll(z=>worldRounds>=z.End);
        foreach(var zone in truthZones)if(InTruthZone(zone,p,n))QueueTruth(zone,actor,true);
    }
    void ObserveTruthMove(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        foreach(var zone in truthZones)
            if(InTruthZone(zone,to,n)&&(oldN==0||!InTruthZone(zone,from,oldN)))QueueTruth(zone,actor,false);
    }
    IEnumerator ResolveTruth(StartStatus entry)
    {
        var zone=truthZones.Find(z=>z.Id==entry.Revision&&worldRounds<z.End);
        int id=entry.Actor;
        if(zone==null||!TruthSubject(zone,id))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,0,zone.Dc,failed,"诚实之域 #"+zone.Id,5);
        if(failed.Contains(id))zone.Bound[id]=FriendsIdentity(id);
        history.Insert(0,"诚实之域 #"+zone.Id+" · "+TransitActorName(id)+(failed.Contains(id)?"魅力豁免失败":"魅力豁免成功")
            +(TruthRequired(id)?"，在域内不能故意说谎，可拒答。":"。"));
    }
    void DrawMindAreas(Rect board)
    {
        bool preview=panel=="spells"&&(selectedSpellName=="Zone of Truth"||selectedSpellName=="Synaptic Static");
        if(!preview&&truthZones.Count==0)return;
        if(preview&&map.IsContained(true))preview=false;
        var center=SelectedSpellPoint();
        int radius=selectedSpellName=="Zone of Truth"?15:20;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            foreach(var zone in truthZones)if(InTruthZone(zone,p,1)){Fill(CellRect(board,p),new Color(.45f,.75f,1,.2f));break;}
            if(preview&&map.Inside(center,1)&&BattleMap.BodyDistance(center,1,p,1)<=radius&&!WallBetween(center,1,p,1))
                Fill(CellRect(board,p),new Color(.7f,.48f,1,.3f));
        }
    }
    void DrawTruthStatus()
    {
        if(truthZones.Count==0)return;
        foreach(int id in BreathActors())if(TruthRequired(id))
            GUILayout.Label(TransitActorName(id)+" · 诚实之域，不能故意说谎，可拒答或回避。",small);
    }
}
