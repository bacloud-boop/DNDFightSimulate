using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    SpellMetadataSet spellMetadata;
    SpellMetadataSet SpellBook => spellMetadata ?? (spellMetadata =
        JsonUtility.FromJson<SpellMetadataSet>(Resources.Load<TextAsset>("Rules2024/Spells").text));
    // The cast button and the coroutine must check the same touch target.
    int DirectTouchTarget(string name,bool self)
    {
        switch(name){
            case DreamName:return dreamMessenger;
            case SequesterName:return seclusionMode==0?seclusionActor:0;
            case InstantName:case "Stone Shape":case "Passwall":case ScriptName:return 0;
            case "Beast Sense":return sharedBeast;
            case "Nondetection":case MaskSpell:return wardDraft.Mode==0?wardDraft.Actor:0;
            case BestowName:return bestowTarget;
            case "Contagion":return contagionTarget;
            case "Mind Blank":return mindTarget;
            case "Greater Restoration":return greaterTarget;
            case "Remove Curse":return curseTarget;
            default:return self?0:-1;
        }
    }
    SpellMetadata SpellInfo(string name) => SpellBook.Find(name);
    string spellSearch="",selectedSpellName="";
    Vector2 spellLibraryScroll,directSpellScroll;
    bool onlyClassSpells=true;
    bool trueStrikeRadiant=true;
    int energyChoice=2;bool energyTargetWilling;
    static readonly int[] EnergyTypes={3,4,5,7,12};
    readonly HashSet<string> learnedUtilitySpells=new HashSet<string>();
    static readonly HashSet<string> LearningOnly = new HashSet<string>(StringComparer.Ordinal)
    {
        "Fly", "Levitate", "Feather Fall", "Gaseous Form", "Wind Walk", "Comprehend Languages",
        "Arcane Lock", "Animal Messenger", "Alarm", "Goodberry", "Find Familiar", "Teleport",
        "Plane Shift", "Gate", "Spider Climb", "Control Water", "Reverse Gravity",
        "Astral Projection", "Etherealness", "Teleportation Circle", "Transport via Plants", "Word of Recall",
        "Knock", "Demiplane", "Leomund’s Secret Chest", "Mordenkainen’s Magnificent Mansion", "Rope Trick"
    };
    static readonly HashSet<string> ReactionSpells = new HashSet<string>(StringComparer.Ordinal)
    {
        "Shield", "Counterspell", "Hellish Rebuke"
    };

    static string LearningScopeSummary(string name)
    {
        if(name=="Reverse Gravity")return "反转重力令未固定的生物和物件向上坠落，结束时再落回地面。平面训练场暂未模拟高度与坠落，当前仅供学习。";
        const string travel="\n训练场外目的地与位面旅行暂缓。可在战斗前学习，不能实际施放。";
        string effect;
        switch(name){
        case "Arcane Lock":return "接触关闭的门窗、容器或舱盖并施加魔法锁。施法者可指定能正常开启的生物及临时解锁的口令。训练场暂无可上锁物件，仅供学习。";
        case "Knock":return "指定60尺内可见的封闭物件，每次开启一把普通锁、解除卡住或闩住的状态，或压制秘法锁10分钟。敲击声可传至300尺。训练场暂无门锁和容器，仅供学习。";
        case "Demiplane":return "在60尺内可见的坚实平面开启通往30尺见方房间的门，可新建或重连半位面。1小时后门消失，物件留在其中，生物可选择返回门旁空位并倒地。"+travel;
        case "Leomund’s Secret Chest":return "将箱子及至多12立方尺的非生物物品藏入以太位面。用魔法动作取回或送回，取回时出现在5尺内地面空位。60天后每日失效概率累加5个百分点。"+travel;
        case "Mordenkainen’s Magnificent Mansion":return "开启通往异次元住所的门，持续24小时。施法时指定入内者，30尺内可自由开关，关闭后无法察觉。住所提供食物和无法攻击的仆役。"+travel;
        case "Rope Trick":return "绳子竖起，顶部出现通向异次元空间的隐形入口。攀入后可收绳，最多容纳8名中型或更小生物。内部可向外看，攻击与法术无法穿过。1小时后内部事物落出。"+travel;
        case "Astral Projection":return "自己与10尺内至多8名自愿生物投射至星界，原身体暂停活动。银索被明确切断会致死，原身或投影生命降至0将结束该目标的投影。"+travel;
        case "Etherealness":return "进入以太边境，能感知原位面60尺内的情况。回归时若位置被占，挪至最近空位，每挪动1尺受2点力场伤害。升环可带自愿同伴。"+travel;
        case "Teleportation Circle":return "在地面绘制半径5尺的法阵，链接同位面已知符印的永久法阵。传送门维持至施法者下回合结束。连续365天在同处施放可建永久法阵。"+travel;
        case "Transport via Plants":return "将附近大型或更大的非活化植物，与同位面见过或触摸过的目的植物连接。持续期间生物可花5尺移动力穿行。"+travel;
        case "Word of Recall":return "先施法指定庇护所。之后可带5尺内至多5名自愿生物回到指定位置附近空位。未指定庇护所时无效。"+travel;
        case "Teleport":return "传送自己和至多8名可见的自愿生物，或传送一件大型及以下的可见物件，到同位面已知地点。熟悉程度决定偏差与意外风险。"+travel;
        case "Plane Shift":return "与至多8名自愿生物牵手围成一圈，前往另一位面的指定地点附近，或前往符印已知的传送法阵。"+travel;
        case "Gate":return "在可见空位开启直径5至20尺的圆形传送门，连接另一位面的精确地点。可看见对面，从正面穿过才能传送。"+travel;
        case "Fly":effect="接触自愿目标，获得60尺飞行速度与悬浮，专注至多10分钟；每升环可多选1名目标，法术结束时仍在空中者可能坠落。";break;
        case "Levitate":effect="60尺内可见生物或至多500磅的非固定物件可垂直升起至多20尺；不自愿生物体质豁免。维持专注并控制高度，结束时缓缓落地。";break;
        case "Feather Fall":effect="坠落触发的反应，可影响60尺内至多5名坠落生物，使下降速度变为每回合60尺；持续期间落地不受坠落伤害。";break;
        case "Gaseous Form":effect="接触自愿生物，使其连同装备变为雾状，只有10尺飞行移动并能悬浮，获得物理伤害抗性及多项行动限制；专注至多1小时。";break;
        case "Wind Walk":effect="施法1分钟，使自己及30尺内至多10名自愿生物变为云雾，获得300尺飞行速度与悬浮；变回原形需要1分钟，效果持续8小时。";break;
        default:return "仅开放学习，不能施放或带入预先生成的效果。";
    }return effect+"\n飞行、高度与坠落按既定范围暂缓，本阶段仅开放学习，不生成战斗或战前效果。";}
    bool AftermathLightSpell(string name) =>
        SpellRoutes.Find(name)?.Aftermath == true || name == AnimalShapesName || name == AlterSelfName ||
        name == ForesightName || name == FriendsName || name == "Enthrall" || IsCharmSpell(name) ||
        name == "Light" || name == "Dancing Lights";
    int directCastingClass=1,directSlotLevel=1;
    bool directTargetPlayer,directBothTargets;
    static readonly string[] EnglishClassNames={"Fighter","Wizard","Ranger","Sorcerer","Warlock","Bard","Cleric","Rogue","Monk","Paladin","Barbarian","Druid"};
    IEnumerable<int> EligibleCasters(SpellMetadata spell)
    {
        for(int i=0;i<EnglishClassNames.Length;i++)if(classes[i]>0&&(Array.IndexOf(spell.classes,EnglishClassNames[i])>=0||SubclassSpell(i,spell.name)||(i==11&&classes[11]>=2&&spell.name=="Find Familiar")))yield return i;
        if(PlayerSpeciesSpell(spell.name)!=null)yield return SpeciesSpellRules.Caster;
    }
    int SpellAbilityIndex(int classIndex) => classIndex==SpeciesSpellRules.Caster?SpeciesSpellRules.Ability(playerSpecies):classIndex==1?4:classIndex==2||classIndex==6||classIndex==11?3:5;
    static string SchoolChinese(string school)
    {
        switch(school){case "Abjuration":return "防护";case "Conjuration":return "咒法";case "Divination":return "预言";case "Enchantment":return "惑控";case "Evocation":return "塑能";case "Illusion":return "幻术";case "Necromancy":return "死灵";case "Transmutation":return "变化";default:return school;}
    }
    void DrawSpellPanel()
    {
        if(!wishCasting&&!WishCopy(selectedSpellName))wishCopy="";
        if(WishCopy(selectedSpellName)&&selectedSpellName!="Acid Splash")directSlotLevel=Math.Min(directSlotLevel,8);
        if(selectedSpellName=="Acid Splash"){DrawAcidSpellPanel();return;}
        if(selectedSpellName!=""){DrawDirectSpellPanel();return;}
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));
        GUILayout.Label("2024法术集 · "+SpellBook.count+"项",heading);DrawForesightChannel();DrawAnimateChannelControls();DrawRegenerateChannel();DrawPrayerChannel();DrawEnsnaringControls();
        if(spiritualWeapon.Active(worldRounds)&&GUILayout.Button("操控"+SpiritualWeaponEffect.Title(spiritualWeapon.Name)+"（附赠动作）",button))OpenSpiritualWeaponControl();
        if(witchBolt.Active(worldRounds)&&concentrationSpell=="巫术箭"&&GUILayout.Button("巫术箭放电（附赠动作）",button))selectedSpellName="Witch Bolt";
        if(VampiricTouchActive&&GUILayout.Button("使用现存吸血之触（魔法动作）",button))selectedSpellName="Vampiric Touch";
        if(concentrationSpell==CompulsionTitle)DrawCompulsionDirection();
        if(Shapechanging&&GUILayout.Button("形体变化 · 更换形态（魔法动作）",button))panel="reshape";
        if(IsConcentrating&&GUILayout.Button("结束专注："+concentrationSpell,button))EndConcentration("玩家主动结束");
        if(flameBlade.Active(worldRounds)&&GUILayout.Button("使用／重召焰刃",button))selectedSpellName="Flame Blade";
        if(flamingSphere.Active(worldRounds)&&GUILayout.Button("滚动炽焰法球（附赠动作）",button))OpenFlamingSphereControl();
        if(heatMetal.Active(worldRounds)&&GUILayout.Button("再次加热灼热金属（附赠动作）",button))panel="heatMetal";
        if(WoodlandActive){
            bool prior=GUI.enabled;GUI.enabled=prior&&WoodlandCanDisengage;
            if(GUILayout.Button("林地卫士 · 撤离（附赠动作）",button))WoodlandDisengage();
            GUI.enabled=prior;
        }
        if(SunbeamActive&&GUILayout.Button("再次发射阳炎射线（魔法动作）",button))selectedSpellName="Sunbeam";
        if(callLightning.Active(worldRounds)&&GUILayout.Button("控制现存召雷术（魔法动作）",button))selectedSpellName="Call Lightning";
        if(PillarActive&&GUILayout.Button("移动咒唤圣光（每回合共30尺）",button))panel="pillar";
        if(animalPack.Active(worldRounds)&&GUILayout.Button("控制现存兽群（本回合共30尺）",button))OpenAnimalPackControl();
        if(cloudDaggers.Active(worldRounds)&&GUILayout.Button("传送现存匕首之云（魔法动作）",button))OpenCloudDaggersControl();
        if(dancingLights.Active(worldRounds)&&GUILayout.Button("移动现存舞光（附赠动作）",button))OpenDancingLightsControl();
        GUILayout.Label("法术位资源暂不扣除；学习数量限制暂不启用。未接入条目不能施法。飞行相关暂缓。",small);
        spellSearch=GUILayout.TextField(spellSearch,fieldStyle);
        onlyClassSpells=GUILayout.Toggle(onlyClassSpells,"仅显示当前职业与种族的法术",label);
        spellLibraryScroll=GUILayout.BeginScrollView(spellLibraryScroll);
        if(DispelEvilActive)DrawDispelEvilActions();
        DrawHoundControl();
        DrawTruthStatus();
        DrawSwiftControl();
        DrawVineControl();DrawPalmControl();DrawKineticControl();DrawOrbControl(0);ShowHut();ShowFixedGlobe();if(AntiLive)GUILayout.Label("反魔法场 · 10尺 · 剩余"+(concentrationExpiresWorld-worldRounds)+"轮 · 暂时消失 "+absentMagic.Count,small);DrawGateControls();DrawLoosePickup();
        DrawSensorControls();
        if(crown!=null)DrawCrownMaintenance();
        if(domination!=null)DrawDominationOrders();
        DrawServiceOrders();
        if(concentrationSpell=="困惑术"){
            foreach(int actor in confusedBodies.Keys)
                if(Confused(actor))GUILayout.Label(TransitActorName(actor)+" · 困惑 · 无附赠动作与反应",small);
        }
        DrawAppearanceReport();
        DrawPerformances();
        DrawActiveWonders();
        DrawDiskOrders();DrawPhantomOrders(0);
        DrawServantOrders();
        DrawHandControls();
        DrawGlobeControls(0);
        DrawWardReport();
        DrawWishStatus();DrawForbidReport();DrawGraves(0);DrawFortReport(0);DrawPrisonStatus(0);DrawLandscapeStatus();
        foreach(var s in sacredSites)if(s.Scene==map.Scene)GUILayout.Label("圣居 #"+s.Serial+" · "+sacredNames[(int)s.Rite]+" · 半径"+s.Radius+"尺",small);
        foreach(int id in BreathActors()){
            var curse=LeadingCurse(id);
            if(curse!=null)GUILayout.Label(TransitActorName(id)+" · 降咒 · "+BestowDescription(curse),small);
        }
        DrawImageControls();
        if(GazeActive)DrawGazeChoices(true);
        DrawPhantasmControls();
        DrawThoughtControls();
        if(Guiding){UpdateGuidancePath();GUILayout.Label(PathReport(),small);}
        DrawMinuteCasting();
        GUILayout.Label(WorldClockLabel,small);
        DrawWeatherControls();
        DrawStoredControls();DrawCloneControls();DrawSupplyInventory();DrawFeastStatus();DrawBottles(0);
        DrawStoneControls();
        DrawActiveInfluences();
        DrawMemories();
        DrawSpokenOrders();
        DrawOracleSessions();
        DrawLetters();
        DrawMindChannels();
        DrawLanguages();
        DrawInterviews();
        DrawSurveyReport();
        DrawNatureFindings();
        DrawWallTargets();
        foreach(var spell in SpellBook.spells){
            bool eligible=System.Linq.Enumerable.Any(EligibleCasters(spell));
            if(onlyClassSpells&&!eligible)continue;
            var direct=DirectSpell.Find(spell.name);
            string chinese=!string.IsNullOrEmpty(spell.chineseName)?spell.chineseName:direct!=null?direct.Chinese:spell.name=="Acid Splash"?"酸液飞溅":spell.name=="Alarm"?"警报术":spell.name=="Goodberry"?"神莓术":spell.name=="Find Familiar"?"召唤魔宠":spell.name=="Teleport"?"传送术":spell.name=="Plane Shift"?"异界传送":spell.name=="Gate"?"异界之门":"";
            if(spellSearch!=""&&(spell.name+chinese).IndexOf(spellSearch,StringComparison.OrdinalIgnoreCase)<0)continue;
            bool available=direct!=null||spell.name=="Acid Splash";
            bool reactionSpell = ReactionSpells.Contains(spell.name);
            bool learningOnly = LearningOnly.Contains(spell.name);
            string status=reactionSpell?"反应触发时选择施放":available?(spell.name=="Reincarnate"?"复生与新躯体已接入 · 部分种族特性待接入":spell.name=="Polymorph"?"战斗结算已接入 · "+BeastAttack.Supported.Length+"种地面形态":"战斗结算已接入"):learningOnly?((spell.name=="Alarm"?alarmLearned:learnedUtilitySpells.Contains(spell.name))?"已学习 · 战斗禁用":"可学习 · 战斗禁用"):"待接入";
            string text=(chinese==""?spell.name:chinese+" · "+spell.name)+"\n"+(spell.level==0?"戏法":spell.level+"环")+" · "+SchoolChinese(spell.school)+" · "+status;
            string tooltip=spell.name=="Hellish Rebuke"?"炼狱叱喝｜Hellish Rebuke\n一环塑能 · 反应 · 声音、姿势\n受到60尺内可见生物的伤害后可消耗反应。伤害来源敏捷豁免，失败2d10火焰，成功减半；每升环+1d10。守护之链转移不触发。":spell.name=="Counterspell"?CounterspellRules.Summary:reactionSpell?"护盾术｜Shield\n一环防护 · 反应 · 声音、姿势\n被攻击命中或成为魔法飞弹目标时选择施放。AC+5，免疫魔法飞弹，至下一玩家回合开始。选择前隐藏命中骰值与总值。":direct!=null?direct.Summary:spell.name=="Acid Splash"?AcidSplash.Summary:spell.name=="Alarm"?AlarmSpell.Summary:spell.name+"\n施法时间："+spell.castingTime+"\n距离："+spell.range+"\n成分："+string.Join("、",spell.components)+"\n持续："+spell.duration+"\n"+(learningOnly?LearningScopeSummary(spell.name):"效果待接入。");
            bool previous=GUI.enabled;GUI.enabled=eligible&&(available||(learningOnly&&!combat.BattleStarted));
            if(GUILayout.Button(new GUIContent(text,tooltip),new GUIStyle(button){fixedHeight=76,fontSize=17})){
                if(learningOnly){learnedUtilitySpells.Add(spell.name);if(spell.name=="Alarm")alarmLearned=true;}
                else {selectedSpellName=spell.name;directSlotLevel=Math.Max(1,spell.level);directTargetPlayer=direct!=null&&(direct.Name=="Protection from Poison"||direct.Name=="Jump"||direct.Name=="Lesser Restoration"||direct.Name=="Arcane Vigor"||direct.Name=="Detect Evil and Good"||direct.Name=="Mage Armor"||direct.Name=="Shillelagh"||direct.Healing||direct.Stable||IsSenseSpell(direct.Name)||direct.Name=="Mirror Image"||direct.Name=="Death Ward"||direct.Name=="Darkvision"||direct.Name=="Guidance"||direct.Name=="Enhance Ability"||direct.Name=="False Life"||IsTimedBuff(direct.Name)||direct.Name=="Protection from Energy"||direct.Name=="Blade Ward"||direct.Name=="Shield of Faith"||direct.Name=="Aid"||direct.Name=="Armor of Agathys"||direct.Name=="Bless");directBothTargets=false;trueSeeingWilling=false;energyTargetWilling=false;visionWilling=false;}
            }
            GUI.enabled=previous;GUILayout.Space(6);
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    SpellMetadata SelectedSpellMetadata() => SpellInfo(selectedSpellName);
    SpellMetadata SourceMetadata(SpellMetadata info)=>WishCopy(info.name)?SpellInfo(WishName):info;
    void DrawDirectSpellPanel()
    {
        if(RevivalRules.Supported(selectedSpellName)){selectedSpellName="";panel="aftermath";DrawAftermath();return;}
        if(selectedSpellName=="Dancing Lights"){DrawDancingLightsPanel(false);return;}
        if(selectedSpellName=="Gust of Wind"){DrawGustWindPanel();return;}
        if(selectedSpellName=="Conjure Barrage"){DrawBarragePanel();return;}
        if(selectedSpellName=="Lightning Bolt"||selectedSpellName=="Sunbeam"){DrawLineSpellPanel();return;}
        if(selectedSpellName=="Prismatic Spray"||selectedSpellName=="Fear"||selectedSpellName=="Cone of Cold"||selectedSpellName=="Burning Hands"||selectedSpellName=="Color Spray"){DrawBurningHandsPanel();return;}
        if(selectedSpellName=="Light"){DrawLightSpellPanel();return;}
        var definition=DirectSpell.Find(selectedSpellName);var metadata=SelectedSpellMetadata();
        if(definition==null||metadata==null){selectedSpellName="";return;}
        Surface(new Rect(350,110,480,745),paperTexture);
        bool copy=WishCopy(definition.Name);
        if(Btn(new Rect(720,125,90,46),"返回")){selectedSpellName=copy?WishName:"";wishCopy="";directSlotLevel=9;return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));
        directSpellScroll=GUILayout.BeginScrollView(directSpellScroll);
        if(copy)GUILayout.Label("祈愿术复制 · 九环动作，仅需声音，使用祈愿术施法属性",label);
        GUILayout.Label(definition.Chinese,heading);GUILayout.Label(definition.Summary,label);
        if(map.PlayerAquatic.Submerged&&!WaterBreathingAllowed(true)&&(copy||Array.IndexOf(metadata.components,"声音")>=0))GUILayout.Label("水下声音施法会立即结束屏息并呛水，本回合末开始累积窒息力竭。",small);
        var casters=System.Linq.Enumerable.ToArray(EligibleCasters(copy?SpellInfo(WishName):metadata));
        if(Array.IndexOf(casters,directCastingClass)<0&&casters.Length>0)directCastingClass=casters[0];
        foreach(int caster in casters)if(GUILayout.Button((caster==directCastingClass?"✓ ":"")+CasterLabel(caster)+" · "+PlayerAttributes.Names[SpellAbilityIndex(caster)],button))directCastingClass=caster;
        int modifier=AcidSplash.Modifier(attributes[SpellAbilityIndex(directCastingClass)]);
        GUILayout.Label("施法调整值 "+modifier+" · 法术命中 +"+(classes.ProficiencyBonus+modifier+PlayerAquaticD20Penalty)+" · 豁免DC "+(8+classes.ProficiencyBonus+modifier),small);
        if(!copy)DrawSpeciesSpellResource(definition);
        if(definition.Level>0){bool slotEnabled=GUI.enabled;GUI.enabled=slotEnabled&&!(directCastingClass==SpeciesSpellRules.Caster&&useSpeciesFreeCast);GUILayout.Label("施法环阶（法术位资源暂不扣除）",small);directSlotLevel=GUILayout.SelectionGrid(directSlotLevel-definition.Level,System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(definition.Level,(copy?9:10)-definition.Level),x=>x.ToString())),Math.Min(9,10-definition.Level),new GUIStyle(button){fontSize=16,fixedHeight=34})+definition.Level;GUI.enabled=slotEnabled;}
        var route = SpellRoutes.Find(definition.Name);
        if (route != null) route.Draw();
        else if(definition.Name=="Conjure Volley")DrawVolleyChoices();
        else if(definition.Name==LightningArrowName)GUILayout.Label("仅在自身回合远程武器命中或失手后立即选择，不能从法术书直接施放。替换原武器伤害、属性与魔法加值，以及印记等附带效果；原目标不承受溅射，玩家与盟友仍可能被溅射。",small);
        else if(definition.Name=="Ensnaring Strike")DrawEnsnaringInfo();
        else if(definition.Name==AlterSelfName)DrawAlterChoices();
        else if(definition.Name==ForesightName)DrawForesightChoices();
        else if(definition.Name==FriendsName)DrawFriendsChoices();
        else if(definition.Name=="Enthrall")DrawEnthrallChoices();
        else if(IsCharmSpell(definition.Name))DrawCharmChoices(definition.Name);
        else if(definition.Name=="Calm Emotions")DrawCalmChoices();
        else if(definition.Name=="Hail of Thorns")GUILayout.Label("仅在自己的回合远程武器命中后立即触发，选择施法环阶及武器／法术伤害先后；范围包含玩家与盟友。不可从法术书直接施放。",small);
        else if(definition.Name=="Banishing Smite")GUILayout.Label("自身回合近战命中后选择，附赠动作追加5d10力场（暴击10d10）。实际HP至少减少1点且剩余≤50时魅力豁免，失败暂时放逐；专注1分钟，结束始终返回，不按生物类型永久离场。",small);
        else if(definition.Name=="Staggering Smite")GUILayout.Label("自身回合近战命中后选择惊惧斩，消耗附赠动作。4d6心灵，每升环＋1d6，暴击翻倍；感知豁免失败震慑至施法者下回合结束，无需专注。",small);
        else if(definition.Name=="Blinding Smite")GUILayout.Label("自身回合近战命中后选择致盲斩；三环3d8光耀，每升环＋1d8。目标直接目盲，回合末体质豁免成功结束；无需专注。不能直接从法术书施放。",small);
        else if(definition.Name=="Shining Smite")GUILayout.Label("自身回合近战命中后选择闪耀斩；二环2d6光耀，每升环＋1d6。专注至多1分钟，目标5尺明亮光照、被攻击有优势、不能受益于隐形。不能直接从法术书施放。",small);
        else if(definition.Name=="Wrathful Smite")GUILayout.Label("自身回合近战命中后选择激愤斩；每环1d6暗蚀，感知豁免失败恐慌，每回合末重复豁免成功结束。不能直接从法术书施放。",small);
        else if(definition.Name=="Thunderous Smite")GUILayout.Label("在自身回合近战命中后选择雷鸣斩；额外2d6雷鸣，每升环＋1d6。力量豁免失败推离10尺并倒地，成功不减伤。不能直接从法术书施放。",small);
        else if(definition.Name=="Divine Smite")GUILayout.Label("在自身回合近战命中后，从斩击弹窗选择神圣斩；一环2d8光耀，每升环＋1d8，邪魔／亡灵另＋1d8。不能直接从法术书施放。",small);
        else if(definition.Name=="Searing Smite")DrawSearingSmiteInfo();
        else if(definition.Name==AnimalShapesName)DrawAnimalShapesChoices();
        else if(IsPointBurst(definition))DrawPointBurstChoices(definition);
        else if(definition.Name=="Power Word Fortify")DrawFortifyAllocation();
        else if(IsSimpleEmanation(definition.Name))DrawEmanationTargets(definition);
        else if(definition.Name=="Misty Step"||definition.Name=="Expeditious Retreat")DrawMobilityChoices(definition);
        else if(definition.Name=="Darkness"||definition.Name=="Daylight"||definition.Name=="Fog Cloud")DrawVisionSpellChoices(definition);
        else if(definition.Name=="True Strike"){GUILayout.Label("武器："+selectedWeapon.Name+" · "+selectedWeapon.DamageDice+" · "+selectedWeapon.RangeText,small);trueStrikeRadiant=GUILayout.Toggle(trueStrikeRadiant,"将武器基础伤害改为光耀（否则为"+selectedWeapon.DamageType+"）",label);}
        else if(definition.Name=="Thunderwave")GUILayout.Label("确认后选择15尺立方方向并预览范围。",small);
        else if(definition.Name=="Eldritch Blast")DrawMissileTargets(definition.DiceCount(classes.TotalLevel,1),"魔能束","每束分别选择目标，独立攻击并造成1d10力场伤害。");
        else if(definition.Name=="Scorching Ray")DrawMissileTargets(definition.DiceCount(classes.TotalLevel,directSlotLevel),"射线","每道射线单独攻击与伤害；先分配所有目标。");
        else if(definition.Name=="Magic Missile")DrawMissileTargets(definition.DiceCount(classes.TotalLevel,directSlotLevel));
        else if(definition.Name=="Spike Growth")GUILayout.Label("指定地面区域中心，所有生物均受影响。",small);
        else if(definition.Name=="Grease")GUILayout.Label("指定10尺方形地面区域，初始影响其中所有生物。",small);
        else if(definition.Name=="Entangle")GUILayout.Label("指定地面方形区域，初始影响除施法者外的范围内生物。",small);
        else {
        if(GUILayout.Button((directTargetPlayer?"✓ ":"")+"目标：玩家（自身）",button))directTargetPlayer=true;
        if(GUILayout.Button((!directTargetPlayer?"✓ ":"")+"目标：木桩 · "+monsterProfile.Label,button))directTargetPlayer=false;
        }
        if(definition.Name=="Bane"||definition.Name=="Bless"||definition.Name=="Aid"||definition.Name=="Mass Healing Word"||(definition.Name=="Jump"&&directSlotLevel>=2)||(definition.Name=="Blindness/Deafness"&&directSlotLevel>=3)||((definition.Control&&definition.Name!="Sleep"&&directSlotLevel>definition.Level)||(definition.Name=="Enhance Ability"&&directSlotLevel>=3))||(definition.Name=="Longstrider"&&directSlotLevel>=2)||(definition.Name=="Invisibility"&&directSlotLevel>=3))directBothTargets=GUILayout.Toggle(directBothTargets,definition.Name=="Bane"||definition.Name=="Aid"||definition.Name=="Bless"?"同时选择双方（至多3名目标）":definition.Name=="Mass Healing Word"?"同时选择双方（至多6名目标）":"同时选中玩家与木桩（升环额外目标）",label);
        else directBothTargets=false;
        if(definition.Name=="Darkvision")DrawVisionSpellChoices(definition);
        if(definition.Name=="True Seeing"&&!directTargetPlayer)trueSeeingWilling=GUILayout.Toggle(trueSeeingWilling,"确认木桩自愿接受真知术",label);
        if(definition.Name=="Spike Growth")DrawSpikeGrowthChoices();
        if(definition.Name=="Grease")DrawGreaseChoices();
        if(definition.Name=="Entangle")DrawEntangleChoices();
        if(definition.Name=="Enlarge/Reduce")DrawSizeChangeChoices();
        if(definition.Name=="Polymorph")DrawPolymorphChoices();
        if(definition.Name=="Sorcerous Burst")DrawSorcerousBurstChoices();
        if(definition.Name=="Shillelagh")DrawShillelaghOptions();
        if(definition.Name=="Thorn Whip")DrawThornWhipChoices();
        if(definition.Name=="Arcane Vigor")DrawArcaneVigorChoices();
        if(definition.Name=="Blindness/Deafness")DrawBlindnessDeafnessChoices();
        if(definition.Name=="Lesser Restoration")DrawLesserRestorationChoices();
        if(definition.Name=="Jump")DrawJumpChoices();
        if(definition.Name=="Mage Armor"&&!directTargetPlayer)energyTargetWilling=GUILayout.Toggle(energyTargetWilling,"确认木桩自愿接受法师护甲",label);
        DrawCheckBuffChoices(definition);
        if(definition.Name=="Hex")hexAbility=GUILayout.SelectionGrid(hexAbility,PlayerAttributes.Names,3,new GUIStyle(button){fontSize=16,fixedHeight=34});
        if(definition.Name=="Barkskin"&&!directTargetPlayer)energyTargetWilling=GUILayout.Toggle(energyTargetWilling,"确认木桩自愿接受树肤术",label);
        if(definition.Name=="Protection from Energy"){energyChoice=GUILayout.SelectionGrid(energyChoice,new[]{"强酸","寒冷","火焰","闪电","雷鸣"},3,new GUIStyle(button){fontSize=16,fixedHeight=34});if(!directTargetPlayer)energyTargetWilling=GUILayout.Toggle(energyTargetWilling,"确认木桩自愿接受该法术",label);}
        string reason=DirectSpellInvalidReason(definition,casters.Length>0);
        GUILayout.Label(reason==""?"距离合法 · 消耗"+(!copy&&definition.Bonus?"附赠动作":"动作"):reason,small);
        bool previous=GUI.enabled;GUI.enabled=reason=="";
        if(GUILayout.Button("确认施法",button)){panel="";if(definition.Name=="Thunderwave")BeginThunderwave(directCastingClass,directSlotLevel);else StartCoroutine(ResolveDirectSpell(definition,directTargetPlayer,directCastingClass,directSlotLevel));}
        GUI.enabled=previous;GUILayout.EndScrollView();GUILayout.EndArea();
    }
    string DirectSpellInvalidReason(DirectSpell spell,bool eligible)
    {
        if(Befuddled(0))return "摧心术阻止施法与魔法动作。";
        bool copy=WishCopy(spell.Name);
        if((copy||spell.Name==WishName)&&wishLost)return "本次训练已失去祈愿术。";
        if(copy&&(!CopySupported(spell)||directSlotLevel>8))return "只能复制已开放的八环及以下法术。";
        if(!eligible)return "当前职业与种族不可施放。";
        if(!StoneSpellAllowed(spell,directTargetPlayer))return "融身入石期间只能对自己施法。";
        string hutError=HutCastError(spell,directTargetPlayer,directSlotLevel);if(hutError!="")return hutError;
        if(DivinationTargetError(spell.Name,directTargetPlayer)!="")return DivinationTargetError(spell.Name,directTargetPlayer);
        string charmDamageError=CharmDamageSpellError(spell,directTargetPlayer);if(charmDamageError!="")return charmDamageError;
        if(spell.Name==LightningArrowName)return "仅在自身回合远程武器命中或失手后立即触发。";
        if(spell.Name=="Ensnaring Strike")return "仅在自身回合武器命中后立即触发，不能直接施放。";
        if(spell.Name=="Hail of Thorns")return "仅在自己的回合远程武器命中后立即触发。";
        if(spell.Name=="Searing Smite"||spell.Name=="Divine Smite"||spell.Name=="Thunderous Smite"||spell.Name=="Wrathful Smite"||spell.Name=="Shining Smite"||spell.Name=="Blinding Smite"||spell.Name=="Staggering Smite"||spell.Name=="Banishing Smite")return "仅在自身回合的近战命中后立即触发，不能直接施放。";
        if(banishment.Concentrating&&map.SceneOf(0)>0&&(SelectedSpellMetadata()?.concentration==true||spell.Name=="Prayer of Healing")&&spell.Name!="Banishment")return "请先结束当前半位面法术的专注，再选择返回场景中的新法术目标。";
        string speciesError=copy?"":SpeciesSpellCastError(spell.Name,directCastingClass,directSlotLevel);if(speciesError!="")return speciesError;
        if(page!="battle"||!map.Locked)return "部署完成后可施法。";
        if(rolling||spellTargeting||draggingToken>=0)return "请等待当前操作结束。";
        if(InOrb(0)&&spell.Name!="Disintegrate"&&spell.Range>0&&
            !(directTargetPlayer&&spell.Healing))return "弹力法球阻断外部施法路径，可先结束专注。";
        if(RevivalRules.Supported(spell.Name))return RevivalError(spell.Name,directTargetPlayer,false);
        bool aftermathLight=combat.Aftermath&&AftermathLightSpell(spell.Name);
        if(combat.Aftermath&&!PlayerTurnAllowed)return "请等待救援者结束回合。";
        if(aftermathLight?combat.PlayerHp<=0||combat.PlayerDead||combat.PlayerParalyzed||combat.PlayerFeignDeath:!combat.PlayerCanAct)return "玩家当前不能行动。";
        if(!playerResurrectionCaster.CanCast)return "复生术疲惫：完成长休前不能施法。";
        if(!CanCastInCurrentForm)return PlayerFormReplacesStatistics?"当前变形形态不能施法。":"荒野形态不能施法（德鲁伊18级解锁兽形施法）。";
        if(AntiActor(0))return "反魔法场内不能施法。";
        if(!SpellVoiceAllowed(true,copy?WishName:spell.Name))return "当前处于沉默或光辉风暴中，不能进行声音施法。";
        if(MockeryTargetError(spell,directTargetPlayer)!="")return MockeryTargetError(spell,directTargetPlayer);
        if(!ArmorSpellAllowed(copy?WishName:spell.Name))return PlayerArmorUntrained?"未受训护甲使玩家不能施法。":"双手被武器／盾牌／焰刃占用，请先空出一只手执行姿势成分。";
        if(spell.Name=="True Strike"&&(weaponGrip.Stowed||WeaponHandError(selectedWeapon)!=""))return "克敌机先需要可使用的已持握武器。";
        if(!copy&&spell.Bonus?!combat.BonusActionAvailable:!(aftermathLight?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable))return "没有可用的"+(spell.Bonus?"附赠动作":"施法动作")+"。";
        var route = SpellRoutes.Find(spell.Name);
        if (route != null)
        {
            string touch = ShellSpellError(0,DirectTouchTarget(spell.Name,directTargetPlayer),spell.Name);
            if (touch != "") return touch;
            return route.Error(new SpellInput(directTargetPlayer, directCastingClass, directSlotLevel));
        }
        if(spell.Name=="Shillelagh")return !directTargetPlayer?"橡棍术只作用于自身持有的武器。":ShillelaghError();
        if(spell.Name=="Mage Armor"&&MageArmorError(directTargetPlayer)!="")return MageArmorError(directTargetPlayer);
        if(spell.Name=="Detect Evil and Good"&&DetectEvilGoodError(directTargetPlayer)!="")return DetectEvilGoodError(directTargetPlayer);
        if(spell.Name=="Arcane Vigor")return ArcaneVigorError(directTargetPlayer,directSlotLevel);
        if(spell.Name=="Dancing Lights")return DancingLightsError();
        if(spell.Name=="Conjure Barrage"||spell.Name=="Conjure Volley")return ConjuredWeaponsError(spell.Name=="Conjure Volley");
        if(spell.Name=="Cone of Cold")return ConeOfColdError();
        if(spell.Name=="Finger of Death")return FingerOfDeathError(directTargetPlayer);
        if(spell.Name=="Gust of Wind")return GustWindError();
        if(spell.Name==AlterSelfName)return AlterSelfError();
        if(spell.Name==ForesightName)return ForesightError();
        if(spell.Name==FriendsName)return FriendsError();
        if(spell.Name=="Enthrall")return EnthrallError();
        if(IsCharmSpell(spell.Name))return CharmError(spell.Name,directSlotLevel);
        if(spell.Name=="Calm Emotions")return CalmError();
        if(spell.Name==AnimalShapesName)return AnimalDraftCastError();
        if(spell.Name=="Color Spray")return ColorSprayError();
        if(spell.Name=="Fear"){BreathTemplate fear;return worldRounds<0||worldRounds>long.MaxValue-10?"世界时间超出范围。":PlayerBurningTemplate(out fear,30)?"":"请选择有效的30尺锥形源点与方向。";}
        if(spell.Name=="Burning Hands")return BurningHandsError();
        if(spell.Name=="Lightning Bolt")return LightningBoltError();
        if(spell.Name=="Light")return LightSpellError();
        string shellTouch=ShellSpellError(0,directTargetPlayer?0:-1,spell.Name);if(shellTouch!="")return shellTouch;
        if(spell.Name=="Spike Growth")return SpikeGrowthError();
        if(spell.Name=="Grease")return GreaseError();
        if(spell.Name=="Entangle")return EntangleError();
        if(spell.Name=="Enlarge/Reduce")return SizeChangeError(directTargetPlayer);
        if(spell.Name=="Ray of Enfeeblement")return EnfeeblementError(directTargetPlayer);
        if(spell.Name=="Protection from Poison")return PoisonProtectionError(directTargetPlayer);
        if(spell.Name=="Jump")return JumpSpellError(directTargetPlayer,directSlotLevel,directBothTargets);
        if(spell.Name=="Blindness/Deafness")return BlindnessDeafnessError(directTargetPlayer,directSlotLevel,directBothTargets);
        if(spell.Name=="Lesser Restoration")return LesserRestorationError(directTargetPlayer,lesserRestorationCondition);
        if((spell.Name=="Blur"||spell.Name=="See Invisibility")&&!directTargetPlayer)return "此法术只能作用于自身。";
        if(spell.Name=="True Seeing"&&!directTargetPlayer&&!trueSeeingWilling)return "真知术需要自愿目标。";
        if(spell.Name=="Polymorph"){string error=PolymorphError();if(error!="")return error;}
        if(IsPointBurst(spell))return PointBurstError(spell);
        if(spell.Name=="Mirror Image"&&!directTargetPlayer)return "镜像术只能作用于自身。";
        if(spell.Name=="Armor of Agathys"&&!directTargetPlayer)return "黯冰狱铠只能作用于自身。";
        if(SpellRequiresSight(spell.Name)&&(!directTargetPlayer||directBothTargets)&&!PlayerSeesMonster&&spell.Name!="Magic Missile"&&spell.Name!="Power Word Fortify")return "此法术需要看见所选目标。";
        if(spell.Name=="Misty Step")return MistyStepError();
        if(spell.Name=="Expeditious Retreat")return "";
        if(IsVisionSpell(spell.Name))return VisionSpellError(spell);
        if(spell.Name=="Power Word Fortify")return FortifyInvalidReason();
        if(spell.Name=="Blade Ward"&&!directTargetPlayer)return "剑刃防护只能作用于自身。";
        if(spell.Name=="Guidance"&&!directTargetPlayer&&!energyTargetWilling)return "指引术需要自愿目标，请先确认。";
        if(spell.Name=="Barkskin"&&!directTargetPlayer&&!energyTargetWilling)return "树肤术需要自愿目标，请先确认。";
        if(spell.Name=="Protection from Energy"&&!directTargetPlayer&&!energyTargetWilling)return "此法术需要自愿目标，请确认木桩是否接受。";
        if((spell.Name=="Divine Favor"||spell.Name=="Magic Weapon")&&!directTargetPlayer)return "此法术当前仅可用于自身或玩家装备的武器。";
        if(spell.Name=="Magic Weapon"){if(PlayerInBeastForm)return "武器已融入兽形，当前不能触碰。";string e=ElementalWeaponError(PlayerWeaponObject(selectedWeapon));if(e!="")return e;}
        if(spell.Name=="True Strike"){if(IsWildShaped)return "武器已融入兽形，当前无法使用。";if(!selectedWeapon.CanReach(map.DistanceFeet))return "目标超出当前武器射程。";return "";}
        if(spell.Name=="Thunderwave"||IsSimpleEmanation(spell.Name))return "";
        if(spell.Name=="Magic Missile"||spell.Name=="Scorching Ray"||spell.Name=="Eldritch Blast")return MissileTargetError(spell.DiceCount(classes.TotalLevel,directSlotLevel));
        if(spell.Name=="False Life"&&!directTargetPlayer)return "虚假生命只能以自身为目标。";
        int distance=directTargetPlayer?0:map.DistanceFeet;
        if(directBothTargets)distance=map.DistanceFeet;
        if(spell.Control&&(!directTargetPlayer||directBothTargets)&&!spell.AllowsCreatureType(MagicalType(-1)))return "目标类型不合法：木桩不是类人生物。";
        if(distance>spell.EffectiveRange(classes.TotalLevel))return "超出射程：目标 "+distance+" 尺。";
        if(!LocationKnown(0,directTargetPlayer?0:-1))return "目标位置未知，不能直接指定；仍可施放范围法术。";
        if(directTargetPlayer?combat.PlayerDead:combat.Hp==0)return "死亡目标不能接受此法术。";
        if(spell.Stable&&(!directTargetPlayer||combat.PlayerHp!=0))return "维生术需要生命为0且未死亡的目标。";
        return "";
    }
    int spellCastSequence;
    IEnumerator ResolveDirectSpell(DirectSpell spell,bool targetPlayer,int caster,int slotLevel,bool embedded=false,bool sanctuaryChecked=false){
        long token=senses.Token(true,worldRounds);int sequence=spellCastSequence;
        bool copy=!embedded&&WishCopy(spell.Name);
        if(copy)wishCasting=true;
        try{
            yield return ResolveDirectSpellCore(spell,targetPlayer,caster,slotLevel,embedded,sanctuaryChecked);
            if(copy&&instantMinute!=null){
                rolling=true;var finish=instantMinute;instantMinute=null;yield return finish();
            }
        }finally{
            if(copy){wishCasting=false;instantMinute=null;wishCopy="";rolling=false;}
        }
        yield return DrainObjectOverflows();
        if(PendingTerrainCount>0){bool restoreBusy=embedded||rolling;rolling=true;yield return DrainGreaseEntries();rolling=restoreBusy;}
        if(!embedded&&sequence!=spellCastSequence)BreakOrdinaryInvisibility(true,"施法",token);
    }
    IEnumerator ResolveDirectSpellCore(DirectSpell spell,bool targetPlayer,int caster,int slotLevel,bool embedded,bool sanctuaryChecked)
    {
        bool copy=!embedded&&wishCasting&&WishCopy(spell.Name);
        if((copy||spell.Name==WishName)&&wishLost)yield break;
        if(copy&&(!CopySupported(spell)||slotLevel>8||slotLevel<spell.Level||
            !System.Linq.Enumerable.Contains(EligibleCasters(SpellInfo(WishName)),caster)))yield break;
        if(spell.Name==LightningArrowName||spell.Name=="Ensnaring Strike"||spell.Name=="Hail of Thorns"||spell.Name=="Searing Smite"||spell.Name=="Divine Smite"||spell.Name=="Thunderous Smite"||spell.Name=="Wrathful Smite"||spell.Name=="Shining Smite"||spell.Name=="Blinding Smite"||spell.Name=="Staggering Smite"||spell.Name=="Banishing Smite")yield break;
        if(!StoneSpellAllowed(spell,targetPlayer))yield break;
        if(!embedded&&HutCastError(spell,targetPlayer,slotLevel)!="")yield break;
        if(DivinationTargetError(spell.Name,targetPlayer)!="")yield break;
        if(RevivalRules.Supported(spell.Name)){yield return CastRevival(spell.Name,targetPlayer,false);yield break;}
        if(!copy&&SpeciesSpellCastError(spell.Name,caster,slotLevel)!="")yield break;
        var route = SpellRoutes.Find(spell.Name);
        if ((spell.Name=="Prismatic Wall"||System.Array.IndexOf(WallNames,spell.Name)>=0) && PlanWall(spell.Name).Error!="") yield break;
        if(spell.Name=="Forcecage"&&PlanCage().Error!=""||spell.Name=="Dimension Door"&&PlanDoor().Error!="")yield break;
        var prepared = route?.Prepare(new SpellInput(targetPlayer, caster, slotLevel));
        if (route != null && prepared == null) yield break;
        bool charmEngagedBeforeCast=combat.BattleStarted&&!combat.Aftermath;
        var charmSelected=IsCharmSpell(spell.Name)?new List<int>(charmTargets):null;
        var enthrallSelected=spell.Name=="Enthrall"?new List<int>(enthrallTargets):null;
        var enthrallFighting=enthrallSelected==null?null:CaptureEnthrallFighting(enthrallSelected,charmEngagedBeforeCast);
        int alterSelected=alterMode,alterGrowthSelected=alterGrowth,alterMass;int.TryParse(alterPounds,out alterMass);string alterLook=alterAppearance;if(spell.Name==AlterSelfName&&AlterSelfError()!="")yield break;
        int foresightSelected=foresightTarget;if(spell.Name==ForesightName&&ForesightError()!="")yield break;
        PreparedAnimalShape animalSelected=null;string animalError;if(spell.Name==AnimalShapesName&&(animalDraftLater||!TryPrepareAnimalDraft(out animalSelected,out animalError)))yield break;
        int friendsSelected=friendsTarget;bool friendsFighting=spell.Name==FriendsName&&charmEngagedBeforeCast&&CharmEngagementTarget(friendsSelected),friendsRepeated=false;if(spell.Name==FriendsName&&FriendsError()!="")yield break;
        if(spell.Name=="Enthrall"&&EnthrallError()!="")yield break;
        if(IsCharmSpell(spell.Name)&&CharmError(spell.Name,slotLevel)!="")yield break;
        if(CharmDamageSpellError(spell,targetPlayer,slotLevel)!="")yield break;
        var entangleAnchor = spell.Name=="Calm Emotions" || spell.Name=="Conjure Volley" || spell.Name=="Conjure Barrage" ||
            spell.Name=="Spike Growth" || spell.Name=="Grease" || spell.Name=="Entangle" ? SelectedSpellPoint() : default;
        int sizeDelta=sizeEnlarge?1:-1;bool sizeConsent=sizeWilling;var chosenSizeAnchor=sizeAnchor;
        bool blindnessBoth=directBothTargets,blindnessPlayer=blindnessPlayerMode==0,blindnessMonster=blindnessMonsterMode==0;
        int restorationCondition=lesserRestorationCondition;bool jumpBoth=directBothTargets;
        if(ShellSpellError(0,DirectTouchTarget(spell.Name,targetPlayer),spell.Name)!="")yield break;
        if(!SpellVoiceAllowed(true,copy?WishName:spell.Name))yield break;
        if(MockeryTargetError(spell,targetPlayer)!="")yield break;
        if(!ArmorSpellAllowed(copy?WishName:spell.Name))yield break;
        if(spell.Name=="True Strike"&&(weaponGrip.Stowed||WeaponHandError(selectedWeapon)!=""))yield break;
        if(spell.Name=="Mage Armor"&&MageArmorError(targetPlayer)!="")yield break;
        if(spell.Name=="Detect Evil and Good"&&DetectEvilGoodError(targetPlayer)!="")yield break;
        if(spell.Name=="Arcane Vigor"&&ArcaneVigorError(targetPlayer,slotLevel)!="")yield break;
        if(spell.Name=="Dancing Lights"&&DancingLightsError()!="")yield break;
        bool conjuredVolley=spell.Name=="Conjure Volley";var conjuredSelected=conjuredVolley||spell.Name=="Conjure Barrage"?new HashSet<int>(conjuredVolley?volleySelected:barrageSelected):null;
        BreathTemplate coldAim=default(BreathTemplate);if(spell.Name=="Cone of Cold"&&!PlayerBurningTemplate(out coldAim,60))yield break;
        BreathTemplate barrageAim=default(BreathTemplate);if(spell.Name=="Conjure Barrage"&&!PlayerBarrageTemplate(out barrageAim))yield break;
        if((spell.Name=="Conjure Barrage"||conjuredVolley)&&ConjuredWeaponsError(conjuredVolley)!="")yield break;
        BreathTemplate lightningAim=default(BreathTemplate);if(spell.Name=="Lightning Bolt"&&!PlayerLightningTemplate(out lightningAim))yield break;
        BreathTemplate fearAim=default(BreathTemplate);if(spell.Name=="Fear"&&!PlayerBurningTemplate(out fearAim,30))yield break;
        BreathTemplate burningAim=default(BreathTemplate);if((spell.Name=="Burning Hands"||spell.Name=="Color Spray")&&!PlayerBurningTemplate(out burningAim))yield break;
        if(spell.Name=="Color Spray"&&ColorSprayError()!="")yield break;
        if(spell.Name=="Finger of Death"&&FingerOfDeathError(targetPlayer)!="")yield break;
        BreathTemplate gustAim=default;if(spell.Name=="Gust of Wind")PlayerGustTemplate(out gustAim);int gustEdge=gustChoice.Edge,gustOffset=gustChoice.Offset;if(spell.Name=="Gust of Wind"&&GustWindError()!="")yield break;
        bool selectingCalm = spell.Name=="Calm Emotions";
        var calmSelectedModes = selectingCalm ? new Dictionary<int,int>(calmModes) : null;
        var calmSelectedToward = selectingCalm ? new Dictionary<int,HashSet<int>>() : null;
        var calmSelectedWilling = selectingCalm ? new HashSet<int>(calmWilling) : null;
        if(spell.Name=="Calm Emotions"){if(CalmError()!="")yield break;foreach(int actor in CalmTargets(entangleAnchor))calmSelectedToward[actor]=new HashSet<int>(CalmDraftToward(actor));}
        if(spell.Name=="Magic Weapon"&&(PlayerInBeastForm||ElementalWeaponError(PlayerWeaponObject(selectedWeapon))!=""))yield break;
        int lightTarget=lightObjectId,lightR=0,lightG=0,lightB=0;if(spell.Name=="Light"&&(LightSpellError()!=""||!LightColors(out lightR,out lightG,out lightB)))yield break;
        if(spell.Name=="Spike Growth"&&SpikeGrowthError()!="")yield break;
        if(spell.Name=="Grease"&&GreaseError()!="")yield break;
        if(spell.Name=="Entangle"&&EntangleError()!="")yield break;
        if(spell.Name=="Enlarge/Reduce"&&SizeChangeError(targetPlayer)!="")yield break;
        if(spell.Name=="Ray of Enfeeblement"&&EnfeeblementError(targetPlayer)!="")yield break;
        if(spell.Name=="Protection from Poison"&&PoisonProtectionError(targetPlayer)!="")yield break;
        if(spell.Name=="Jump"&&JumpSpellError(targetPlayer,slotLevel,jumpBoth)!="")yield break;
        if(spell.Name=="Blindness/Deafness"&&BlindnessDeafnessError(targetPlayer,slotLevel,blindnessBoth)!="")yield break;
        if(spell.Name=="Lesser Restoration"&&LesserRestorationError(targetPlayer,restorationCondition)!="")yield break;
        if(spell.Name=="Polymorph"&&PolymorphError()!="")yield break;
        if(spell.Name=="Shillelagh"&&(!targetPlayer||ShillelaghError()!=""))yield break;
        if(!embedded){
            bool paid=!copy&&spell.Bonus
                ? (combat.Aftermath?combat.TryUseAftermathBonusAction():combat.TryUseBonusAction())
                : AftermathLightSpell(spell.Name)?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction();
            if(!paid)yield break;
        }
        if(!embedded){if(spell.Name==ForesightName)foresight.Clear();NoteMemoryTarget(spell,targetPlayer,slotLevel);NoteDuelCast(spell,targetPlayer,slotLevel);if(spell.Name==FriendsName)friendsRepeated=BeginFriendsCast(friendsSelected);spellCastSequence++;if(!copy)ConsumeSpeciesSpell(spell.Name,caster);PlayerCastWhileSubmerged(copy?WishName:spell.Name);}
        rolling=true;logScroll=Vector2.zero;
        if(spell.Name==HutName)EndHut("再次尝试施放");
        if(spell.Name=="Produce Flame")EndProduceFlame();
        if(spell.Name=="Light")EndLightSpell("再次施放光亮术");
        bool slowAtCast=Slowed(0);
        if (fixedGlobe!=null&&!embedded&&SpellInfo(spell.Name)?.concentration==true || route?.StartFocus == true || spell.Name==BestowName&&slotLevel<5 || ImageFocus(spell.Name,slotLevel) || spell.Name == AlterSelfName || spell.Name == ForesightName ||
            spell.Name == FriendsName || spell.Name == "Calm Emotions" || spell.Name == "Fear" ||
            spell.Name == "Gust of Wind" || spell.Name == "Dancing Lights" || spell.Name == "Spike Growth" ||
            spell.Name == "Entangle" || spell.Name == "Enlarge/Reduce" || spell.Name == "Ray of Enfeeblement")
            EndConcentration("开始新的专注法术");
        if(globeBursts.Count>0){
            yield return DrainGlobes();
            if(combat.PlayerDead||combat.PlayerHp==0||!combat.PlayerCanAct&&!combat.Aftermath){if(!embedded)rolling=false;yield break;}
        }
        if(deathThroes.Count>0){
            yield return DrainDamageEffects();
            if(!combat.PlayerCanAct){if(!embedded)rolling=false;yield break;}
        }
        var interruption=new SpellInterruption();yield return TryInterruptSpell(true,copy?WishName:spell.Name,interruption,slowAtCast,embedded||spell.Level==0&&!copy?0:copy?9:slotLevel);
        if(interruption.Cancelled){if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Mind Spike")EndConcentration("开始新的专注法术");
        if(!sanctuaryChecked&&SanctuaryPrimaryDamage(spell)){var sanctuary=new SanctuaryPlan(targetPlayer?0:-1,"整次法术");yield return PrepareSanctuary(0,sanctuary,spell.EffectiveRange(classes.TotalLevel),SanctuarySpellSight(spell.Name),true);if(!sanctuary.Accepted){if(!embedded)rolling=false;yield break;}targetPlayer=sanctuary.Targets[0]==0;NoteDuelSpellTarget(sanctuary.Targets[0]);}
        using(BeginSpellImpact(0,copy?9:spell.Level==0?0:slotLevel,embedded,spell.Name)){
        if(ExcludedDirectSpell(spell,targetPlayer,prepared!=null)){if(!embedded)rolling=false;yield break;}
        ObserveStoppedSpell(spell,targetPlayer,slotLevel);
        RememberDispelLevel(spell,targetPlayer,slotLevel);
        var previousDispelFocus=dispelFocus;
        string previousFocusName=concentrationSpell;
        try {
        if (prepared != null)
        {
            var effect = prepared(new SpellInput(targetPlayer, caster, slotLevel));
            if (effect != null) yield return effect;
            if (!embedded) rolling = false;
            yield break;
        }
        int modifier=AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),bonus=classes.ProficiencyBonus+modifier;
        string damageType=spell.Name=="Sorcerous Burst"?BurstTypes[burstType]:spell.DamageType;
        string target=targetPlayer?"玩家":"木桩";bool critical=false,saveSucceeded=false;HitRetaliation selfHitRetaliation=null;
        if(spell.Name=="Shillelagh"){ApplyShillelagh(caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name==AnimalShapesName){yield return CommitAnimalBegin(animalSelected,()=>true,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Mage Armor"){ApplyMageArmor(targetPlayer);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Detect Evil and Good"){ApplyDetectEvilGood();if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Jump"){if(jumpBoth){ApplyJumpSpell(true);if(!ExcludedTarget(-1))ApplyJumpSpell(false);}else ApplyJumpSpell(targetPlayer);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Dancing Lights"){ApplyDancingLights();if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Conjure Barrage"||conjuredVolley){yield return ResolveConjuredWeapons(true,caster,slotLevel,conjuredVolley,barrageAim,entangleAnchor,conjuredSelected);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Cone of Cold"){yield return ResolveConeOfCold(true,caster,slotLevel,coldAim);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Finger of Death"){yield return ResolveFingerOfDeath(targetPlayer,caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Gust of Wind"){yield return CastGustWind(gustAim,gustEdge,gustOffset,caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name==AlterSelfName){CastAlterSelf(alterSelected,alterGrowthSelected,alterMass,alterLook,SpellAbilityIndex(caster));if(!embedded)rolling=false;yield break;}
        if(spell.Name==ForesightName){BeginForesight(foresightSelected);if(!embedded)rolling=false;yield break;}
        if(spell.Name==FriendsName){yield return CastFriends(friendsSelected,caster,friendsFighting,friendsRepeated);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Enthrall"){yield return CastEnthrall(enthrallSelected,caster,enthrallFighting);if(!embedded)rolling=false;yield break;}
        if(IsCharmSpell(spell.Name)){yield return CastCharm(spell.Name,caster,charmSelected,charmEngagedBeforeCast,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Calm Emotions"){yield return CastCalmEmotions(entangleAnchor,caster,calmSelectedModes,calmSelectedToward,calmSelectedWilling);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Fear"){yield return CastFear(fearAim,caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Color Spray"){yield return ResolveColorSpray(true,caster,burningAim);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Lightning Bolt"){yield return ResolveLightningBolt(true,caster,slotLevel,lightningAim);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Burning Hands"){yield return ResolveBurningHands(true,caster,slotLevel,burningAim);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Light"){ApplyLightSpell(lightTarget,lightR,lightG,lightB);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Spike Growth"){ResolveSpikeGrowth(entangleAnchor,caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Grease"){yield return ResolveGrease(entangleAnchor,caster,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Entangle"){yield return ResolveEntangle(entangleAnchor,caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Enlarge/Reduce"){yield return ResolveSizeChange(targetPlayer,caster,sizeDelta,sizeConsent,chosenSizeAnchor);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Ray of Enfeeblement"){yield return ResolveEnfeeblement(targetPlayer,caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Protection from Poison"){ApplyPoisonProtection(targetPlayer);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Lesser Restoration"){ApplyLesserRestoration(targetPlayer,restorationCondition);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Blindness/Deafness"){yield return ResolveBlindnessDeafness(targetPlayer,caster,slotLevel,blindnessBoth,blindnessPlayer,blindnessMonster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Arcane Vigor"){yield return ResolveArcaneVigor(caster,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Polymorph"){yield return ResolvePolymorph(targetPlayer,caster);if(!embedded)rolling=false;yield break;}
        if(IsSenseSpell(spell.Name)){ApplySenseSpell(spell,targetPlayer);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Ice Knife"){yield return ResolveIceKnife(targetPlayer,caster,slotLevel);if(!embedded)rolling=false;yield break;}
        if(IsPointBurst(spell)){yield return ResolvePointBurst(spell,caster,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Mirror Image"){mirrorImage.Cast(worldRounds);history.Insert(0,"镜像术：三个替身，持续1分钟，无需专注。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Death Ward"){ApplyDeathWard(targetPlayer);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Misty Step"||spell.Name=="Expeditious Retreat"){
            var failedEscape=new System.Collections.Generic.HashSet<int>();
            if(spell.Name=="Misty Step"&&TeleportDestination(out var landing))yield return CageEscape(0,landing,map.RiderBodySpaces,failedEscape);
            if(failedEscape.Count==0)ApplyMobilitySpell(spell);if(!embedded)rolling=false;yield break;}
        if(IsVisionSpell(spell.Name)){ApplyVisionSpell(spell,targetPlayer,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="True Strike"){yield return Roll(selectedWeapon,modifier,classes.ProficiencyBonus,"施法属性修正",false,"克敌机先",trueStrike:true,radiantWeapon:trueStrikeRadiant);if(!embedded)rolling=false;yield break;}
        if(IsSimpleEmanation(spell.Name)){yield return ResolveSimpleEmanation(spell,caster,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Guidance"||spell.Name=="Enhance Ability"){ApplyCheckBuff(spell,targetPlayer);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Magic Missile"){yield return ResolveMagicMissile(spell.DiceCount(classes.TotalLevel,slotLevel),caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Bane"){yield return ResolveBane(targetPlayer,caster,directBothTargets);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Hex"||spell.Name=="Hunter's Mark"){EndConcentration("开始新的专注法术");bool hex=spell.Name=="Hex";mark.Cast(hex,targetPlayer,hexAbility);concentrationSpell=spell.Chinese;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+MarkEffect.Duration(hex,slotLevel);history.Insert(0,spell.Chinese+"标记"+target+"，攻击检定命中额外1d6"+(hex?"死灵；所选属性检定劣势（不影响豁免）":"力场；寻找目标的察觉/求生优势")+"。玩家技能入口已接入对应属性劣势与寻找目标优势；场景探索结果由手动DC检定表示。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Bless"){EndConcentration("开始新的专注法术");concentrationSpell="祝福术";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;if(targetPlayer||directBothTargets)combat.PlayerBlessed=true;if(!targetPlayer||directBothTargets)combat.MonsterBlessed=true;history.Insert(0,"祝福术：选定目标攻击与豁免每次+1d4，专注至多1分钟。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Armor of Agathys"){agathys.Cast(slotLevel,worldRounds);combat.GrantPlayerTemporaryHp(slotLevel*5);history.Insert(0,"黯冰狱铠：获得"+(slotLevel*5)+"临时生命，近战命中反击"+(slotLevel*5)+"寒冷，至多1小时，临时生命耗尽时结束。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Power Word Fortify"){ApplyFortify();if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Aid"){ApplyAid(targetPlayer,slotLevel,directBothTargets);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Shield of Faith"){EndConcentration("开始新的专注法术");concentrationSpell="虔诚护盾";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+100;if(targetPlayer)combat.PlayerArmorBonus=2;else combat.MonsterArmorBonus=2;history.Insert(0,target+"护甲等级+2，专注至多10分钟。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Blade Ward"){EndConcentration("开始新的专注法术");concentrationSpell="剑刃防护";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;combat.PlayerBladeWard=true;history.Insert(0,"剑刃防护：攻击玩家的检定减去1d4，专注至多1分钟。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Protection from Energy"){EndConcentration("开始新的专注法术");concentrationSpell="防护能量";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+600;if(targetPlayer)combat.PlayerEnergyResistance=EnergyTypes[energyChoice];else combat.MonsterEnergyResistance=EnergyTypes[energyChoice];history.Insert(0,target+"获得"+DamageTypes.Names[EnergyTypes[energyChoice]]+"抗性，专注至多1小时。");if(!embedded)rolling=false;yield break;}
        if(IsTimedBuff(spell.Name)){ApplyTimedBuff(spell,targetPlayer,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Eldritch Blast"){yield return ResolveEldritchBlast(caster);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Scorching Ray"){yield return ResolveScorchingRays(caster,slotLevel);if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Power Word Kill"&&(targetPlayer?combat.PlayerHp:combat.Hp)<=100){if(targetPlayer)combat.KillPlayer();else combat.KillMonster(0);history.Insert(0,"律令死亡："+target+((targetPlayer?combat.PlayerDead:combat.Hp==0)?"生命不超过100，直接死亡。":"防死结界抵消本次直接死亡，生命不变。"));CheckBattleOutcome();if(!embedded)rolling=false;yield break;}
        if(spell.Control){yield return ResolveHoldPerson(spell,targetPlayer,caster,directBothTargets);if(!embedded)rolling=false;yield break;}
        if(spell.Stable){combat.StabilizePlayer();history.Insert(0,"维生术："+target+"稳定。");if(!embedded)rolling=false;yield break;}
        bool potent=spell.Level==0&&spell.Sides>0&&PotentCantrip&&!copy;
        bool partialCantrip=false;
        if(spell.Attack){
            bonus+=PlayerAquaticD20Penalty;
            // A hostile creature within 5 feet imposes ranged-attack disadvantage.
            bool disadvantage=EvilGoodAttackPenalty(0,targetPlayer?0:-1)||(!targetPlayer&&MonsterDodgeAgainst(0))||BlurDisadvantage(true,targetPlayer)||Visibility(true,targetPlayer)==2||!spell.Melee&&combat.MonsterCanAct&&MonsterSeesPlayer&&map.DistanceFeet<=5;
            bool advantage=fighter.ConsumeAdvantage(classes[0])||FaerieAdvantage(targetPlayer?0:-1,Visibility(true,targetPlayer)<2)||Visibility(targetPlayer,true)==2||(!targetPlayer&&(combat.MonsterHelpless||(combat.MonsterProne&&map.DistanceFeet<=5)));
            advantage=Entangled(targetPlayer)|combat.ConsumeGuidingLight(targetPlayer)||advantage;
            disadvantage=ResurrectionD20Disadvantage(true)|MentalDisadvantage(true)|Entangled(true)|RayAttackDisadvantage(true,SpellAbilityIndex(caster))||combat.PlayerPoisoned||combat.PlayerProne||disadvantage||(!targetPlayer&&combat.MonsterProne&&map.DistanceFeet>5);
            NoteSanctuaryAttack(0,targetPlayer?0:-1);advantage|=Foresight(0);bool rollHigh=advantage&&!disadvantage,rollLow=disadvantage&&!advantage;
            int first=UnityEngine.Random.Range(1,21),second=rollHigh||rollLow?UnityEngine.Random.Range(1,21):0;
            int value=rollHigh?Math.Max(first,second):rollLow?Math.Min(first,second):first,armor=AttackArmor(true,targetPlayer);
            LogAttackCover(true,targetPlayer);
            int blessing=combat.PlayerBlessed?UnityEngine.Random.Range(1,5):0,bane=combat.PlayerBaned?UnityEngine.Random.Range(1,5):0;bonus+=blessing-bane;
            int staticDie=StaticPenalty(0);
            if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(0,staticDie);}
            BreakOrdinaryInvisibility(true,"进行攻击检定");
            int wardPenalty=targetPlayer&&combat.PlayerBladeWard?UnityEngine.Random.Range(1,5):0;bonus-=wardPenalty;
            mirrorIntercepted=false;
            if(targetPlayer&&value!=1&&(value==20||value+bonus>=armor)){yield return ResolvePlayerHitDefense(value,value+bonus,true,PerceivesWithSpecialSense(true,true),AttackCover(true,true));armor=AttackArmor(true,true);}
            critical=value==20;dice=spell.Chinese+(spell.Melee?" · 近战法术攻击":" · 远程法术攻击");
            yield return PresentRoll(20,second>0?new[]{first,second}:new[]{first},(rollHigh?"优势，采用 ":rollLow?"劣势，采用 ":"采用 ")+value+" + "+bonus+" / 护甲 "+armor);
            if(blessing>0)yield return PresentRoll(4,new[]{blessing},"祝福术：本次攻击 +"+blessing);
            if(bane>0)yield return PresentRoll(4,new[]{bane},"灾祸术：本次攻击 -"+bane);
            if(wardPenalty>0)yield return PresentRoll(4,new[]{wardPenalty},"剑刃防护减值 "+wardPenalty);
            if(mirrorIntercepted){dice="镜像术拦截 · 本体伤害0";if(!embedded)rolling=false;yield break;}
            if(value==1||(!critical&&value+bonus<armor)){
                history.Insert(0,spell.Chinese+"对"+target+"：D20="+value+" + "+bonus+"，未命中。");
                fighter.RecordMiss(classes[0]);
                if(!potent){if(!embedded)rolling=false;yield break;}
                partialCantrip=true;
            }
        }
        if(!partialCantrip&&spell.Attack&&targetPlayer&&spell.Melee)selfHitRetaliation=CaptureHitRetaliation(0,true);
        if(!partialCantrip&&spell.Attack&&!targetPlayer&&combat.MonsterHelpless&&map.DistanceFeet<=5)critical=true;
        if(spell.SaveAbility>=0){
            int targetModifier=AcidSplash.Modifier((targetPlayer?attributes:monsterAttributes)[spell.SaveAbility]);
            if(targetPlayer)targetModifier=PlayerSavingThrowModifier(spell.SaveAbility);
            NoteFriendsSave(0);var armorSave=RollArmorSave(targetPlayer,spell.SaveAbility);int value=armorSave.Value,dc=8+bonus;bool automatic=(spell.SaveAbility==0||spell.SaveAbility==1)&&(targetPlayer?(combat.PlayerHelpless||combat.IsStunned(true)):combat.MonsterHelpless||combat.IsStunned(false));
            automatic=automatic||(spell.Name=="Blight"&&!targetPlayer&&MagicalType(-1)==12);
            dice=spell.Chinese+" · "+target+"豁免";
            var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(targetPlayer,automatic,adjustment,spell.SaveAbility,ignoreCover:spell.Name=="Sacred Flame");targetModifier+=adjustment.Value;
            if(!automatic)yield return PresentRoll(20,armorSave.Dice,value+" + "+targetModifier+" / DC "+dc);
            saveSucceeded=!automatic&&value+targetModifier>=dc;
            partialCantrip=saveSucceeded&&potent;
            if(saveSucceeded&&(!spell.HalfSave&&!partialCantrip||PowerBenefits(targetPlayer?0:-1))){history.Insert(0,spell.Chinese+"："+target+"豁免成功，伤害0。");if(!embedded)rolling=false;yield break;}
        }
        if(spell.Name=="Mind Spike"&&!saveSucceeded){mindSpike.Cast(targetPlayer,worldRounds);concentrationSpell=spell.Chinese;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+600;history.Insert(0,"心灵尖刺：持续知晓"+(targetPlayer?"玩家":"木桩")+"位置，目标的隐形对施法者失去效果；黑暗与云雾仍会遮挡视觉。");}
        int damageSides=spell.Name=="Toll the Dead"&&(targetPlayer?combat.PlayerHp<combat.PlayerMaxHp:combat.Hp<combat.MaxHp)?12:spell.Sides;
        int count=spell.DiceCount(classes.TotalLevel,slotLevel)*(critical?2:1),amount=0;
        bool maximize=spell.Healing&&SupremeHealing;
        int healingSlot=caster==SpeciesSpellRules.Caster||embedded?0:slotLevel;
        int[] rolls=new int[count];for(int i=0;i<count;i++){rolls[i]=maximize?damageSides:UnityEngine.Random.Range(1,damageSides+1);amount+=rolls[i];}
        if(spell.Healing)amount=Math.Max(0,amount+modifier);
        if(spell.Name=="False Life")amount+=4+5*(slotLevel-1);

        dice=spell.Chinese+(critical?" · 暴击":"")+" · "+count+"d"+damageSides;
        if(maximize)history.Insert(0,"至高治疗 · "+spell.Chinese+"治疗骰取最大值。");
        else yield return PresentRoll(damageSides,rolls,"骰值 ["+string.Join("+",rolls)+"]"+(spell.Healing?" + 施法属性 "+modifier:spell.Name=="False Life"?" + 固定加值 "+(4+5*(slotLevel-1)):"")+(saveSucceeded&&spell.HalfSave?"，豁免成功减半向下取整":"")+" = "+amount);
        if(spell.Name=="Sorcerous Burst"){var burst=new BurstDamage();yield return RollSorcerousBurstExtra(rolls,modifier,critical,burst);amount+=burst.Extra;}
        if(spell.Name=="False Life"){combat.GrantPlayerTemporaryHp(amount);history.Insert(0,"虚假生命：掷出临时生命 "+amount+"，当前保留 "+combat.PlayerTemporaryHp+"（不叠加）。");if(!embedded)rolling=false;yield break;}
        if(spell.Name=="Mass Healing Word"&&directBothTargets){int playerHeal=combat.HealPlayer(LifeHealingAmount(0,amount,(long)count*damageSides+modifier,healingSlot)),monsterHeal=ExcludedTarget(-1)?0:combat.HealMonster(LifeHealingAmount(-1,amount,(long)count*damageSides+modifier,healingSlot));ApplySteedLifeBond(playerHeal,spell.Level);BlessedHealer(healingSlot,monsterHeal>0);history.Insert(0,"群体治愈真言：玩家实际恢复 "+playerHeal+"，木桩实际恢复 "+monsterHeal+"；使用同组治疗骰结果。");dice="群体治愈真言 · 已结算";if(!embedded)rolling=false;yield break;}
        if(!spell.Healing&&spell.Sides>0)amount=SubclassSpellDamage(spell.Name,caster,damageType,amount);
        if(partialCantrip){
            var cantrip=new RayDamage();
            yield return ReduceRayDamage(true,amount,damageType,"强效戏法",cantrip);
            int half=AdjustCasterDamage(targetPlayer,cantrip.Amount/2,DamageTypes.Index(damageType));
            if(targetPlayer){combat.ApplyPlayerDamage(half,sourcePlayer:true);yield return MaintainConcentration(half);}
            else combat.ApplyDamage(half);
            dice="强效戏法 · "+half+" "+damageType;
            history.Insert(0,spell.Chinese+" · "+target+"受到 "+half+" 点半伤，不附加其他效果。");
            CheckBattleOutcome();if(!embedded)rolling=false;yield break;
        }
        if(spell.Name=="Ray of Sickness"){combat.ApplyPoison(targetPlayer);history.Insert(0,target+"中毒，至施法者下一回合结束；攻击与属性检定具有劣势。");}
        if(spell.Name=="Mind Sliver"){combat.ApplySliver(targetPlayer);history.Insert(0,target+"下一次豁免减1d4，至玩家下一回合结束失效。");}
        if(!spell.Healing){
            var raw=new long[DamageTypes.Names.Length];raw[DamageTypes.Index(damageType)]=amount;
            if(spell.Attack&&spell.Melee)yield return AddMoonlightDamage(critical,raw);
            if(spell.Attack)yield return AddMinorDamage(targetPlayer?0:-1,critical,raw);
            if(spell.Attack){var extra=new ExtraMarkDamage();yield return RollMarkDamage(targetPlayer,critical,extra);if(extra.Raw>0)raw[mark.DamageType]+=extra.Raw;}
            var reduced=new RayDamage();yield return ReduceRayPacket(true,raw,true,spell.Chinese,reduced);
            if(saveSucceeded&&spell.HalfSave)for(int i=0;i<reduced.Raw.Length;i++)reduced.Raw[i]/=2;
            amount=ResolveRayPacket(targetPlayer,WithCurseDamage(targetPlayer?0:-1,reduced.Raw,critical));
        }
        if(spell.Healing){amount=LifeHealingAmount(targetPlayer?0:-1,amount,(long)count*damageSides+modifier,healingSlot);amount=targetPlayer?combat.HealPlayer(amount):combat.HealMonster(amount);if(targetPlayer)ApplySteedLifeBond(amount,spell.Level);else BlessedHealer(healingSlot,amount>0);}
        else if(targetPlayer){combat.ApplyPlayerDamage(amount,critical,sourcePlayer:true);if(selfHitRetaliation!=null)yield return ResolveHitRetaliation(0,selfHitRetaliation);yield return MaintainConcentration(amount);if(selfHitRetaliation!=null)yield return MaintainRetaliationConcentration(selfHitRetaliation);}else combat.ApplyDamage(amount);
        if(spell.Name=="Harm"&&!saveSucceeded){int reduced=combat.ReduceMaxHp(targetPlayer,amount);history.Insert(0,"伤害术："+target+"生命上限减少 "+reduced+"，上限最低1；不恢复生命。");}
        if(spell.Name=="Guiding Bolt"){combat.ApplyGuidingLight(targetPlayer);history.Insert(0,"对"+target+"的下一次攻击具有优势，最迟在施法者下一回合结束失效。");}
        if(spell.Name=="Ray of Frost"){combat.ApplyFrostSlow(targetPlayer);history.Insert(0,target+"速度降低10尺，至玩家下一回合开始。");}
        if(spell.Name=="Shocking Grasp"){combat.BlockOpportunity(targetPlayer);history.Insert(0,target+"不能借机攻击，至其下一回合开始；其他反应不受影响。");}
        if(spell.Name=="Thorn Whip")ApplyThornWhipPull(targetPlayer);
        if(spell.Name=="Vicious Mockery"){combat.ApplyMockery(targetPlayer);history.Insert(0,target+"下次攻击具有劣势，最迟在其下一回合结束时失效。");}
        if(spell.Name=="Chill Touch"){combat.BlockHealing(targetPlayer);history.Insert(0,target+"不能恢复生命，持续至玩家下一回合结束。");}
        history.Insert(0,spell.Chinese+"对"+target+(spell.Healing?"实际治疗 ":"造成"+damageType+"伤害 ")+amount+"。");
        dice=spell.Chinese+" · "+amount;CheckBattleOutcome();if(!embedded)rolling=false;
        }finally{
            if(IsConcentrating&&(previousFocusName!=concentrationSpell||previousDispelFocus!=dispelFocus||concentrationSpell==spell.Chinese))
                RecordNewFocus(spell,targetPlayer,slotLevel);
        }
        }
    }
}
