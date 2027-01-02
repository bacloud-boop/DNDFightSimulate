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
        if(actor!=BattleMap.RescueId&&NeutralUnit(actor))return false;
        return map.SceneBody(actor,out var cell,out int spaces) &&
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)<=30;
    }
    const string PurityTitle="净化灵光";
    bool PurityBenefits(int actor)=>concentrationSpell==PurityTitle&&worldRounds<concentrationExpiresWorld&&
        combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerBanished&&!combat.ConditionIncapacitated(true)&&
        HidingAllies(0,actor)&&LaughterAlive(actor)&&InHolyRange(actor);
    bool AuraResistance(int actor,int type)=>HolyRite(actor,Consecration.Resistance,type)||PotionResistance(actor,type)?true:type==11?actor==0&&MoonlightActive:type==9?PurityBenefits(actor):type==8&&LifeAuraBenefits(actor);
    void CastPurity()
    {
        concentrationSpell=PurityTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+100;
        history.Insert(0,"净化灵光 · 30尺内自己与盟友获得毒素抗性，避免或结束目盲、魅惑、耳聋、恐慌、麻痹、中毒、震慑的豁免具有优势。");
    }
    void InitializeLifeAura()
    {
        var vulnerability=combat.DamageVulnerability;
        combat.DamageVulnerability=(player,type)=>HolyRite(player?0:-1,Consecration.Vulnerability,type)||vulnerability?.Invoke(player,type)==true;
        rescueCarrier.SiteVulnerability=type=>HolyRite(BattleMap.RescueId,Consecration.Vulnerability,type);
        combat.PlayerPoisonImmunity=()=>LandPoisonImmune(0);
        var resistance=combat.DamageResistance;
        combat.DamageResistance=(player,type)=>player&&SubclassResistance(type)||WishResists(player?0:-1,type)||!player&&AuraResistance(-1,type)||player&&AuraResistance(0,type)||resistance?.Invoke(player,type)==true;
        combat.MaxHpProtected=player=>player&&LifeAuraBenefits(0);
        var rescueResistance=rescueCarrier.ExtraResistance;
        rescueCarrier.ExtraResistance=type=>WishResists(BattleMap.RescueId,type)||AuraResistance(BattleMap.RescueId,type)||rescueResistance?.Invoke(type)==true;
        map.SummonAdded+=unit=>{
            unit.SiteVulnerability=type=>HolyRite(unit.Id,Consecration.Vulnerability,type);
            var previous=unit.FormDamageResistance;
            unit.FormDamageResistance=type=>WishResists(unit.Id,type)||AuraResistance(unit.Id,type)||previous?.Invoke(type)==true;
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
