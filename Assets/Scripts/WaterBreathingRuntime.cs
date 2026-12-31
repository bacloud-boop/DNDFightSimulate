using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly BreathingState playerBreathing=new BreathingState(),monsterBreathing=new BreathingState();
    int PlayerAquaticD20Penalty=>combat.PlayerRevivalPenalty+playerBreathing.D20Penalty;
    readonly HashSet<int> selectedWaterBreathingSummons=new HashSet<int>();
    readonly long[] waterBreathingExpires=new long[2];
    bool WaterBreathingActive(bool player)=>!AntiActor(player?0:-1)&&worldRounds<waterBreathingExpires[player?0:1];
    bool waterBreathingPlayer=true,waterBreathingMonster,waterBreathingMonsterWilling;
    void ApplyWaterBreathing(bool player,bool both)
    {
        if(waterBreathingPlayer)waterBreathingExpires[0]=worldRounds+14400;
        if(waterBreathingMonster&&!ExcludedTarget(-1))waterBreathingExpires[1]=worldRounds+14400;
        foreach(var unit in map.Summons)
            if(selectedWaterBreathingSummons.Contains(unit.Id)&&WaterBreathingSummonInRange(unit)&&!ExcludedTarget(unit.Id))unit.WaterBreathingExpires=worldRounds+14400;
        ObserveWaterBreathing();
        history.Insert(0,"水下呼吸生效，持续24小时，保留原呼吸方式。");
    }
    void DrawWaterBreathingChoices()
    {
        selectedWaterBreathingSummons.RemoveWhere(id=>FindSummon(id)==null);
        waterBreathingPlayer=GUILayout.Toggle(waterBreathingPlayer,"玩家自身",label);
        waterBreathingMonster=GUILayout.Toggle(waterBreathingMonster,"木桩",label);
        if(waterBreathingMonster)waterBreathingMonsterWilling=GUILayout.Toggle(waterBreathingMonsterWilling,"木桩自愿",label);
        foreach(var unit in map.Summons)if(unit.Alive){bool chosen=GUILayout.Toggle(selectedWaterBreathingSummons.Contains(unit.Id),unit.Name+"（自愿）",label);if(chosen)selectedWaterBreathingSummons.Add(unit.Id);else selectedWaterBreathingSummons.Remove(unit.Id);}
    }
    bool WaterBreathingSummonInRange(SummonedUnit unit)
        =>unit.Alive&&BattleMap.BodyDistance(map.Player,map.PlayerSpaces,new Vector2Int(unit.X,unit.Y),unit.Spaces)<=30;
    string WaterBreathingError(bool player,bool both)
    {
        int count=(waterBreathingPlayer?1:0)+(waterBreathingMonster?1:0)+selectedWaterBreathingSummons.Count;
        if(count<1||count>10)return "请选择1至10个自愿目标。";
        if(worldRounds>long.MaxValue-14400)return "世界时间超出范围。";
        if(waterBreathingMonster&&(combat.Hp<=0||map.IsContained(false)||map.DistanceFeet>30||!waterBreathingMonsterWilling))return "木桩须存活、自愿且在30尺内。";
        foreach(int id in selectedWaterBreathingSummons){var unit=FindSummon(id);if(unit==null||!WaterBreathingSummonInRange(unit))return "所选召唤物必须存活且在30尺内。";}
        return "";
    }
    bool WaterBreathingAllowed(bool player)
    {
        if(Confined(player?0:-1)||InOrb(player?0:-1)||combat.Suspended(player)||map.SceneOf(player?0:-1)>0)return true;
        bool air,water;BodyBreathing(player?0:-1,true,false,out air,out water);
        var aquatic=player?map.PlayerAquatic:map.MonsterAquatic;var cell=player?map.Player:map.Monster;int spaces=player?map.PlayerSpaces:map.MonsterSpaces;
        if(map.IsCarried(player)&&map.RescuePosition.HasValue)return map.RescueAquatic.CanBreathe(air,water||PotionWater(player?0:-1)||WaterBreathingActive(player)||player&&AlterAquatic,map.ActorWaterCells(BattleMap.RescueId,map.RescuePosition.Value,map.RescueSpaces));
        return aquatic.CanBreathe(air,water||PotionWater(player?0:-1)||WaterBreathingActive(player)||player&&AlterAquatic,map.ActorWaterCells(player?0:-1,cell,spaces));
    }
    void ObserveWaterBreathing()
    {
        if(page!="battle"||!map.Locked)return;
        ObserveRescueBreathing();
        playerBreathing.ExhaustionImmune=EffectiveExhaustionImmune(true);monsterBreathing.ExhaustionImmune=EffectiveExhaustionImmune(false);
        if(!combat.PlayerDead)playerBreathing.Observe(WaterBreathingAllowed(true),worldRounds,EffectivePlayerAbility(2),fixedHoldRounds:BodyHoldBreathRounds(0));
        if(combat.Hp>0)monsterBreathing.Observe(WaterBreathingAllowed(false),worldRounds,EffectiveMonsterAbility(2),fixedHoldRounds:BodyHoldBreathRounds(-1));
        foreach(var unit in map.Summons)if(unit.Alive){
            int cells=map.ActorWaterCells(unit.Id,new Vector2Int(unit.X,unit.Y),unit.Spaces);
            unit.Aquatic.ObservePosition(cells,unit.Spaces*unit.Spaces);unit.Breathing.ExhaustionImmune=CurrentBeastBody(unit.Id)?.exhaustionImmune??unit.ExhaustionImmune;
            bool air,water;BodyBreathing(unit.Id,unit.BreathesAir,unit.BreathesWater,out air,out water);
            unit.Breathing.Observe(Confined(unit.Id)||unit.Suspended||InOrb(unit.Id)||map.SceneOf(unit.Id)>0||unit.Aquatic.CanBreathe(air,water||PotionWater(unit.Id)||worldRounds<unit.WaterBreathingExpires,cells),worldRounds,SummonAbility(unit,2),fixedHoldRounds:BodyHoldBreathRounds(unit.Id));
        }
    }
    bool RestoreBreathingAfterRevival(bool player)
    {
        var state=player?playerBreathing:monsterBreathing;state.ExhaustionImmune=EffectiveExhaustionImmune(player);
        if(state.ReconcileRevival(WaterBreathingAllowed(player)))return true;
        combat.ApplyFatalExhaustion(player,state.SuffocationExhaustion);
        history.Insert(0,(player?"玩家":"木桩")+"复活后仍无法呼吸，保留6级窒息力竭，立即再次死亡；必须先移至可呼吸环境。");
        return false;
    }
    void PlayerCastWhileSubmerged(string name)
    {
        HiddenVoice(0,name);EndSanctuary(0,"施放法术");
        var spell = SpellInfo(name);
        if (spell != null && Array.IndexOf(spell.components, "声音") >= 0)
            PlayerVoiceWhileSubmerged("声音施法");
    }
    // Commands and verbal spell components have the same respiratory cost.
    // Invoke only after the requested operation has passed its legality checks.
    void PlayerVoiceWhileSubmerged(string reason)
    {
        ObserveWaterBreathing();
        if(!map.PlayerAquatic.Submerged||playerBreathing.CanBreathe||combat.PlayerDead)return;
        bool wasHolding=playerBreathing.BreathEndsAt>worldRounds;
        playerBreathing.Observe(false,worldRounds,EffectivePlayerAbility(2),true,BodyHoldBreathRounds(0));
        if(wasHolding)history.Insert(0,"水下"+reason+"：本次操作照常生效，玩家立即结束屏息并呛水，从本回合末起结算窒息力竭。");
    }
    bool IssueSummonVerbalCommand(SummonedUnit unit,SummonCommand command)
    {
        if(unit!=null&&runeBeasts.ContainsKey(unit.Id))return false;
        if(unit!=null&&!unit.Orders.Equals(command)&&(Discordant(0)||Discordant(unit.Id)))return false;
        if(Animated(unit)!=null)return IssueAnimatedOrder(unit,command);
        if(Undead(unit)!=null&&!Undead(unit).Verbal)return IssueUndeadOrder(unit,command);
        if(unit==null||!map.SameScene(0,unit.Id)||!unit.Alive||!combat.PlayerCanAct||!FormAllowsVerbalCommands(0)||summonTurns.Active||rolling||reactionPending)return false;
        bool registered=false;foreach(var candidate in map.Summons)if(ReferenceEquals(candidate,unit)){registered=true;break;}
        if(!registered||!ContractAllowsOrder(unit,command))return false;
        if(!unit.Orders.Equals(command)&&!SilenceHearCommand(unit)){history.Insert(0,"沉默术阻止口头指令传达，保留旧指令。");return false;}
        bool changed;if(!unit.ReceiveVerbalOrders(command,out changed))return false;
        if(!changed)return true; // Continuing an existing order is silent.
        combat.MarkBattleStarted();
        if(!SilenceCentre(true))RevealHiding(0,"发出口头指令");PlayerVoiceWhileSubmerged("口头指令");
        history.Insert(0,"玩家向"+unit.Name+"发出新口头指令，不消耗动作或附赠动作；指令跨回合保留，更改时才需重新开口。");
        return true;
    }
    void FinishWaterBreathingTurn(bool player)
    {
        if(player?combat.PlayerDead:combat.Hp==0)return;
        ObserveWaterBreathing();var state=player?playerBreathing:monsterBreathing;
        long now=worldRounds+(player?1:0);
        bool increased=state.EndTurn(terrainTurn,now,()=>{
            if(!deathWard.Consume(player,now))return false;
            history.Insert(0,"防死结界抵消本次致死窒息力竭，"+(player?"玩家":"木桩")+"保持5级，结界消耗。");return true;
        });
        if(increased)history.Insert(0,(player?"玩家":"木桩")+"窒息力竭 "+state.SuffocationExhaustion+"级，d20减值 "+state.D20Penalty+"，速度减少 "+state.SpeedPenalty+"尺。");
        if(state.Fatal){if(player&&!combat.Aftermath)worldRounds=now;combat.ApplyFatalExhaustion(player,state.SuffocationExhaustion);CheckBattleOutcome();}
        SyncTimedBuffs();
    }
}
