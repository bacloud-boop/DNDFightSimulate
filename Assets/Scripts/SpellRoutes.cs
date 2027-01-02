using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    SpellRouteTable spellRoutes;
    SpellRouteTable SpellRoutes
    {
        get
        {
            if (spellRoutes != null) return spellRoutes;
            var routes = new SpellRouteTable();
            RegisterAreas(routes);
            RegisterTargets(routes);
            RegisterEffects(routes);
            RegisterSurvey(routes);
            RegisterStoredMagic(routes);
            foreach(string name in new[]{ProvisionsName,PurifyName,WaterName})
                routes.Instant(name,()=>DrawSupplies(name),q=>SupplyError(PickSupply(name,q.Slot)),()=>PickSupply(name,directSlotLevel),
                    (q,c)=>{c.Slot=q.Slot;ApplySupply(c);},aftermath:true);
            routes.Instant(MirageName,()=>DrawLandscape(true),q=>LandError(CaptureLandPlan(true)),()=>CaptureLandPlan(true),
                (q,p)=>{p.Slot=q.Slot;StartMinuteCasting(MirageName,()=>CastMirage(p),minutes:10);},aftermath:true,startFocus:true);
            routes.Instant(MoveEarthName,()=>DrawLandscape(false),q=>LandError(CaptureLandPlan(false)),()=>CaptureLandPlan(false),
                (q,p)=>StartEarth(p),aftermath:true,startFocus:true);
            routes.Instant(PotSpell,DrawPot,q=>PotError(PickPot()),PickPot,
                (q,p)=>Brew(p,q.Caster,q.Slot),aftermath:true);
            foreach(var name in new[]{"Creation","Fabricate"})
                routes.Instant(name,()=>DrawProduct(name),q=>ProductError(PlanProduct(name,q.Slot)),
                    ()=>PlanProduct(name,directSlotLevel),(q,p)=>{
                        p.Slot=q.Slot;
                        StartMinuteCasting(name,()=>FinishProduct(p)," · "+p.Form,p.Temporary?1:10,()=>ProductError(p));
                    },aftermath:true,startFocus:true);
            routes.Instant(FeastName,DrawFeast,q=>FeastError(PlanFeast()),PlanFeast,
                (q,p)=>StartMinuteCasting(FeastName,()=>ServeFeast(p)," · 摆宴",10),aftermath:true,startFocus:true);
            routes.Instant(SnowName,DrawSnowPlan,q=>SnowError(PickSnow()),PickSnow,
                (q,p)=>{p.Slot=q.Slot;StartMinuteCasting(SnowName,()=>FinishSnow(p)," · 冰雪堆",720,()=>SnowError(p));},aftermath:true,startFocus:true);
            routes.Instant(CloneName,DrawVesselChoices,q=>VesselError(CaptureVessel()),CaptureVessel,
                (q,v)=>StartMinuteCasting(CloneName,()=>GrowClone(v)," · "+ActorName(v.Owner),60,()=>VesselError(v)),aftermath:true,startFocus:true);
            routes.Instant(RaiseName,DrawRaiseChoices,q=>RaiseError(CaptureRaise(q.Slot)),()=>CaptureRaise(directSlotLevel),
                (q,p)=>{p.Slot=q.Slot;BeginRaise(p);},aftermath:true,startFocus:true);
            routes.Instant("Tree Stride",DrawTreeStride,q=>worldRounds>long.MaxValue-10?"世界时间超出范围。":"",
                q=>BeginTreeStride(),aftermath:true,startFocus:true);
            foreach(string name in new[]{"Passwall","Stone Shape"})
                routes.Instant(name,()=>DrawPassageOptions(name),q=>PassageError(SelectPassage(name)),()=>SelectPassage(name),
                    (q,choice)=>OpenPassage(choice),aftermath:true);
            foreach(string name in wonders.Keys)
                routes.Instant(name,()=>DrawWonder(name),q=>WonderError(CaptureWonder(name)),()=>CaptureWonder(name),
                    (q,choice)=>CastWonder(choice),aftermath:true);
            spellRoutes = routes;
            return routes;
        }
    }

    Vector2Int SelectedSpellPoint()
    {
        VisionPoint(out var point);
        return point;
    }

    long RouteSaveDc(int caster) => 8L + (classes.ProficiencyBonus + AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]));

    void DrawSelfSpell(string message)
    {
        directTargetPlayer = true;
        directBothTargets = false;
        GUILayout.Label(message, small);
    }

    void RegisterAreas(SpellRouteTable routes)
    {
        routes.Coroutine("Sunbeam", DrawLineSpellPanel, q => SunbeamError(), SunbeamTemplate,
            (q, choice) => CastSunbeam(choice, q.Caster, q.Slot), startFocus: true);
        routes.Coroutine("Meteor Swarm", DrawMeteorChoices, q => MeteorError(),
            () => new List<UnityEngine.Vector2Int>(meteorPoints),
            (q, choice) => ResolveMeteors(true, q.Caster, choice));
        routes.Coroutine("Fire Storm", DrawFireStormChoices, q => FireStormError(),
            () => new List<FireStormRules.Block>(fireStormBlocks),
            (q, choice) => ResolveFireStorm(true, q.Caster, choice));
        routes.Coroutine("Flame Strike", DrawFlameStrikeChoices, q => FlameStrikeError(),
            SelectedSpellPoint,
            (q, choice) => ResolveFlameStrike(true, q.Caster, q.Slot, choice));
        routes.Instant("Cordon of Arrows", DrawCordonChoices, q => CordonError(q.Slot),
            () => (plants: new List<Vector2Int>(cordonPlanting), excluded: new HashSet<int>(cordonIgnored), bolts: cordonBolts),
            (q, choice) => CastCordon(choice.plants, q.Slot, q.Caster, choice.excluded, choice.bolts), aftermath: true);
        routes.Coroutine("Disintegrate", DrawDisintegration, q=>DisintegrationError(dustChoice),
            ()=>dustChoice, (q,choice)=>CastDisintegration(choice,q.Caster,q.Slot));
        routes.Instant("Prismatic Wall", ()=>DrawWallChoices("Prismatic Wall"), q=>PlanWall("Prismatic Wall").Error,
            ()=>PlanWall("Prismatic Wall"), (q,plan)=>CastPrism(plan,q.Caster));
        routes.Coroutine("Prismatic Spray",DrawBurningHandsPanel,q=>ConeOfColdError(),
            ()=>{PlayerBurningTemplate(out var cone,60);return cone;},
            (q,cone)=>CastPrismaticSpray(cone,q.Caster));
        routes.Coroutine("Otto’s Irresistible Dance",DrawDance,q=>DanceError(danceTarget),
            ()=>danceTarget,(q,id)=>CastDance(id,q.Caster),startFocus:true);
        routes.Instant("Mind Blank",DrawMindBlank,q=>MindBlankError(mindTarget),
            ()=>mindTarget,(q,id)=>CastMindBlank(id),aftermath:true);
        routes.Coroutine("Flesh to Stone",DrawFleshTargets,q=>FleshError(fleshTarget),
            ()=>fleshTarget,(q,id)=>CastStoneCurse(id,q.Caster),startFocus:true);
        routes.Instant("Forcecage", DrawCageChoices, q=>PlanCage().Error, PlanCage, (q, plan)=>CastCage(plan,q.Caster), startFocus:true);
        routes.Coroutine("Dimension Door", DrawDoorChoices, q=>PlanDoor().Error, PlanDoor, (q, plan)=>CastDoor(plan));
        foreach (string wall in WallNames)
            routes.Coroutine(wall, () => DrawWallChoices(wall), q => PlanWall(wall).Error,
                () => PlanWall(wall), (q, plan) => CastWall(plan,q.Caster,q.Slot), startFocus:true);
        routes.Instant("Plant Growth", DrawPlantChoices, q => PlantError(),
            () => (center: SelectedSpellPoint(), excluded: new HashSet<Vector2Int>(plantExcluded)),
            (q, choice) => GrowPlants(choice.center,choice.excluded));
        routes.Coroutine("Incendiary Cloud", () => DrawCloudChoices(true), q => CloudError(true), SelectedSpellPoint,
            (q, point) => CastSurfaceHazard(point, q.Caster, q.Slot, SurfaceKind.Incendiary), startFocus: true);
        routes.Coroutine("Cloudkill", () => DrawCloudChoices(false), q => CloudError(false), SelectedSpellPoint,
            (q, point) => CastSurfaceHazard(point, q.Caster, q.Slot, SurfaceKind.Cloudkill), startFocus: true);
        routes.Coroutine("Insect Plague", DrawInsectChoices, q => InsectError(), SelectedSpellPoint,
            (q, point) => CastInsects(point, q.Caster, q.Slot), startFocus: true);
        routes.Coroutine("Moonbeam", DrawMoonbeamChoices, q => MoonbeamError(),
            SelectedSpellPoint,
            (q, choice) => CastMoonbeam(choice, q.Caster, q.Slot), startFocus: true);
        routes.Coroutine(HypnoticName, DrawHypnoticChoices, q => HypnoticError(),
            SelectedSpellPoint,
            (q, choice) => CastHypnotic(choice, q.Caster), aftermath: true);
        routes.Coroutine(TentaclesName, DrawBlackTentaclesChoices, q => BlackTentaclesError(),
            SelectedSpellPoint,
            (q, choice) => CastBlackTentacles(choice, q.Caster));
        routes.Instant("Hunger of Hadar", DrawHadarChoices, q => HadarError(),
            () => (point: SelectedSpellPoint(), cold: hadarCold),
            (q, choice) => CastHadar(choice.point, q.Caster, q.Slot, choice.cold), startFocus: true);
        routes.Instant("Stinking Cloud", DrawStinkingCloudChoices, q => StinkingCloudError(),
            SelectedSpellPoint,
            (q, choice) => CastStinkingCloud(choice, q.Caster), startFocus: true);
        routes.Instant("Yolande's Regal Presence",()=>DrawSelfSpell("逐目标选择是否要求豁免，失败后选择推离距离。"),
            q=>worldRounds>long.MaxValue-10?"世界时间超出范围。":"",q=>CastWoodland(q.Caster,q.Slot,true),startFocus:true);
        routes.Instant("Conjure Woodland Beings", DrawWoodlandChoices, q => GuardianError(),
            q => CastWoodland(q.Caster,q.Slot), startFocus: true);
        routes.Instant("Spirit Guardians", DrawGuardianChoices, q => GuardianError(),
            () => (excluded: new HashSet<int>(guardianExclusions), appearance: guardianAppearance),
            (q, choice) => CastGuardians(q.Caster, q.Slot, choice.excluded, choice.appearance), startFocus: true);
        routes.Instant("Sleet Storm", DrawSleetStormChoices, q => SleetStormError(),
            SelectedSpellPoint,
            (q, choice) => CastSleetStorm(choice, q.Caster), startFocus: true);
        routes.Coroutine("Call Lightning", DrawCallLightningChoices, q => CallLightningError(),
            () => { CloudPoint(out var cloud); return (cloud: cloud, point: SelectedSpellPoint()); },
            (q, choice) => CastCallLightning(choice.cloud, choice.point, q.Caster, q.Slot), startFocus: true);
        routes.Instant("Conjure Animals", DrawConjureAnimalsChoices, q => ConjureAnimalsError(),
            () => (point: SelectedSpellPoint(), appearance: packAppearance),
            (q, choice) => CastConjureAnimals(choice.point, q.Caster, q.Slot, choice.appearance), startFocus: true);
        foreach(string name in new[]{"Spiritual Weapon","Mordenkainen’s Sword","Conjure Fey"})
            routes.Coroutine(name, () => DrawSpiritualWeaponChoices(name), q => SpiritualWeaponError(name),
                () => { SpiritualInput(out var point); return (point: point, target: spiritualTarget, attack: name==SpiritualWeaponEffect.Sword||spiritualAttack, host: SpiritualCreationHost(point)); },
                (q, choice) => CastSpiritualWeapon(choice.point, q.Caster, q.Slot, choice.target, choice.attack, choice.host, name), startFocus: true);
        routes.Instant(ThoughtName,DrawThoughtChoices,q=>ThoughtError(thoughtOption,false),()=>CaptureThoughts(thoughtOption),
            (q,choice)=>CastThoughts(q.Caster,choice),aftermath:true,startFocus:true);
        routes.Coroutine(PhantasmName,DrawPhantasm,q=>PhantasmError(),CapturePhantasm,
            (q,image)=>CastPhantasm(image,q.Caster),aftermath:true,startFocus:true);
        routes.Instant(DeadSpeechSpell,DrawDeadSpeech,q=>DeadSpeechError(),
            ()=>(actor:interviewTarget,mouth:mouthPresent,generation:CurrentCorpse(interviewTarget).Generation),
            (q,choice)=>CastDeadSpeech(choice.actor,choice.mouth,choice.generation),aftermath:true);
        foreach(string name in new[]{DelayedName,FreezingName}){
            bool fire=name==DelayedName;
            routes.Coroutine(name,()=>DrawGlobeCast(fire),q=>GlobeError(fire,SelectedSpellPoint(),!fire&&storeGlobe),
                ()=>(cell:SelectedSpellPoint(),hold:!fire&&storeGlobe,corner:freezeCorner),
                (q,c)=>CastGlobe(fire,c.cell,c.hold,c.corner,q.Caster,q.Slot),startFocus:fire);
        }
        foreach(string name in new[]{"Magic Circle","Mordenkainen’s Private Sanctum"}){
            bool isCircle=name==CircleName;
            routes.Instant(name,()=>DrawWardChoices(isCircle),q=>DraftWardError(isCircle,q.Slot),
                ()=>CaptureSiteWard(isCircle),(q,w)=>BeginSiteWard(w,q.Caster,q.Slot),aftermath:true,startFocus:true);
        }
        routes.Coroutine(WishName,DrawWish,q=>WishError(PickWish()),PickWish,(q,p)=>GrantWish(p),aftermath:true);
        foreach(bool retain in new[]{true,false})
            routes.Coroutine(retain?ShapeName:TrueFormName,()=>DrawGreaterForms(retain,false),
                q=>GreaterError(PickGreater(retain)),()=>PickGreater(retain),
                (q,p)=>ApplyGreater(p,q.Caster),aftermath:true,startFocus:true);
        routes.Instant(JarName,()=>GUILayout.Label("灵魂移入所在格的可搬运水晶容器。返回本体前，本体无法行动。",small),
                q=>JarError(),q=>StartMinuteCasting(JarName,()=>BeginSoul(q.Caster,q.Slot),minutes:1,contact:JarError),aftermath:true,startFocus:true);
        routes.Instant(PrisonName,DrawPrison,q=>PrisonError(ChoosePrison()),ChoosePrison,
            (q,p)=>{p.Dc=RouteSaveDc(q.Caster);StartMinuteCasting(PrisonName,()=>FinishPrison(p)," · "+cellNames[(int)p.Mode],1,()=>PrisonError(p));},aftermath:true,startFocus:true);
        routes.Instant(FortName,DrawFort,q=>FortError(CopyFort()),CopyFort,
            (q,f)=>{f.Dc=RouteSaveDc(q.Caster);f.Slot=q.Slot;StartMinuteCasting(FortName,()=>FinishFort(f),minutes:60);},aftermath:true,startFocus:true);
        routes.Instant(HallowName,DrawHallow,q=>HallowError(PickHallow()),PickHallow,
            (q,s)=>{s.Slot=q.Slot;StartMinuteCasting(HallowName,()=>FinishHallow(s)," · "+sacredNames[(int)s.Rite],1440,()=>HallowError(s));},aftermath:true,startFocus:true);
        routes.Instant("Forbiddance",DrawForbidChoices,q=>ForbidError(CopyForbid()),CopyForbid,
            (q,w)=>{w.Slot=q.Slot;StartMinuteCasting(ForbidName,()=>FinishForbid(w),minutes:10);},aftermath:true,startFocus:true);
        routes.Instant(BlinkName,()=>GUILayout.Label("自身 · 回合末1d6，4～6闪现",small),
            q=>worldRounds>long.MaxValue-10?"世界时间超出范围。":"",q=>CastBlink(),aftermath:true);
        routes.Instant(PhantomName,DrawPhantomChoices,q=>PhantomError(CapturePhantom()),CapturePhantom,
            (q,c)=>StartMinuteCasting(PhantomName,()=>FinishPhantom(c)),aftermath:true,startFocus:true);
        routes.Instant(DiskName,()=>DrawSurveyPoint("可见空格 · 30尺内"),q=>ForcePlacement(SelectedSpellPoint(),false),
            SelectedSpellPoint,(q,p)=>CastDisk(p,q.Slot),aftermath:true);
        routes.Instant(ServantName,()=>DrawSurveyPoint("陆地空格 · 60尺内"),q=>ForcePlacement(SelectedSpellPoint(),true),
            SelectedSpellPoint,(q,p)=>CastServant(p,q.Slot),aftermath:true);
        routes.Instant("Mage Hand",()=>DrawHandChoices(true),q=>HandError(CaptureHand(true),true),()=>CaptureHand(true),
            (q,c)=>UseMageHand(c,true),aftermath:true);
        routes.Instant(SequesterName,DrawSeclusion,q=>SeclusionError(CaptureSeclusion()),CaptureSeclusion,
            (q,s)=>CastSeclusion(s),aftermath:true);
        routes.Instant(InstantName,DrawInstantSummons,q=>MarkError(instantTarget,instantLength),
            ()=>instantTarget,(q,item)=>MarkForRecall(item),aftermath:true);
        routes.Instant("Identify",DrawIdentify,q=>IdentifyError(),()=>identifyChoice,
            (q,target)=>BeginIdentify(target),aftermath:true,startFocus:true);
        routes.Instant("Mending",DrawMending,q=>MendingError(),()=>(item:mendObject,damage:mendBreak),
            (q,c)=>StartMinuteCasting(MendingName,()=>MendEquipment(c.item,c.damage),c.item.Name),aftermath:true,startFocus:true);
        routes.Instant(PlantSpeechSpell,DrawPlantSpeech,q=>PlantSpeechError(),PlanPlantSpeech,
            (q,area)=>StartPlantSpeech(area),aftermath:true);
        foreach(string name in new[]{AnimalSpeechSpell,TonguesSpell}){
            bool animal=name==AnimalSpeechSpell;
            routes.Instant(name,()=>DrawLanguageChoice(animal),q=>LanguageError(animal),()=>tonguesTarget,
                (q,id)=>CastLanguage(animal,id,q.Slot),aftermath:true);
        }
        foreach(string name in new[]{WhisperSpell,SendingSpell,MindLinkSpell,GroupLinkSpell})
            routes.Coroutine(name,()=>DrawCommunication(name),q=>CommunicationError(name),()=>CaptureCommunication(name),
                (q,plan)=>CastCommunication(plan,q.Slot),aftermath:true);
        routes.Instant("Hallucinatory Terrain",DrawLandscapeChoices,q=>LandscapeError(),CaptureLandscape,
            (q,image)=>StartMinuteCasting(TerrainImageName,()=>CastLandscape(image,q.Caster),minutes:10),aftermath:true,startFocus:true);
        routes.Instant("Programmed Illusion",()=>DrawPerformance(false),q=>PerformanceError(false),()=>CapturePerformance(false),
            (q,effect)=>PlaceProgram(effect,q.Caster,q.Slot),aftermath:true);
        routes.Instant("Magic Mouth",()=>DrawPerformance(true),q=>PerformanceError(true),()=>CapturePerformance(true),
            (q,effect)=>StartMinuteCasting(MouthName,()=>PlaceMouth(effect,q.Slot)),aftermath:true,startFocus:true);
        routes.Coroutine("Eyebite",()=>DrawGazeChoices(false),q=>GazeError(gazeTarget,false),
            ()=>(id:gazeTarget,mode:gazeMode),(q,choice)=>CastEyebite(choice.id,choice.mode,q.Caster),startFocus:true);
        routes.Instant("Mislead",()=>DrawDoubleChoices(true),q=>DoubleError(true),()=>CaptureDouble(true),
            (q,image)=>CastDouble(image,q.Caster),aftermath:true,startFocus:true);
        routes.Instant("Project Image",()=>DrawDoubleChoices(false),q=>DoubleError(false),()=>CaptureDouble(false),
            (q,image)=>CastDouble(image,q.Caster),aftermath:true,startFocus:true);
        foreach(string name in new[]{MinorImage,SilentImage,MajorImage})
            routes.Instant(name,()=>DrawImageChoices(name),q=>ImageError(name,q.Slot),()=>ImageDraft(name),
                (q,image)=>CastImage(image,q.Caster,q.Slot),aftermath:true);
        foreach(string name in new[]{"Disguise Self","Seeming"}){
            bool self=name=="Disguise Self";
            routes.Coroutine(name,()=>DrawAppearanceChoices(self),q=>AppearanceError(self),
                ()=>CaptureLooks(self),(q,choices)=>CastAppearance(self,q.Caster,choices,q.Slot),aftermath:true);
        }
        routes.Coroutine("Crown of Madness",DrawCrown,q=>CrownError(),()=>crownTarget,
            (q,id)=>CastCrown(id,q.Caster),aftermath:true,startFocus:true);
        foreach(var rule in DominationRules)
            routes.Coroutine(rule.Name,()=>DrawDomination(rule),q=>DominationError(rule,q.Slot),
                ()=>(target:dominationTarget,fighting:DominationEngaged(dominationTarget)),
                (q,choice)=>CastDomination(rule,choice.target,q.Caster,q.Slot,choice.fighting),aftermath:true,startFocus:true);
        routes.Coroutine("Compulsion", DrawCompulsion, q=>CompulsionError(),
            ()=>new List<int>(compulsionTargets),(q,targets)=>CastCompulsion(q.Caster,targets),aftermath:true,startFocus:true);
        routes.Coroutine("Confusion",DrawConfusion,q=>ConfusionError(),()=>SelectedSpellPoint(),
            (q,point)=>CastConfusion(point,q.Caster,q.Slot),startFocus:true);
        routes.Coroutine("Slow", DrawSlowChoices, q => SlowError(),
            () => (point: SelectedSpellPoint(), targets: new List<int>(slowTargets)),
            (q, choice) => CastSlow(choice.point, choice.targets, q.Caster), startFocus: true);
        routes.Coroutine("Weird", DrawWeirdChoices, q => WeirdError(),
            () => (point: SelectedSpellPoint(), targets: new List<int>(weirdTargets)),
            (q, choice) => CastWeird(choice.point, choice.targets, q.Caster), startFocus: true);
        routes.Coroutine("Sunburst", DrawSunburstChoices, q => SunburstError(), SelectedSpellPoint,
            (q, center) => ResolveSunburst(true, q.Caster, center));
        routes.Coroutine("Vitriolic Sphere", DrawVitriolicSphereChoices, q => VitriolicSphereError(),
            SelectedSpellPoint,
            (q, choice) => ResolveVitriolicSphere(true, q.Caster, q.Slot, choice));
        routes.Coroutine("Ice Storm", DrawIceStormChoices, q => IceStormError(),
            SelectedSpellPoint,
            (q, choice) => ResolveIceStorm(true, q.Caster, q.Slot, choice));
        routes.Instant("Flaming Sphere", DrawFlamingSphereChoices, q => FlamingSphereError(),
            SelectedSpellPoint,
            (q, choice) => CastFlamingSphere(choice, q.Caster, q.Slot), startFocus: true);
        routes.Coroutine("Faerie Fire", DrawFaerieFireChoices, q => FaerieFireError(),
            SelectedSpellPoint,
            (q, choice) => ResolveFaerieFire(choice, q.Caster, q.Slot), startFocus: true);
        routes.Coroutine("Cloud of Daggers", DrawCloudDaggersChoices, q => CloudDaggersError(),
            SelectedSpellPoint,
            (q, choice) => CastCloudDaggers(choice, q.Slot), startFocus: true);
        routes.Instant("Web", DrawWebChoices, q => WebError(),
            SelectedSpellPoint,
            (q, choice) => ApplyWeb(choice, q.Caster), startFocus: true);
    }

    void RegisterTargets(SpellRouteTable routes)
    {
        routes.Coroutine("Befuddlement", DrawBefuddlementChoices, q => BefuddlementError(), () => befuddlementTarget,
            (q, target) => ResolveBefuddlement(0, target, q.Caster));
        routes.Coroutine("Phantasmal Killer", DrawKillerChoices, q => KillerError(), () => killerChoice,
            (q, actor) => CastKiller(actor, q.Caster, q.Slot), startFocus: true);
        routes.Instant("Haste", DrawHasteChoices, q => HasteError(), () => hasteTarget,
            (q, actor) => ApplyHaste(actor), aftermath: true, startFocus: true);
        foreach(var spirit in SpiritChoices)
            routes.Instant(spirit.Name,()=>DrawSpiritProfile(spirit),
                q=>ProfileError(spirit,q.Caster,q.Slot),()=>ProfileSelection(spirit),
                (q,p)=>CastProfile(p.form,p.cell,q.Caster,q.Slot,p.breath,p.ward),aftermath:true,startFocus:true);
        routes.Instant("Summon Fey",DrawSummonFeyChoices,
            q=>SpiritCell(out var p)?SummonFeyError(q.Caster,q.Slot,feyMood,p):"落位列、行必须为地图内的整数。",
            ()=>{SpiritCell(out var cell);return (mood:feyMood,cell:cell);},
            (q,choice)=>CastSummonFey(q.Caster,q.Slot,choice.mood,choice.cell),aftermath:true,startFocus:true);
        routes.Instant("Summon Elemental",DrawSummonElementalChoices,
            q=>SpiritCell(out var p)?SummonElementalError(q.Caster,q.Slot,elementalForm,p):"落位列、行必须为地图内的整数。",
            ()=>{SpiritCell(out var cell);return (form:elementalForm,cell:cell);},
            (q,choice)=>CastSummonElemental(q.Caster,q.Slot,choice.form,choice.cell),aftermath:true,startFocus:true);
        routes.Instant("Summon Beast", DrawSummonBeastChoices, q => SummonBeastError(q.Caster, q.Slot),
            () => { SpiritCell(out var cell); return (water: spiritWater, cell: cell, appearance: spiritAppearance); },
            (q, choice) => CastBestialSpirit(q.Caster, q.Slot, choice.water, choice.cell, true, choice.appearance), aftermath: true, startFocus: true);
        routes.Instant("Prayer of Healing", DrawPrayerChoices, q => PrayerError(q.Slot),
            () => new List<int>(prayerTargets),
            (q, choice) => BeginPrayer(choice, q.Slot), aftermath: true, startFocus: true);
        routes.Coroutine(LaughterEffect.Name, DrawLaughterChoices, q => LaughterError(q.Slot),
            () => new List<int>(laughterTargets),
            (q, choice) => CastLaughter(choice, q.Caster), startFocus: true);
        routes.Instant("Resistance", DrawResistanceChoices, q => ResistanceError(),
            () => (target: resistanceTarget, type: ResistanceTypes[resistanceType]),
            (q, choice) => CastResistance(choice.target, choice.type), startFocus: true);
        routes.Coroutine(DuelName, DrawDuelChoices, q => DuelError(),
            () => duelTarget,
            (q, choice) => CastDuel(choice, q.Caster), aftermath: true, startFocus: true);
        routes.Instant(SanctuaryName, DrawSanctuaryChoices, q => SanctuaryError(),
            () => sanctuaryTarget,
            (q, choice) => CastSanctuary(choice, q.Caster, q.Slot), aftermath: true);
        routes.Instant(EvilGoodName, DrawEvilGoodChoices, q => EvilGoodError(),
            () => evilGoodTarget,
            (q, choice) => CastEvilGoodProtection(choice), aftermath: true, startFocus: true);
        routes.Instant("Elemental Weapon", DrawElementalWeaponChoices, q => ElementalWeaponError(elementalObject),
            () => (item: elementalObject, type: EnergyTypes[elementalEnergy]),
            (q, choice) => CastElementalWeapon(choice.item, q.Slot, choice.type), startFocus: true);
        routes.Instant("Fire Shield", DrawFireShieldChoices, q => FireShieldError(),
            () => fireShieldCold,
            (q, choice) => CastFireShield(q.Slot, choice), aftermath: true);
        routes.Coroutine("Chromatic Orb", DrawChromaticOrbChoices, q => ChromaticOrbError(),
            () => (target: orbTarget, type: ChromaticOrbRules.Types[orbType]),
            (q, choice) => ResolveChromaticOrb(q.Caster, q.Slot, choice.target, choice.type));
        routes.Coroutine("Witch Bolt", DrawWitchBoltChoices, q => WitchBoltError(),
            () => witchTarget,
            (q, choice) => CastWitchBolt(q.Caster, q.Slot, choice), startFocus: true);
        routes.Instant("Find the Path",DrawPathChoice,q=>FindPathError(),CapturePlace,
            (q,c)=>StartMinuteCasting(FindPathName,()=>RevealPath(c)," · "+c.Name),aftermath:true,startFocus:true);
        routes.Instant("Awaken",DrawAwakening,q=>AwakeningError(CaptureAwakening()),CaptureAwakening,
            (q,c)=>StartMinuteCasting(AwakenName,()=>FinishAwakening(c),minutes:480),aftermath:true,startFocus:true);
        routes.Instant(AllyName,DrawPlanarAlly,q=>AllyError(CaptureAlly(),q.Caster),CaptureAlly,
            (q,offer)=>StartMinuteCasting(AllyName,()=>ReceiveEnvoy(offer,q.Caster)," · "+offer.Patron,10),
            aftermath:true,startFocus:true);
        routes.Instant("Planar Binding",DrawBinding,q=>BindingError(bindingChoice,q.Slot),
            ()=>(id:bindingChoice,body:FriendsIdentity(bindingChoice)),(q,c)=>BeginBinding(c.id,c.body,q.Slot,q.Caster),aftermath:true,startFocus:true);
        routes.Instant(DreamName,DrawDreamChoices,q=>DreamError(CaptureDream()),CaptureDream,BeginDream,
            aftermath:true,startFocus:true);
        routes.Coroutine(MemoryName,DrawMemoryChoice,q=>MemoryError(q.Slot),CaptureMemory,BeginMemory,
            aftermath:true,startFocus:true);
        routes.Instant("Geas", () => DrawOrder(GeasName), q => OrderError(GeasName,q.Slot),
            () => CaptureOrder(GeasName), (q, request) => BeginGeas(request,q.Caster,q.Slot), aftermath:true, startFocus:true);
        routes.Coroutine("Suggestion", () => DrawOrder(SingleSuggestion), q => OrderError(SingleSuggestion,q.Slot),
            () => CaptureOrder(SingleSuggestion), (q, request) => CastSuggestion(SingleSuggestion,request,q.Caster,q.Slot), aftermath:true, startFocus:true);
        routes.Coroutine("Mass Suggestion", () => DrawOrder(MassSuggestion), q => OrderError(MassSuggestion,q.Slot),
            () => CaptureOrder(MassSuggestion), (q, request) => CastSuggestion(MassSuggestion,request,q.Caster,q.Slot), aftermath:true);
        routes.Coroutine("Bestow Curse",DrawBestow,q=>BestowError(bestowTarget,q.Slot),
            ()=>(target:bestowTarget,mode:bestowMode,ability:bestowAbility),
            (q,c)=>CastBestow(c.target,c.mode,c.ability,q.Caster,q.Slot),aftermath:true);
        routes.Instant("Remove Curse", DrawRemoveCurse, q => CurseTouchError(curseTarget),
            () => curseTarget, (q, actor) => RemoveCreatureCurses(actor), aftermath:true);
        routes.Instant("Regenerate", DrawRegenerateChoices, q => RegenerateError(),
            () => regenerateTarget,
            (q, choice) => BeginRegenerate(choice,q.Slot), aftermath: true);
        routes.Coroutine("Banishment", DrawBanishmentChoices, q => BanishmentError(q.Slot),
            () => new List<int>(banishTargets),
            (q, choice) => ResolveBanishment(q.Caster, q.Slot, choice), startFocus: true);
        routes.Coroutine("Vampiric Touch", DrawVampiricTouchChoices, q => VampiricTouchError(),
            () => vampiricTarget,
            (q, choice) => CastVampiricTouch(q.Caster, q.Slot, choice), startFocus: true);
        routes.Instant("Continual Flame", DrawContinualFlameChoices, q => ContinualFlameError(continualObject),
            () => continualObject,
            (q, choice) => CastContinualFlame(choice, q.Slot), aftermath: true);
        routes.Instant("Pass without Trace", DrawPassTraceChoices, q => PassTraceError(),
            () => new List<int>(passTraceTargets),
            (q, choice) => CastPassTrace(choice), aftermath: true, startFocus: true);
        routes.Instant("Beacon of Hope", DrawBeaconHopeChoices, q => BeaconHopeError(),
            () => new List<int>(beaconTargets),
            (q, choice) => CastBeaconHope(choice), aftermath: true, startFocus: true);
        routes.Instant("Freedom of Movement", DrawFreedomMovementChoices, q => FreedomMovementError(q.Slot),
            () => new List<int>(freedomTargets),
            (q, choice) => CastFreedomMovement(ImpactTargets(choice), q.Slot), aftermath: true);
        routes.Instant("Water Walk", DrawWaterWalkChoices, q => WaterWalkError(),
            () => new List<int>(waterWalkTargets),
            (q, choice) => CastWaterWalk(ImpactTargets(choice)), aftermath: true);
        routes.Instant("Warding Bond", DrawWardingBondChoices, q => WardingBondError(),
            () => bondTarget,
            (q, choice) => CastWardingBond(choice));
        routes.Coroutine("Heat Metal", DrawHeatMetalChoices, q => HeatObjectError(heatObject, true),
            () => heatObject,
            (q, choice) => CastHeatMetal(choice, q.Caster, q.Slot), startFocus: true);
        routes.Instant("Heroism", DrawHeroismChoices, q => HeroismError(q.Slot),
            () => new List<int>(heroismTargets),
            (q, choice) => ApplyHeroism(q.Caster, q.Slot, choice), startFocus: true);
        routes.Coroutine("Melf’s Acid Arrow", DrawAcidArrowChoices, q => AcidArrowError(),
            () => acidArrowTarget,
            (q, choice) => ResolveAcidArrow(0, q.Caster, q.Slot, choice));
        routes.Instant("Dragon’s Breath", DrawDragonBreathChoices, q => DragonBreathError(),
            () => (target: dragonBreathTarget, type: DragonBreathTypes[dragonBreathType]),
            (q, choice) => CastDragonBreath(q.Caster, choice.target, q.Slot, choice.type), aftermath: true, startFocus: true);
        routes.Coroutine("Dissonant Whispers", DrawDissonantWhispersChoices, q => DissonantWhispersError(),
            () => whispersTarget,
            (q, choice) => ResolveDissonantWhispers(0, q.Caster, q.Slot, choice));
        routes.Coroutine("Command", DrawCommandChoices, q => CommandError(q.Slot),
            () => (word: (CommandWord)commandChoice, targets: new List<int>(commandTargets)),
            (q, choice) => ResolveCommandCast(0, q.Caster, choice.word, ImpactTargets(choice.targets)));
        routes.Coroutine("Starry Wisp", DrawStarryChoices, q => StarryWispError(),
            () => starryTarget,
            (q, choice) => ResolvePlayerStarryWisp(q.Caster, choice));
        routes.Instant("Feign Death", DrawFeignDeathChoices, q => FeignDeathError(),
            () => feignTarget,
            (q, choice) => ApplyFeignDeath(choice), aftermath: true);
        routes.Coroutine("Divine Word", DrawDivineWordChoices, q => DivineWordError(),
            () => new List<int>(divineTargets),
            (q, choice) => ResolveDivineWord(0, RouteSaveDc(q.Caster), ImpactTargets(choice)));
        routes.Coroutine("Power Word Heal", DrawPowerHealChoices, q => PowerHealTargetError(powerHealTarget),
            () => powerHealTarget,
            (q, choice) => ResolvePowerWordHeal(choice));
        routes.Instant("Power Word Stun", DrawPowerStunChoices, q => powerWordStun.CanAdd(0)?PowerHealTargetError(powerStunTarget):"震慑记录超出范围。",
            () => powerStunTarget,
            (q, choice) => { if(PowerHealTargetError(choice)=="")ApplyPowerWordStun(choice, 0, RouteSaveDc(q.Caster)); });
        routes.Instant("Water Breathing", DrawWaterBreathingChoices, q => WaterBreathingError(q.Self, directBothTargets),
            () => directBothTargets,
            (q, choice) => ApplyWaterBreathing(q.Self, choice));
    }

    void RegisterEffects(SpellRouteTable routes)
    {
        routes.Instant("Animate Dead", DrawAnimateDeadChoices, q => AnimateDeadError(),
            q => BeginAnimateDead(q.Caster, q.Slot), aftermath: true);
        routes.Instant("Animate Objects", DrawAnimateObjectsChoices, q => AnimateObjectsError(q.Caster, q.Slot),
            q => CastAnimateObjects(q.Caster, q.Slot), aftermath: true);
        routes.Instant("Crusader's Mantle", () => GUILayout.Label("30尺光环随玩家移动，自己与范围内受控盟友的武器或徒手命中额外1d4光耀；暴击2d4。兽形自然攻击可受益，法术攻击不受益。专注至多1分钟；升环不增强。吞咽隔离内外，其他位面不受益。", small), q => CrusaderMantleError(),
            q => CastCrusaderMantle(), startFocus: true);
        routes.Instant("Flame Blade", DrawFlameBladeChoices, q => FlameBladeError(),
            q => CastFlameBlade(q.Caster, q.Slot), aftermath: true, startFocus: true);
        routes.Instant("Produce Flame", DrawProduceFlameChoices, q => ProduceFlameError(),
            q => CastProduceFlame(q.Caster), aftermath: true);
        routes.Instant(HoundName,DrawHoundChoices,
            q=>VisionPoint(out var p)?HoundError(p):"请填写地图内的列与行。",SelectedSpellPoint,
            (q,p)=>CastHound(p,q.Caster,q.Slot),aftermath:true);
        routes.Instant("Guardian of Faith",DrawGuardChoices,
            q=>VisionPoint(out var p)?GuardError(p):"请填写地图内的列与行。",SelectedSpellPoint,
            (q,p)=>CastFaithGuard(p,q.Caster,q.Slot),aftermath:true);
        routes.Coroutine(DispelName,DrawDispelChoices,q=>DispelError(CurrentDispelTarget()),CurrentDispelTarget,
            (q,target)=>CastDispel(target,q.Caster,q.Slot),aftermath:true);
        routes.Instant(PolarityName,DrawInfluence,q=>InfluenceError(ChosenInfluence()),ChosenInfluence,
            (q,plan)=>BeginInfluence(plan,q.Caster,q.Slot),aftermath:true,startFocus:true);
        routes.Instant(MeldName,()=>DrawSelfSpell("完整占地须为石质陆地。进入后可在法术面板选择离开，原位置须空闲。"),
            q=>StoneError(),q=>MeldStone(),aftermath:true);
        routes.Instant(WeatherName,DrawWeatherChoice,q=>WeatherError(WeatherChoice()),WeatherChoice,
            (q,w)=>StartMinuteCasting(WeatherName,()=>ChangeWeather(w,true),minutes:10,contact:()=>ControlOutdoors?"":"需要留在户外"),aftermath:true,startFocus:true);
        routes.Coroutine(TimeStopName,()=>DrawSelfSpell("获得1d4＋1个额外回合。可移动和对自己施法。影响他人或其随身物品时，剩余额外回合结束。"),
            q=>q.Self?"":"时间停止只能对自己施放。",q=>CastTimeStop(),aftermath:true);
        routes.Instant(TsunamiName,DrawWaveChoice,q=>WaveError(PlanWave()),PlanWave,
            (q,p)=>StartMinuteCasting(TsunamiName,()=>FinishTsunami(p,q.Caster)),aftermath:true,startFocus:true);
        routes.Coroutine(VengeanceName,()=>DrawSurveyPoint("复仇风暴 · 半径300尺，覆盖整张训练场地图"),q=>TempestError(),
            SelectedSpellPoint,(q,p)=>BeginTempest(p,q.Caster),aftermath:true,startFocus:true);
        routes.Coroutine("Earthquake",()=>DrawSurveyPoint("震源 · 500尺内可见陆地，半径100尺"),q=>QuakeError(),
            SelectedSpellPoint,(q,p)=>BeginEarthquake(p,q.Caster),aftermath:true,startFocus:true);
        routes.Instant(HutName,DrawHutChoice,q=>HutError(),()=>(color:hutColor,light:hutLighting),
            (q,c)=>BeginHut(c.color,c.light),aftermath:true,startFocus:true);
        routes.Instant(AntiName,()=>GUILayout.Label("以施法者为中心，按生物占地中心判定。即时创造的亡灵不消失。",small),
            q=>worldRounds>long.MaxValue-600?"世界时间超出范围。":"",q=>StartAntimagic(),aftermath:true,startFocus:true);
        routes.Instant(InvulnerabilityName,()=>GUILayout.Label("以施法时占地为中心固定10尺结界。来自外部、低于本次环阶的法术仍可选中内部目标，但不产生效果。",small),
            q=>worldRounds>long.MaxValue-10?"世界时间超出范围。":"",q=>StartInvulnerability(q.Slot),aftermath:true,startFocus:true);
        routes.Instant(GateName,()=>DrawGateSettings(true),q=>GateError(CopyGates()),CopyGates,
            (q,c)=>OpenGates(c),aftermath:true,startFocus:true);
        routes.Coroutine(SphereName,DrawOrb,q=>OrbError(CopyOrb()),CopyOrb,
            (q,c)=>CastOrb(c,q.Caster),aftermath:true,startFocus:true);
        routes.Coroutine(KinesisName,DrawKinesis,q=>KineticError(CopyKinesis(),true),CopyKinesis,
            (q,c)=>UseKinesis(c,true,q.Caster),aftermath:true,startFocus:true);
        routes.Coroutine(BigbyName,()=>DrawPalm(true),q=>PalmError(CopyPalm(true),true),
            ()=>CopyPalm(true),(q,c)=>OrderPalm(c,true,q.Caster,q.Slot),aftermath:true,startFocus:true);
        routes.Coroutine("Grasping Vine",DrawVineChoices,q=>VineError(),
            ()=>(p:SelectedSpellPoint(),id:vineTarget),(q,choice)=>CastVine(choice.p,choice.id,q.Caster,q.Slot),startFocus:true);
        routes.Instant("Arcane Eye",()=>DrawSensor(false),q=>SensorError(false),SelectedSpellPoint,(q,p)=>StartSensor(p,false,false),aftermath:true,startFocus:true);
        routes.Instant("Legend Lore",DrawLegend,q=>LegendError(),()=>(topic:LegendTopic(),famous:legendary),
            (q,choice)=>StartMinuteCasting(LegendName,()=>ResolveLegend(choice.topic,choice.famous),minutes:10),aftermath:true,startFocus:true);
        routes.Instant("Illusory Script",DrawLetter,q=>LetterError(),CaptureLetter,
            (q,letter)=>StartMinuteCasting(ScriptName,()=>WriteLetter(letter)),aftermath:true,startFocus:true);
        routes.Instant("Augury", ()=>DrawOracle(AuguryName), q=>OracleError(AuguryName),
            CaptureOracle, (q,query)=>BeginOracle(AuguryName,query), aftermath:true, startFocus:true);
        routes.Coroutine("Divination", ()=>DrawOracle(DivinationName), q=>OracleError(DivinationName),
            CaptureOracle, (q,query)=>ResolveOracle(DivinationName,query), aftermath:true);
        routes.Instant("Commune", ()=>DrawOracle(CommuneName), q=>OracleError(CommuneName),
            q=>BeginOracle(CommuneName,null), aftermath:true, startFocus:true);
        routes.Instant("Contact Other Plane", ()=>DrawOracle(ContactName), q=>OracleError(ContactName),
            q=>BeginOracle(ContactName,null), aftermath:true, startFocus:true);
        routes.Instant("Scrying", DrawScry, q=>ScryError(), CaptureScry,
            (q,target)=>BeginScry(target,q.Caster), aftermath:true, startFocus:true);
        routes.Instant("Clairvoyance",()=>DrawSensor(true),q=>SensorError(true),()=>(p:SelectedSpellPoint(),hearing:chooseHearing),
            (q,c)=>StartSensor(c.p,true,c.hearing),aftermath:true,startFocus:true);
        routes.Instant("Nondetection",()=>DrawWard(false),q=>WardError(wardDraft,false),()=>wardDraft,(q,c)=>CastWard(c,false,q.Slot),aftermath:true);
        routes.Instant("Nystul’s Magic Aura",()=>DrawWard(true),q=>WardError(wardDraft,true),()=>wardDraft,(q,c)=>CastWard(c,true,q.Slot),aftermath:true);
        routes.Coroutine("Contagion",DrawContagion,q=>ContagionError(contagionTarget),
            ()=>(id:contagionTarget,ability:contagionAbility),(q,c)=>CastContagion(c.id,c.ability,q.Caster,q.Slot));
        routes.Coroutine("Maze",DrawMazeChoices,q=>MazeError(mazeTarget),()=>mazeTarget,
            (q,id)=>CastMaze(id,q.Caster,q.Slot),startFocus:true);
        routes.Coroutine("Steel Wind Strike",DrawSteelChoices,q=>SteelError(),()=>new List<int>(steelTargets),
            (q,targets)=>CastSteelWind(targets,q.Caster));
        routes.Coroutine("Conjure Celestial",DrawPillarChoices,q=>PillarError(),SelectedSpellPoint,
            (q,p)=>CastPillar(p,q.Caster,q.Slot),aftermath:true,startFocus:true);
        routes.Instant("Conjure Elemental",DrawElementChoices,
            q=>VisionPoint(out var p)?ElementError(p):"请填写地图内的列与行。",
            ()=>(point:SelectedSpellPoint(),kind:elementChoice),
            (q,plan)=>CastElement(plan.point,plan.kind,q.Slot,q.Caster),startFocus:true);
        routes.Instant("Conjure Minor Elementals",()=>DrawSelfSpell("15尺光环随你移动，敌人经过光环内陆地时额外消耗移动力。"),
            q=>worldRounds>long.MaxValue-100?"世界时间超出范围。":"",q=>CastMinor(q.Slot),startFocus:true);
        routes.Instant("Holy Aura", DrawHolyChoices, q=>HolyError(), ()=>new List<int>(holyChoices),
            (q,targets)=>CastHolyAura(targets,q.Caster), aftermath:true, startFocus:true);
        routes.Coroutine("Swift Quiver",()=>DrawSelfSpell("当前武器 "+selectedWeapon.Name+"。可先施法，之后换用弓弩。"+SwiftError(SwiftWeapon)),
            q=>worldRounds>long.MaxValue-10?"世界时间超出范围。":"",q=>SwiftVolley(true),startFocus:true);
        routes.Coroutine("Jallarzi's Storm of Radiance",()=>DrawMindArea(StormTitle,120,10),q=>StormError(),SelectedSpellPoint,
            (q,p)=>CastStorm(p,q.Caster,q.Slot),startFocus:true);
        routes.Coroutine("Synaptic Static",()=>DrawMindArea(StaticTitle,120,20),q=>MindAreaError(120,10,true),SelectedSpellPoint,
            (q,p)=>CastStatic(p,q.Caster));
        routes.Instant("Zone of Truth",()=>DrawMindArea("诚实之域",60,15),q=>MindAreaError(60,100),SelectedSpellPoint,
            (q,p)=>PlaceTruthZone(p,q.Caster,q.Slot),aftermath:true);
        routes.Instant("Dispel Evil and Good",()=>DrawSelfSpell("指定五类生物攻击你时具有劣势。施放后可在法术列表中使用解除或驱逐。"),
            q=>LifeAuraError(),q=>CastDispelEvil(q.Caster),aftermath:true,startFocus:true);
        routes.Instant("Fount of Moonlight",()=>DrawSelfSpell("自身发光、获得光耀抗性与近战附伤，受伤后可用反应致盲。"),
            q=>LifeAuraError(),q=>CastMoonlight(q.Caster,q.Slot),aftermath:true,startFocus:true);
        routes.Instant("Circle of Power",()=>DrawSelfSpell("30尺魔法防护随自身移动。仅豁免成功原本减半的魔法伤害改为0。"),
            q=>LifeAuraError(),q=>CastPowerCircle(),aftermath:true,startFocus:true);
        routes.Instant("Aura of Purity",()=>DrawSelfSpell("半径30尺，随你移动。离开灵光失去保护，重新进入时恢复。"),
            q=>LifeAuraError(),q=>CastPurity(),aftermath:true,startFocus:true);
        routes.Instant("Aura of Life", DrawLifeAuraChoices, q => LifeAuraError(),
            q => CastLifeAura(), aftermath: true, startFocus: true);
        routes.Coroutine("Aura of Vitality", DrawAuraVitalityChoices, q => AuraVitalityError(),
            q => CastAuraVitality(q.Slot), aftermath: true, startFocus: true);
        routes.Instant("Silence", DrawSilenceChoices, q => SilenceError(),
            q => ApplySilence());
        routes.Coroutine("Destructive Wave", DrawDestructiveWaveChoices, q => DestructiveWaveError(),
            q => ResolveDestructiveWave(q.Caster));
        routes.Coroutine("Chain Lightning", DrawChainLightningChoices, q => ChainLightningError(q.Slot),
            q => ResolveChainLightning(q.Caster, q.Slot));
        routes.Instant("Mass Heal", DrawMassHealChoices, q => MassHealError(),
            q => ApplyMassHeal());
        routes.Instant("Greater Restoration", DrawGreaterChoices, q => GreaterError(greaterTarget),
            () => (actor: greaterTarget, effect: greaterChoice),
            (q, choice) => ApplyGreaterRestoration(choice.actor, choice.effect), aftermath: true);
        routes.Instant("Heal", DrawHealChoices, q => HealSpellError(),
            q => ApplyHealSpell(q.Slot));
        routes.Instant(ShellName, () => DrawSelfSpell("10尺外壳，非构装／非亡灵不能穿越边界。已有生物留在原位；远程与触及武器、非接触法术可穿过，接触法术不能伸手穿壳。施法者移动迫使生物穿壳时结束，专注至多1小时。"), q => ShellError(q.Self),
            q => ApplyAntilifeShell(), aftermath: true, startFocus: true);
        routes.Instant("Glibness", () => DrawSelfSpell("自身获得1小时花言巧语；魅力检定投骰展示后逐次选择是否采用15。保留对话／语言说明，当前无自动对话系统。"), q => GlibnessError(q.Self),
            q => ApplyGlibness(0), aftermath: true);
        routes.Instant("Find Steed", DrawFindSteedChoices, q => FindSteedError(q.Slot),
            q => ApplyFindSteed(q.Caster, q.Slot));
        routes.Instant("Stoneskin", DrawStoneskinChoices, q => StoneskinError(),
            q => ApplyStoneskin(), startFocus: true);
        routes.Coroutine("Sleep", DrawSleepChoices, q => SleepError(),
            q => ResolveSleep(q.Caster), startFocus: true);
    }
}
