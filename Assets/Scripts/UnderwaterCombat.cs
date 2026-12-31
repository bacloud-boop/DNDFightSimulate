public sealed partial class TrainingGame
{
    int PlayerSwimSpeed=>MovementFreedom(0)||AlterAquatic?System.Math.Max(map.PlayerSpeed,PlayerInBeastForm?PlayerBeast.swim:0):PlayerInBeastForm?PlayerBeast.swim:0;
    int MonsterSwimSpeed=>MovementFreedom(-1)?System.Math.Max(combat.MonsterSpeed,MonsterInBeastForm?MonsterBeast.swim:0):MonsterInBeastForm?MonsterBeast.swim:0;
    bool PlayerUnderwaterWeaponDisadvantage(Weapon weapon)=>!weapon.IsMelee&&WindPenalty(0)||UnderwaterCombatRules.Disadvantage(map.PlayerAquatic.Submerged,true,weapon.IsMelee,PlayerSwimSpeed,weapon.DamageType=="穿刺");
    bool MonsterUnderwaterDisadvantage()
    {
        bool piercing=false;
        if(MonsterInBeastForm)piercing=CurrentMonsterNaturalAttack.DamageType=="穿刺";
        else {for(int i=0;i<monster.Counts.Length;i++)if(monster.Counts[i]>0&&monster.Types[i]==DamageTypes.Index("穿刺"))piercing=true;if(monster.Bonus>0&&monster.Types[5]==DamageTypes.Index("穿刺"))piercing=true;}
        return combat.MonsterAttackIsWeapon&&!MonsterMeleeAttack&&WindPenalty(-1)||UnderwaterCombatRules.Disadvantage(map.MonsterAquatic.Submerged,MonsterInBeastForm||combat.MonsterAttackIsWeapon,MonsterMeleeAttack,MonsterSwimSpeed,piercing);
    }
}
