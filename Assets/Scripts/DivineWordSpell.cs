using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly DivineWordEffects divineWord=new DivineWordEffects();
    readonly HashSet<int> divineTargets=new HashSet<int>{-1};
    bool divineOrderPending;int divineOrderChoice;string divineOrderName="";
    bool DivineBlind(int actor)=>divineWord.Has(actor,0,worldRounds);
    bool DivineDeaf(int actor)=>divineWord.Has(actor,1,worldRounds);
    bool DivineStunned(int actor)=>divineWord.Has(actor,4,worldRounds);
    string DivineTargetError(int actor,int source)
    {
        Vector2Int cell,origin;int spaces,n;string name;
        if(!LocationKnown(source,actor)||!BanishLiving(actor)||!map.SameScene(source,actor)||!HealingHandsTarget(actor,out cell,out spaces,out name)||!map.SceneBody(source,out origin,out n))return "请选择同一场景内尚未死亡的生物。";
        if(AcidArrowIsolated(source,actor))return "吞咽内外隔离，不能选择该目标。";
        return BattleMap.BodyDistance(origin,n,cell,spaces)<=30?"":"目标超出30尺。";
    }
    string DivineWordError()
    {
        if(!DivineWordEffects.ValidTime(worldRounds))return "世界时间超出范围。";
        if(divineTargets.Count==0)return "请至少选择一个目标。";
        foreach(int id in divineTargets){string error=DivineTargetError(id,0);if(error!="")return TransitActorName(id)+"："+error;}
        return CharmSafeTargets(0,divineTargets)?"":CharmTargetError;
    }
    List<int> MonsterDivineTargets()
    {
        var result=new List<int>();foreach(int id in BreathActors())if(id!=-1&&MonsterLocatedEnemy(id)&&DivineTargetError(id,-1)==""&&!CharmBlocksHarm(-1,id))result.Add(id);return result;
    }
    void DrawDivineWordChoices()
    {
        foreach(int id in BreathActors()){
            string error=DivineTargetError(id,0);bool chosen=GUILayout.Toggle(divineTargets.Contains(id),TransitActorName(id)+(error==""?"":"（"+error+"）"),label);
            if(chosen)divineTargets.Add(id);else divineTargets.Remove(id);
        }
        GUILayout.Label("30尺内自选生物进行魅力豁免，无需看见或听见。失败按当前HP：≤20直接死亡；21～30目盲、耳聋、震慑1小时；31～40目盲、耳聋10分钟；41～50耳聋1分钟。无重复豁免。非原生位面的天界、元素、妖精、邪魔另被送回原生位面，24小时不能返回当前位面（祈愿术除外）。死亡与驱逐同时发生时，每个目标分别选择顺序。",small);
    }
    IEnumerator ResolveDivineWord(int source,long dc,IEnumerable<int> selected)
    {
        if(!DivineWordEffects.ValidTime(worldRounds))yield break;
        var targets=new List<int>(new HashSet<int>(selected));targets.Sort();
        targets.RemoveAll(id=>DivineTargetError(id,source)!=""||CharmBlocksHarm(source,id));
        var sanctuary=new SanctuaryPlan(targets,"整次圣言");
        yield return CheckSanctuary(source,sanctuary,(id,index)=>DivineTargetError(id,source)==""&&!CharmBlocksHarm(source,id),source==-1,redirect:true);
        if(!sanctuary.Accepted)yield break;
        var failed=new HashSet<int>();outcomeDeferDepth++;
        try{
            var valid=new List<int>();var hitPoints=new Dictionary<int,int>();var planar=new Dictionary<int,bool>();
            foreach(int id in new HashSet<int>(sanctuary.Targets)){
                if(DivineTargetError(id,source)!="")continue;
                yield return RollMappedAbilitySave(id,source,dc,failed,"圣言",5,otherPurityCondition:true);
                if(!failed.Contains(id)||!BanishLiving(id))continue;
                valid.Add(id);hitPoints[id]=PowerWordTargetHp(id);planar[id]=DivineWordEffects.PlanarType(DivineCreatureType(id))&&!OnNativePlane(id);
            }
            foreach(int id in valid){
                int hp=hitPoints[id];bool lethal=DivineWordEffects.Lethal(hp),expel=planar[id];
                int order=1;
                if(lethal&&expel){
                    divineOrderName=TransitActorName(id);divineOrderChoice=0;divineOrderPending=true;
                    try{while(divineOrderChoice==0)yield return null;order=divineOrderChoice;}finally{divineOrderPending=false;divineOrderName="";}
                }
                // The HP branch is captured once after the failed save. A ward
                // preventing death does not substitute a different HP branch.
                if(lethal&&order==1)DivineDeath(id,source);
                if(expel&&BanishLiving(id))SendToHomePlane(id,true);
                if(lethal&&order==2)DivineDeath(id,source);
                if(!lethal&&divineWord.AddConditions(id,hp,worldRounds))history.Insert(0,"圣言："+TransitActorName(id)+"受到对应生命阈值的固定时长状态，无回合末重复豁免。");
                RefreshConcentration();SyncTimedBuffs();ObserveDeaths();
            }
            dice="圣言 · 魅力豁免及效果已结算";
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
    int DivineCreatureType(int actor)=>MagicalType(actor);
    void DivineDeath(int actor,int source)
    {
        if(actor==0)combat.KillPlayer();else if(actor==-1)combat.KillMonster(source);else if(actor==BattleMap.RescueId)rescueCarrier.Kill();else FindSummon(actor)?.Dismiss();
        history.Insert(0,"圣言："+TransitActorName(actor)+(BanishLiving(actor)?"的直接死亡被防死结界抵消。":"直接死亡，遗体保留在死亡时所在位面。"));
        ObserveDeaths();RefreshConcentration();
    }
    void SendToHomePlane(int actor,bool prohibitReturn)
    {
        if(PlanarWard(actor)){history.Insert(0,"私人密室阻止了位面旅行。");return;}
        int departedPlane=map.SceneOf(actor);if(departedPlane<0||OnNativePlane(actor))return;
        var travelers=new HashSet<int>{actor};
        if(map.HasContainedCreature&&actor==(map.IsContained(true)?-1:0))travelers.Add(actor==0?-1:0);
        if(map.HasContainedCreature&&travelers.Contains(0)!=travelers.Contains(-1))map.SeparatePlanarContainment();
        if(map.Riding&&travelers.Contains(0)!=travelers.Contains(map.RiderMountId))map.SeparatePlanarRider();
        // A carried live body and its carrier cannot retain a cross-plane link.
        if(map.RescueCargoId.HasValue&&(travelers.Contains(BattleMap.RescueId)||travelers.Contains(map.RescueCargoId.Value))){map.ForceReleaseRescueCargo();rescueCarrier.Load.Clear();rescueDropMode=false;}
        if(prohibitReturn)divineWord.ProhibitReturn(actor,departedPlane,worldRounds);
        int destination=NativeToTraining(actor)?0:-1;
        foreach(int id in travelers){
            Vector2Int cell;int spaces;map.SceneBody(id,out cell,out spaces);
            if(id==actor){banishment.Displace(id);planarHomes.RemoveAll(h=>h.Actor==id);}
            if(destination==0){bool shared;if(map.RestoreSceneBody(id,0,cell,out shared)&&shared)ObserveForcedSharedStop(id);}
            else map.SetActorScene(id,destination);
        }
        SyncBanishmentFlags();map.ViewActorScene(0);ObserveWaterBreathing();
        if(prohibitReturn)history.Insert(0,"圣言："+TransitActorName(actor)+"被送回原生位面，24小时内禁止返回刚离开的位面；不自动产生返回或伤害。");
    }
    void DrawDivineOrderPrompt()
    {
        Surface(new Rect(430,250,740,350),paperTexture);GUILayout.BeginArea(new Rect(460,280,680,290));
        GUILayout.Label("圣言 · "+divineOrderName,heading);GUILayout.Label("请选择此次直接死亡与驱逐的先后顺序。死亡先结算且未被结界抵消时，遗体留在当前位面。",label);
        if(GUILayout.Button("先死亡，后驱逐",button))divineOrderChoice=1;
        if(GUILayout.Button("先驱逐，后死亡",button))divineOrderChoice=2;
        GUILayout.EndArea();
    }
}
