using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool CanUseFeature => combat.PlayerCanAct && !spellTargeting && !rolling && panel=="" && page=="battle" && draggingToken<0;
    void SecondWind()
    {
        if(PlayerFormReplacesStatistics || !CanUseFeature || fighter.WindRemaining(classes[0])<=0 || !combat.TryUseBonusAction())return;
        fighter.UseWind();StartCoroutine(HealWithSecondWind(classes[0]));
    }
    IEnumerator HealWithSecondWind(int fighterLevel)
    {
        rolling=true;logScroll=Vector2.zero;
        int value=Random.Range(1,11);
        dice="回气 · 1d10 + 战士等级 "+fighterLevel;
        yield return PresentRoll(10,new[]{value},"回气："+value+" + 战士等级 "+fighterLevel+" = "+(value+fighterLevel)+"，治疗不超过生命上限");
        int rolled=value+fighterLevel,healing=RollHealingAmount(0,rolled,10L+fighterLevel),actual=combat.HealPlayer(healing);
        dice="回气 D10="+value+" + "+fighterLevel+(healing!=rolled?"；希望信标按最大值 "+healing+" 治疗":"")+"，实际恢复 "+actual;
        history.Insert(0,dice+"，生命 "+combat.PlayerHp+" / "+combat.PlayerMaxHp+"。");
        if(fighterLevel>=5){map.GrantTacticalMovement();history.Insert(0,"战术转进：获得独立 "+(map.PlayerSpeed/2)+" 尺移动，本回合使用，不引发借机攻击。");}
        rolling=false;
    }
    void ActionSurge()
    {
        if(PlayerFormReplacesStatistics || !CanUseFeature || !fighter.CanSurge(classes[0]))return;
        fighter.UseSurge();combat.AddSurgeAction();
        dice="动作如潮 · 本回合额外获得 1 个动作";
        history.Insert(0,dice+"，本回合不能再次使用。");logScroll=Vector2.zero;
    }
    void ResetCombat()
    {
        if(rolling || panel!="" || draggingToken>=0)return;
        ResetWish();ClearSpiritActions();
        dustBodies.Clear();dustChoice=null;
        ResetInfluences();
        ResetDispel();
        ResetStoredMagic();
        ResetRaised();ResetClones();ResetSupplies();ResetCrafts();suppers.Clear();feastGrants.Clear();feastGuests.Clear();feastGuests.Add(0);ResetAntimagic();snow=null;approvedRepair=0;snowTarget=0;
        ResetStone();
        ResetWeather();
        ResetStoppedTime();
        ResetGlobes();
        ResetWalls();
        EndWoodland();
        EndSurfaceHazard();
        sunbeamBlind.Clear();vision.ClearLightGroup(SunbeamGroup);ResetMoonlight();
        meteorPoints.Clear();monsterMeteors=null;
        slowedActors.Clear();slowTargets.Clear();
        ResetAnimalShapesLifecycle();EndAlterSelf();alterMode=alterGrowth=0;alterPounds="150";alterAppearance="";alterAppearanceValid=false;alterUseNatural=true;staticEffects.Clear();staticSerial=0;truthZones.Clear();truthSerial=0;swiftShot=swiftChoice=0;sensor=null;EndRadianceStorm();hut=null;hutColor=hutLighting=0;ClearWave();tempest=null;earthquake=null;fixedGlobe=null;gates=null;UnsealOrb();kinesis=null;ClearPalm();EndVine();vineTarget=-1;mazeTarget=-1;steelTargets.Clear();steelChoosing=false;steelLanding=null;steelLandings.Clear();EndPillar();EndElement();elementChoice=0;minorSlot=0;minorPrompt=false;holyChoices.Clear();holyChoices.Add(0);holyTargets.Clear();StopDance();danceTarget=-1;sharedBeast=-1;sharedWilling=false;soughtNature="野兽";ResetSurvey();bodySigns.Clear();itemSigns.Clear();shieldedPlaces.Clear();wardDraft=new WardChoice{Width=1,Height=1,Appearance=1};ClearGuidancePath();pathPlace="";pathFamiliar=false;ResetSiteWards();ClearProhibitions();ClearSanctuaries();ResetForts();ResetPrisons();ResetSoul();ResetGreaterForms();ResetLandscape();ResetBestow();infections.Clear();infectionSerial=0;contagionTarget=-1;contagionAbility=0;mindWards.Clear();mindTarget=0;mindWilling=false;foresight.Clear();foresightChannel=null;foresightTarget=0;foresightWilling=false;ClearFireShield();retaliationOrderPending=false;blindingSmite.Clear();orbBouncePending=false;orbBounceOptions.Clear();EndFlameBlade();EndSpiritualWeapon();EndShiningSmite();searingSmite.Clear();wrathfulSmite.Clear();startStatuses.Clear();searingPromptPending=startStatusOrderPending=false;witchBolt.Clear();regenerateChannel=null;regeneration.Clear();ResetBanishment();ResetBlink();acidArrows.Clear();vampiricTouch.Clear();dragonBreath.Clear();dragonChoice.AimX=-1;fireStormBlocks.Clear();activeFireStorm=null;fireStormMessage="";ResetUndeadFollowers();barrageSelected.Clear();barrageSelected.Add(-1);volleySelected.Clear();volleySelected.Add(-1);iceStorm.Clear();ResetHellishRebuke();EndPassTrace();EndBeaconHope();
        playerSpeciesAbilities.Reset();monsterSpeciesAbilities.Reset();playerSpeciesSpellUses.LongRest();highElfCantripReplacement=false;
        EndFaerieFire();spikeGrowth.Clear();spikeEntries.Clear();grease.Clear();greaseEntries.Clear();EndEntangle();poisonProtection.Clear();
        jumpEffect.Clear();
        EndDuel();duelTarget=-1;EndFriends();friendsHistory.Clear();friendsTarget=-1;sanctuaryEffects.Clear();sanctuaryTarget=0;sanctuaryChoosing=false;sanctuaryOptions.Clear();EndEvilGoodProtection();evilGoodTarget=0;evilGoodWilling=false;EndHypnotic();EndBlackTentacles();ResetAnimatedObjects();EndEnthrall();enthrallTargets.Clear();enthrallTargets.Add(-1);charms.Clear();ResetOrders();minuteCast=null;ResetOracles();ResetLetters();ClearAppearances();ResetImages();ResetWonders();ResetMending();ResetIdentify();ClearServices();ClearPlanarAllies();ResetAwakening();ResetMageHand();ResetPhantoms();forceCarriers.Clear();transportPounds.Clear();nextForce=0;ResetPhantasm();thinkingActors.Clear();thoughtOption=0;thoughtActor=-1;surfaceThought=deepThought="";monsterResistsProbe=true;ResetCommunication();ResetLanguage();interviews.Clear();interviewTarget=-1;mouthPresent=false;nextImageLook="";crownPrompt=false;crownTarget=dominationTarget=-1;mindColumn=mindRow="1";charmTargets.Clear();charmTargets.Add(-1);checkSocial=false;checkSocialTarget=-1;EndCalmEmotions();calmModes.Clear();calmToward.Clear();calmWilling.Clear();EndFearSpell();EndEyebite();fearOrderPending=false;EndHadar();hadarCold=true;EndEnsnaring();ensnaringPromptPending=false;lightningArrowPromptPending=false;lightningArrowSlot=3;ResetCordon();ResetNonPlayerHitDice();prayerTargets.Clear();prayerTargets.Add(0);EndLaughter();laughterTargets.Clear();laughterTargets.Add(-1);EndMoonbeam(true);resistanceSpell.Clear(true);resistanceRolls.Clear();resistanceTarget=resistanceType=0;resistanceWilling=false;EndGustWind();gustChoice.AimX=-1;gustChoice.Offset=-1;gustDirection=-1;stinkingCloud.Clear();EndStinkingCloud();EndGuardians();guardianExclusions.Clear();EndSleetStorm();callLightning.Clear();hailPromptPending=false;hailSlot=1;hailBefore=false;EndAnimalPack();packAppearance=0;elementalWeapon.Clear();elementalObject=elementalEnergy=0;EndAuraVitality();freedomMovement.Clear();freedomTargets.Clear();freedomTargets.Add(0);freedomWilling=false;waterWalk.Clear();waterWalkTargets.Clear();waterWalkTargets.Add(0);waterWalkWilling=false;wardingBond.Clear();bondConcentration.Clear();EndFlamingSphere();heatMetal.Clear();heatObject=0;EndHeroism();heroismTargets.Clear();heroismTargets.Add(0);heroismWilling=false;commandEffect.Clear();commandTargets.Clear();commandTargets.Add(-1);commandActor=int.MaxValue;
        ExitAftermathTurns();EndCloudDaggers();EndWeb();terrainMovementEvent=0;terrainTurn=0;terrainActor=0;ResetTreeStride();greaterTarget=0;greaterChoice=RestorationChoice.Exhaustion;befuddlements.Clear();befuddlementTarget=-1;ResetLifeAura();EndNightmare();killerChoice=-1;weirdTargets.Clear();sunburstBlindness.Clear();sunburstSequence=0;turnConditions.Clear();ClearStarryWisp();feignDeath.Clear();SyncFeignDeath();sensory.Clear();enfeeblement.Clear();
        monsterSpells.Reset();playerResurrectionCaster.Reset();externalResurrectionCaster.Reset();
        rescueCarrier.Reset();map.Remains.Clear();playerWeight.Weight.SetStoredGear(0);monsterWeight.Weight.SetStoredGear(0);playerCorpseLoad.Clear();monsterCorpseLoad.Clear();
        DismissSteed();mountFallPending=false;steedFears.Clear();summonTurns.Reset();summonActing=summonEndRequested=false;
        shillelagh.Clear();EndLightSpell("");EndProduceFlame();EndContinualFlames();ResetDreams();ResetSeclusions();ResetDisarmedGear();equipmentObjects.ResetBattle();ResetInstantSummons();
        weaponGrip.Reset();
        ammunition.Reset();
        mageArmor.Clear();
        playerBreathing.Reset();monsterBreathing.Reset();waterBreathingExpires[0]=waterBreathingExpires[1]=0;selectedWaterBreathingSummons.Clear();
        senses.Clear();hasMonsterLongRest=false;playerCorpse.Clear();monsterCorpse.Clear();revivalWilling=false;mirrorImage.Clear();deathWard.Clear();vision.ClearEffects();agathys.Clear();aidEffects.Clear();timedBuffs.Clear();combat.MonsterSpeedBonus=0;EndConcentration("重置战斗");ClearFiendActions();EndWildShape("重置战斗");druid.LongRest();knownFormReplacement=false;outcomeRecorded=false;stableRecoveryAt=-1;combat.ResetBattle();ResetWeaponInventory();fighter.ResetBattle();actionWeapon=null;BeginDeployment();
        dice="战斗已重置 · 可修改配置";
        history.Insert(0,"—— 重置战斗：双方回满、回合归 1、特性次数与行动额度恢复 ——");
        logScroll=Vector2.zero;
    }
}
