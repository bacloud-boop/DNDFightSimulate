using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    sealed class SummonOpportunity {public int Id,Reach=5;public double At;public CreatureCover.Body Target;}
    List<SummonOpportunity> opportunityChoices;
    int opportunityChoice=-1;
    string reactionActorLabel="";
    CreatureCover.Body MovingBodyAt(Vector2Int from,Vector2Int to,int spaces,double at)=>new CreatureCover.Body(from.x+(to.x-from.x)*at,from.y+(to.y-from.y)*at,spaces);
    void DrawSummonOpportunityOrder()
    {
        if(opportunityChoices==null)return;
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.7f));Surface(new Rect(450,220,700,500),paperTexture);
        GUILayout.BeginArea(new Rect(480,250,640,440));GUILayout.Label("同时触发借机攻击 · 选择先处理者",heading);
        for(int i=0;i<opportunityChoices.Count;i++){int id=opportunityChoices[i].Id;var unit=FindSummon(id);if(GUILayout.Button(id==0?"玩家":unit==null?"已消失的召唤物":unit.Name,button))opportunityChoice=i;}
        GUILayout.EndArea();
    }
    IEnumerator ResolveMonsterMoveSummonReactions(Vector2Int from,Vector2Int to)
    {
        var candidates=new List<SummonOpportunity>();int ps,ms;
        if(PlayerWeaponReactionReady&&combat.PlayerCanAct&&combat.PlayerReactionAvailable&&!combat.PlayerReactionsBlocked&&!combat.PlayerOpportunityBlocked&&BattleMap.LeavesReach(from,to,map.Player,PlayerMeleeReach,map.MonsterSpaces,map.PlayerSpaces)&&OpportunitySight(false,from,to,PlayerMeleeReach,out ps,out ms)){
            double at=VisionState.ReachExit(from.x,from.y,to.x,to.y,map.MonsterSpaces,map.Player.x,map.Player.y,map.PlayerSpaces,PlayerMeleeReach);
            candidates.Add(new SummonOpportunity{Id=0,Reach=PlayerMeleeReach,At=at,Target=MovingBodyAt(from,to,map.MonsterSpaces,at)});
        }
        foreach(var unit in map.SceneSummons)if(unit.Alive&&unit.ControllerReady&&CanSpiritOpportunity(unit)&&(!IsSteed(unit)||!ControlledSteed)&&unit.ReactionAvailable&&BattleMap.LeavesReach(from,to,new Vector2Int(unit.X,unit.Y),UndeadOpportunityReach(unit),map.MonsterSpaces,unit.Spaces)){
            double at=VisionState.ReachExit(from.x,from.y,to.x,to.y,map.MonsterSpaces,unit.X,unit.Y,unit.Spaces,UndeadOpportunityReach(unit));
            var target=MovingBodyAt(from,to,map.MonsterSpaces,at);
            if(at>=0&&ShellAttackAllowed(unit.Id,-1,UndeadOpportunityReach(unit),targetAt:target)&&SpiritSeesAt(unit,-1,unit.X,unit.Y,target.X,target.Y,map.MonsterSpaces))candidates.Add(new SummonOpportunity{Id=unit.Id,Reach=UndeadOpportunityReach(unit),At=at,Target=target});
        }
        candidates.Sort((a,b)=>a.At.CompareTo(b.At));
        while(candidates.Count>0&&combat.Hp>0&&!combat.BattleFinished){
            int chosen=0;var simultaneous=candidates.FindAll(x=>Math.Abs(x.At-candidates[0].At)<1e-7);
            if(simultaneous.Count>1){opportunityChoices=simultaneous;opportunityChoice=-1;while(opportunityChoice<0)yield return null;chosen=candidates.IndexOf(simultaneous[opportunityChoice]);opportunityChoices=null;}
            var candidate=candidates[chosen];candidates.RemoveAt(chosen);var unit=FindSummon(candidate.Id);
            if(candidate.Id!=0&&(unit==null||!unit.ReactionAvailable||!CanOrderReaction(candidate.Id)))continue;
            reactionActorLabel=candidate.Id==0?"玩家":unit.Name+(Dominated(unit.Id)?" · 双方各消耗反应":"");reactionForPlayer=candidate.Id==0;reactionRange=candidate.Reach;reactionDecision=0;reactionPending=true;
            while(reactionDecision==0)yield return null;reactionPending=false;reactionActorLabel="";
            if(reactionDecision!=1)continue;
            if(candidate.Id==0){
                if(!combat.TryUseReaction(true))continue;
                OpportunitySight(false,from,to,candidate.Reach,out ps,out ms);playerSightOverride=ps;monsterSightOverride=ms;opportunitySenseDistance=candidate.Reach;SnapshotOpportunityCover(false,from,to,candidate.Reach);
                try{if(UseAlterNatural||PlayerInBeastForm)yield return RollNaturalAttack(true,UseAlterNatural);else{var weapon=selectedWeapon;yield return Roll(weapon,weapon.AttackModifier(attributes),classes.ProficiencyBonus,weapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",false,"玩家借机攻击",true);}}
                finally{playerSightOverride=monsterSightOverride=null;opportunitySenseDistance=null;playerAttackCoverOverride=monsterAttackCoverOverride=null;playerOpportunityTarget=null;rolling=true;}
            }else if(SpendOrderReaction(unit.Id)&&unit.UseReaction())yield return ResolveSpiritAttack(unit,-1,true,candidate.Target);
        }
    }
    IEnumerator SpiritDeparture(SummonedUnit unit,Vector2Int from,Vector2Int target)
    {
            if(!combat.Aftermath&&!unit.Disengaged&&SummonNaturalAttack(unit)?.Agile!=true&&!MonsterAvoidsTarget(unit.Id)&&MonsterCanCastAttack&&combat.MonsterCanAct&&combat.MonsterReactionAvailable&&!combat.MonsterReactionsBlocked&&!combat.MonsterOpportunityBlocked&&BattleMap.LeavesReach(from,target,map.Monster,MonsterAttackReach,unit.Spaces,map.MonsterSpaces)){
                double at=VisionState.ReachExit(from.x,from.y,target.x,target.y,unit.Spaces,map.Monster.x,map.Monster.y,map.MonsterSpaces,MonsterAttackReach);
                var body=MovingBodyAt(from,target,unit.Spaces,at);
                if(at>=0&&CanOrderReaction(-1)&&MonsterShellAttackAllowed(unit.Id,body)&&VisibilityBetween(false,map.Monster.x,map.Monster.y,map.MonsterSpaces,body.X,body.Y,unit.Spaces)<2){
                    reactionActorLabel="木桩 → "+unit.Name+(Dominated(-1)?" · 双方各消耗反应":"");reactionForPlayer=false;reactionRange=MonsterAttackReach;reactionDecision=0;reactionPending=true;
                    while(reactionDecision==0)yield return null;reactionPending=false;reactionActorLabel="";
                    if(reactionDecision==1&&SpendOrderReaction(-1)&&combat.TryUseReaction(false))yield return ResolveMonsterSpiritAttack(unit,body);
                }
            }
    }
    IEnumerator MoveSpiritWithReactions(SummonedUnit unit,Vector2Int target,bool greaseStep=false,int? prepaid=null,int? travelDistance=null,bool reactionMove=false,System.Func<bool> movementGuard=null,bool nativeLeap=false)
    {
        if(page!="battle"||unit==null||!unit.Alive||!CommandMoving(unit.Id)&&(combat.Aftermath||combat.BattleFinished))yield break;
        System.Func<bool> validate=()=>nativeLeap?CanUseNativeLeap(unit.Id,target):reactionMove?map.CanReactionStep(unit.Id,target):prepaid.HasValue?map.WithMovementCost(target,prepaid.Value,()=>map.CanMoveSummon(unit.Id,target)):map.CanMoveSummon(unit.Id,target);
        if(!(greaseStep?map.WithCreatureTransitStep(unit.Id,validate):validate()))yield break;
        if(!nativeLeap&&InWave(unit.Id)){yield return TryWaveSwim(unit.Id);if(SwimFailed(unit.Id))yield break;}
        if(!nativeLeap&&!greaseStep&&(WaveHere||GateActive||grease.Any(worldRounds)||spikeGrowth.Active(worldRounds)||web.Active(worldRounds)||cloudDaggers.Active(worldRounds)||map.CreaturePathNeedsSteps(unit.Id,new Vector2Int(unit.X,unit.Y),target,unit.Spaces))){yield return MoveSpiritThroughGrease(unit,target);yield break;}
        bool previous=summonActing;summonActing=true;
        try{
            var from=new Vector2Int(unit.X,unit.Y);
            yield return SpiritDeparture(unit,from,target);
            if(!unit.Alive||!CommandMoving(unit.Id)&&(combat.BattleFinished||combat.Aftermath))yield break;
            System.Func<bool> move=()=>nativeLeap?CanUseNativeLeap(unit.Id,target)&&map.NativeLeap(unit.Id,target):reactionMove?map.MoveReactionStep(unit.Id,target):prepaid.HasValue?map.WithMovementCost(target,prepaid.Value,()=>map.MoveSummon(unit.Id,target),travelDistance):map.MoveSummon(unit.Id,target);
            if((movementGuard==null||movementGuard())&&(greaseStep?map.WithCreatureTransitStep(unit.Id,move):move())){history.Insert(0,unit.Name+(nativeLeap?"原生跳跃至(":"移动至(")+(target.x+1)+","+(target.y+1)+")，继续原指令，无需开口。");ObserveWaterBreathing();}
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        }finally{summonActing=previous;reactionActorLabel="";}
    }
}
