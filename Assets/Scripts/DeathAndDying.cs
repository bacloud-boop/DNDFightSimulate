using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    bool outcomeRecorded;int outcomeDeferDepth;
    long stableRecoveryAt=-1;
    void UpdateStableRecovery(){if(combat.PlayerStable&&stableRecoveryAt>=0&&worldRounds>=stableRecoveryAt){combat.HealPlayer(1);stableRecoveryAt=-1;history.Insert(0,"稳定休息后恢复1生命，苏醒。");}}
    void CheckBattleOutcome()
    {
        ObserveDeaths();if(combat.PlayerDead)commandEffect.Remove(0);if(combat.Hp==0)commandEffect.Remove(-1);if(rescueCarrier.Dead)commandEffect.Remove(BattleMap.RescueId);
        if(outcomeDeferDepth>0||!combat.BattleFinished||outcomeRecorded)return;
        iceStorm.EndTurn(terrainActor,terrainTurn);
        ResumeTime("战斗结束");
        outcomeRecorded=true;history.Insert(0,combat.PlayerDeparted?"玩家被送离训练场，战斗结束；保留所在位面和生命状态，重置战斗可返回。":combat.MonsterDeparted?(combat.Hp==0?"木桩已离场并在异位面死亡，训练场不生成遗体。":"木桩被送离训练场，玩家胜利。木桩仍存活；重置战斗可返回。"):combat.PlayerDead&&combat.Hp==0?"双方死亡。战斗结束，保留现场，可手动重置。":combat.PlayerDead?"玩家死亡。战斗结束，保留现场，可手动重置。":"木桩死亡。战斗结束，保留现场，可手动重置。");
    }
    IEnumerator PlayerDeathSave()
    {
        if(WaveLive)yield return AdvanceWave();
        if(TempestLive)yield return NextStormRound();
        yield return DrainFingerRaising();
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();ChampionRally();yield return PlayerDeathSaveCore();yield return FollowPlayerCommand();
    }
    IEnumerator PlayerDeathSaveCore()
    {
        if(!combat.NeedsDeathSave)yield break;
        var d20=RollD20Test(true,advantage:BeaconHope(0)||ChampionSurvivor);int value=d20.Value;dice="玩家回合开始 · 死亡豁免";
        var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(true,false,adjustment);
        bool revive=ChampionSurvivor&&value>=18;
        yield return PresentRoll(20,d20.Dice,revive?"幸存者：恢复1生命":value==20?"自然20：恢复1生命":value==1?"自然1：累计2次失败":value+adjustment.Value>=10?"累计1次成功":"累计1次失败");
        combat.ResolveDeathSave(revive?20:value,adjustment.Value);
        history.Insert(0,"死亡豁免 D20="+value+"，"+combat.PlayerLifeLabel+"；成功 "+combat.DeathSuccesses+" / 3，失败 "+combat.DeathFailures+" / 3。");
        if(combat.PlayerStable){int hours=Random.Range(1,5);dice="稳定后自然恢复时间";yield return PresentRoll(4,new[]{hours},hours+"小时后恢复1生命");stableRecoveryAt=worldRounds+hours*600;}
        CheckBattleOutcome();
    }
}
