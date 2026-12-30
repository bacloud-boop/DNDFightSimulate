using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class GateStep
    {
        public Vector2Int From,Walk,End;
        public int Cost;
    }
    // Each edge is a paid adjacent step with an optional free transit. Ordinary
    // routes and portal routes therefore compete in the same shortest-path search.
    List<GateStep> GatePursuit(int reach,bool needsWeapon)
    {
        var root=map.Monster;int n=map.MonsterSpaces;
        var best=root;int closest=int.MaxValue;
        var queue=new List<Vector2Int>{root};
        var costs=new Dictionary<Vector2Int,int>{{root,0}};
        var previous=new Dictionary<Vector2Int,GateStep>();
        int[] single={-1};
        while(queue.Count>0){
            int k=0;
            for(int j=1;j<queue.Count;j++)if(costs[queue[j]]<costs[queue[k]])k=j;
            var p=queue[k];queue.RemoveAt(k);
            int id=map.NearestEnemyFrom(p,n,!combat.PlayerDead,int.MaxValue,out int gap);
            if(id<0)break;
            if(gap<=reach&&(!needsWeapon||NearestMonsterShellVictim(p,reach)!=-2)){best=p;break;}
            if(gap<closest){closest=gap;best=p;}
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                if(dx==0&&dy==0)continue;
                var q=p+new Vector2Int(dx,dy);
                if(!map.Inside(q,n)||!HutTravel(-1,p,q,n)||PhysicalWall(p,q,n)||!map.SlidePlatform(single,q-root,false)||
                    !map.VoluntaryMovementAllowed(-1,q))continue;
                var end=q;
                if(!ActorDiving(-1)&&CrossPortal(p,q,n,out var exit)){
                    if(!GateLanding(-1,exit,n))continue;
                    end=exit;
                }
                int price=map.WaterMovementCost(p,q,n,map.MonsterSwimmingSpeed,combat.MonsterProne,-1);
                if(price<=0||price>=int.MaxValue-costs[p])continue;
                int next=costs[p]+price;
                if(costs.TryGetValue(end,out int known)&&known<=next)continue;
                if(!costs.ContainsKey(end))queue.Add(end);
                costs[end]=next;previous[end]=new GateStep{From=p,Walk=q,End=end,Cost=price};
            }
        }
        var path=new List<GateStep>();
        for(var p=best;p!=root;p=previous[p].From)path.Add(previous[p]);
        path.Reverse();return path;
    }
    IEnumerator ChaseThroughGates(int reach,bool needsWeapon)
    {
        foreach(var step in GatePursuit(reach,needsWeapon)){
            if(!GateActive||!combat.MonsterCanMove||step.From!=map.Monster||!map.CanMoveMonsterTo(step.Walk))yield break;
            yield return ResolveMovement(false,step.Walk,false,true);
            if(map.Monster!=step.End||combat.BattleFinished)yield break;
            if(combat.MonsterProne){
                int price=combat.MonsterSpeed/2;
                if(combat.ConditionProne(false)||price>map.MonsterMovementRemaining)yield break;
                map.SpendMonsterMovement(price);combat.MonsterProne=false;SyncTimedBuffs();
            }
        }
    }
}
