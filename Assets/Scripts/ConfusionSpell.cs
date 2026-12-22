using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const int ConfusionSaveKind=37;
    readonly Dictionary<int,object> confusedBodies=new Dictionary<int,object>();
    readonly Dictionary<int,long> confusionActed=new Dictionary<int,long>();
    readonly Dictionary<int,long> confusionSaved=new Dictionary<int,long>();
    long confusionDc,confusionRevision;
    bool Confused(int actor)=>concentrationSpell=="困惑术"&&worldRounds<concentrationExpiresWorld&&
        confusedBodies.TryGetValue(actor,out var body)&&ReferenceEquals(body,FriendsIdentity(actor))&&LaughterAlive(actor);
    static int ConfusionRadius(int slot)=>10+5*System.Math.Max(0,slot-4);
    bool ConfusionCell(Vector2Int center,Vector2Int cell,int radius)=>
        BattleMap.BodyDistance(center,1,cell,1)<=radius&&!WallBetween(center,1,cell,1);
    List<int> ConfusionTargets(Vector2Int center,int slot)
    {
        var actors=new List<int>();
        int radius=ConfusionRadius(slot);
        foreach(int actor in BreathActors()){
            if(!map.SameScene(0,actor)||!HealingHandsTarget(actor,out var cell,out int n,out _))continue;
            if(map.IsContained(true)){
                if(actor==0||actor==-1)actors.Add(actor);
                continue;
            }
            if(actor==-1&&map.IsContained(false))continue;
            bool inside=false;
            for(int y=0;y<n&&!inside;y++)for(int x=0;x<n&&!inside;x++)
                inside=ConfusionCell(center,new Vector2Int(cell.x+x,cell.y+y),radius);
            if(inside)actors.Add(actor);
        }
        return actors;
    }
    string ConfusionError()
    {
        if(!VisionPoint(out var center)||map.DistanceToCell(true,center)>90)return "请选择90尺内的中心格。";
        if(map.IsContained(true)&&!BattleMap.Overlap(center,1,map.Monster,map.MonsterSpaces))return "只能选择吞咽者体内。";
        if(WallBetween(map.Player,map.PlayerSpaces,center,1))return "墙体阻挡施法路径。";
        return worldRounds>long.MaxValue-10?"世界时间超出范围。":"";
    }
    void DrawConfusion()
    {
        GUILayout.Label("中心列／行 · 半径"+ConfusionRadius(directSlotLevel)+"尺 · 所有生物均受影响",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        if(VisionPoint(out var center))GUILayout.Label("范围内 · "+string.Join("、",ConfusionTargets(center,directSlotLevel).ConvertAll(TransitActorName)),small);
        GUILayout.Label("1d10 · 1 随机方向移动，2至6 停留，7至8 随机近战一次，9至10 自由行动。均不能使用附赠动作和反应。",small);
    }
    void DrawConfusionArea(Rect board)
    {
        if(panel!="spells"||selectedSpellName!="Confusion"||!VisionPoint(out var center))return;
        var tint=new Color(.84f,.46f,.9f,.33f);
        if(map.IsContained(true)){Fill(BodyRect(board,map.Monster,map.MonsterSpaces),tint);return;}
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);
            if(ConfusionCell(center,cell,ConfusionRadius(directSlotLevel)))Fill(CellRect(board,cell),tint);
        }
    }
    IEnumerator CastConfusion(Vector2Int center,int caster,int slot)
    {
        confusionDc=RouteSaveDc(caster);
        confusionRevision++;
        var failed=new HashSet<int>();
        foreach(int actor in ConfusionTargets(center,slot))
            yield return RollMappedAbilitySave(actor,0,confusionDc,failed,"困惑术",3);
        foreach(int actor in failed)if(LaughterAlive(actor))confusedBodies[actor]=FriendsIdentity(actor);
        if(confusedBodies.Count==0)yield break;
        concentrationSpell="困惑术";
        concentrationExpiresWorld=worldRounds+10;
        concentrationExpiresRound=int.MaxValue;
        history.Insert(0,"困惑术 · "+confusedBodies.Count+"名生物无法使用附赠动作和反应。");
    }
    void EndConfusion()
    {
        confusedBodies.Clear();confusionActed.Clear();confusionSaved.Clear();
        startStatuses.RemoveAll(s=>s.Kind==ConfusionSaveKind);
    }
    bool ConfusionEndAvailable(int actor)=>Confused(actor)&&
        (!confusionSaved.TryGetValue(actor,out long turn)||turn!=terrainTurn);
    void QueueConfusionSave(int actor)
    {
        if(!ConfusionEndAvailable(actor))return;
        confusionSaved[actor]=terrainTurn;
        startStatuses.Add(new StartStatus{Kind=ConfusionSaveKind,Actor=actor,Revision=confusionRevision});
    }
    IEnumerator RepeatConfusionSave(int actor,long revision)
    {
        if(revision!=confusionRevision||!Confused(actor))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,confusionDc,failed,"困惑术 · 回合末",3);
        if(failed.Contains(actor)||revision!=confusionRevision||!Confused(actor))yield break;
        confusedBodies.Remove(actor);
        history.Insert(0,TransitActorName(actor)+"摆脱困惑术。");
        RefreshConcentration();
    }
    List<int> ConfusionLine(int actor,int direction)
    {
        var path=new List<int>();
        if(!CommandBody(actor,out var cell,out _))return path;
        var delta=compassSteps[new[]{1,4,6,3}[direction-1]];
        int budget=CommandBudget(actor),keep=0;
        while(budget>0){
            var next=cell+delta;
            if(next.x<0||next.y<0||next.x>=map.Size||next.y>=map.Size)break;
            int cost=map.CommandStepCost(actor,cell,next);
            if(cost<=0||cost==int.MaxValue||cost>budget)break;
            path.Add(next.y*map.Size+next.x);
            if(map.CommandCanEnd(actor,next))keep=path.Count;
            cell=next;budget-=cost;
        }
        path.RemoveRange(keep,path.Count-keep);
        return path;
    }
    IEnumerator FollowConfusion(int actor,CommandResolution result)
    {
        if(!Confused(actor)||confusionActed.TryGetValue(actor,out long turn)&&turn==terrainTurn)yield break;
        confusionActed[actor]=terrainTurn;
        int previous=commandActor;
        bool busy=rolling;
        rolling=true;
        commandActor=actor;
        try{
            int roll=Random.Range(1,11);
            string text=TransitActorName(actor)+" · 困惑 "+roll+" · "+(roll==1?"随机移动":roll<=6?"原地停留":roll<=8?"随机近战":"自主行动");
            history.Insert(0,text);
            yield return PresentRoll(10,new[]{roll},text);
            if(!Confused(actor)||roll>=9)yield break;
            result.Consumed=true;
            if(roll==1){
                int dir=Random.Range(1,5);
                string direction="困惑移动 · "+new[]{"北","东","南","西"}[dir-1];
                history.Insert(0,direction);
                yield return PresentRoll(4,new[]{dir},direction);
                if(!CommandCanMove(actor))yield break;
                CommandStand(actor);
                yield return WalkDirectedPath(actor,ConfusionLine(actor,dir),()=>Confused(actor));
            }else if(roll>=7&&!combat.Aftermath)yield return ConfusionStrike(actor);
        }finally{
            ObserveForcedSharedStop(actor);commandActor=previous;rolling=busy;
        }
    }
}
