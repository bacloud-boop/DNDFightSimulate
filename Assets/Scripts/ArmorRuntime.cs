using System;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly ArmorEquipment playerArmor=new ArmorEquipment(),monsterArmor=new ArmorEquipment(true);
    readonly WeaponGripState weaponGrip=new WeaponGripState();
    readonly AmmunitionState ammunition=new AmmunitionState();
    ArmorTraining monsterArmorTraining=ArmorTraining.Light|ArmorTraining.Medium|ArmorTraining.Heavy|ArmorTraining.Shield;
    bool clericProtector,druidWarden;
    ArmorTraining PlayerArmorTraining=>ArmorEquipment.ForPlayer(classes,clericProtector,druidWarden);
    bool PlayerArmorMelded=>PlayerInBeastForm&&!Shapechanging;
    bool PlayerArmorUntrained=>playerArmor.Untrained(PlayerArmorTraining,PlayerArmorMelded);
    bool PlayerHasShield=>playerArmor.Shield&&!PlayerArmorMelded;
    bool PlayerWeaponReactionReady=>UseAlterNatural||PlayerInBeastForm||!weaponGrip.Stowed&&WeaponHandError(selectedWeapon)=="";
    bool MonsterArmorAttackDisadvantage=>!MonsterInBeastForm&&combat.MonsterAttackIsWeapon&&monsterArmor.Untrained(monsterArmorTraining);
    bool MonsterCanCastAttack=>MonsterInBeastForm||(!TempestWind(-1)||MonsterMeleeAttack||!combat.MonsterAttackIsWeapon)&&!UndeadClaimsCustomWeapon()&&(combat.MonsterAttackIsWeapon?(!combat.MonsterWeaponIsHeld||!monsterGroundWeapon.Dropped&&!ObjectWeaponDestroyed(-1,"custom")):!monsterArmor.Untrained(monsterArmorTraining));
    int PlayerArmorSpeedPenalty=>playerArmor.SpeedPenalty(EffectivePlayerAbility(0),PlayerArmorMelded);
    int MonsterArmorSpeedPenalty=>monsterArmor.SpeedPenalty(EffectiveMonsterAbility(0),MonsterInBeastForm);
    bool ArmorD20Disadvantage(bool player,int ability)=>(player?playerArmor:monsterArmor).D20Disadvantage(ability,player?PlayerArmorTraining:monsterArmorTraining,player?PlayerArmorMelded:MonsterInBeastForm);
    bool ArmorSpellAllowed(string spell)
    {
        if(!playerResurrectionCaster.CanCast||!SpellVoiceAllowed(true,spell))return false;
        if(PlayerArmorUntrained)return false;
        if(PlayerInBeastForm||PlayerFreeHand)return true;
        var entry = SpellInfo(spell);
        return entry == null || Array.IndexOf(entry.components, "姿势") < 0;
    }
    string WeaponHandError(Weapon weapon)=>!weapon.IsMelee&&TempestWind(0)?"复仇风暴中无法使用远程武器。":ObjectWeaponDestroyed(0,weapon.InventoryKey)?"武器已毁坏，不能攻击。":!carriedWeapons.Carried(weapon.Name)?"武器未携带或已掉落。":(SparePlayerHands+(PlayerOrdinaryWeaponHeld?1:0)<(weapon.RequiresTwoHands?2:1))?"盾牌、焰刃或冰封法球占手，无法使用所选武器攻击。":!ammunition.CanFire(weapon.Name,PlayerReloadHandFree)?"武器未装填；需要空手才能随攻击装填。":"";
    sealed class ArmorSaveRoll {public int Value;public int[] Dice;}
    ArmorSaveRoll RollArmorSave(bool player,int ability,bool disadvantage=false,bool avoidsOrEndsPoisoned=false,bool avoidsOrEndsCharmed=false,bool avoidsOrEndsFrightened=false,bool advantage=false,bool magical=true)
    {
        disadvantage|=ability==1&&Entangled(player);
        disadvantage|=SizeStrengthDisadvantage(player,ability);
        disadvantage|=ArmorD20Disadvantage(player,ability)||RayStrengthDisadvantage(player,ability);
        advantage|=magical&&PowerBenefits(player?0:-1);
        advantage|=(avoidsOrEndsPoisoned||avoidsOrEndsCharmed||avoidsOrEndsFrightened)&&PurityBenefits(player?0:-1);
        advantage|=SpeciesSaveAdvantage(player,ability,avoidsOrEndsPoisoned,avoidsOrEndsCharmed,avoidsOrEndsFrightened)||SizeStrengthAdvantage(player,ability)||avoidsOrEndsPoisoned&&combat.HasPoisonConditionSaveAdvantage(player);
        return RollD20Test(player,advantage,disadvantage,ability);
    }
    void SyncArmorEquipment()
    {
        SyncObjectBreakage();
        mageArmor.Observe(true,MageArmorTargetWearing(true),worldRounds);mageArmor.Observe(false,MageArmorTargetWearing(false),worldRounds);
        int dex=EffectivePlayerAbility(1);
        int armor=ArmorFormulaRules.BestBase(playerArmor,dex,EffectivePlayerAbility(2),EffectivePlayerAbility(3),!PlayerFormReplacesStatistics&&classes[10]>0,!PlayerFormReplacesStatistics&&classes[8]>0,PlayerArmorMelded?PlayerBeast.armor:-1,PlayerArmorMelded,AntiActor(0)?0:mageArmor.BaseArmor(true,dex,worldRounds));
        if(SubclassActive(3,2)&&(!playerArmor.WearingArmor||PlayerArmorMelded))
            armor=Math.Max(armor,10+AcidSplash.Modifier(dex)+AcidSplash.Modifier(EffectivePlayerAbility(5)));
        if(Shapechanging)armor=Math.Max(armor,PlayerBeast.armor);
        combat.PlayerEquipmentArmor=armor+playerArmor.ShieldBonus(PlayerArmorTraining,PlayerArmorMelded);
        int monsterBase=MonsterInBeastForm?MonsterBeast.armor:monsterArmor.Custom?combat.MonsterBaseArmorClass:monsterArmor.BaseArmor(EffectiveMonsterAbility(1));
        monsterBase=Math.Max(monsterBase,AntiActor(-1)?0:mageArmor.BaseArmor(false,EffectiveMonsterAbility(1),worldRounds));
        combat.MonsterEquipmentArmor=monsterBase+monsterArmor.ShieldBonus(monsterArmorTraining,MonsterInBeastForm);
        playerWeight.Weight.SetArmorWeight(playerArmor.Weight);monsterWeight.Weight.SetArmorWeight(monsterArmor.Weight);
    }
    void ToggleHeldWeapon()
    {
        if(combat.ConditionIncapacitated(true)||!PlayerTurnAllowed||rolling||spellTargeting||reactionPending||PlayerInBeastForm||combat.PlayerHp<=0||combat.PlayerDead||combat.PlayerParalyzed||combat.PlayerFeignDeath||summonTurns.Active)return;
        bool preparation=page=="deployment"||!map.Locked;
        bool stow=!weaponGrip.Stowed;if(!stow&&!PlayerCanDrawOrdinaryWeapon){dice="双手已占用，请先腾出一只手。";return;}if(!stow&&!carriedWeapons.Carried(selectedWeapon.Name)){dice="武器未携带或已掉落，无法取出。";return;}
        if(!weaponGrip.TrySetStowed(stow,combat.PlayerRound,worldRounds,PayEquipmentAction,preparation)){dice="本回合自由交互已用，且没有可用动作收起／取出武器。";return;}
        if(!preparation)combat.MarkBattleStarted();RefreshShillelagh();
        history.Insert(0,(stow?"收起":"取出")+selectedWeapon.Name+"。每回合一次自由物件交互，额外操作消耗动作；攻击动作还可使用自身的装备操作额度。");
    }
    bool SelectHeldWeapon(Weapon weapon)
    {
        if(combat.ConditionIncapacitated(true)||!PlayerTurnAllowed||combat.PlayerFeignDeath||!carriedWeapons.Carried(weapon.Name))return false;
        if(weapon==selectedWeapon)return true;
        if(combat.BattleStarted&&!weaponGrip.Stowed&&!weaponGrip.TrySetStowed(true,combat.PlayerRound,worldRounds,PayEquipmentAction)){dice="请先收起当前武器：自由交互已用且没有可用动作。";return false;}
        selectedWeapon=weapon;RefreshShillelagh();return true;
    }
}
