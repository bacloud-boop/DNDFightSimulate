using UnityEngine;
public sealed partial class TrainingGame
{
    readonly TimedSpellBuffs timedBuffs=new TimedSpellBuffs();
    static bool IsTimedBuff(string name)=>name=="Divine Favor"||name=="Magic Weapon"||name=="Longstrider"||name=="Barkskin";
    void SyncTimedBuffs(){RefreshHiding();divineWord.Expire(worldRounds);powerWordStun.RemoveMissing(LaughterAlive);RefreshGustClouds();SyncFeignDeath();SyncWeb();SyncEntangleActors();map.MonsterCrawling=combat.MonsterProne;map.RescueCrawling=rescueCarrier.Prone;SyncArmorEquipment();combat.PlayerUnderwater=map.PlayerAquatic.Submerged;combat.MonsterUnderwater=map.MonsterAquatic.Submerged;map.PlayerCrawling=combat.PlayerProne;combat.MonsterFormSpeed=MonsterBeast==null?(int?)null:MonsterBeast.walk;combat.PlayerArmorFloor=timedBuffs.ArmorFloor(true,worldRounds);combat.MonsterArmorFloor=timedBuffs.ArmorFloor(false,worldRounds);combat.MonsterSpeedBonus=timedBuffs.SpeedBonus(false,worldRounds)-monsterBreathing.SpeedPenalty-MonsterArmorSpeedPenalty;combat.MonsterSpeedBonus-=combat.MonsterUnmodifiedSpeed-SizeLoadSpeed(false,combat.MonsterUnmodifiedSpeed);map.SetPlayerSpeed(TimeSpellSpeed(0,PowerStunSpeedZero(0)||HypnoticSpeedZero(0)||combat.PlayerFeignDeath&&!MovementFreedom(0)||Entangled(true)?0:SizeLoadSpeed(true,Mathf.Max(0,BodyWalkSpeed(0,NaturalPlayerSpeed)+timedBuffs.SpeedBonus(true,worldRounds)-playerBreathing.SpeedPenalty-PlayerArmorSpeedPenalty-(combat.PlayerSlowed?10:0)))));map.PlayerSwimmingSpeed=PlayerSwimSpeed;map.MonsterSwimmingSpeed=MonsterSwimSpeed;map.RescueSwimmingSpeed=MovementFreedom(BattleMap.RescueId)?Mathf.Max(rescueCarrier.SwimSpeed,rescueCarrier.EffectiveSpeed):rescueCarrier.SwimSpeed;}
    void ApplyTimedBuff(DirectSpell spell,bool player,int slot)
    {
        if(spell.Name=="Divine Favor"){timedBuffs.DivineFavor(worldRounds);history.Insert(0,"神恩：武器命中额外1d4光耀，持续1分钟，无需专注。");}
        else if(spell.Name=="Magic Weapon"){timedBuffs.MagicWeapon(selectedWeapon.Name,slot,worldRounds,PlayerWeaponObject(selectedWeapon));history.Insert(0,"魔化武器："+selectedWeapon.Name+" 命中/伤害 +"+timedBuffs.WeaponBonus(selectedWeapon.Name,worldRounds)+"，持续1小时；原先的魔化武器效果结束。");}
        else if(spell.Name=="Barkskin"){timedBuffs.Barkskin(player,worldRounds);history.Insert(0,"树肤术："+(player?"玩家":"木桩")+"的最终AC至少17，持续1小时，无需专注。");}
        else {timedBuffs.Longstrider(player,worldRounds);if(directBothTargets)timedBuffs.Longstrider(!player,worldRounds);history.Insert(0,"大步奔行："+(directBothTargets?"双方":player?"玩家":"木桩")+"速度+10尺，持续1小时，不叠加。");}
        SyncTimedBuffs();dice=spell.Chinese+" · 效果已生效";
    }
}
