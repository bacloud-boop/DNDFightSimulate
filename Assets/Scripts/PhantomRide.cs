using System;
using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    void PreparePhantomTurn(Phantom p)
    {
        var h=p.Horse;
        if(!h.Alive||!p.Seated)return;
        long turn=worldRounds;
        if(p.LastRide==turn)return;
        h.EndTurn();p.LastRide=turn;h.BeginTurn(turn,false);
    }
    void EndPhantomRideTurn(int rider)
    {
        foreach(var p in phantoms)if(p.Rider==rider&&p.Horse.TurnActive)p.Horse.EndTurn();
    }
    int RideGuardCost(Phantom p,Vector2Int from,Vector2Int to)
    {
        var h=p.Horse;
        if(!p.Seated||!h.Alive||h.Banished||h.Prone||h.Helpless||!map.OnScene(h.Id)||
            !map.VoluntaryMovementAllowed(h.Id,to)||map.OrdinaryStepAllowed?.Invoke(h.Id,to)==false||
            !FearAllowsMovement(p.Rider,to)||!DuelMoveAllowed(p.Rider,to)||
            !GateStepAllowed(h.Id,from,to,h.Spaces)||PhysicalWall(from,to,h.Spaces)||WallAt(to,h.Spaces))return int.MaxValue;
        return map.WaterMovementCost(from,to,h.Spaces,h.SwimSpeed,false,h.Id);
    }
    IEnumerator RidePhantom(Phantom p,Vector2Int goal,int reach=0)
    {
        var h=p.Horse;
        PreparePhantomTurn(p);
        if(!p.Seated||h.MovementRemaining<1||!map.OnScene(h.Id))yield break;
        bool chase=p.Rider==-1;
        int[] pair={h.Id,p.Rider};
        int Distance(Vector2Int cell){
            if(!chase)return BattleMap.FeetBetween(cell,goal);
            map.NearestEnemyFrom(cell,h.Spaces,!combat.PlayerDead,int.MaxValue,out int distance);
            return distance;
        }
        if(Distance(p.Cell)==int.MaxValue||!chase&&!map.Inside(goal,h.Spaces))yield break;
        var path=ForcePath(p.Cell,h.Spaces,Distance,reach,(a,b)=>
            map.SlidePlatform(pair,b-p.Cell,false)&&RideGuardCost(p,a,b)!=int.MaxValue,chase);
        if(path==null){history.Insert(0,"魅影驹无法到达所选位置。");yield break;}
        bool wasBusy=summonActing;summonActing=true;
        try{
            foreach(var to in path){
                var from=p.Cell;
                int cost=RideGuardCost(p,from,to);
                if(cost==int.MaxValue||!map.SlidePlatform(pair,to-from,false))break;
                if(chase&&cost>h.MovementRemaining)h.Dash();
                if(!h.CanSpendMovement(cost))break;
                if(!combat.Aftermath&&!h.Disengaged){
                    if(chase)yield return ResolveMonsterMoveSummonReactions(from,to);
                    else yield return SpiritDeparture(h,from,to);
                }
                if(!LaughterAlive(p.Rider)||from!=p.Cell||!h.Alive||!p.Seated||
                    RideGuardCost(p,from,to)!=cost||!h.CanSpendMovement(cost)||
                    !map.SlidePlatform(pair,to-from,true,false))break;
                h.SpendMovement(cost);
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                ObserveWaterBreathing();RefreshPhantoms();
                if(!h.Alive||!p.Seated||h.Prone||!LaughterAlive(p.Rider)||p.Cell!=to)break;
            }
            if(chase&&h.Alive&&h.ActionAvailable)h.Dodge();
        }finally{summonActing=wasBusy;reactionActorLabel="";}
    }
}
