public sealed partial class TrainingGame
{
    // Keep native bases and existing spell/ward callbacks intact; a hidden or ended form returns null.
    void InitializeAuxiliaryShapeBodies()
    {
        rescueCarrier.FormArmorOverride=()=>CurrentBeastBody(BattleMap.RescueId)?.armor;
        rescueCarrier.FormSpeedOverride=()=>CurrentBeastBody(BattleMap.RescueId)?.walk;
        rescueCarrier.FormSwimSpeedOverride=()=>CurrentBeastBody(BattleMap.RescueId)?.swim;
    }
    void HookAuxiliaryShapeBody(SummonedUnit unit)
    {
        unit.FormArmorOverride=()=>CurrentBeastBody(unit.Id)?.armor;
        unit.FormSpeedOverride=()=>CurrentBeastBody(unit.Id)?.walk;
        unit.FormSwimSpeedOverride=()=>CurrentBeastBody(unit.Id)?.swim;
    }
}
