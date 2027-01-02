using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool HasteReady(int actor)
    {
        if (!haste.Available(actor) || Nauseated(actor) || !HidingObserverAwake(actor)) return false;
        if (actor == -1) return combat.MonsterCanAct && !combat.BattleFinished;
        if (rolling || spellTargeting || reactionPending || summonActing || draggingToken >= 0) return false;
        if (actor == 0) return PlayerTurnAllowed && !summonTurns.Active && !combat.PlayerParalyzed &&
            !combat.ConditionIncapacitated(true) && (combat.Aftermath || combat.PlayerCanAct);
        if (actor == BattleMap.RescueId) return RescueTurnAllowed && rescueCarrier.TurnActive && !rescueCarrier.ConditionIncapacitated;
        var unit = FindSummon(actor);
        return unit != null && unit.ControllerReady && !unit.Banished && !unit.ConditionIncapacitated &&
            unit.SleepStage == 0 && unit.TurnActive && !NeutralUnit(actor) &&
            (summonTurns.Active && summonTurns.Current == unit || unit == steed && ControlledSteed);
    }
    bool SpendHaste(int actor, bool disengage = false)
    {
        if (!HasteReady(actor) || !haste.Spend(actor, disengage)) return false;
        history.Insert(0, TransitActorName(actor) + "使用加速动作。");
        return true;
    }
    // WeaponGripState calls this only after exhausting free interactions.
    bool PayEquipmentAction() => preferHasteEquipment && SpendHaste(0) || combat.TryUseObjectAction();

    void DrawHastePanel()
    {
        Surface(new Rect(350,110,480,745),paperTexture);
        if (Btn(new Rect(720,125,90,46),"关闭")) { panel = ""; return; }
        GUILayout.BeginArea(new Rect(375,185,430,635));
        GUILayout.Label("加速术 · 额外动作", heading);
        GUILayout.Label("剩余 "+(haste.Available(0)?1:0)+" 次 · 当前速度 "+map.PlayerSpeed+" 尺", label);
        bool old = GUI.enabled;
        GUI.enabled = old && HasteReady(0) && !combat.Aftermath;
        if (GUILayout.Button("攻击一次（不触发额外攻击）",button)) { panel=""; HasteAttack(); }
        GUI.enabled = old && HasteReady(0);
        if (GUILayout.Button("疾走",button) && SpendHaste(0)) { map.Dash(); panel=""; }
        if (GUILayout.Button("撤离（本回合移动免借机）",button) && SpendHaste(0,true)) panel="";
        string error = HideError(0);
        GUI.enabled = GUI.enabled && error == "" && (SkillProfileReady || PlayerFormReplacesStatistics);
        if (GUILayout.Button("躲藏（敏捷／隐匿 DC15）",button))
        {
            panel="";
            StartCoroutine(RollSkillCheck(15,hidingCheck:true,payment:()=>SpendHaste(0)));
        }
        GUI.enabled = old;
        if (error != "") GUILayout.Label(error,small);
        preferHasteEquipment = GUILayout.Toggle(preferHasteEquipment,"自由交互用完后优先使用加速动作",label);
        GUILayout.Label("在原有界面收取或拾回武器、遮盖或揭开装备、回收装备时生效。搬运遗体仍需普通动作。",small);
        GUILayout.EndArea();
    }
    void HasteAttack()
    {
        if (!combat.PlayerCanAct || !HasteReady(0)) return;
        if (CharmBlocksHarm(0,-1)) { dice=CharmTargetError; return; }
        if (AlterAttackSelected || PlayerInBeastForm)
        {
            bool altered = AlterAttackSelected;
            if (map.DistanceFeet > (altered ? 5 : PlayerNaturalReach)) { dice="目标超出天生武器触及范围。"; return; }
            if (SpendHaste(0)) StartCoroutine(RollNaturalAttack(false,altered));
            return;
        }
        Weapon weapon = fighter.AttacksRemaining > 0 ? actionWeapon : selectedWeapon;
        if (weapon == null) return;
        string error = WeaponHandError(weapon);
        if (error != "") { dice=error; return; }
        if (!CheckWeaponRange(weapon) || !SpendHaste(0)) return;
        BeginSacredWeapon(weapon);
        weaponGrip.BeginAttack(combat.PlayerRound,worldRounds);
        if (weapon.HasLight) lightAttacksThisTurn.Add(weapon);
        StartCoroutine(Roll(weapon,weapon.AttackModifier(attributes),classes.ProficiencyBonus,
            weapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",false,"加速攻击"));
    }

    void DrawAuxiliaryHaste(int actor)
    {
        if (!haste.Active(actor) && !haste.Exhausted(actor)) return;
        GUILayout.Label(HasteStatus(actor),small);
        bool old = GUI.enabled;
        GUI.enabled = old && HasteReady(actor);
        var unit = actor > 0 ? FindSummon(actor) : null;
        if (GUILayout.Button("加速 · 疾走",button) && SpendHaste(actor))
        {
            if (unit != null) unit.GrantDash(); else rescueCarrier.GrantDash();
        }
        if (unit != null && GUILayout.Button("加速 · 撤离",button) && SpendHaste(actor)) unit.GrantDisengage();
        GUI.enabled = GUI.enabled && HideError(actor) == "" && !(unit != null && IsSteed(unit) && ControlledSteed);
        if (GUILayout.Button("加速 · 躲藏",button)) StartCoroutine(HideAuxiliary(actor,()=>SpendHaste(actor)));
        GUI.enabled = old;
    }

    IEnumerator RunHasteMonster()
    {
        if (!HasteReady(-1) || page!="battle" || !map.Locked || CalmMonsterIdle ||
            map.NearestEnemyInReach(!combat.PlayerDead,int.MaxValue)<0) yield break;
        int victim = NearestMonsterShellVictim(map.Monster);
        if (victim != -2)
        {
            if (monsterActions.Enabled((int)MonsterActionKind.CustomAttack) && MonsterCanCastAttack && SpendHaste(-1))
                yield return ResolveCustomMonsterAttack(victim);
        }
        else if (combat.MonsterCanMove && combat.MonsterSpeed>0 && SpendHaste(-1))
        {
            map.GrantMonsterDash(combat.MonsterSpeed);
            history.Insert(0,"木桩使用加速动作疾走追击。");
            yield return ChasePlayer(MonsterAttackReach);
        }
        rolling=true;
    }
}
