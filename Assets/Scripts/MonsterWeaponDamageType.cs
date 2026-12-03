public sealed partial class TrainingGame
{
    // Zero is Bludgeoning; kept independent from each existing damage group.
    int monsterBaseWeaponType,monsterBaseWeaponTypeDraft;
    int MonsterBaseWeaponDamageType=>MonsterInBeastForm?DamageTypes.Index(CurrentMonsterNaturalAttack.DamageType):monsterBaseWeaponType;
}
