using UnityEngine;

public sealed partial class TrainingGame
{
    const string LifeAuraTitle="生命灵光";
    const int LifeAuraHealKind=17;
    long lifeAuraStartStamp=-1;
    bool LifeAuraActive=>concentrationSpell==LifeAuraTitle && worldRounds<concentrationExpiresWorld &&
        combat.PlayerHp>0 && !combat.PlayerDead && !combat.PlayerBanished && !combat.PlayerParalyzed &&
        !combat.PlayerFeignDeath && !combat.ConditionIncapacitated(true);

    bool LifeAuraBenefits(int actor)
    {
        if(!LifeAuraActive)return false;
        if(actor==0)return true;
        if(actor==-1||map.IsContained(true)||!map.SameScene(0,actor)||!LaughterAlive(actor))return false;
        if(actor!=BattleMap.RescueId&&NeutralUndead(actor))return false;
        return map.SceneBody(actor,out var cell,out int spaces) &&
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)<=30;
    }
    void InitializeLifeAura()
    {
        var resistance=combat.DamageResistance;
        combat.DamageResistance=(player,type)=>player&&type==8&&LifeAuraBenefits(0)||resistance?.Invoke(player,type)==true;
        combat.MaxHpProtected=player=>player&&LifeAuraBenefits(0);
        var rescueResistance=rescueCarrier.ExtraResistance;
        rescueCarrier.ExtraResistance=type=>type==8&&LifeAuraBenefits(BattleMap.RescueId)||rescueResistance?.Invoke(type)==true;
        map.SummonAdded+=unit=>{
            var previous=unit.FormDamageResistance;
            unit.FormDamageResistance=type=>type==8&&LifeAuraBenefits(unit.Id)||previous?.Invoke(type)==true;
        };
    }
    string LifeAuraError()=>worldRounds<0||worldRounds>long.MaxValue-100?"世界时间超出范围。":"";
    void CastLifeAura()
    {
        concentrationSpell=LifeAuraTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+100;
        history.Insert(0,"生命灵光：30尺内自己和盟友获得死灵抗性，生命上限不能被削减。盟友以0HP开始回合时恢复1HP。");
    }
    void ResetLifeAura()
    {
        lifeAuraStartStamp=-1;
        startStatuses.RemoveAll(e=>e.Kind==LifeAuraHealKind);
    }
    void QueueLifeAuraStart(int actor,long stamp)
    {
        // Summons disappear at zero HP. The rescuer can still be alive at zero.
        if(actor!=BattleMap.RescueId||!LifeAuraBenefits(actor)||rescueCarrier.Hp!=0||lifeAuraStartStamp==stamp)return;
        lifeAuraStartStamp=stamp;
        startStatuses.Add(new StartStatus{Kind=LifeAuraHealKind,Actor=actor});
    }
    void HealLifeAuraAlly(int actor)
    {
        if(actor!=BattleMap.RescueId||!LifeAuraBenefits(actor)||rescueCarrier.Heal(1)==0)return;
        history.Insert(0,"生命灵光：救援者以0HP开始回合，恢复1HP。");
    }
    void DrawLifeAuraChoices()
    {
        DrawSelfSpell("半径30尺，随施法者移动。自己和范围内的盟友获得死灵抗性，生命上限不能被削减。存活的盟友以0HP开始回合时恢复1HP。专注至多10分钟。");
    }
}
