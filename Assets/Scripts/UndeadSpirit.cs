using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly Dictionary<int,int> ghostFears=new Dictionary<int,int>();
    bool GhostFearActive(int id)=>!FearConditionImmune(id)&&turnConditions.Has(id,TurnBoundConditions.GhostFear,worldRounds);
    void EndGhostFear(int id)
    {
        turnConditions.End(id,TurnBoundConditions.GhostFear,worldRounds);
        ghostFears.Remove(id);
    }
    SummonedUnit GhostSource(int id)
    {
        if(!GhostFearActive(id)||!ghostFears.TryGetValue(id,out int source)||!map.SameScene(id,source))return null;
        return FindSummon(source);
    }
    bool GhostFearVisible(int id)
    {
        var ghost=GhostSource(id);
        return ghost!=null&&TargetSeesSpirit(id,ghost);
    }
    bool GhostMovementAllowed(int id,Vector2Int dest)
    {
        var ghost=GhostSource(id);
        if(ghost==null||!map.SceneBody(id,out var from,out int n))return true;
        var source=new Vector2Int(ghost.X,ghost.Y);
        int start=BattleMap.BodyDistance(from,n,source,ghost.Spaces);
        int steps=Mathf.Max(Mathf.Abs(dest.x-from.x),Mathf.Abs(dest.y-from.y))*2;
        for(int i=1;i<=steps;i++){
            var p=new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(from.x,dest.x,(float)i/steps)),
                Mathf.RoundToInt(Mathf.Lerp(from.y,dest.y,(float)i/steps)));
            if(BattleMap.BodyDistance(p,n,source,ghost.Spaces)<start)return false;
        }
        return true;
    }
    bool SpiritTargetPoisoned(int actor)=>actor==0?combat.PlayerPoisoned:actor==-1?combat.MonsterPoisoned:
        FindSummon(actor)?.Poisoned?.Invoke()==true;
    void UndeadSpiritHit(SummonedUnit unit,SpiritProfile rules,int target,bool poisoned)
    {
        if(rules.Kind==SpiritKind.Ghostly&&!NewFearImmune(target,unit.Id)){
            if(turnConditions.Add(target,target,TurnBoundConditions.GhostFear,worldRounds,terrainActor==target)){
                ghostFears[target]=unit.Id;
                history.Insert(0,TransitActorName(target)+"因死亡之触恐慌，至其下回合结束。");
            }
        }
        if(rules.Kind!=SpiritKind.Putrid||!poisoned||FindSummon(target)?.ParalysisImmune==true||MovementFreedom(target))return;
        if(!turnConditions.Add(target,target,2,worldRounds,terrainActor==target))return;
        history.Insert(0,TransitActorName(target)+"因腐烂之爪麻痹，至其下回合结束。");
        if(target==0)RefreshConcentration();
        SyncTimedBuffs();
    }
    bool FesteringTarget(SummonedUnit unit,int actor)
    {
        return actor!=0&&ProfileFor(unit)?.Kind==SpiritKind.Putrid&&unit.Alive&&unit.Id!=actor&&
            map.OnScene(unit.Id)&&LivingBodyOnScene(actor)&&map.SceneBody(actor,out var cell,out int n)&&
            BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,cell,n)<=5&&
            !WallBetween(new Vector2Int(unit.X,unit.Y),unit.Spaces,cell,n);
    }
    void QueuePutridAura(int actor)
    {
        var unit=bestialSpirit.Unit;
        if(FesteringTarget(unit,actor))startStatuses.Add(new StartStatus{
            Kind=SpiritStartKind,Actor=actor,Revision=terrainTurn,Group=-unit.Id});
    }
    IEnumerator ResolvePutridAura(StartStatus entry)
    {
        int actor=entry.Actor;
        var unit=FindSummon((int)-entry.Group);
        if(entry.Revision!=terrainTurn||!FesteringTarget(unit,actor))yield break;
        if(FindSummon(actor)?.PoisonImmune==true||Petrified(actor))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,unit.Id,ProfileFor(unit).Dc,failed,"腐烂灵光",2,avoidsPoisoned:true,magical:false);
        if(failed.Contains(actor)&&turnConditions.AddUntilStart(actor,actor,3,worldRounds))
            history.Insert(0,TransitActorName(actor)+"因腐烂灵光中毒，至其下回合开始。");
    }
    IEnumerator EndGhostPassage(SummonedUnit unit)
    {
        if(ProfileFor(unit)?.Kind!=SpiritKind.Ghostly||!map.OnScene(unit.Id)||
            !map.SpiritInsideObject(unit.Id,new Vector2Int(unit.X,unit.Y),unit.Spaces))yield break;
        int distance;
        if(!map.ShuntSpirit(unit,out distance)){
            history.Insert(0,"幽魂附近没有可用的空位，暂留原地。");
            yield break;
        }
        int[] rolls=new int[distance/5];
        int total=0;
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,11);total+=rolls[i];}
        yield return PresentRoll(10,rolls,"幽魂被挤出"+distance+"尺 · "+rolls.Length+"d10 = "+total+" 力场");
        ApplyMappedAreaDamage(unit.Id,unit.Id,total,6,"虚体穿行",creatureSource:false);
        ObserveWaterBreathing();
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        RefreshBestialSpirit();
    }
}
