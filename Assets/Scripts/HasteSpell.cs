using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly HasteEffect haste = new HasteEffect();
    int hasteTarget;
    bool hasteWilling, preferHasteEquipment = true;
    object hasteIdentity;

    void InitializeHaste()
    {
        combat.SpellConfusion = player => Confused(player ? 0 : -1);
        rescueCarrier.SpellConfusion = () => Confused(BattleMap.RescueId);
        combat.SpellSlow = player => Slowed(player ? 0 : -1);
        fighter.SpellSlow = () => Slowed(0);
        rescueCarrier.SpellSlow = () => Slowed(BattleMap.RescueId);
        var condition = combat.ExtraIncapacitated;
        var rescueCondition = rescueCarrier.ExtraIncapacitated;
        var transit = map.CreatureIncapacitated;
        var monsterSpeed = combat.MonsterSpeedTransform;
        var rescueSpeed = rescueCarrier.SpeedTransform;
        combat.ExtraIncapacitated = player => player&&contactIncapacitated || haste.Exhausted(player ? 0 : -1) || condition?.Invoke(player) == true;
        rescueCarrier.ExtraIncapacitated = () => haste.Exhausted(BattleMap.RescueId) || rescueCondition?.Invoke() == true;
        map.CreatureIncapacitated = actor => actor==0&&contactIncapacitated || haste.Exhausted(actor) || transit?.Invoke(actor) == true;
        combat.MonsterSpeedTransform = speed => TimeSpellSpeed(-1, monsterSpeed?.Invoke(speed) ?? speed);
        rescueCarrier.SpeedTransform = speed => TimeSpellSpeed(BattleMap.RescueId, rescueSpeed?.Invoke(speed) ?? speed);
        combat.ExtraArmor = player => TimeSpellArmor(player ? 0 : -1);
        rescueCarrier.ExtraArmor = () => TimeSpellArmor(BattleMap.RescueId);
        map.SummonAdded += unit =>
        {
            unit.SpellConfusion = () => Confused(unit.Id);
            unit.SpellSlow = () => Slowed(unit.Id);
            var prior = unit.ExtraIncapacitated;
            var speedRule = unit.SpeedTransform;
            unit.ExtraIncapacitated = () => haste.Exhausted(unit.Id) || prior?.Invoke() == true;
            unit.ExtraArmor = () => TimeSpellArmor(unit.Id);
            unit.SpeedTransform = speed => TimeSpellSpeed(unit.Id, speedRule?.Invoke(speed) ?? speed);
        };
    }
    int TimeSpellArmor(int actor) => haste.Active(actor) ? 2 : Slowed(actor) ? -2 : 0;
    string HasteStatus(int actor) =>
        (Slowed(actor) ? " · 缓慢／AC与敏捷豁免−2／无反应" : "") +
        (haste.Active(actor) ? " · 加速／AC+2／动作" + (haste.Available(actor) ? "1" : "0") : "") +
        (haste.Exhausted(actor) ? " · 加速后失能／速度0" : "");

    string HasteTargetError(int actor)
    {
        if (!LaughterAlive(actor) || !HealingHandsTarget(actor, out var cell, out var spaces, out _) ||
            AcidArrowIsolated(0, actor) || !ConjuredTargetVisible(true, actor))
            return "需要同场景中可见的存活目标。";
        if (BattleMap.BodyDistance(map.Player, map.PlayerSpaces, cell, spaces) > 30)
            return "超出30尺施法距离。";
        if ((bestialSpirit.Active && actor == bestialSpirit.Unit.Id) || (actor > 0 && Animated(FindSummon(actor)) != null))
            return "切换专注会使该召唤物消失。";
        return "";
    }
    string HasteError() => !hasteWilling ? "请确认目标自愿。" :
        worldRounds > long.MaxValue - 10 ? "世界时间超出范围。" : HasteTargetError(hasteTarget);

    void DrawHasteChoices()
    {
        foreach (int actor in BreathActors())
        {
            string error = HasteTargetError(actor);
            if (GUILayout.Toggle(hasteTarget == actor, TransitActorName(actor) + (error == "" ? "" : " · " + error), label)
                && actor != hasteTarget)
            {
                hasteTarget = actor;
                hasteWilling = false;
            }
        }
        hasteWilling = GUILayout.Toggle(hasteWilling, "确认目标自愿接受加速术", label);
        GUILayout.Label("每回合另有一次受限动作。专注结束时立即失能，速度降至0，直到目标下个回合结束。", small);
    }
    void ApplyHaste(int actor)
    {
        if (!LaughterAlive(actor) || combat.ConditionIncapacitated(true)) return;
        haste.Begin(actor);
        hasteIdentity = FriendsIdentity(actor);
        concentrationSpell = "加速术";
        concentrationExpiresRound = int.MaxValue;
        concentrationExpiresWorld = worldRounds + 10;
        SyncTimedBuffs();
        history.Insert(0, TransitActorName(actor) + "获得加速术，速度翻倍、AC+2、敏捷豁免优势，每回合增加一次受限动作。");
    }
    void EndHaste()
    {
        if (!haste.Target.HasValue) return;
        int actor = haste.Target.Value;
        haste.End();
        hasteIdentity = null;
        SyncTimedBuffs();
        history.Insert(0, TransitActorName(actor) + "的加速术结束，失能且速度为0，持续至其下个回合结束。");
    }
}
