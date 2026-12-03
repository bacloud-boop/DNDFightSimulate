public sealed partial class TrainingGame
{
    // Keep native bases and existing spell/ward callbacks intact; a hidden or ended form returns null.
    void InitializeAuxiliaryShapeBodies()
    {
        rescueCarrier.FormArmorOverride=()=>CurrentBeastBody(BattleMap.RescueId)?.armor;
        rescueCarrier.FormSpeedOverride=()=>CurrentBeastBody(BattleMap.RescueId)?.walk;
        rescueCarrier.FormSwimSpeedOverride=()=>CurrentBeastBody(BattleMap.RescueId)?.swim;
        rescueCarrier.FormAbilityOverride=ability=>CurrentBeastBody(BattleMap.RescueId)==null?(int?)null:TransformationAbility(BattleMap.RescueId,ability);
        rescueCarrier.FormSaveOverride=ability=>CurrentAnimalShapeStats(BattleMap.RescueId)?.Save(ability);
        rescueCarrier.FormSkillOverride=(skill,ability)=>{var form=CurrentAnimalShapeStats(BattleMap.RescueId);return form==null?(int?)null:skill<0?AcidSplash.Modifier(form.Ability(ability)):form.Skill(skill);};
        rescueCarrier.FormSizeOverride=()=>{var form=CurrentBeastBody(BattleMap.RescueId);return form==null?(int?)null:BeastSizeIndex(form);};
        rescueCarrier.FormEquipmentOuncesOverride=()=>CurrentBeastBody(BattleMap.RescueId)==null?(long?)null:0L;
    }
    BeastAttack SummonNaturalAttack(SummonedUnit unit)
    {
        var form=unit==null?null:CurrentBeastBody(unit.Id);
        return form==null?null:BeastAttack.Find(form.name);
    }
    void HookAuxiliaryShapeBody(SummonedUnit unit)
    {
        unit.FormArmorOverride=()=>CurrentBeastBody(unit.Id)?.armor;
        unit.FormSpeedOverride=()=>CurrentBeastBody(unit.Id)?.walk;
        unit.FormSwimSpeedOverride=()=>CurrentBeastBody(unit.Id)?.swim;
        unit.FormAttacksPerActionOverride=()=>CurrentBeastBody(unit.Id)==null?(int?)null:1;
    }
}
