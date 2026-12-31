using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool InfluenceMoveAllowed(int actor,Vector2Int to)
    {
        if(influences.Count==0||!map.MovementBody(actor,out var from,out int n))return true;
        foreach(var e in influences){
            if(!Influenced(e,actor)||!InfluenceOrigin(e,out var p,out int size,out int scene)||scene!=map.SceneOf(actor))continue;
            int initial=BattleMap.BodyDistance(from,n,p,size);
            if(e.Attract&&initial>5)continue;
            foreach(var cell in BattleMap.MovementAnchors(from,to)){
                int distance=BattleMap.BodyDistance(cell,n,p,size);
                if(e.Attract?distance>5:distance<initial)return false;
            }
        }
        return true;
    }
    bool RepulsionVisible(int actor)
    {
        foreach(var e in influences){
            if(e.Attract||!Influenced(e,actor)||!InfluenceOrigin(e,out var p,out int n,out int scene)||scene!=map.SceneOf(actor))continue;
            if(e.Item!=null&&e.Item.Covered)continue;
            if(e.Item==null&&e.Anchor==0){if(FearSourceSeen(actor))return true;continue;}
            if(e.Item==null&&ActorInvisible(e.Anchor))continue;
            if(actor==0||actor==-1){
                if(VisibilityAt(actor==0,p,n)<2)return true;
            }else if(actor==BattleMap.RescueId){
                if(!ActorBlinded(actor)&&map.RescuePosition.HasValue&&
                    vision.Quality(map.RescuePosition.Value.x*5,map.RescuePosition.Value.y*5,p.x*5,p.y*5,
                    rescueCarrier.Species.Darkvision,worldRounds)<2)return true;
            }else if(FindSummon(actor) is SummonedUnit unit&&SpiritSees(unit,e.Item==null?e.Anchor:actor,p,n))return true;
        }
        return false;
    }
    void EndRepulsion(int actor)
    {
        foreach(var e in influences)if(!e.Attract&&e.Targets.TryGetValue(actor,out var s))s.Affected=false;
    }
    // Reuse the fear planner's risk-first search. Negating the distance turns
    // the same search into an approach without granting an extra Dash.
    List<int> InfluencePath(int actor,Influence e,Vector2Int from,int n,Vector2Int p,int size)
    {
        int w=map.Size;
        Vector2Int Cell(int i)=>new Vector2Int(i%w,i/w);
        int Score(int i){
            int d=BattleMap.BodyDistance(Cell(i),n,p,size);
            return e.Attract?-Math.Max(5,d):d;
        }
        return FearRoute.Plan(w,from.y*w+from.x,CommandBudget(actor),
            (a,b)=>map.CommandStepCost(actor,Cell(a),Cell(b)),Score,
            (a,b)=>FearRisk(actor,Cell(a),Cell(b),n),i=>map.CommandCanEnd(actor,Cell(i)),
            e.Attract?(Func<int,int>)(i=>0):null);
    }
    IEnumerator FollowInfluence(int actor)
    {
        if(!HasInfluence(actor)||!CommandCanMove(actor))yield break;
        int prev=commandActor;bool busy=rolling;rolling=true;commandActor=actor;
        try{
            foreach(var e in influences.ToArray()){
                if(!Influenced(e,actor)||!InfluenceOrigin(e,out var source,out int size,out int scene)||scene!=map.SceneOf(actor)||
                    !map.MovementBody(actor,out var from,out int n)||e.Attract&&BattleMap.BodyDistance(from,n,source,size)<=5)continue;
                if(actor==0&&map.Riding){
                    int paid=map.PlayerSpeed/2;
                    if(map.PlayerSpeed==0||map.MovementRemaining<paid||!map.DismountRider())yield break;
                    map.SpendPlayerMovement(paid);
                    if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                    if(!map.MovementBody(actor,out from,out n))yield break;
                }
                var path=InfluencePath(actor,e,from,n,source,size);
                if(path.Count==0)continue;
                history.Insert(0,TransitActorName(actor)+"受"+e.Title+"影响，沿安全路线"+(e.Attract?"接近":"远离")+"效应源。");
                foreach(int step in path){
                    var cell=new Vector2Int(step%map.Size,step/map.Size);
                    if(!CommandCanMove(actor)||!Influenced(e,actor)||!map.MovementBody(actor,out var before,out int old)||old!=n)break;
                    int cost=map.CommandStepCost(actor,before,cell);bool prone=ActorProne(actor);
                    if(cost<1||cost==int.MaxValue||cost>CommandBudget(actor))break;
                    if(actor==0||actor==-1)yield return ResolveMovement(actor==0,cell,false,true,false,true,cost,n);
                    else if(actor==BattleMap.RescueId){
                        map.WithCreatureTransitStep(actor,()=>map.WithMovementCost(cell,cost,()=>map.MoveRescue(cell,rescueCarrier.Move)));
                        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                    }else yield return MoveSpiritWithReactions(FindSummon(actor),cell,true,cost);
                    if(!map.MovementBody(actor,out var at,out int current)||at!=cell||current!=n||!prone&&ActorProne(actor)||
                        e.Attract&&BattleMap.BodyDistance(at,n,source,size)<=5)break;
                }
            }
        }finally{ObserveForcedSharedStop(actor);commandActor=prev;rolling=busy;}
    }
}
