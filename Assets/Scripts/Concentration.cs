using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly MindSpikeEffect mindSpike=new MindSpikeEffect();
    string concentrationSpell="";
    int concentrationExpiresRound;
    long concentrationExpiresWorld=-1;
    int holdPersonDc;
    bool resolvingHoldPerson;
    bool IsConcentrating => concentrationSpell!="";
    void EndConcentration(string reason)
    {
        if(!IsConcentrating)return;excavation=null;EndAntimagic();dispelFocus=null;EndWeather();FinishMemory();ClearGuidancePath();EndFocusedCurse();EndFireBead();tracking=default;sensor=null;EndRadianceStorm();ClearWave();tempest=null;earthquake=null;fixedGlobe=null;gates=null;UnsealOrb();kinesis=null;ClearPalm();EndVine();EndPillar();EndElement();EndAntilifeShell();EndAlterSelf();foresightChannel=null;EndDuel();EndFriends();EndEvilGoodProtection();EndHypnotic();EndBlackTentacles();EndAnimatedObjects();RestoreExchange(focusedExchange);EndEnthrall();EndCompulsion();EndDomination();EndCrown();EndCalmEmotions();EndFearSpell();EndEyebite();EndHadar();EndEnsnaring();prayerChannel=null;EndLaughter();resistanceSpell.Clear();EndMoonbeam();EndGustWind();EndStinkingCloud();EndGuardians();EndSleetStorm();callLightning.Clear();EndAnimalPack();elementalWeapon.Clear();EndFlameBlade();EndSpiritualWeapon();EndShiningSmite();regenerateChannel=null;minuteCast=null;ReleaseSuggestion();witchBolt.Clear();EndBanishment();vampiricTouch.Clear();dragonBreath.Clear();CancelAnimateDead();
        EndPassTrace();EndBeaconHope();EndAuraVitality();EndFlamingSphere();heatMetal.Clear();EndHeroism();ClearStoneskin();ClearSleepEffects();EndFaerieFire();EndDancingLights();
        EndCloudDaggers();EndWeb();spikeGrowth.Clear();spikeEntries.Clear();EndEntangle();if(!sizeChange.FromPotion)EndSizeChange();if(!polymorph.Permanent)EndPolymorph();mindSpike.Clear();DismissBestialSpirit();
        enfeeblement.Clear();detectEvilGood.Clear();
        silence.Clear();
        history.Insert(0,concentrationSpell+"专注结束："+reason+"。");
        senses.EndConcentration();expeditiousRetreat=false;vision.EndFog();vision.EndDarkness();concentrationSpell="";concentrationExpiresWorld=-1;checkBuff.Clear();mark.Clear();combat.PlayerBaned=combat.MonsterBaned=false;combat.PlayerBlessed=combat.MonsterBlessed=false;combat.PlayerArmorBonus=combat.MonsterArmorBonus=0;combat.PlayerBladeWard=false;combat.PlayerEnergyResistance=combat.MonsterEnergyResistance=-1;combat.PlayerParalyzed=false;combat.MonsterParalyzed=false;
        holyTargets.Clear();
        ResetLifeAura();
        EndNightmare();
        EndHaste();
        StopDance();
        StopStoneCurse();
        EndWall();
        EndWoodland();
        EndSurfaceHazard();
        EndSlow();
        EndConfusion();
        EndFocusedImage();
        phantasm=null;reading=null;
        vision.ClearLightGroup(SunbeamGroup);ResetMoonlight();
    }
    void RefreshConcentration()
    {
        SettleGreaterDuration();
        TickLandscape();RefreshAntimagic();
        if(weatherControlled&&!ControlOutdoors)EndConcentration("离开户外");
        RefreshMemory();
        RefreshSeclusions();
        RefreshStonePassages();
        if(phantasm!=null&&!BelievesPhantasm(phantasm.Actor))EndConcentration("魅影失效");
        RefreshNightmare();RefreshEnsnaring();RefreshLaughter();RefreshBestialSpirit();RefreshSleepConcentration();
        if(!IsConcentrating||resolvingHoldPerson)return;
        if(dance!=null&&!DanceActive(dance.Actor)){EndConcentration("迷舞失效");return;}
        if(concentrationSpell=="困惑术"&&!System.Linq.Enumerable.Any(confusedBodies.Keys,Confused)){EndConcentration("所有目标均已摆脱困惑术");return;}
        if(concentrationSpell=="缓慢术"&&!System.Linq.Enumerable.Any(slowedActors.Keys,Slowed)){EndConcentration("所有目标均已摆脱缓慢术");return;}
        if(haste.Target.HasValue && !ReferenceEquals(hasteIdentity,FriendsIdentity(haste.Target.Value))){EndConcentration("加速目标离场");return;}
        if(combat.Hp==0)combat.MonsterParalyzed=false;
        if(combat.PlayerHp==0||combat.PlayerDead||combat.PlayerBanished||combat.PlayerParalyzed||combat.PlayerFeignDeath||combat.ConditionIncapacitated(true))EndConcentration("施法者失能或死亡");
        else if((concentrationExpiresWorld>=0&&worldRounds>=concentrationExpiresWorld)||combat.Round>=concentrationExpiresRound)EndConcentration("持续时间结束");
        else if(concentrationSpell=="衰弱射线"&&!enfeeblement.Active(true,worldRounds,combat.Round)&&!enfeeblement.Active(false,worldRounds,combat.Round))EndConcentration("衰弱射线效果已结束");
        else if((concentrationSpell=="人类定身术"||concentrationSpell=="怪物定身术")&&!combat.PlayerParalysisEffect&&!combat.MonsterParalysisEffect)EndConcentration("所有目标均已摆脱效果");
    }
    int PlayerSavingThrowModifier(int ability) => BasePlayerSavingThrowModifier(ability)-(ability==1&&Slowed(0)?2:0);
    int BasePlayerSavingThrowModifier(int ability)
    {
        var animal=CurrentAnimalShapeStats(0);if(animal!=null)return animal.Save(ability);
        if(PlayerPolymorphed)return Shapechanging?Mathf.Max(polymorph.Save(ability),AcidSplash.Modifier(EffectivePlayerAbility(ability))+(classes.SavingThrowProficient(ability)?classes.ProficiencyBonus:0)):polymorph.Save(ability);
        int modifier=AcidSplash.Modifier(EffectivePlayerAbility(ability));
        bool beastProficient=IsWildShaped&&wildForm.saves[ability]>AcidSplash.Modifier(wildForm.abilities[ability]);
        int result=modifier+((classes.SavingThrowProficient(ability)||beastProficient)?classes.ProficiencyBonus:0);
        return beastProficient?Mathf.Max(result,wildForm.saves[ability]):result;
    }
    IEnumerator MaintainConcentration(int damage){yield return DrainResistanceRolls();yield return DrainDamageEffects();yield return MaintainConcentrationCore(damage);if(globeBursts.Count>0)yield return DrainGlobes();}
    IEnumerator MaintainConcentrationCore(int damage)
    {
        if(!IsConcentrating||damage<=0)yield break;
        if(combat.PlayerHp==0||combat.PlayerDead||combat.PlayerBanished||combat.PlayerParalyzed||combat.PlayerFeignDeath||combat.ConditionIncapacitated(true)){EndConcentration("施法者失能或死亡");yield break;}
        var concentrationRoll=RollD20Test(true,ability:2);int dc=ConcentrationRules.DamageSaveDc(damage),value=concentrationRoll.Value,modifier=PlayerSavingThrowModifier(2);
        int staticDie=StaticPenalty(0);
        if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(0,staticDie);}
        dice=concentrationSpell+" · 受伤专注豁免";
        var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(true,false,adjustment);modifier+=adjustment.Value;
        yield return PresentRoll(20,concentrationRoll.Dice,value+" + 体质豁免 "+modifier+" / DC "+dc);
        if(value+modifier<dc)EndConcentration("专注豁免失败");else history.Insert(0,"专注豁免成功，维持"+concentrationSpell+"。");
    }
    IEnumerator RepeatHoldPersonSave()
    {
        if(!combat.MonsterParalysisEffect||(concentrationSpell!="人类定身术"&&concentrationSpell!="怪物定身术")||combat.Hp==0)yield break;
        var d20=RollD20Test(false,ability:3);int value=d20.Value,modifier=MonsterSavingThrowModifier(3);
        dice="木桩回合结束 · "+concentrationSpell+"感知豁免";
        var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(false,false,adjustment);modifier+=adjustment.Value;
        yield return PresentRoll(20,d20.Dice,value+" + "+modifier+" / DC "+holdPersonDc);
        if(value+modifier>=holdPersonDc){combat.MonsterParalyzed=false;history.Insert(0,"木桩通过感知豁免，摆脱麻痹。");RefreshConcentration();}
        else history.Insert(0,MovementFreedom(-1)?"木桩感知豁免失败；定身术仍持续，行动自如暂时抑制麻痹。":"木桩感知豁免失败，继续麻痹。");
    }
    IEnumerator ResolveHoldPerson(DirectSpell spell,bool player,int caster,bool both)
    {
        EndConcentration("开始新的专注法术");
        resolvingHoldPerson=true;concentrationSpell=spell.Chinese;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;
        holdPersonDc=8+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);
        bool[] targets={both||!player,both||player};
        for(int i=0;i<2;i++)if(targets[i]){
            bool targetPlayer=i==1;
            if(!targetPlayer&&(!spell.AllowsCreatureType(MagicalType(-1))||combat.Hp==0))continue;
            if(targetPlayer&&combat.PlayerDead)continue;
            string target=targetPlayer?"玩家":"木桩";
            if(MovementFreedom(targetPlayer?0:-1)){history.Insert(0,target+"受到行动自如保护，定身术不能造成麻痹。");continue;}
            var d20=RollD20Test(targetPlayer,advantage:PowerBenefits(targetPlayer?0:-1)||PurityBenefits(targetPlayer?0:-1),ability:3);int value=d20.Value,modifier=targetPlayer?PlayerSavingThrowModifier(3):MonsterSavingThrowModifier(3);
            dice=spell.Chinese+" · "+target+"感知豁免";
            var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(targetPlayer,false,adjustment);modifier+=adjustment.Value;
            yield return PresentRoll(20,d20.Dice,value+" + "+modifier+" / DC "+holdPersonDc);
            if(value+modifier<holdPersonDc){if(targetPlayer){combat.PlayerParalyzed=true;EndWildShape("麻痹导致失能");}else combat.MonsterParalyzed=true;history.Insert(0,target+"豁免失败，陷入麻痹。");}
            else history.Insert(0,target+"豁免成功，未受定身影响。");
        }
        resolvingHoldPerson=false;RefreshConcentration();
    }
}
