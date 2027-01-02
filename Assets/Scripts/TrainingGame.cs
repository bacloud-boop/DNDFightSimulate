using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame : MonoBehaviour
{
    readonly CombatState combat = new CombatState();
    readonly List<string> history = new List<string>();
    string page = "home", dice = "D10 · 待投掷";
    Weapon selectedWeapon = Weapon.Available[0];
    bool rolling;
    readonly FighterFeatures fighter = new FighterFeatures();
    Weapon actionWeapon;
    readonly HashSet<Weapon> lightAttacksThisTurn=new HashSet<Weapon>();
    bool CanLightBonusAttack => !PlayerInBeastForm && selectedWeapon.HasLight && System.Linq.Enumerable.Any(lightAttacksThisTurn,w=>w!=selectedWeapon);
    string panel="";
    readonly MonsterDamage monster = new MonsterDamage();
    readonly int[] damageTypeInputs=new int[6];
    readonly string[] damageInputs = {"0","0","0","0","0","0"};
    string inputError="";
    readonly PlayerAttributes attributes = new PlayerAttributes();
    readonly string[] attributeInputs = {"10","10","10","10","10","10"};
    string attributeError="";
    readonly PlayerAttributes monsterAttributes = new PlayerAttributes();
    bool projectileDraft=true;
    bool monsterHeldWeaponDraft;string monsterWeaponWeightInput="16";
    readonly CreatureProfile monsterProfile=new CreatureProfile();
    int monsterChallengeDraft;
    int monsterTypeDraft=9,monsterSizeDraft=2,monsterAttackKindDraft,monsterAttackNatureDraft;
    readonly string[] monsterAttributeInputs = {"10","10","10","10","10","10"};
    string monsterSpeedInput="30";
    string monsterHpInput="1000", monsterArmorInput="10", monsterProficiencyInput="0", monsterRangeInput="5", monsterAttributeError="";
    readonly PlayerClasses classes = new PlayerClasses();
    readonly string[] classInputs = CreateClassInputs();
    static string[] CreateClassInputs(){var values=new string[PlayerClasses.Names.Length];for(int i=0;i<values.Length;i++)values[i]=i==0?"1":"0";return values;}
    Vector2 classScroll;
    Vector2 weaponScroll;
    int selectedClass;
    string classError="";
    float musicVolume, sfxVolume;
    AudioSource music, sfx;
    AudioClip rollClip;
    Font font;
    GUIStyle title, heading, label, button;

    void Awake()
    {
        map.PrisonLock=PrisonRooted;map.PlaneEntryAllowed=(actor,scene)=>!PrisonClosed(actor,scene)&&divineWord.CanEnter(actor,scene,worldRounds);InitializeAntilifeShell();InitializeAlterSelf();InitializeAnimalRemainsRecovery();InitializeShapeCarrying();combat.MonsterDamaged=()=>{if(combat.MonsterSleepStage>0)WakeSleepMonster();};InitializeLaughter();InitializeResistance();InitializeGustWind();InitializeStinkingCloud();InitializeGuardians();InitializeGrease();map.MovementObserved+=ObserveInscriptionMove;combat.ConditionDamageReceived+=(player,amount)=>{if(player&&amount>0)ObserveContingency(true);};map.MovementObserved+=ObserveSurveyMovement;map.MovementObserved+=ObserveHandRange;map.MovementObserved+=DiskMovement;map.OnFloatingPlatform=id=>PlatformOf(id)!=null;map.MovementObserved+=RecordPlantTravel;map.MovementObserved+=ObservePanicEscape;map.MovementObserved+=ObserveHidingMovement;InitializeEntangle();InitializeDeathWard();InitializeInvisibilityEvents();InitializeSilence();InitializePoisonProtection();InitializeDevotion();
        map.MovementObserved+=ObserveOrb;map.MovementObserved+=ObserveGate;map.PermitGateStep=GateStepAllowed;
        combat.IsolatedDamage=(p,s)=>OrbBlocksDamage(p?0:-1,s);
        map.VoluntaryMovement=(id,cell)=>!InOrb(id)&&!PhantomRiding(id)&&PlatformOf(id)==null&&!DreamingMessenger(id)&&(!Feigning(id)||MovementFreedom(id))&&(!combat.Aftermath||CommandMoving(id)||(id==0?PlayerTurnAllowed:id==BattleMap.RescueId&&RescueTurnAllowed))&&FearAllowsMovement(id,cell)&&DuelMoveAllowed(id,cell);map.EnemyEligible=MonsterLocatedEnemy;InitializeCreatureTransit();InitializeWeb();InitializeSurfaceHazards();map.MovementObserved+=ObserveWoodlandMovement;map.SummonAdded+=unit=>QueueWoodlandEnd(unit.Id);InitializeWardingBond();combat.DamageReceived=(p,s,n)=>{QueueHellishDamage(p,s,n);QueueMoonlight(p,s,n);NoteSanctuaryDamage(s,n,p?0:-1);NoteCharmDamage(p?0:-1,s,n);};InitializeWaterWalk();InitializeFreedomMovement();map.ContainmentEnded=ReleaseContainedWeapons;
        combat.ExtraParalysis=player=>turnConditions.Has(player?0:-1,2,worldRounds);
        combat.ExtraConditionRemoval=(player,condition,now)=>EndAuxiliaryCondition(player?0:-1,condition,now);
        InitializeHaste();
        InitializeWalls();
        InitializeLifeAura();
        combat.MonsterReducedToZero=DarkOnesBlessing;
        combat.MagicBlocked=()=>AntiActor(0)||Befuddled(0);
        Application.targetFrameRate = 60;
        font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei", "SimHei", "Arial"}, 24);
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", .35f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("SfxVolume", .65f));
        music = gameObject.AddComponent<AudioSource>(); sfx = gameObject.AddComponent<AudioSource>();
        music.loop = true; music.volume = musicVolume; sfx.volume = sfxVolume;
        music.clip = MakeMusic(); rollClip = Tone(420, .09f); music.Play();
        InitializePresentation();
    }
    AudioClip Tone(float frequency, float seconds)
    {
        int count = (int)(44100 * seconds); float[] data = new float[count];
        for(int i=0;i<count;i++) data[i] = Mathf.Sin(2*Mathf.PI*frequency*i/44100f)*.22f*(1f-i/(float)count);
        var clip = AudioClip.Create("Dice",count,1,44100,false); clip.SetData(data,0); return clip;
    }
    AudioClip MakeMusic()
    {
        float[] notes = {130.81f,164.81f,196f,164.81f,146.83f,174.61f,220f,174.61f};
        int step = 28665; float[] data = new float[step*notes.Length];
        for(int n=0;n<notes.Length;n++) for(int i=0;i<step;i++)
            data[n*step+i] = Mathf.Sin(2*Mathf.PI*notes[n]*i/44100f)*.12f*Mathf.Sin(Mathf.PI*i/step);
        var clip = AudioClip.Create("Training Theme",data.Length,1,44100,false); clip.SetData(data,0); return clip;
    }
    void SaveVolume() { music.volume=musicVolume; sfx.volume=sfxVolume; PlayerPrefs.SetFloat("MusicVolume",musicVolume); PlayerPrefs.SetFloat("SfxVolume",sfxVolume); PlayerPrefs.Save(); }
    void PlayRoll() { sfx.pitch=Random.Range(.7f,1.5f); sfx.PlayOneShot(rollClip); }
    public void Attack()
    {
        if(!combat.PlayerCanAct || spellTargeting || rolling || panel!="" || page!="battle" || draggingToken>=0)return;
        if(WallAttackBlocked(0,-1)){dice="实体墙阻挡攻击。";return;}
        if(AlterAttackSelected){AlterNaturalAttack();return;}
        if(PlayerInBeastForm){NaturalAttack();return;}
        Weapon weapon=fighter.AttacksRemaining>0?actionWeapon:selectedWeapon;
        if(WeaponHandError(weapon)!=""){dice=WeaponHandError(weapon);return;}
        if(!CheckWeaponRange(weapon))return;
        if(fighter.AttacksRemaining==0) {
            if(!combat.TryUseAction())return;
            alterAttackAction=false;actionWeapon=selectedWeapon;fighter.BeginAttackAction(classes[0]);BeginSacredWeapon(actionWeapon);
        }
        fighter.ConsumeAttack();
        weaponGrip.BeginAttack(combat.PlayerRound,worldRounds);
        if(actionWeapon.HasLight)lightAttacksThisTurn.Add(actionWeapon);
        bool advantage=false;
        StartCoroutine(Roll(actionWeapon,actionWeapon.AttackModifier(attributes),classes.ProficiencyBonus,actionWeapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",advantage));
    }
    public void BonusAttack()
    {
        if(!combat.PlayerCanAct || spellTargeting || rolling || panel!="" || page!="battle" || draggingToken>=0 || !CanLightBonusAttack)return;
        if(WeaponHandError(selectedWeapon)!=""){dice=WeaponHandError(selectedWeapon);return;}
        if(!combat.BonusActionAvailable||!CheckWeaponRange(selectedWeapon))return;
        if(weaponGrip.Stowed&&!weaponGrip.TrySetStowed(false,combat.PlayerRound,worldRounds,PayEquipmentAction)){dice="请先取出武器：没有可用交互或动作。";return;}
        if(!combat.TryUseBonusAction())return;
        Weapon weapon=selectedWeapon;
        bool advantage=false;
        StartCoroutine(Roll(weapon,weapon.AttackModifier(attributes),classes.ProficiencyBonus,weapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",advantage,"轻型附赠攻击"));
    }
    bool CheckWeaponRange(Weapon weapon)
    {
        if(CharmBlocksHarm(0,-1)){dice=CharmTargetError;return false;}
        if(WallAttackBlocked(0,-1)){dice="实体墙阻挡攻击。";return false;}
        if(weapon.CanReach(map.DistanceFeet))return true;
        dice="无法进行攻击：目标距离 "+map.DistanceFeet+" 尺，"+weapon.Name+"射程 "+weapon.RangeText+"。";
        return false;
    }
    IEnumerator Roll(Weapon attackWeapon, int abilityModifier, int proficiencyBonus, string abilityLabel, bool advantage, string attackKind="动作攻击", bool opportunity=false,bool trueStrike=false,bool radiantWeapon=false,GateShot gateShot=null)
    {
        rolling=true;logScroll=Vector2.zero;
        int attackRange=gateShot?.Range??map.DistanceFeet;
        if(gateShot!=null&&!GateShotHasTarget(gateShot)){yield return MissEmptyGate(attackWeapon);yield break;}
        var sanctuary=new SanctuaryPlan(-1,"本次攻击");yield return PrepareSanctuary(0,sanctuary,int.MaxValue,primary:true,redirect:false);if(!sanctuary.Accepted){rolling=false;yield break;}
        bool shillelaghAttack=shillelagh.Applies(attackWeapon.Name,worldRounds);
        if(!ammunition.Fire(attackWeapon.Name,PlayerReloadHandFree)){dice="无法攻击：缺少装填所需的空手。";rolling=false;yield break;}
        bool forceWeapon=shillelaghAttack&&shillelaghForce;
        if(shillelaghAttack&&!trueStrike&&shillelaghUseCasting){abilityModifier=AcidSplash.Modifier(attributes[shillelagh.Ability]);abilityLabel=PlayerAttributes.Names[shillelagh.Ability]+"修正（橡棍术）";}
        int sacredBonus=SacredBonus(attackWeapon);
        proficiencyBonus+=PlayerAquaticD20Penalty+sacredBonus;
        if(sacredBonus>0)history.Insert(0,"神圣武器 · 本次命中检定 +"+sacredBonus+"。");
        int attackObject=PlayerWeaponObject(attackWeapon),elementalBonus=elementalWeapon.AttackBonus(attackObject,worldRounds);
        int magicBonus=timedBuffs.MagicObjectBonus(attackObject,worldRounds),blessing=combat.PlayerBlessed?Random.Range(1,5):0;int bane=combat.PlayerBaned?Random.Range(1,5):0;proficiencyBonus+=magicBonus+elementalBonus+blessing-bane;
        bool windMiss=gateShot!=null?gateShot.Deflected:!attackWeapon.IsMelee&&WallAttackBlocked(0,-1,wind:true);
        bool underwaterMiss=UnderwaterCombatRules.AutoMiss(map.PlayerAquatic.Submerged,true,attackWeapon.IsMelee,opportunity?(opportunitySenseDistance??attackRange):attackRange,attackWeapon.ReachFeet);
        int targetArmor=gateShot==null?AttackArmor(true,false):combat.MonsterArmorClass+map.CreatureCoverFromPoint(gateShot.Exit,-1,2);
        if(gateShot==null)LogAttackCover(true,false);
        advantage=fighter.ConsumeAdvantage(classes[0])||advantage;advantage=Entangled(false)|combat.ConsumeGuidingLight(false)||FaerieAdvantage(-1,PlayerSeesMonster)||advantage||!MonsterSeesPlayer||combat.MonsterHelpless||(combat.MonsterProne&&attackRange<=5);
        bool disadvantage=gateShot!=null||EvilGoodAttackPenalty(0,-1)||MonsterDodgeAgainst(0)||ArmorD20Disadvantage(true,trueStrike||shillelaghAttack&&shillelaghUseCasting?-1:attackWeapon.UsesDexterity(attributes)?1:0)||PlayerUnderwaterWeaponDisadvantage(attackWeapon)||!PlayerSeesMonster||(!attackWeapon.IsMelee&&combat.MonsterCanAct&&MonsterSeesPlayer&&map.DistanceFeet<=5)||(!opportunity && attackWeapon.HasRangeDisadvantage(attackRange))||(combat.MonsterProne&&attackRange>5);
        disadvantage=ResurrectionD20Disadvantage(true)|MentalDisadvantage(true)|Entangled(true)|RayAttackDisadvantage(true,trueStrike?-1:shillelaghAttack&&shillelaghUseCasting?shillelagh.Ability:attackWeapon.UsesDexterity(attributes)?1:0)||combat.PlayerPoisoned||combat.PlayerProne||disadvantage;
        advantage|=Foresight(0);// Presence, not source count, determines advantage/disadvantage. Both cancel.
        bool rollHigh=advantage&&!disadvantage,rollLow=disadvantage&&!advantage;
        bool twoDice=rollHigh||rollLow;
        NoteSanctuaryAttack(0,-1);int firstHit=Random.Range(1,21),secondHit=twoDice?Random.Range(1,21):0;
        int hitRoll=rollHigh?Mathf.Max(firstHit,secondHit):rollLow?Mathf.Min(firstHit,secondHit):firstHit;
        int staticDie=StaticPenalty(0);
        if(staticDie>0){proficiencyBonus-=staticDie;yield return ShowStaticPenalty(0,staticDie);}
        BreakOrdinaryInvisibility(true,"进行攻击检定");
        string rollMode=rollHigh?"优势 2d20 取高":rollLow?"劣势 2d20 取低":advantage&&disadvantage?"优势劣势抵消 · 单骰":"单骰";
        dice="玩家命中判定 · "+rollMode;
        yield return PresentRoll(20,twoDice?new[]{firstHit,secondHit}:new[]{firstHit},"采用 "+hitRoll+" + 熟练/魔法/复活 "+proficiencyBonus+" + 属性 "+abilityModifier+" = "+(hitRoll+proficiencyBonus+abilityModifier)+" / 护甲 "+targetArmor+(windMiss?"，风墙弹开投射物，自动未命中":underwaterMiss?"，水下超过通常射程，必定未命中":hitRoll>=CriticalThreshold?"，暴击":hitRoll==1?"，必失":hitRoll+proficiencyBonus+abilityModifier>=targetArmor?"，命中":"，未命中"));
        if(blessing>0)yield return PresentRoll(4,new[]{blessing},"祝福术：本次武器攻击 +"+blessing);
        if(bane>0)yield return PresentRoll(4,new[]{bane},"灾祸术：本次武器攻击 -"+bane);
        int hitTotal=hitRoll+proficiencyBonus+abilityModifier;
        string hitDetails=attackKind+" · "+rollMode+(twoDice?" ["+firstHit+", "+secondHit+"]":"")+" D20="+hitRoll+"，熟练/魔法/复活 "+proficiencyBonus+"，"+abilityLabel+" "+abilityModifier+"，命中总值 "+hitTotal+" / 目标护甲 "+targetArmor;
        bool critical=hitRoll>=CriticalThreshold;
        bool weaponHit=!windMiss&&!underwaterMiss&&hitRoll!=1&&(critical||hitTotal>=targetArmor);
        if(!weaponHit)fighter.RecordMiss(classes[0]);
        critical=weaponHit&&(critical||((combat.MonsterHelpless)&&attackRange<=5));
        var lightningArrow=new LightningArrowHit();
        if(!attackWeapon.IsMelee)yield return OfferLightningArrow(-1,weaponHit,critical,lightningArrow);
        if(lightningArrow.Replaced){history.Insert(0,hitDetails+"，此次攻击的原伤害与附带效果已由闪电箭矢替换。");rolling=false;yield break;}
        if(!weaponHit) {
            dice=hitDetails+(windMiss?"，风墙弹开投射物，自动未命中":underwaterMiss?"，水下超过通常射程，自动未命中":"，未命中")+"，伤害 0";
            if(!windMiss&&!underwaterMiss&&!shillelaghAttack&&!trueStrike&&elementalBonus==0)
                CaptureWeaponAttack(attackWeapon,hitRoll,hitTotal,targetArmor,combat.Hp,0,
                    attackWeapon.FixedDamage+magicBonus+(attackWeapon.DiceCount==0?0:attackKind=="轻型附赠攻击"?Mathf.Min(0,abilityModifier):abilityModifier));
            history.Insert(0,attackWeapon.Name+" "+dice);
            rolling=false; yield break;
        }
        string hitLabel=critical?"暴击（伤害骰数量翻倍）":"命中";
        dice=hitDetails+"，"+hitLabel;
        yield return new WaitForSecondsRealtime(fastAnimation?.15f:.5f);
        if(sacredBonus>0)yield return ChooseSacredDamage();
        bool radiantHit=trueStrike&&radiantWeapon||sacredBonus>0&&sacredChoice==2;
        int weaponDamageType=DamageTypes.Index(radiantHit?"光耀":forceWeapon?"力场":attackWeapon.DamageType);
        var ensnaringHit=new EnsnaringHit();yield return OfferEnsnaringStrike(-1,ensnaringHit);
        var hailHit=new HailHit();if(!attackWeapon.IsMelee)yield return OfferHailThorns(-1,hailHit);
        var searingHit=new SmiteHitResult();if(attackWeapon.IsMelee)yield return OfferSearingSmite(-1,critical,searingHit);
        int damageModifier=attackWeapon.DiceCount==0&&!trueStrike?0:attackKind=="轻型附赠攻击"?Mathf.Min(0,abilityModifier):abilityModifier;
        int damageSides=shillelaghAttack?ShillelaghEffect.Sides(classes.TotalLevel):attackWeapon.DiceSides;
        int damageCount=shillelaghAttack?ShillelaghEffect.Count(classes.TotalLevel,critical):attackWeapon.DiceCount*(critical?2:1);
        int[] damageRolls=new int[damageCount];for(int i=0;i<damageCount;i++)damageRolls[i]=Random.Range(1,damageSides+1);
        if(damageRolls.Length>0) {
            dice=hitLabel+" · 投掷 "+damageRolls.Length+"d"+damageSides;
            yield return PresentRoll(damageSides,damageRolls,"骰值 + 固定 "+attackWeapon.FixedDamage+" + 属性 "+damageModifier+" + 魔法 "+magicBonus+"，伤害 "+Mathf.Max(0,System.Linq.Enumerable.Sum(damageRolls)+attackWeapon.FixedDamage+damageModifier+magicBonus));
        }
        int result=System.Linq.Enumerable.Sum(damageRolls)+attackWeapon.FixedDamage+magicBonus;
        string damageDice=damageRolls.Length==0?"固定伤害 "+attackWeapon.FixedDamage:damageRolls.Length+"d"+damageSides+"="+string.Join("+",damageRolls)+(attackWeapon.FixedDamage!=0?"，固定加值 "+attackWeapon.FixedDamage:"");
        int[] weaponDamageByType=new int[DamageTypes.Names.Length];weaponDamageByType[weaponDamageType]=Mathf.Max(0,result+damageModifier);
        var sizedWeapon=new RayDamage();var rawWeapon=new long[weaponDamageByType.Length];for(int i=0;i<rawWeapon.Length;i++)rawWeapon[i]=weaponDamageByType[i];
        rawWeapon[5]+=searingHit.Fire;rawWeapon[11]+=searingHit.Radiant;rawWeapon[12]+=searingHit.Thunder;rawWeapon[8]+=searingHit.Necrotic;rawWeapon[10]+=searingHit.Psychic;rawWeapon[6]+=searingHit.Force;
        yield return ApplySizeWeaponDamage(true,rawWeapon,weaponDamageType,critical,sizedWeapon);
        for(int i=0;i<weaponDamageByType.Length;i++)weaponDamageByType[i]=(int)sizedWeapon.Raw[i];
        if(trueStrike){int count=(AcidSplash.DiceCount(classes.TotalLevel)-1)*(critical?2:1);if(count>0){int[] extra=new int[count];int radiant=0;for(int i=0;i<count;i++){extra[i]=Random.Range(1,7);radiant+=extra[i];}yield return PresentRoll(6,extra,"克敌机先强化：额外 "+radiant+" 光耀");weaponDamageByType[DamageTypes.Index("光耀")]+=radiant;}}
        int[] favor=null;
        if(timedBuffs.DivineActive(worldRounds)){favor=new int[critical?2:1];int radiant=0;for(int i=0;i<favor.Length;i++){favor[i]=Random.Range(1,5);radiant+=favor[i];}yield return PresentRoll(4,favor,"神恩额外 "+radiant+" 光耀伤害");weaponDamageByType[DamageTypes.Index("光耀")]+=radiant;history.Insert(0,"神恩：额外"+radiant+"光耀伤害。");}
        if(elementalBonus>0)history.Insert(0,"元素武器：本次攻击检定＋"+elementalBonus+"，额外能量骰见投骰记录。");
        if(magicBonus>0)history.Insert(0,"魔化武器：本次命中与伤害 +"+magicBonus+"（固定加值不因暴击翻倍）。");
        var markDamage=new ExtraMarkDamage();yield return RollMarkDamage(false,critical,markDamage);
        var rawPacket=new long[DamageTypes.Names.Length];for(int i=0;i<rawPacket.Length;i++)rawPacket[i]=weaponDamageByType[i];if(markDamage.Raw>0)rawPacket[mark.DamageType]+=markDamage.Raw;
        var slayer=new SlayerHit();
        yield return RollSlayerDamage(critical,weaponDamageType,rawPacket,slayer);
        yield return AddEnchantedWeaponDamage(attackObject,-1,critical,rawPacket,false);
        yield return AddCrusaderMantleDamage(0,critical,rawPacket);
        if(attackWeapon.IsMelee)yield return AddMoonlightDamage(critical,rawPacket);
        yield return AddMinorDamage(-1,critical,rawPacket);
        var reduced=new RayDamage();yield return ReduceRayPacket(true,rawPacket,elementalBonus>0||CrusaderMantleBenefits(0)||damageRolls.Length>0||searingHit.Fire>0||searingHit.Radiant>0||searingHit.Thunder>0||searingHit.Necrotic>0||searingHit.Psychic>0||searingHit.Force>0||sizeChange.Applies(true)&&sizeChange.Delta>0||trueStrike&&classes.TotalLevel>=5||timedBuffs.DivineActive(worldRounds)||MinorCanHit(-1)||markDamage.Rolled||slayer.Dice!=null,attackWeapon.Name,reduced);
        int damage=0;
        long[] weaponTypes=null;
        string modifierText=(damageModifier>=0?"+":"")+damageModifier;
        outcomeDeferDepth++;try{
        if(ensnaringHit.Before)yield return ResolveEnsnaringHit(ensnaringHit);
        if(hailHit.Before)yield return ResolveHailThorns(hailHit);
        searingHit.HpBefore=combat.Hp;
        if(combat.Hp>0){damage=combat.AdjustIncomingDamagePacket(false,WithCurseDamage(-1,reduced.Raw,critical));weaponTypes=combat.CaptureAdjustedDamage(false);combat.ApplyDamage(damage,resolvedTypes:weaponTypes);}else damage=0;
        searingHit.HpAfter=combat.Hp;
        if(!trueStrike&&!shillelaghAttack&&!forceWeapon&&!ensnaringHit.Cast&&hailHit.Slot==0&&elementalBonus==0&&
            searingHit.Fire==0&&searingHit.Radiant==0&&searingHit.Thunder==0&&searingHit.Necrotic==0&&searingHit.Psychic==0&&searingHit.Force==0)
            CaptureWeaponAttack(attackWeapon,hitRoll,hitTotal,targetArmor,searingHit.HpBefore,damage,
                attackWeapon.FixedDamage+magicBonus+damageModifier,critical,damageRolls,favor,markDamage.Dice,slayer.Dice,weaponDamageType);
        if(!hailHit.Before)yield return ResolveHailThorns(hailHit);
        if(!ensnaringHit.Before)yield return ResolveEnsnaringHit(ensnaringHit);
        dice=hitLabel+" · "+damageDice+"，"+abilityLabel+" "+modifierText+"，伤害 "+damage;
        history.Insert(0,hitDetails+" "+hitLabel+"；"+attackWeapon.Name+" "+damageDice+"，"+abilityLabel+" "+modifierText+"，本次伤害 "+damage+"。");
        ApplyBlindingSmiteHit(-1,searingHit);BeginShiningSmite(-1,searingHit);
        yield return ResolveThunderousSmiteHit(-1,searingHit);
        yield return ResolveWrathfulSmiteHit(-1,searingHit);
        yield return ResolveStaggeringSmiteHit(-1,searingHit);
        yield return ResolveBanishingSmiteHit(-1,searingHit);
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
        rolling=false;
    }
    void EndCombatRound()
    {
        if(!combat.Aftermath&&!combat.BattleFinished && !spellTargeting && !rolling && panel=="" && page=="battle" && draggingToken<0) {
            combat.MarkBattleStarted();
            FinishWaterBreathingTurn(true);if(combat.PlayerDead)return;
            ApplySharedTurnEnd(0);combat.ExpirePlayerTurnEffects();
            history.Insert(0,"结束第 "+combat.Round+" 回合：跳过剩余动作 "+combat.ActionsRemaining+"、附赠动作 "+(combat.BonusActionAvailable?1:0)+"。");
            StartCoroutine(EndPlayerTurnWithSensorySaves());
        }
    }
    IEnumerator Counterattack(bool endTurn=true,bool priorityAction=false,bool sanctuaryChecked=false)
    {
        rolling=true;
        if(combat.PlayerDead){rolling=false;yield break;}
        if(combat.Hp==0){if(endTurn){worldRounds++;yield return AdvanceGlobes();if(alliesById.Count!=0)yield return RefreshPlanarAllies();yield return RepeatBefuddlementSaves();RefreshAidEffects();RefreshConcentration();RefreshWildShape();SyncTimedBuffs();FinishWaterBreathingTurn(false);yield return RepeatSensorySaves(false);combat.FinishMonsterTurnEffects();EndPhantomRideTurn(-1);if(blinkTrip!=null)yield return ReturnFromBlink();combat.EndRound();fighter.EndRound();lightAttacksThisTurn.Clear();map.RefreshMovement();RefreshConcentration();yield return PlayerDeathSave();}rolling=false;yield break;}
        if(endTurn) {
            worldRounds++;yield return AdvanceGlobes();if(alliesById.Count!=0)yield return RefreshPlanarAllies();
            if(combat.Hp==0||combat.PlayerDead){CheckBattleOutcome();rolling=false;yield break;}
            yield return RepeatBefuddlementSaves();RefreshAidEffects();RefreshConcentration();RefreshWildShape();SyncTimedBuffs();yield return FinishPendingRegenerate();yield return FinishMinuteCasting();yield return FinishPendingForesight();yield return FinishPendingPrayer();FinishSensor();if(ScryDue)yield return FinishScry();if(combat.MonsterDeparted){CheckBattleOutcome();rolling=false;yield break;}shortRestReady=false;combat.StartMonsterTurn();map.StartMonsterMovementTurn(combat.MonsterSpeed);if(!ReturningObject(-1)&&!OccupiedSoul(-1)){DiskMonsterTurn();PhantomMonsterTurn();MonsterOrbInteraction();RecoverLooseMonsterGear();}if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            if(ReturningObject(-1)||OccupiedSoul(-1)){yield return FinishMonsterSpellTurn();yield break;}
            var commandTurn=new CommandResolution();yield return FollowCommand(-1,commandTurn);if(commandTurn.Consumed){yield return FinishMonsterSpellTurn();yield break;}
            if(InOrb(-1)&&combat.MonsterCanAct){
                yield return MonsterOrbTurn();yield return FinishMonsterSpellTurn();yield break;
            }
            if(VineHeld(-1)&&combat.MonsterCanAct&&combat.MonsterActionAvailable)
            {
                yield return EscapeVine(-1,VineSkill(-1,0)>=VineSkill(-1,1)?0:1);
                if(!VineHeld(-1))yield return ChasePlayer();
                yield return FinishMonsterSpellTurn();
                yield break;
            }
            if(InMaze(-1)&&combat.MonsterCanAct&&combat.MonsterActionAvailable)
            {
                yield return StudyMaze(-1);
                if(!InMaze(-1))yield return ChasePlayer();
                yield return FinishMonsterSpellTurn();
                yield break;
            }
            if(DancePenalty(-1)&&combat.MonsterCanAct&&combat.MonsterActionAvailable)
            {
                yield return EscapeDance(-1);
                if(!DanceActive(-1)) yield return ChasePlayer();
                yield return FinishMonsterSpellTurn();
                yield break;
            }
            RefreshHiding();
            if(map.NearestEnemyInReach(!combat.PlayerDead,int.MaxValue)<0){if(HasHiddenMonsterEnemy()){yield return MonsterSearchHidden();yield return RunHasteMonster();}else {CalmMonsterDodge();history.Insert(0,"木桩没有可攻击的敌对目标，结束主动行动。");}yield return FinishMonsterSpellTurn();yield break;}
            if(CanEscapeRestraint(-1)&&combat.MonsterCanAct&&combat.MonsterActionAvailable){
                if(BindingIce(-1)!=null)yield return BreakIce(-1);else yield return EscapeMonsterEntangle();
                if(!Entangled(false)){yield return FollowFear(-1);if(combat.MonsterProne&&combat.MonsterSpeed>0){combat.MonsterProne=false;map.SpendMonsterMovement(combat.MonsterSpeed/2);}yield return ChasePlayer();}
                yield return FinishMonsterSpellTurn();yield break;
            }
            if(combat.MonsterProne&&combat.MonsterCanAct&&combat.MonsterSpeed>0){combat.MonsterProne=false;map.SpendMonsterMovement(combat.MonsterSpeed/2);history.Insert(0,"木桩消耗"+(combat.MonsterSpeed/2)+"尺移动力起身。");}
            if(combat.MonsterBanished){yield return ChasePlayer(MonsterAttackReach,false);yield return FinishMonsterSpellTurn();yield break;}
            if(monsterResistsProbe&&CanResistProbe(-1))yield return ResistThoughtProbe(-1);
            if(investigateLooks)yield return MonsterExamineLook();
            yield return RunMonsterPriorityTurn();yield return RunHasteMonster();yield return FinishMonsterSpellTurn();yield break;
        }
        if(!sanctuaryChecked){var wardCheck=new SanctuaryPlan(0,"本次攻击");yield return PrepareSanctuary(-1,wardCheck,int.MaxValue,primary:true,redirect:false);if(!wardCheck.Accepted){rolling=false;yield break;}}
        if(!MonsterShellAttackAllowed(0,monsterOpportunityTarget)){history.Insert(0,"生命之壳阻止木桩伸过壳面攻击。");if(endTurn)yield return FinishMonsterSpellTurn();else rolling=false;yield break;}
        if(MonsterMeleeAttack)
        {
            yield return PrismReach(-1,0);
            if(!combat.MonsterCanAct){if(endTurn)yield return FinishMonsterSpellTurn();else rolling=false;yield break;}
        }
        mirrorIntercepted=false;int attackDistance=opportunitySenseDistance??map.DistanceFeet;int firstHit=Random.Range(1,21);
        bool monsterAdvantage=Entangled(true)|combat.ConsumeGuidingLight(true)|(MonsterInBeastForm&&CurrentMonsterNaturalAttack.HasWoundedPreyAdvantage(combat.PlayerHp,combat.PlayerMaxHp))||FaerieAdvantage(0,MonsterSeesPlayer,-1)||!PlayerSeesMonster||combat.PlayerHelpless||(combat.PlayerProne&&attackDistance<=5),monsterDisadvantage=EvilGoodAttackPenalty(-1,0)||MentalDisadvantage(false)||Entangled(false)|RayAttackDisadvantage(false,MonsterCustomAttackAbility)||MonsterArmorAttackDisadvantage||MonsterUnderwaterDisadvantage()||combat.MonsterPoisoned||BlurDisadvantage(false,true)||!MonsterSeesPlayer||combat.MonsterProne||(combat.PlayerProne&&attackDistance>5)||(!MonsterMeleeAttack&&combat.PlayerCanAct&&PlayerSeesMonster&&attackDistance<=5);
        monsterDisadvantage|=HunterAttackPenalty(-1,!endTurn&&!priorityAction);
        NoteSanctuaryAttack(-1,0);monsterAdvantage|=Foresight(-1);int secondHit=monsterAdvantage!=monsterDisadvantage?Random.Range(1,21):0;
        int hitRoll=secondHit>0?(monsterAdvantage?Mathf.Max(firstHit,secondHit):Mathf.Min(firstHit,secondHit)):firstHit;
        BreakOrdinaryInvisibility(false,"进行攻击检定");
        long proficiency=MonsterInBeastForm?CurrentMonsterNaturalAttack.HitBonus+combat.MonsterRevivalPenalty:MonsterCustomHitBonus;
        proficiency+=monsterBreathing.D20Penalty;
        int staticDie=StaticPenalty(-1);
        if(staticDie>0){proficiency-=staticDie;yield return ShowStaticPenalty(-1,staticDie);}
        int targetArmor=AttackArmor(false,true);
        LogAttackCover(false,true);
        int blessing=combat.MonsterBlessed?Random.Range(1,5):0,bane=combat.MonsterBaned?Random.Range(1,5):0;
        int wardPenalty=combat.PlayerBladeWard?Random.Range(1,5):0;
        long hitTotal=(long)hitRoll+proficiency+blessing-wardPenalty-bane;
        bool windMiss=MonsterWindMiss(0,monsterOpportunityTarget);
        if(!windMiss&&hitRoll!=1&&(hitRoll==20||hitTotal>=targetArmor)){yield return ResolvePlayerHitDefense(hitRoll,hitTotal,MonsterSeesPlayer,PerceivesWithSpecialSense(false,true),AttackCover(false,true));targetArmor=AttackArmor(false,true);}
        dice="木桩反击 · 命中判定 D20";
        yield return PresentRoll(20,secondHit>0?new[]{firstHit,secondHit}:new[]{firstHit},"采用骰值 "+hitRoll+" + 熟练 "+proficiency+" + 祝福 "+blessing+" - 剑刃防护 "+wardPenalty+" - 灾祸 "+bane+" = "+hitTotal+" / 护甲 "+targetArmor+(windMiss?"，风墙弹开投射物，自动未命中":hitRoll==20?"，暴击":hitRoll==1?"，必失":hitTotal>=targetArmor?"，命中":"，未命中"));
        if(blessing>0)yield return PresentRoll(4,new[]{blessing},"祝福术：本次木桩攻击 +"+blessing);
        if(bane>0)yield return PresentRoll(4,new[]{bane},"灾祸术：本次木桩攻击 -"+bane);
        if(wardPenalty>0)yield return PresentRoll(4,new[]{wardPenalty},"剑刃防护：攻击检定减去 "+wardPenalty+"；命中总值 "+hitTotal);
        string hitDetails=(endTurn||priorityAction?"木桩反击":"木桩借机攻击")+" D20="+hitRoll+"，熟练及复活减值 "+proficiency+"，命中总值 "+hitTotal+" / 玩家护甲 "+targetArmor;
        bool critical=hitRoll==20 || ((combat.PlayerHelpless)&&attackDistance<=5&&hitRoll!=1&&hitTotal>=targetArmor);
        if(windMiss){dice="风墙弹开投射物，自动未命中";history.Insert(0,hitDetails+"，"+dice);}
        else if(mirrorIntercepted){dice="镜像术拦截 · 本体伤害0";history.Insert(0,hitDetails+"，攻击转移至镜像，本体伤害0。");}
        else if(hitRoll!=1 && (critical || hitTotal>=targetArmor)) {
            HunterHitBy(-1);
            if(MonsterMeleeAttack)yield return HolyMeleeHit(-1,0);
            var retaliation=CaptureHitRetaliation(-1,MonsterMeleeAttack,opportunitySenseDistance??map.DistanceFeet);
            string details;
            var sides=new List<int>();var results=new List<int[]>();var counts=new List<int>();
            var damagePacket=CurrentMonsterDamage();
            int damage=damagePacket.Roll(out details,critical,(s,v,c)=>{sides.Add(s);results.Add(v);counts.Add(c);});
            dice=critical?"木桩暴击 · 伤害骰数量翻倍":"木桩命中";
            yield return new WaitForSecondsRealtime(fastAnimation?.15f:.5f);
            for(int i=0;i<sides.Count;i++) {
                dice="木桩伤害 · "+counts[i]+"d"+sides[i]+(counts[i]>2?"（立体展示前两骰，完整合计见卷轴）":"");
                yield return PresentRoll(sides[i],results[i],i==sides.Count-1?details:"本组 "+counts[i]+"d"+sides[i]+"；完整伤害见最终结算");
            }
            var sized=new RayDamage();sized.Raw=damagePacket.LastRawTypedDamage;
            if(MonsterInBeastForm||combat.MonsterAttackIsWeapon)yield return ApplySizeWeaponDamage(false,sized.Raw,MonsterBaseWeaponDamageType,critical,sized);
            yield return AddEnchantedWeaponDamage(MonsterWeaponObject,MonsterBaseWeaponDamageType,critical,sized.Raw);
            var reduced=new RayDamage();yield return ReduceRayPacket(false,sized.Raw,elementalWeapon.AttackBonus(MonsterWeaponObject,worldRounds)>0||sides.Count>0||sizeChange.Applies(false)&&sizeChange.Delta>0&&(MonsterInBeastForm||combat.MonsterAttackIsWeapon),"木桩攻击",reduced);
            int rawDamage=damage;damage=ResolveRayPacket(true,reduced.Raw);
            if(damage!=rawDamage)details+="；抗性后伤害 "+damage;
            int hpBeforeAttack=combat.PlayerHp;
            combat.ApplyPlayerDamage(damage,critical);
            if(!MonsterInBeastForm&&!combat.PlayerHelpless&&!sizeChange.Applies(false)&&!combat.ShieldActive&&!RayWeakened(false)&&elementalWeapon.AttackBonus(MonsterWeaponObject,worldRounds)==0)
                CaptureMonsterAttack(hitRoll,hitTotal,targetArmor,hpBeforeAttack,damage,damagePacket,critical);
            if(MonsterInBeastForm&&CurrentMonsterNaturalAttack.CanKnockProne(EffectiveCreatureSize(true))&&combat.PlayerHp>0)combat.PlayerProne=true;
            yield return ResolveHitRetaliation(-1,retaliation);
            yield return MaintainConcentration(damage);
            dice=(critical?"木桩暴击":"木桩命中")+" · 伤害 "+damage;
            history.Insert(0,hitDetails+(critical?"，暴击；":"，命中；")+details);
        } else {if(!MonsterInBeastForm&&!combat.ShieldActive&&!sizeChange.Applies(false)&&!combat.PlayerHelpless&&!RayWeakened(false)&&elementalWeapon.AttackBonus(MonsterWeaponObject,worldRounds)==0)
                CaptureMonsterAttack(hitRoll,hitTotal,targetArmor,combat.PlayerHp,0,monster,false,true);
            dice="木桩未命中 · 伤害 0";history.Insert(0,hitDetails+"，未命中，伤害 0。");}
        CheckBattleOutcome();
        if(endTurn && !combat.PlayerDead) {
            FinishWaterBreathingTurn(false);yield return RepeatSensorySaves(false);combat.FinishMonsterTurnEffects();EndPhantomRideTurn(-1);if(blinkTrip!=null)yield return ReturnFromBlink();combat.EndRound();fighter.EndRound();lightAttacksThisTurn.Clear();map.RefreshMovement();tacticalMovement=false;movementMessage="拖动玩家棋子移动。";
            RefreshConcentration();yield return PlayerDeathSave();
        }
        if(endTurn)rolling=false;logScroll=Vector2.zero;
    }
    void DrawPanel()
    {
        if(panel=="subclass"){DrawSubclassPanel();return;}
        if(panel=="haste"){DrawHastePanel();return;}
        if(panel=="dream"){DrawDreamPanel();return;}
        if(panel=="reshape"){DrawReshape();return;}
        if(panel=="soulJar"){DrawSoulPanel();return;}
        if(panel=="seclusion"){DrawSeclusionPanel();return;}
        if(panel=="jump"){DrawJumpPanel();return;}
        if(panel=="dragonBreath"){DrawDragonBreathPanel();return;}
        if(panel=="remains"){DrawRemainsPanel();return;}
        if(panel=="speciesActions"){DrawSpeciesActions();return;}
        if(panel=="species"||panel=="monsterSpecies"){DrawSpeciesPanel(panel=="species");return;}
        if(panel=="monsterSpells"){DrawMonsterSpells();return;}
        if(panel=="armor"||panel=="monsterArmor"){DrawArmorPanel(panel=="armor");return;}
        if(panel=="summons"){DrawSummonControl();return;}
        if(panel=="rescue"){DrawRescueControl();return;}
        if(panel=="spiritualWeapon"){DrawSpiritualWeaponControl();return;}
        if(panel=="flamingSphere"){DrawFlamingSphereControl();return;}
        if(panel=="heatMetal"){DrawHeatMetalControl();return;}
        if(panel=="pillar"){DrawPillarControl();return;}
        if(panel=="animalPack"){DrawAnimalPackControl();return;}
        if(panel=="cloudDaggers"){DrawCloudDaggersControl();return;}
        if(panel=="dancingLights"){DrawDancingLightsPanel(true);return;}
        if(panel=="equipmentObjects"){DrawEquipmentObjectsPanel();return;}
        if(panel=="breathRescue"){DrawBreathPanel(BattleMap.RescueId);return;}
        if(panel=="originalMonster"){DrawOriginalMonster();return;}
        if(panel=="frozen"){DrawFrozenRemainsPanel();return;}
        if(panel=="aftermath"){DrawAftermath();return;}
        if(panel=="spells"){DrawSpellPanel();return;}
        if(panel=="rest"){DrawRestPanel();return;}
        if(panel=="features"){DrawFeatureCatalog();return;}
        if(panel=="beasts"){DrawBeastCatalog();return;}
        if(panel=="druid"){DrawDruidPanel();return;}
        if(panel=="skills"){DrawSkillPanel();return;}
        if(panel=="monsterSkills"){DrawMonsterSkills();return;}
        bool left=panel=="weapons" || panel=="attributes" || panel=="classes";
        float targetX=left?350:770;
        float x=Mathf.Lerp(left?35:1120,targetX,Mathf.SmoothStep(0,1,drawerProgress));
        Surface(new Rect(x,110,480,745),paperTexture);
        if(Btn(new Rect(x+370,125,90,46),"关闭")) {panel=""; return;}
        GUILayout.BeginArea(new Rect(x+20,185,440,640));
        if(combat.BattleStarted && panel!="weapons")GUILayout.Label("战斗已开始，重置战斗后才能修改配置。",label);
        if(panel=="weapons"&&PlayerInBeastForm)GUILayout.Label("武器已融入荒野形态，恢复原形后可切换。",label);
        if(panel=="weapons" && (rolling||fighter.AttacksRemaining>0))GUILayout.Label("本次攻击动作尚未完成，暂时不能切换武器。",label);
        GUI.enabled=panel=="weapons"?(!rolling&&fighter.AttacksRemaining==0&&!PlayerInBeastForm):!combat.BattleStarted;
        panelScroll=GUILayout.BeginScrollView(panelScroll);
        if(panel=="weapons") {
            GUILayout.Label("玩家武器",heading);DrawCarriedWeapons();
            weaponScroll=GUILayout.BeginScrollView(weaponScroll,GUILayout.Height(310));
            foreach(var weapon in Weapon.Available) {
                if(!carriedWeapons.Carried(weapon.Name))continue;
                if(GUILayout.Button((selectedWeapon==weapon?"✓ ":"")+weapon.Name+" · "+weapon.DamageDice+" · "+weapon.Traits,button)) {
                    if(!SelectHeldWeapon(weapon))continue;
                    RefreshShillelagh();
                    if(!rolling) dice=weapon.DamageDice+" · 待投掷";
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Label("本次按攻击开始时的武器结算；切换从下次攻击生效。",label);
            if(AmmunitionState.RequiresAmmo(selectedWeapon.Name))GUILayout.Label(ammunition.Loaded(selectedWeapon.Name)?"已预装1发；切换或收起不会补充装填。":"未装填：下次攻击须有空手才能装填，弹药暂不限。",small);
            {bool previous=GUI.enabled;GUI.enabled=!rolling&&!PlayerInBeastForm;if(GUILayout.Button(weaponGrip.Stowed?"取出所选武器":"收起武器（腾出空手）",button))ToggleHeldWeapon();GUI.enabled=previous;}
            if(shillelagh.Active){bool previous=GUI.enabled;GUI.enabled=!rolling;DrawShillelaghOptions();GUI.enabled=previous;}
        } else if(panel=="classes") {
            GUILayout.Label("玩家职业 · 选择初始职业",heading);
            classScroll=GUILayout.BeginScrollView(classScroll,GUILayout.Height(230));
            for(int i=0;i<PlayerClasses.Names.Length;i++) {
                GUILayout.BeginHorizontal();
                if(GUILayout.Button((selectedClass==i?"✓ ":"")+PlayerClasses.Names[i],button,GUILayout.Width(130))) selectedClass=i;
                GUILayout.Label("等级（当前 "+classes[i]+"）",label,GUILayout.Width(150));
                classInputs[i]=IntegerField(classInputs[i],false);
                GUILayout.EndHorizontal();
                DrawSubclassChoice(i);
            }
            GUILayout.EndScrollView();
            GUILayout.Label("总等级 1～20，各职业 0～20，初始职业至少 1 级。当前总等级："+classes.TotalLevel,label);
            if(GUILayout.Button("应用",button)) {
                if(ValidateSubclassDraft() && classes.TryApply(classInputs,selectedClass) && classes.TryApplySubclasses(subclassChoices)) { ApplySubclassChoices();ResetRestResources();druid.LongRest();knownFormsLevel=-1; combat.UpdatePlayerMaxHp(attributes[2],classes);ApplySpeciesHp(true,true); classError="职业等级已应用。"; }
                else classError="等级须合法，初始职业至少1级；每个达到3级的职业须选择子职业。";
            }
            GUILayout.Label(classError,label);
            GUI.enabled=true;if(GUILayout.Button("查看职业特性目录 / 接入状态",button)){catalogClassIndex=selectedClass;panel="features";}
        } else if(panel=="monsterAttributes") {
            GUILayout.Label("怪物属性",heading);
            if(GUILayout.Button("怪物种族 · "+monsterSpecies.Name,button)){BeginSpeciesDraft(false);panel="monsterSpecies";}
            DrawWeightInputs(monsterWeight);DrawHitDiceFields(ref monsterHitDiceInput,ref monsterHitDieFace);
            GUILayout.Label("挑战等级CR（当前 "+ChallengeRatings.Names[monsterProfile.ChallengeIndex]+"）",small);monsterChallengeDraft=GUILayout.SelectionGrid(monsterChallengeDraft,ChallengeRatings.Names,6,new GUIStyle(button){fontSize=15,fixedHeight=30});
            GUILayout.Label("基础移动力（尺，当前 "+combat.MonsterBaseSpeed+"）",small);monsterSpeedInput=IntegerField(monsterSpeedInput,false);
            DrawVisionConfiguration(false);DrawSleepTraitConfiguration(false);DrawNativePlaneConfiguration(false);
            GUILayout.Label("攻击类型（当前 "+(combat.MonsterAttackIsMelee?"近战":"远程")+"）",label);
            GUILayout.Label("自定义攻击属性（只增加命中调整，不增加伤害）",label);monsterAttackAbilityDraft=GUILayout.SelectionGrid(monsterAttackAbilityDraft,MonsterAttackAbility.Names,3,button);
            GUILayout.Label("基础武器伤害类型（额外武器伤害骰沿用此类型）",label);monsterBaseWeaponTypeDraft=GUILayout.SelectionGrid(monsterBaseWeaponTypeDraft,DamageTypes.Names,4,new GUIStyle(button){fontSize=15,fixedHeight=32});
            monsterAttackKindDraft=GUILayout.SelectionGrid(monsterAttackKindDraft,new[]{"近战攻击","远程攻击"},2,new GUIStyle(button){fontSize=17,fixedHeight=36});
            GUILayout.Label("攻击性质",label);monsterAttackNatureDraft=GUILayout.SelectionGrid(monsterAttackNatureDraft,new[]{"武器攻击","法术攻击"},2,new GUIStyle(button){fontSize=17,fixedHeight=36});
            GUILayout.Label("自定义武器来源",label);monsterHeldWeaponDraft=GUILayout.SelectionGrid(monsterHeldWeaponDraft?1:0,new[]{"自然武器","手持武器"},2,button)==1;
            projectileDraft=GUILayout.Toggle(projectileDraft,"普通投射物（仅远程武器攻击，穿越风墙必失）",label);
            monsterReachWeaponDraft=GUILayout.Toggle(monsterReachWeaponDraft,"手持近战武器具有触及词条（攻击距离仍单独填写）",label);
            GUILayout.Label("手持武器重量（非负整数盎司，16盎司＝1磅）",small);monsterWeaponWeightInput=IntegerField(monsterWeaponWeightInput,false);
            GUILayout.Label("生物类型（当前 "+CreatureProfile.TypeNames[monsterProfile.TypeIndex]+"）",label);
            monsterTypeDraft=GUILayout.SelectionGrid(monsterTypeDraft,CreatureProfile.TypeNames,3,new GUIStyle(button){fontSize=16,fixedHeight=34});
            GUILayout.Label("体型（当前 "+CreatureProfile.SizeNames[monsterProfile.SizeIndex]+"）",label);
            monsterSizeDraft=GUILayout.SelectionGrid(monsterSizeDraft,CreatureProfile.SizeNames,3,new GUIStyle(button){fontSize=16,fixedHeight=34});
            for(int i=0;i<6;i++) {
                GUILayout.BeginHorizontal();
                GUILayout.Label(PlayerAttributes.Names[i]+"（当前 "+monsterAttributes[i]+"）",label,GUILayout.Width(230));
                monsterAttributeInputs[i]=IntegerField(monsterAttributeInputs[i],false);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("基础最大 HP（当前总上限 "+combat.MaxHp+"）",label,GUILayout.Width(230));
            monsterHpInput=IntegerField(monsterHpInput,false);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("护甲等级（当前 "+combat.MonsterArmorClass+"）",label,GUILayout.Width(230));
            monsterArmorInput=IntegerField(monsterArmorInput,false);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("熟练加值（当前 "+combat.MonsterProficiencyBonus+"）",label,GUILayout.Width(230));
            monsterProficiencyInput=IntegerField(monsterProficiencyInput,true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("攻击距离（尺，当前 "+combat.MonsterAttackRange+"）",label,GUILayout.Width(230));
            monsterRangeInput=IntegerField(monsterRangeInput,false);
            GUILayout.EndHorizontal();
            if(GUILayout.Button("应用",button)) {
                int maxHp, armorClass, proficiency, attackRange, visionRange, speed, weaponWeight, hitCount;
                if(!ValidHitDiceInput(monsterHitDiceInput,monsterHitDieFace,out hitCount))monsterAttributeError="生命骰数量必须为非负整数。";
                else if(!int.TryParse(monsterWeaponWeightInput,out weaponWeight)||weaponWeight<0)monsterAttributeError="手持武器重量必须为非负整数盎司。";
                else if(!int.TryParse(monsterSpeedInput,out speed)||speed<0)monsterAttributeError="移动力必须为非负整数。";
                else if(!VisionInputValid(false,out visionRange))monsterAttributeError="黑暗视觉距离必须为非负整数。";
                else if(!int.TryParse(monsterHpInput,out maxHp) || maxHp<1) monsterAttributeError="最大 HP 必须是至少为 1 的整数。";
                else if(!int.TryParse(monsterArmorInput,out armorClass) || armorClass<5 || armorClass>30) monsterAttributeError="护甲等级必须为 5～30 的整数。";
                else if(!int.TryParse(monsterProficiencyInput,out proficiency)) monsterAttributeError="熟练加值必须为整数，允许负数。";
                else if(!int.TryParse(monsterRangeInput,out attackRange) || attackRange<0) monsterAttributeError="攻击距离必须为非负整数（尺）。";
                else if(!AttributeLoadFits(false,monsterAttributeInputs,monsterSizeDraft,monsterHeldWeaponDraft?weaponWeight:0))monsterAttributeError="拒绝配置：力量／体型不足以携带现有装备，或力量输入无效。";
                else if(!monsterAttributes.TryApply(monsterAttributeInputs)) monsterAttributeError="六项属性必须为 3～20 的整数。";
                else {monsterHitDice.Configure(hitCount,HitDicePool.Faces[monsterHitDieFace]);bool resized=map.MonsterSpaces!=CreatureProfile.SpacesForSize(monsterSizeDraft);if(resized){map.Unlock();map.TrySetFootprint(false,CreatureProfile.SpacesForSize(monsterSizeDraft));page="deployment";deploymentMessage="怪物占地已更新，请重新确认双方初始位置。";}combat.UpdateMonsterBaseSpeed(speed);map.StartMonsterMovementTurn(combat.MonsterSpeed);vision.MonsterRange=visionRange;ApplySleepTraitConfiguration(false);monsterProfile.TryApply(monsterTypeDraft,monsterSizeDraft);monsterProfile.TryApplyChallenge(monsterChallengeDraft);combat.UpdateMonsterMaxHp(maxHp); combat.UpdateMonsterArmorClass(armorClass); combat.MonsterProficiencyBonus=proficiency;monsterAttackAbility=monsterAttackAbilityDraft;monsterBaseWeaponType=monsterBaseWeaponTypeDraft; combat.UpdateMonsterAttackRange(attackRange);combat.MonsterAttackIsMelee=monsterAttackKindDraft==0;combat.MonsterAttackIsWeapon=monsterAttackNatureDraft==0;combat.MonsterWeaponIsHeld=monsterHeldWeaponDraft;combat.OrdinaryProjectile=projectileDraft;combat.MonsterWeaponReach=monsterReachWeaponDraft;combat.MonsterWeaponOunces=weaponWeight; monsterAttributeError="已应用；最大 HP 改变时同步回满。";}
            }
            GUILayout.Label(monsterAttributeError,label);
        } else if(panel=="attributes") {
            GUILayout.Label("玩家属性",heading);
            GUILayout.Label("阵营（当前："+Alignment2024.Names[playerAlignment]+"）",small);alignmentDraft=GUILayout.SelectionGrid(alignmentDraft,Alignment2024.Names,3,button);
            if(GUILayout.Button("玩家种族 · "+playerSpecies.Name,button)){BeginSpeciesDraft(true);panel="species";}
            DrawWeightInputs(playerWeight);
            DrawVisionConfiguration(true);DrawSleepTraitConfiguration(true);DrawNativePlaneConfiguration(true);
            for(int i=0;i<6;i++) {
                GUILayout.BeginHorizontal();
                GUILayout.Label(PlayerAttributes.Names[i]+"（当前 "+attributes[i]+"）",label,GUILayout.Width(230));
                attributeInputs[i]=IntegerField(attributeInputs[i],false);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("每项为 3～20 的整数；默认 10。",label);
            if(GUILayout.Button("应用",button)) {
                int visionRange;
                if(!VisionInputValid(true,out visionRange))attributeError="黑暗视觉距离必须为非负整数。";
                else if(!AttributeLoadFits(true,attributeInputs,NaturalPlayerSize))attributeError="拒绝配置：力量不足以携带现有装备，或力量输入无效。";
                else if(attributes.TryApply(attributeInputs)) { playerAlignment=alignmentDraft; vision.PlayerRange=visionRange;ApplySleepTraitConfiguration(true);vision.BaseLight=lightDraft;combat.UpdatePlayerMaxHp(attributes[2],classes);ApplySpeciesHp(true,true); attributeError="属性已应用。"; }
                else attributeError="每项必须为 3～20 的整数，未保存本次修改。";
            }
            GUILayout.Label(attributeError,label);
        } else {
            GUILayout.Label("怪物伤害更改",heading);
            for(int i=0;i<6;i++) {
                GUILayout.BeginHorizontal();
                GUILayout.Label(i<5?"D"+MonsterDamage.Sides[i]+" 数量":"固定加值",label,GUILayout.Width(200));
                damageInputs[i]=IntegerField(damageInputs[i],i==5);
                GUILayout.EndHorizontal();
                damageTypeInputs[i]=GUILayout.SelectionGrid(damageTypeInputs[i],DamageTypes.Names,5,new GUIStyle(button){fontSize=15,fixedHeight=30});
                GUILayout.Space(8);
            }
            GUILayout.Label("骰子数量为非负整数；固定加值可为负，只抵扣同类型；每类最低为0。",label);
            if(GUILayout.Button("应用",button)) ApplyMonsterSettings();
            GUILayout.Label(inputError,label);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();GUI.enabled=true;
    }
    string IntegerField(string current, bool allowNegative)
    {
        string proposed=GUILayout.TextField(current,11,fieldStyle,GUILayout.Height(34));
        for(int i=0;i<proposed.Length;i++)
            if(!(proposed[i]>='0' && proposed[i]<='9') && !(allowNegative && i==0 && proposed[i]=='-')) return current;
        return proposed;
    }
    void ApplyMonsterSettings()
    {
        if(combat.BattleStarted)return;
        int[] values=new int[6];
        for(int i=0;i<6;i++) {
            if(!int.TryParse(damageInputs[i],out values[i]) || (i<5 && values[i]<0)) { inputError="请输入有效整数，骰子数量不能为负。";return; }
        }
        // Keep a mistyped huge input from freezing the main thread during dice rolls.
        long count=0;for(int i=0;i<5;i++) count+=values[i];
        if(count>10000) {inputError="单次反击骰子总数不能超过 10000。";return;}
        for(int i=0;i<5;i++) monster.Counts[i]=values[i];
        for(int i=0;i<6;i++)monster.Types[i]=damageTypeInputs[i];
        monster.Bonus=values[5]; inputError="已应用，下次回合结束时生效。";
    }
    public void QuitGame()
    {
        SaveVolume();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy() { DisposePresentation(); if(music && music.clip) Destroy(music.clip); if(rollClip) Destroy(rollClip); if(font) Destroy(font); }
}
