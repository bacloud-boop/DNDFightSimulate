using System;
using System.Collections.Generic;

// Run the production TrainingGame selector against native effect and combat models.
public sealed partial class TrainingGame
{
    bool AwakenedIntelligence(int id)=>false;
    BeastAttack BaseNaturalStrike(SummonedUnit unit)=>null;
    bool MindBlank(int actor)=>false;
    bool Petrified(int actor)=>false;
    bool Slowed(int actor)=>false;
    sealed class BeastRecord { public string name;public string[] actionNames;public bool noSleep,exhaustionImmune; public float challenge; public int hp;public int Size=2;public int fly=0,armor=13,walk=40,swim=0,darkvision=0,blindsight=0;public int[] abilities={13,11,17,10,2,5},saves={1,0,3,2,-2,-3},skillModifiers=Skills(); }
    // Geometry is exercised by ShapeChangeMapChecks. Here capture requests at the production game-to-map boundary.
    sealed class MapHost
    {
        public int Restores,RecoveryChanges,SpeedChanges;public bool Present=true,GeometryAllowed=true;public string ShapeLoadError="";
        public IReadOnlyList<BattleMap.ShapePlacement> Proposed;public ISet<int> Pinned;
        public int? RescueCargoId,Released;public bool RescueCargoDragging;
        public bool RestoreForm(bool player){Restores++;return false;}public bool TrySetRecoverySize(bool p,int spaces){RecoveryChanges++;return true;}public void SetPlayerSpeed(int speed){SpeedChanges++;}
        public bool TryGetShapeBody(int actor,out Vector2Int cell,out int spaces){cell=Vector2Int.zero;spaces=1;return Present;}
        public bool TryFindShapeGroup(IReadOnlyList<BattleMap.ShapePlacement> desired,ISet<int> pinned,out BattleMap.ShapeGroupPlan plan)
        {Proposed=new List<BattleMap.ShapePlacement>(desired).AsReadOnly();Pinned=new HashSet<int>(pinned);plan=GeometryAllowed?new BattleMap.ShapeGroupPlan(Proposed,new List<BattleMap.ShapeProjection>().AsReadOnly()):null;return GeometryAllowed;}
        public bool TryFindShapeRestoration(IReadOnlyList<BattleMap.ShapePlacement> desired,int? released,out BattleMap.ShapeGroupPlan plan)
        {Released=released;return TryFindShapeGroup(desired,new HashSet<int>(),out plan);}
    }
    readonly MapHost map=new MapHost();
    readonly List<string> history=new List<string>();
    sealed class FighterHost {public void CancelAttackAction(){}}
    readonly FighterHost fighter=new FighterHost();object actionWeapon,polymorphTemporaryHp;
    Vector2Int wildNormalOffset;Vector2Int FormReferenceCell=>Vector2Int.zero;
    bool laughterCasting;int buffSyncs,hpClears,bodyRestores;int NaturalPlayerSpeed=>30;
    void SyncTimedBuffs(){buffSyncs++;}void RestoreSizedPlayerForm(Vector2Int cell){bodyRestores++;}
    void ClearOwnedTemporaryHp(object lease){hpClears++;}
    static int[] Skills(){var skills=new int[18];for(int i=0;i<18;i++)skills[i]=-999;skills[4]=-2;skills[12]=2;return skills;}
    readonly Dictionary<string,BeastRecord> beasts=new Dictionary<string,BeastRecord>
    {
        {"Rat",new BeastRecord{name="Rat",challenge=0,hp=1,Size=0}},
        {"Wolf",new BeastRecord{name="Wolf",challenge=.25f,hp=11}},
        {"Camel",new BeastRecord{name="Camel",challenge=.125f,hp=17}},
        {"Bear",new BeastRecord{name="Bear",challenge=1,hp=34,Size=3}}
    };
    readonly CombatState combat=new CombatState();
    readonly PolymorphEffect polymorph=new PolymorphEffect();
    readonly object druid=new object();
    sealed class CarrySpecies {public bool Powerful;public int CapacitySize(int size)=>Powerful?Math.Min(5,size+1):size;}
    readonly CarrySpecies playerSpecies=new CarrySpecies(),monsterSpecies=new CarrySpecies();
    sealed class WeightDraft {public readonly BodyWeight Weight;public WeightDraft(int? pounds=150){Weight=new BodyWeight(pounds,0);}}
    readonly WeightDraft playerWeight=new WeightDraft(),monsterWeight=new WeightDraft();
    readonly Dictionary<string,WeightDraft> weights=new Dictionary<string,WeightDraft>();
    WeightDraft BeastWeight(string name){WeightDraft value;if(!weights.TryGetValue(name,out value)){value=new WeightDraft(null);weights.Add(name,value);}return value;}
    readonly AlterSelfEffect alterSelf=new AlterSelfEffect();
    AnimalShapesLifetime lifetime;
    AnimalShapesLifetime AnimalShapesLifetimeState=>lifetime??(lifetime=new AnimalShapesLifetime(AnimalShapeLayers,FriendsIdentity,(actor,at)=>CurrentTransformation(actor),(a,b,c)=>{},actor=>actor==0?!combat.PlayerDead:actor==-1?combat.Hp>0:true));
    sealed class Breath {public int D20Penalty=0;}
    sealed class RescueScores {public Func<bool> StoneBody,MindWard;public readonly BodyWeight Weight=new BodyWeight();public readonly CarrySpecies Species=new CarrySpecies();public Func<bool> FormStatisticsReplaced;public Func<int,bool> FormDamageResistance;public Func<int,int,int?> FormSkillOverride;public int BaseSize=>Size;public Func<int,int?> FormAbilityOverride,FormSaveOverride;public Func<int?> FormSizeOverride;public Func<long?> FormEquipmentOuncesOverride;public Func<int?> FormArmorOverride,FormSpeedOverride,FormSwimSpeedOverride;public int Size=2;public int fly=0,armor=13,walk=40,swim=0,darkvision=0,blindsight=0;public int ProficiencyBonus=>0;public int RevivalPenalty=0;public readonly Breath Breathing=new Breath();public int SkillTier(int skill)=>0;public int[] Scores={10,10,10,14,16,18};public int Ability(int ability)=>Scores[ability];}
    readonly RescueScores rescueCarrier=new RescueScores();
    readonly int[] attributes={12,14,16,18,20,10},monsterAttributes={10,10,10,8,12,6};
    sealed class SummonedUnit {public bool Slowed=false;public Func<bool> StoneBody,MindWard;public Func<bool> FormStatisticsReplaced;public Func<int,bool> FormDamageResistance;public Func<int?> FormArmorOverride,FormSpeedOverride,FormSwimSpeedOverride,FormAttacksPerActionOverride;public int Id;public int BaseSize=2;public readonly Breath Breathing=new Breath();public int[] Scores={10,10,10,6,8,12};}
    readonly SummonedUnit follower=new SummonedUnit{Id=8};
    SummonedUnit FindSummon(int actor)=>actor==follower.Id?follower:null;
    int SummonBaseAbility(SummonedUnit unit,int ability)=>unit.Scores[ability];
    readonly PlayerClasses classes=new PlayerClasses();
    readonly Breath monsterBreathing=new Breath();
    int PlayerAquaticD20Penalty=>0;
    BeastRecord ExchangeBody(int actor)=>null;
    bool PlayerPolymorphed=>polymorph.Active&&polymorph.TargetPlayer;
    bool MonsterPolymorphed=>polymorph.Active&&!polymorph.TargetPlayer;
    bool IsWildShaped=>wildForm!=null;
    int EffectivePlayerSkillTier(int skill)=>0;
    int EffectiveMonsterSkillTier(int skill)=>0;
    sealed class UndeadRules {public int Save(int ability)=>0;}
    sealed class UndeadRecord {public readonly BodyWeight Weight=new BodyWeight();public readonly UndeadRules Rules=new UndeadRules();}
    UndeadRecord Undead(SummonedUnit unit)=>null;
    readonly SizeChangeEffect sizeChange=new SizeChangeEffect();
    sealed class MonsterSize {public int SizeIndex=2;}
    readonly MonsterSize monsterProfile=new MonsterSize();
    int NaturalPlayerSize=2;
    int BeastSizeIndex(BeastRecord beast)=>beast.Size;
    BeastRecord wildForm;
    long worldRounds,wildShapeAppliedOrder,wildShapeAppliedAt,wildShapeEndsAt;
    object FriendsIdentity(int actor)=>actor==0||actor==-1?(object)combat:actor==BattleMap.RescueId?(object)rescueCarrier:FindSummon(actor);
    BeastRecord FindBeast(string form){BeastRecord beast;return beasts.TryGetValue(form,out beast)?beast:null;}
    static void C(bool value,string message){if(!value)throw new Exception(message);}
    void Wild(string form,long now,long expires)
    {
        worldRounds=now;wildForm=FindBeast(form);wildShapeAppliedAt=now;
        wildShapeEndsAt=expires;wildShapeAppliedOrder=ShapeChangeOrder.Next();
    }
    void Poly(bool player,string form,long now)
    {
        worldRounds=now;
        polymorph.Begin(player,form,now,10,30,0,0,1,new[]{10,10,10,10,10,10},new int[6],new int[18]);
    }
    AnimalShapesSession Animal(int actor,string form,long now)
    {
        worldRounds=now;var cast=new AnimalShapesSession();
        C(cast.Begin(new[]{new AnimalShapesSession.Target(actor,FriendsIdentity(actor),form,FindBeast(form).hp)},now),"animal cast");
        C(AnimalShapesLifetimeState.Register(cast,now)!=null,"register animal cast");return cast;
    }
    void Top(ShapeChangeKind kind,string form,string message)
    {
        var top=CurrentTransformation(0);
        C(top!=null&&top.Kind==kind&&top.Form==form,message);
    }
    public static void CheckPolymorphRetirementPreparation()
    {
        var g=new TrainingGame();var lower=g.Animal(0,"Bear",0);g.Poly(true,"Rat",1);long order=g.polymorph.AppliedOrder,expires=g.polymorph.Expires;
        BattleMap.ShapeGroupPlan plan;int? release;string error;
        C(g.TryPreparePolymorphRetirement(out plan,out release,out error)&&!release.HasValue&&plan.Placements[0].SizeIndex==3&&plan.Placements[0].RecoverySizeMask==((1<<2)|(1<<3)),"retirement preview reveals actual Large Animal body and excludes obsolete Tiny Polymorph from future sizes");
        C(g.polymorph.Active&&g.CurrentBeastBody(0).name=="Rat"&&g.polymorph.AppliedOrder==order&&g.polymorph.Expires==expires&&lower.Expires==14400&&g.combat.ActionAvailable&&g.combat.BonusActionAvailable&&g.hpClears==0,"retirement preview does not end, reorder or refresh sources, clear HP, or pay actions");
        g.map.GeometryAllowed=false;C(!g.TryPreparePolymorphRetirement(out plan,out release,out error)&&g.polymorph.Active,"failed restoration preview preserves old physical/stat layer for retry");g.map.GeometryAllowed=true;
        g.worldRounds=14400;C(g.TryPreparePolymorphRetirement(out plan,out release,out error)&&plan.Placements[0].SizeIndex==2&&plan.Placements[0].CarryProfile.TotalOunces==2400,"expired lower source restores actual original body and gear weight");
        g=new TrainingGame();g.Animal(-1,"Bear",0);g.Poly(false,"Rat",1);C(g.TryPreparePolymorphRetirement(out plan,out release,out error)&&plan.Placements[0].Actor==-1&&plan.Placements[0].SizeIndex==3,"monster retirement has independent lower Animal source");
        g.polymorph.Clear();C(!g.TryPreparePolymorphRetirement(out plan,out release,out error),"no spurious retirement after source ended");
        Console.WriteLine("PASS: production read-only Polymorph retirement plans, exact underlying body and future sizes, source/HP/resource preservation and retry");
    }
    public static void CheckAnimalRestoration()
    {
        var g=new TrainingGame();var source=g.Animal(0,"Wolf",0);g.worldRounds=AnimalShapesSession.Duration;g.combat.KillPlayer();
        BattleMap.ShapeGroupPlan plan;int? release;string error;
        C(g.TryPrepareEndedAnimalBodies(new[]{0},out plan,out release,out error)&&!release.HasValue&&plan.Placements[0].SizeIndex==2&&plan.Placements[0].RecoverySizeMask==1<<2&&g.combat.PlayerDead,"ended source restores actual original corpse body without living-target gate");
        g=new TrainingGame();source=g.Animal(0,"Rat",0);g.Animal(0,"Wolf",100);g.worldRounds=14400;
        C(g.TryPrepareEndedAnimalBodies(new[]{0},out plan,out release,out error)&&plan.Placements[0].SizeIndex==2&&plan.Placements[0].RecoverySizeMask==1<<2&&g.CurrentBeastBody(0).name=="Wolf","ending old source preserves still-active visible body and removes expired Tiny future");
        g=new TrainingGame();source=g.Animal(BattleMap.RescueId,"Bear",0);g.worldRounds=14400;g.rescueCarrier.Scores[0]=3;g.map.RescueCargoId=0;
        C(g.TryPrepareEndedAnimalBodies(new[]{BattleMap.RescueId},out plan,out release,out error)&&release==0&&g.map.Released==0&&plan.Placements.Count==2,"restored weak carrier includes unchanged heavy target in one mandatory release batch");
        foreach(var body in plan.Placements)C(body.SizeIndex==2&&body.CarryProfile.TotalOunces==2400,"actual original bodies and weights are used instead of maximum former beast");
        C(g.combat.MagicActionAvailable&&g.combat.BonusActionAvailable&&source.Expires==14400&&g.map.RescueCargoId==0,"restoration preparation consumes no resources and does not detach before map commit");
        g.rescueCarrier.Scores[0]=20;
        C(g.TryPrepareEndedAnimalBodies(new[]{BattleMap.RescueId},out plan,out release,out error)&&!release.HasValue&&plan.Placements.Count==1,"restored capable carrier keeps cargo without redundant target transformation");
        C(!g.TryPrepareEndedAnimalBodies(new[]{0,0},out plan,out release,out error)&&!g.TryPrepareEndedAnimalBodies(new[]{999},out plan,out release,out error),"duplicate and identity-less recovery bodies rejected");
        Console.WriteLine("PASS: production exact ended-body preparation, retained corpse shape, remaining source, weak-carrier joint release and unchanged capable carrying");
    }
    public static void CheckAnimalConfirmation()
    {
        var g=new TrainingGame();g.BeastWeight("Wolf").Weight.TryApply("50","0");
        var anchors=new Dictionary<int,Vector2Int>{{0,Vector2Int.zero}};PreparedAnimalShape prepared;string error;
        C(g.TryPrepareAnimalBegin(new[]{new AnimalShapesSession.Target(0,g.combat,"Wolf",11)},anchors,out prepared,out error),"prepare confirmation baseline");anchors.Clear();
        C(g.ValidatePreparedAnimalShape(prepared,out error)&&prepared.Anchors.Count==1&&g.combat.MagicActionAvailable&&g.AnimalShapesLifetimeState.Casts.Count==0,"unchanged live rules validate with owned explicit anchors and no payment/source");
        g.worldRounds=1;C(!g.ValidatePreparedAnimalShape(prepared,out error)&&error.Contains("失效"),"world-time advance invalidates old proposal");g.worldRounds=0;
        g.BeastWeight("Wolf").Weight.TryApply("51","0");C(!g.ValidatePreparedAnimalShape(prepared,out error)&&error.Contains("变化")&&g.combat.MagicActionAvailable,"changed concrete body weight requires a new preview before any action");g.BeastWeight("Wolf").Weight.TryApply("50","0");
        g.playerWeight.Weight.TryApply("151","0");C(!g.ValidatePreparedAnimalShape(prepared,out error),"changed hidden original-body mass also invalidates selected beast preview");g.playerWeight.Weight.TryApply("150","0");
        C(g.ValidatePreparedAnimalShape(prepared,out error),"restored data matches value snapshot even when freshly allocated profile objects differ");
        g.map.Present=false;C(!g.ValidatePreparedAnimalShape(prepared,out error)&&error.Contains("场景"),"departed body cannot confirm");g.map.Present=true;
        g.combat.KillPlayer();C(!g.ValidatePreparedAnimalShape(prepared,out error),"dead initial target cannot confirm previously valid proposal");

        g=new TrainingGame();var source=g.Animal(0,"Wolf",0);
        C(g.TryPrepareAnimalLater(source,new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},null,out prepared,out error)&&g.ValidatePreparedAnimalShape(prepared,out error),"later-form confirmation resolves same immutable selected operation");
        source.Clear();C(!g.ValidatePreparedAnimalShape(prepared,out error)&&g.combat.MagicActionAvailable,"source generation change invalidates later-form proposal");
        g=new TrainingGame();source=g.Animal(0,"Wolf",0);C(g.TryPrepareAnimalRevert(0,null,out prepared,out error)&&g.ValidatePreparedAnimalShape(prepared,out error),"revert confirmation retains actor identity and regenerates lower body");
        g.Poly(true,"Rat",0);C(!g.ValidatePreparedAnimalShape(prepared,out error)&&g.combat.BonusActionAvailable,"new lower source changes projected reversion and requires fresh confirmation without spending BA");
        var one=new ShapeCarryProfile(10,2,new BodyWeight(50));var two=new ShapeCarryProfile(3,0,new BodyWeight(1));
        C(SameAnimalCarrySet(ShapeCarryProfile.ForRecovery(new[]{one,two}),ShapeCarryProfile.ForRecovery(new[]{two,one,one})),"recovery alternatives compare semantic sets regardless of enumeration order or equivalent duplicates");
        C(!SameAnimalCarrySet(one,new ShapeCarryProfile(11,2,new BodyWeight(50)))&&!SameAnimalCarrySet(one,new ShapeCarryProfile(10,3,new BodyWeight(50))),"changed strength or carrying size cannot hide behind identical body mass");
        Console.WriteLine("PASS: live prepared confirmation, stale time/source/death/scene/weight/recovery rejection, immutable pins and semantic profile comparison without resource use");
    }
    public static void CheckAnimalPreparation()
    {
        var g=new TrainingGame();g.BeastWeight("Wolf").Weight.TryApply("50","0");g.sizeChange.Begin(true,-1,0);
        var targets=new List<AnimalShapesSession.Target>{new AnimalShapesSession.Target(0,g.combat,"Wolf",11)};
        var anchors=new Dictionary<int,Vector2Int>{{0,Vector2Int.zero}};PreparedAnimalShape prepared;string error;
        C(g.TryPrepareAnimalBegin(targets,anchors,out prepared,out error)&&error==""&&prepared.At==0&&prepared.Session==null&&prepared.Targets.Count==1,"production initial preparation snapshots selection and time");
        var body=prepared.Geometry.Placements[0];targets.Clear();anchors.Clear();
        C(body.SizeIndex==1&&body.RecoverySizeMask==((1<<1)|(1<<2))&&body.RecoverySizeIndex==2&&body.CarryProfile.TotalOunces==100&&body.RecoveryCarryProfile.IsRecoverySet&&g.map.Pinned.Contains(0),"preparation combines visible scaled size, hidden recovery mask, exact weight and explicit anchor constraints");
        C(prepared.Targets.Count==1&&g.combat.MagicActionAvailable&&g.AnimalShapesLifetimeState.Casts.Count==0&&g.CurrentTransformation(0)==null,"preparation consumes no action, first HP or source registration and owns immutable inputs");
        C(!g.TryPrepareAnimalBegin(prepared.Targets,new Dictionary<int,Vector2Int>{{99,Vector2Int.zero}},out var rejected,out error)&&rejected==null&&error!="","foreign placement target rejected");
        g.map.GeometryAllowed=false;g.map.ShapeLoadError="carrying limit";
        C(!g.TryPrepareAnimalBegin(prepared.Targets,null,out rejected,out error)&&error=="carrying limit"&&g.combat.MagicActionAvailable,"native map rejection preserves resources and presents carrying reason");
        g.map.GeometryAllowed=true;g.map.Present=false;
        C(!g.TryPrepareAnimalBegin(prepared.Targets,null,out rejected,out error)&&error.Contains("场景"),"departed target rejected before geometry search");

        g=new TrainingGame();g.FindBeast("Camel").Size=3;var source=g.Animal(0,"Wolf",0);g.Poly(true,"Rat",0);
        var changes=new List<AnimalShapesSession.Change>{new AnimalShapesSession.Change(0,g.combat,"Camel",true)};
        C(g.TryPrepareAnimalLater(source,changes,null,out prepared,out error)&&prepared.Session==source&&prepared.Generation==source.Generation&&prepared.Geometry.Placements[0].SizeIndex==3,"later preparation projects successful operation above newer polymorph");
        changes.Clear();C(prepared.Changes.Count==1&&source.Find(0,g.combat,0).Form=="Wolf"&&source.Expires==14400&&!source.Find(0,g.combat,0).InitialGrantOffered,"later preview snapshots selected forms without changing source, clocks or HP opportunity");
        C(g.TryPrepareAnimalRevert(0,null,out prepared,out error)&&prepared.Geometry.Placements[0].SizeIndex==0&&prepared.Geometry.Placements[0].RecoverySizeMask==((1<<0)|(1<<2))&&g.combat.BonusActionAvailable&&source.Find(0,g.combat,0).Transformed,"all-source revert preparation exposes lower polymorph and omits exited Animal bodies from future recovery");
        g.combat.KillPlayer();C(!g.TryPrepareAnimalLater(source,new[]{new AnimalShapesSession.Change(0,g.combat,"Wolf",true)},null,out rejected,out error),"dead later target cannot produce a plan");
        Console.WriteLine("PASS: production initial/later/revert preparation, immutable inputs, correct visible and hidden profiles, exact weight, pinned anchors and free rejection");
    }
    public static void CheckAnimalCarryBuilders()
    {
        var g=new TrainingGame();g.playerSpecies.Powerful=true;g.playerWeight.Weight.TryApply("150","10");g.playerWeight.Weight.SetWeaponWeight(4);g.playerWeight.Weight.SetStoredGear(8);
        C(g.alterSelf.Begin(1,0,300,"appearance",4,0),"appearance underneath animal body");
        g.playerWeight.Weight.TemporaryBodyPounds=()=>g.alterSelf.AppearanceWeight(g.PlayerInBeastForm,g.worldRounds);
        var profile=g.PreviewAnimalCarryProfile(0,null);
        C(profile.Strength==12&&profile.BodySize==2&&profile.CapacitySize==3&&profile.TotalOunces==4972,"original preview projects active appearance and racial capacity without confusing body size with carrying size");
        g.BeastWeight("Wolf").Weight.TryApply("50","0");var source=g.Animal(0,"Wolf",0);g.sizeChange.Begin(true,-1,0);
        profile=g.PreviewAnimalCarryProfile(0,g.FindBeast("Wolf"));
        C(profile.BodySize==1&&profile.CapacitySize==1&&profile.Weight.GearOunces==0&&profile.TotalOunces==100,"current prospective beast merges gear, suppresses race and scales exact body ounces");
        var future=g.AnimalRecoveryCarryProfile(0);var totals=new HashSet<long>();int count=0;bool racialSmall=false,beastSmall=false;
        foreach(var candidate in future.Possibilities){count++;if(candidate.TotalOunces.HasValue)totals.Add(candidate.TotalOunces.Value);racialSmall|=candidate.BodySize==1&&candidate.CapacitySize==2&&candidate.Weight.GearOunces==172;beastSmall|=candidate.BodySize==1&&candidate.CapacitySize==1&&candidate.TotalOunces==100;}
        C(count==6&&totals.SetEquals(new long[]{2572,472,4972,772,800,100})&&racialSmall&&beastSmall,"recovery includes stored/appearance masses and size-spell expiry variants for original and beast, with exact gear");
        C(!source.Find(0,g.combat,0).InitialGrantOffered&&source.Expires==14400&&g.playerWeight.Weight.CopyStored().BodyPounds==150,"profile building does not consume first HP, renew source or overwrite original mass");
        g.FindBeast("Camel").Size=3;g.BeastWeight("Camel").Weight.TryApply("100","0");
        future=g.AnimalRecoveryCarryProfile(0,source,new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)});totals.Clear();foreach(var item in future.Possibilities)if(item.TotalOunces.HasValue)totals.Add(item.TotalOunces.Value);
        C(totals.Contains(1600)&&totals.Contains(200)&&!totals.Contains(800)&&!totals.Contains(100),"later operation replaces obsolete source form in recovery profiles");
        g.sizeChange.Clear();future=g.AnimalRecoveryCarryProfile(0,initial:g.FindBeast("Rat"));
        C(future!=null&&!future.TotalOunces.HasValue&&g.PreviewAnimalCarryProfile(0,g.FindBeast("Wolf")).TotalOunces==800,"unknown future body does not masquerade as current known mass");
        future=g.AnimalRecoveryCarryProfile(0,revertAll:true);count=0;foreach(var candidate in future.Possibilities){count++;C(candidate.Weight.GearOunces==172,"reversion restores original gear sources only");}C(count==2,"all Animal sources excluded from voluntary reversion profiles");
        g.worldRounds=600;future=g.AnimalRecoveryCarryProfile(0,revertAll:true);C(!future.IsRecoverySet&&future.TotalOunces==2572,"expired hidden appearance stops influencing future original body");
        var summoned=g.PreviewAnimalCarryProfile(8,null);C(summoned!=null&&!summoned.TotalOunces.HasValue&&summoned.CanHold(new ShapeCarryProfile(10,2,new BodyWeight(50)),false),"missing original spirit mass remains unknown but does not affect its known strength/own-equipment carrying capacity");
        Console.WriteLine("PASS: production current/recovery carrying builders, body versus racial capacity, merged/restored gear, hidden appearance and size clocks, projected replacement and unknown masses");
    }
    public static void CheckRecoverySizeMasks()
    {
        var g=new TrainingGame();var source=g.Animal(0,"Rat",0);g.sizeChange.Begin(true,-1,0);
        C(g.AnimalRecoverySizeMask(0)==0,"invalid hidden Tiny shrink cannot produce a misleading recovery mask");
        var changes=new[]{new AnimalShapesSession.Change(0,g.combat,"Wolf",true)};
        C(g.AnimalRecoverySizeMask(0,source,changes)==((1<<1)|(1<<2)),"replacement removes obsolete Tiny form and includes base/scaled Medium/Small bodies");
        C(source.Find(0,g.combat,0).Form=="Rat"&&source.Expires==14400&&!source.Find(0,g.combat,0).InitialGrantOffered,"mask preview does not mutate source, clock or first HP");
        g=new TrainingGame();g.monsterProfile.SizeIndex=5;g.Animal(-1,"Wolf",0);g.sizeChange.Begin(false,-1,0);
        C(g.AnimalRecoverySizeMask(-1)==((1<<5)|(1<<4)|(1<<2)|(1<<1)),"original Gargantuan and hidden beast both retain unscaled and scaled restoration sizes");
        g=new TrainingGame();g.FindBeast("Camel").Size=3;g.Animal(0,"Wolf",0);g.Poly(true,"Rat",0);
        C(g.AnimalRecoverySizeMask(0,initial:g.FindBeast("Camel"))==((1<<0)|(1<<2)|(1<<3)),"initial suppressed Large form joins existing original/Animal/Polymorph recovery bodies");
        C(g.AnimalRecoverySizeMask(0,revertAll:true)==((1<<0)|(1<<2)),"all-source voluntary reversion excludes Animal links but retains active Polymorph");
        g.polymorph.Clear();C(g.AnimalRecoverySizeMask(0,revertAll:true)==1<<2,"reversion original body mask excludes ended lower effect");
        g.worldRounds=14400;C(g.AnimalRecoverySizeMask(0)==1<<2,"exact expiry removes hidden Animal recovery sizes");
        Console.WriteLine("PASS: production discrete recovery masks for originals/hidden sources, projected initial/later/reversion forms, exact expiry and size-spell variants");
    }
    public static void CheckAnimalPhysicalPreviews()
    {
        var g=new TrainingGame();IReadOnlyDictionary<int,BeastRecord> bodies;string error;
        var targets=new[]{new AnimalShapesSession.Target(0,g.combat,"Wolf",11)};
        C(g.TryPreviewAnimalBeginForms(targets,out bodies,out error)&&bodies[0].name=="Wolf"&&g.AnimalShapesLifetimeState.Casts.Count==0&&g.PlayerBeast==null&&g.combat.MagicActionAvailable,"new physical preview creates no source, body or action mutation");
        g.Animal(0,"Wolf",0);g.Poly(true,"Rat",0);
        C(g.TryPreviewAnimalBeginForms(new[]{new AnimalShapesSession.Target(0,g.combat,"Camel",17)},out bodies,out error)&&bodies[0].name=="Rat","new weaker same-name cast cannot promote old winner past newer Polymorph");
        C(g.TryPreviewAnimalBeginForms(targets,out bodies,out error)&&bodies[0].name=="Wolf"&&g.PlayerBeast.name=="Rat"&&g.AnimalShapesLifetimeState.Casts.Count==1,"equal CR fresh cast wins while preview leaves active body/source untouched");
        g=new TrainingGame();g.beasts.Add("Huge",new BeastRecord{name="Huge",Size=4,challenge=0,hp=10});
        C(!g.TryPreviewAnimalBeginForms(new[]{new AnimalShapesSession.Target(0,g.combat,"Huge",10)},out bodies,out error)&&bodies==null&&g.combat.MagicActionAvailable,"oversized selection fails with no partial preview or payment");
        g.FindBeast("Wolf").fly=30;
        C(!g.TryPreviewAnimalBeginForms(new[]{new AnimalShapesSession.Target(0,g.combat,"Wolf",11)},out bodies,out error)&&bodies==null,"deferred flight profile remains unavailable");
        g.FindBeast("Wolf").fly=0;g.sizeChange.Begin(true,-1,0);
        C(!g.TryPreviewAnimalBeginForms(new[]{new AnimalShapesSession.Target(0,g.combat,"Rat",1)},out bodies,out error)&&bodies==null&&g.AnimalShapesLifetimeState.Casts.Count==0,"initial preview includes existing size-change boundary without registering source");
        g=new TrainingGame();var old=g.Animal(0,"Camel",0);g.Poly(true,"Rat",0);var current=g.Animal(0,"Wolf",0);
        var change=new[]{new AnimalShapesSession.Change(0,g.combat,"Rat",true)};
        long order=current.Find(0,g.combat,0).AppliedOrder,expires=current.Expires;
        C(g.TryPreviewAnimalLaterForms(current,change,out bodies,out error)&&bodies[0].name=="Rat"&&g.PlayerBeast.name=="Wolf","weaker retransform reveals older winning Animal only if its operation still beats other transformation types");
        C(current.Find(0,g.combat,0).AppliedOrder==order&&current.Expires==expires&&!current.Find(0,g.combat,0).InitialGrantOffered&&g.combat.MagicActionAvailable,"later preview preserves application order/clock/grant/resource");
        C(current.TransformBatch(change,0,all=>true,()=>true)&&g.PlayerBeast.name==bodies[0].name,"actual source commit agrees with cross-type projected winner");
        g=new TrainingGame();old=g.Animal(0,"Wolf",0);var newer=g.Animal(0,"Wolf",0);g.Poly(true,"Rat",0);
        C(g.TryPreviewAnimalLaterForms(old,new[]{new AnimalShapesSession.Change(0,g.combat,"Wolf",true)},out bodies,out error)&&bodies[0].name=="Rat","reapplying older equal-CR source does not change original cast ranking");
        C(g.TryPreviewAnimalLaterForms(newer,new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},out bodies,out error)&&bodies[0].name=="Rat","lowering newer source lets older Wolf win with its old stamp, still below Polymorph");
        g=new TrainingGame();current=g.Animal(-1,"Wolf",0);g.Poly(false,"Rat",0);
        C(g.TryPreviewAnimalLaterForms(current,new[]{new AnimalShapesSession.Change(-1,g.combat,"Camel",true)},out bodies,out error)&&bodies[-1].name=="Camel","selected same-name winner gets fresh operation precedence on later Magic action");
        g.combat.KillMonster();C(!g.TryPreviewAnimalLaterForms(current,new[]{new AnimalShapesSession.Change(-1,g.combat,"Camel",true)},out bodies,out error)&&bodies==null&&current.Find(-1,g.combat,0).Form=="Wolf","confirmed dead target policy applies to actual physical preview");
        C(g.combat.Revive(false,1,false)&&g.TryPreviewAnimalLaterForms(current,new[]{new AnimalShapesSession.Change(-1,g.combat,"Camel",true)},out bodies,out error),"revived target becomes previewable through original registered source");
        g=new TrainingGame();g.Wild("Rat",0,20);g.Poly(true,"Wolf",0);g.Animal(0,"Camel",0);
        C(g.PreviewAnimalReversionBody(0).name=="Wolf"&&g.PlayerBeast.name=="Camel"&&g.combat.BonusActionAvailable,"all-animal reversion previews lower Polymorph without spending BA or changing live source");
        g.polymorph.Clear();C(g.PreviewAnimalReversionBody(0).name=="Rat","reversion preview follows still-active Wild Shape");g.worldRounds=20;
        C(g.PreviewAnimalReversionBody(0)==null&&g.PlayerBeast.name=="Camel","expired hidden wild source is excluded from original-body reversion preview");
        Console.WriteLine("PASS: production Animal initial/later/reversion physical previews, fresh versus original cast priority, cross-type projections, no mutation, supported/boundary/life gates and revival");
    }
    public static void CheckFixedBodyBreath()
    {
        var g=new TrainingGame();g.beasts.Add("Crocodile",new BeastRecord{name="Crocodile",challenge=.5f,hp=22});g.beasts.Add("Hippopotamus",new BeastRecord{name="Hippopotamus",challenge=4,hp=75});
        var breath=new BreathingState();breath.Observe(false,0,10);var source=g.Animal(0,"Crocodile",1);
        C(g.BodyHoldBreathRounds(0)==600&&!g.BodyHoldBreathRounds(-1).HasValue,"fixed hold follows visible actor body independently");
        breath.Observe(false,1,g.TransformationAbility(0,2),fixedHoldRounds:g.BodyHoldBreathRounds(0));C(breath.BreathEndsAt==600,"actual body selector extends original breath without restarting at transform timestamp");
        g.Poly(true,"Rat",2);C(!g.BodyHoldBreathRounds(0).HasValue,"newer different shape suppresses hidden fixed-breath trait");g.polymorph.Clear();C(g.BodyHoldBreathRounds(0)==600,"removing upper layer reveals remaining hold-breath source");
        g.Animal(-1,"Hippopotamus",2);g.Animal(BattleMap.RescueId,"Crocodile",2);g.Animal(8,"Hippopotamus",2);
        C(g.BodyHoldBreathRounds(-1)==100&&g.BodyHoldBreathRounds(BattleMap.RescueId)==600&&g.BodyHoldBreathRounds(8)==100,"NPC, rescue and summon use their own current fixed duration");
        source.Revert(0,g.combat,2);C(!g.BodyHoldBreathRounds(0).HasValue,"voluntary source exit restores constitution-based hold rule");
        g.worldRounds=14402;C(!g.BodyHoldBreathRounds(-1).HasValue&&!g.BodyHoldBreathRounds(BattleMap.RescueId).HasValue&&!g.BodyHoldBreathRounds(8).HasValue,"expired sources cannot leave behind fixed-hold traits");
        Console.WriteLine("PASS: production fixed-hold body selector, cross-source suppression/reveal, reversion/expiry and all four actor origins");
    }
    public static void CheckBodyBreathing()
    {
        var g=new TrainingGame();bool air,water;
        g.BodyBreathing(8,false,true,out air,out water);C(!air&&water,"original water-only summon keeps its native respiration");
        var form=g.FindBeast("Camel");form.actionNames=new[]{"Water Breathing"};var cast=g.Animal(BattleMap.RescueId,"Camel",0);
        g.BodyBreathing(BattleMap.RescueId,true,false,out air,out water);C(!air&&water,"rescue body can replace original air breathing with water-only trait");
        form.actionNames=new[]{"Amphibious"};g.BodyBreathing(BattleMap.RescueId,true,false,out air,out water);C(air&&water,"amphibious form breathes both media");
        form.actionNames=null;g.Animal(8,"Wolf",0);g.BodyBreathing(8,false,true,out air,out water);C(air&&!water,"land body does not retain original spirit underwater respiration");
        g.worldRounds=cast.Expires;g.BodyBreathing(8,false,true,out air,out water);C(!air&&water,"body expiry restores native water respiration without overwriting original data");
        Console.WriteLine("PASS: production current-body respiration, independent rescue/summon origins, land/water/amphibious traits and exact expiry");
    }
    public static void CheckAuxiliaryPhysicalHooks()
    {
        var g=new TrainingGame();g.InitializeAuxiliaryShapeBodies();g.HookAuxiliaryShapeBody(g.follower);
        C(g.rescueCarrier.FormArmorOverride()==null&&g.follower.FormSpeedOverride()==null,"production auxiliary hooks leave original models in charge while unshaped");
        var camel=g.FindBeast("Camel");camel.armor=14;camel.walk=50;camel.swim=20;camel.Size=3;
        var rescueCast=g.Animal(BattleMap.RescueId,"Camel",0);var followerCast=g.Animal(8,"Rat",0);
        C(g.rescueCarrier.FormArmorOverride()==14&&g.rescueCarrier.FormSpeedOverride()==50&&g.rescueCarrier.FormSwimSpeedOverride()==20,"production rescue body hooks resolve its current form data");
        C(g.follower.FormAttacksPerActionOverride()==1&&g.SummonNaturalAttack(g.follower)==BeastAttack.Find("Rat")&&g.follower.FormArmorOverride()==g.FindBeast("Rat").armor&&g.follower.FormSpeedOverride()==g.FindBeast("Rat").walk&&g.follower.FormSwimSpeedOverride()==0,"summon overlay is isolated from rescue form");
        C(g.rescueCarrier.FormAbilityOverride(0)==camel.abilities[0]&&g.rescueCarrier.FormAbilityOverride(4)==16&&g.rescueCarrier.FormSaveOverride(1)==g.CurrentAnimalShapeStats(BattleMap.RescueId).Save(1),"production rescue effective ability/save hooks retain its own mental data and use beast proficiency");
        C(g.rescueCarrier.FormSkillOverride(0,0)==g.CurrentAnimalShapeStats(BattleMap.RescueId).Skill(0)&&g.rescueCarrier.FormSizeOverride()==3&&g.OriginalShapeSize(BattleMap.RescueId)==2&&g.rescueCarrier.FormEquipmentOuncesOverride()==0,"production body size never overwrites original restoration size and equipment is melded");
        followerCast.Revert(8,g.follower,0);C(g.follower.FormArmorOverride()==null&&g.follower.FormSpeedOverride()==null&&g.rescueCarrier.FormSpeedOverride()==50,"summon reversion releases only its own physical overlay");
        g.beasts.Add("Badger",new BeastRecord{name="Badger",challenge=0,hp=3});g.Animal(8,"Badger",0);
        C(g.follower.FormStatisticsReplaced()&&g.follower.FormDamageResistance(9)&&!g.follower.FormDamageResistance(0)&&g.rescueCarrier.FormStatisticsReplaced(),"production auxiliary hooks supply current beast-only defenses and replacement flags");
        g.beasts.Add("Giant Fire Beetle",new BeastRecord{name="Giant Fire Beetle",challenge=0,hp=4});var luminous=g.Animal(8,"Giant Fire Beetle",0);C(g.follower.FormDamageResistance(5)&&!g.follower.FormDamageResistance(9),"visible fire beetle replaces hidden badger poison resistance with fire resistance");luminous.Revert(8,g.follower,0);C(g.follower.FormDamageResistance(9)&&!g.follower.FormDamageResistance(5),"reversion reveals only current underlying body resistance");
        g.worldRounds=rescueCast.Expires;C(g.rescueCarrier.FormArmorOverride()==null&&g.rescueCarrier.FormSpeedOverride()==null&&g.rescueCarrier.FormSwimSpeedOverride()==null,"expired rescue source automatically yields back to native data");
        Console.WriteLine("PASS: production auxiliary physical hook lifecycle, null fallback, independent actor sources, reversion and exact expiry");
    }
    public static void CheckCommunicationInheritance()
    {
        var g=new TrainingGame();C(g.FormAllowsVerbalCommands(0),"original character can issue verbal orders");
        var animal=g.Animal(0,"Rat",0);long expires=animal.Expires;
        C(g.FormAllowsVerbalCommands(0)&&!g.CanCastInCurrentForm,"Animal Shapes retains original communication without granting spellcasting");
        g=new TrainingGame();g.Wild("Wolf",0,2);animal=g.Animal(0,"Rat",0);expires=animal.Expires;
        C(!g.FormAllowsVerbalCommands(0)&&g.PlayerBeast.name=="Rat","animal over a nonspeaking Wild Shape retains its communication restriction");
        g.worldRounds=2;C(g.FormAllowsVerbalCommands(0)&&g.PlayerBeast.name=="Rat"&&animal.Expires==expires,"underlying wild expiry dynamically restores speech without changing animal body or duration");
        g=new TrainingGame();g.Wild("Wolf",0,1000);g.Poly(true,"Rat",0);animal=g.Animal(0,"Camel",0);
        C(!g.FormAllowsVerbalCommands(0),"multiple nonspeaking lower layers retain restriction");
        g.polymorph.Clear();C(!g.FormAllowsVerbalCommands(0),"clearing lower Polymorph does not bypass still-active Wild Shape restriction");
        g.wildForm=null;C(g.FormAllowsVerbalCommands(0)&&g.PlayerBeast.name=="Camel"&&!animal.Find(0,g.combat,0).InitialGrantOffered,"clearing final lower restriction restores speech without consuming HP opportunity");
        g=new TrainingGame();g.Poly(true,"Wolf",0);animal=g.Animal(0,"Rat",0);g.worldRounds=600;
        C(g.FormAllowsVerbalCommands(0)&&g.polymorph.Active&&g.PlayerBeast.name=="Rat","expired raw polymorph object cannot continue blocking retained communication");
        g.Animal(-1,"Camel",600);g.Animal(BattleMap.RescueId,"Wolf",600);g.Animal(8,"Rat",600);
        C(g.FormAllowsVerbalCommands(-1)&&g.FormAllowsVerbalCommands(BattleMap.RescueId)&&g.FormAllowsVerbalCommands(8),"independent animal targets use their own lower-layer communication");
        Console.WriteLine("PASS: confirmed dynamic retained communication, lower Wild/Polymorph expiry/removal, actor isolation and separation from casting/HP resources");
    }
    public static void CheckCoveredRetirement()
    {
        var g=new TrainingGame();g.Wild("Rat",0,20);g.Poly(true,"Wolf",0);var animal=g.Animal(0,"Camel",0);
        g.combat.ChooseTemporaryHp(true,17,true);long expiry=animal.Expires;
        g.EndPolymorph();
        C(!g.polymorph.Active&&g.map.Restores==0&&g.map.RecoveryChanges==0&&g.PlayerBeast.name=="Camel"&&g.combat.PlayerTemporaryHp==17,"covered Polymorph clears only own source/HP lease without touching animal geometry or other HP");
        C(g.wildForm!=null&&animal.Expires==expiry&&g.buffSyncs==1,"covered retirement preserves lower wild source and Animal original clock");
        g.worldRounds=20;g.RefreshWildShape();
        C(g.wildForm==null&&g.PlayerBeast.name=="Camel"&&g.map.Restores==0&&g.map.RecoveryChanges==0&&g.bodyRestores==0&&g.combat.PlayerTemporaryHp==17,"expired hidden Wild Shape retires without restoring or releasing animal recovery reservations");
        C(g.CurrentAnimalShapeStats(0).Ability(4)==20,"mental inheritance updates after hidden source retirement");
        g=new TrainingGame();g.Poly(false,"Rat",0);g.Animal(-1,"Camel",0);g.EndPolymorph();
        C(!g.polymorph.Active&&g.map.Restores==0&&g.MonsterBeast.name=="Camel"&&g.combat.MonsterFormArmor==g.MonsterBeast.armor,"monster covered Polymorph clears without restoring current animal footprint");
        g=new TrainingGame();g.Wild("Wolf",0,100);g.Animal(0,"Rat",0);g.combat.KillPlayer();g.RefreshWildShape();
        C(g.wildForm==null&&g.PlayerBeast.name=="Rat"&&g.map.RecoveryChanges==0&&g.bodyRestores==0,"native death ends hidden Wild Shape while confirmed Animal corpse body stays");
        g=new TrainingGame();g.Poly(true,"Rat",0);g.EndPolymorph();
        C(g.polymorph.Active&&g.map.Restores==1,"visible Polymorph still waits for legal original-body landing");
        Console.WriteLine("PASS: actual covered Polymorph/Wild Shape retirement, unchanged geometry/recovery/other HP, source clocks, death retention and visible landing gate");
    }
    public static void CheckVisiblePhysicalBody()
    {
        var g=new TrainingGame();
        C(g.PlayerBeast==null&&!g.PlayerInBeastForm&&g.CanCastInCurrentForm&&g.BodyWalkSpeed(0,30)==30,"original body has no beast data and permits casting");
        var rat=g.FindBeast("Rat");rat.walk=20;rat.darkvision=30;rat.blindsight=10;
        var wolf=g.FindBeast("Wolf");wolf.walk=40;wolf.darkvision=0;wolf.blindsight=0;
        var camel=g.FindBeast("Camel");camel.walk=50;camel.swim=15;
        g.Wild("Rat",0,20);g.Poly(true,"Wolf",0);var cast=g.Animal(0,"Camel",0);
        C(g.PlayerBeast==camel&&g.PlayerInBeastForm&&g.PlayerFormReplacesStatistics&&!g.CanCastInCurrentForm,"animal body covers both earlier wild shape and polymorph and blocks casting/class features");
        C(g.BodyWalkSpeed(0,30)==50&&g.BodyDarkvision(0,120,0)==0&&g.BodyBlindsight(0)==0,"covered species/wild senses do not leak into visible animal physical profile");
        C(g.BodyDarkvision(0,120,60)==60,"spell-granted darkvision remains available in animal body");
        cast.Revert(0,g.combat,0);
        C(g.PlayerBeast==wolf&&g.BodyWalkSpeed(0,30)==40&&!g.CanCastInCurrentForm,"animal reversion reveals still-active polymorph physical profile");
        g.polymorph.Clear();
        C(g.PlayerBeast==rat&&g.BodyDarkvision(0,120,0)==30&&g.BodyBlindsight(0)==10&&!g.PlayerFormReplacesStatistics,"polymorph end restores wild body senses and retained features");
        var levels=new string[PlayerClasses.Names.Length];for(int i=0;i<levels.Length;i++)levels[i]="0";levels[11]="18";
        C(g.classes.TryApply(levels,11)&&g.CanCastInCurrentForm,"18th-level druid can cast in visible Wild Shape");
        g.Animal(0,"Camel",0);C(!g.CanCastInCurrentForm,"18th-level Wild Shape permission does not bypass Animal Shapes casting restriction");
        g.worldRounds=AnimalShapesSession.Duration;
        C(g.PlayerBeast==null&&!g.PlayerInBeastForm&&g.CanCastInCurrentForm&&g.BodyWalkSpeed(0,30)==30,"expired sources restore original physical view despite retained raw source objects");
        g=new TrainingGame();g.Poly(false,"Rat",0);g.Animal(-1,"Camel",0);
        C(g.MonsterInBeastForm&&g.MonsterBeast.name=="Camel"&&g.CurrentMonsterNaturalAttack==BeastAttack.Find("Camel"),"monster natural attack follows visible animal rather than covered polymorph");
        C(!g.PlayerInBeastForm&&g.CurrentBeastBody(8)==null,"monster physical state cannot leak into player or summon");
        g.Animal(BattleMap.RescueId,"Rat",0);g.Animal(8,"Wolf",0);
        C(g.CurrentBeastBody(BattleMap.RescueId).name=="Rat"&&g.BodyWalkSpeed(8,30)==40,"rescue and summon resolve independent bodies through same production selector");
        g.combat.ApplyDamage(g.combat.MaxHp);C(g.MonsterBeast.name=="Camel","confirmed Animal Shapes corpse retains physical data after native death");
        Console.WriteLine("PASS: production visible body, walk/senses/natural actions, covered-source isolation, spell darkvision, casting/feature gates, expiry and four actor kinds");
    }
    public static void CheckDynamicAnimalStats()
    {
        var g=new TrainingGame();
        g.polymorph.Begin(true,"Rat",0,10,30,0,0,1,new[]{8,6,10,4,2,6},new int[6],new int[18]);
        var cast=g.Animal(0,"Bear",0);var initial=g.CurrentAnimalShapeStats(0);
        C(initial.Ability(0)==13&&initial.Ability(1)==11&&initial.Ability(2)==17,"animal physical scores override lower polymorph");
        C(g.EffectivePlayerAbility(4)==2&&initial.Ability(3)==4&&initial.Ability(4)==2&&initial.Ability(5)==6,"animal mental scores inherit active lower polymorph");
        C(initial.Save(3)==-1&&initial.Save(4)==-2&&initial.Skill(4)==-2&&initial.Skill(12)==-1,"saves and mental skills retain beast proficiency with lower mental modifiers");
        C(g.PlayerSavingThrowModifier(4)==-2&&g.PerceptionBaseBonus(0)==-1&&g.PlayerFormReplacesStatistics,"actual player save/perception entry points use animal proficiency and current mental scores");
        long expires=cast.Expires,order=cast.Find(0,g.combat,0).AppliedOrder;
        g.worldRounds=600;var restored=g.CurrentAnimalShapeStats(0);
        C(restored.Ability(3)==18&&restored.Ability(4)==20&&restored.Ability(5)==10&&restored.Ability(0)==13,"lower polymorph expiry restores base mental scores without changing animal body");
        C(restored.Save(3)==6&&restored.Save(4)==7&&restored.Skill(4)==7&&restored.Skill(12)==6,"dynamic mental restoration updates saving throws and trained skills");
        C(g.EffectivePlayerAbility(4)==20&&g.PlayerSavingThrowModifier(4)==7&&g.PerceptionBaseBonus(0)==6,"actual player stat/save/perception entry points update after lower expiry");
        C(cast.Expires==expires&&cast.Find(0,g.combat,600).AppliedOrder==order&&!cast.Find(0,g.combat,600).InitialGrantOffered,"stat reads never renew order/duration or offer temporary HP");
        g.attributes[4]=18;C(g.TransformationAbility(0,4)==18&&g.CurrentAnimalShapeStats(0).Skill(4)==6&&initial.Ability(4)==2,"base changes are dynamic while old result snapshots stay immutable");
        g.polymorph.Clear();C(g.CurrentAnimalShapeStats(0).Ability(3)==18,"clearing expired lower source preserves current animal layer");
        g.Poly(true,"Rat",600);C(g.CurrentAnimalShapeStats(0)==null&&g.TransformationAbility(0,0)==10,"newer polymorph suppresses animal stat projection");
        g.polymorph.Clear();C(g.CurrentAnimalShapeStats(0).Ability(4)==18,"removing upper source reveals animal with current base mental scores");

        g=new TrainingGame();g.Wild("Wolf",0,1);cast=g.Animal(0,"Bear",0);
        C(g.CurrentAnimalShapeStats(0).Ability(3)==18,"wild shape retains original mental scores under animal layer");
        g.worldRounds=1;C(g.CurrentAnimalShapeStats(0).Ability(3)==18&&g.TransformationAbility(0,0)==13,"expired hidden wild shape does not remove animal form");
        cast.Revert(0,g.combat,1);C(g.TransformationAbility(0,0)==12&&g.CurrentAnimalShapeStats(0)==null,"reversion reveals original physical scores after old wild shape expired");

        g=new TrainingGame();g.Poly(false,"Rat",0);g.Animal(-1,"Bear",0);
        C(g.CurrentAnimalShapeStats(-1).Ability(4)==10&&g.CurrentAnimalShapeStats(0)==null,"monster inherits its own lower layer, not player's");
        g.worldRounds=600;C(g.CurrentAnimalShapeStats(-1).Ability(3)==8&&g.CurrentAnimalShapeStats(-1).Ability(4)==12,"monster restores its configured mental scores at lower expiry");
        C(g.EffectiveMonsterAbility(4)==12&&g.MonsterSavingThrowModifier(4)==3&&g.PerceptionBaseBonus(-1)==1,"actual monster entry points use restored mental values and beast proficiency");
        g.Animal(BattleMap.RescueId,"Bear",600);g.Animal(8,"Wolf",600);
        C(g.CurrentAnimalShapeStats(BattleMap.RescueId).Ability(4)==16&&g.CurrentAnimalShapeStats(8).Ability(4)==8,"rescue and summon inherit independent original mental data");
        g.rescueCarrier.Scores[4]=14;g.follower.Scores[4]=6;
        C(g.CurrentAnimalShapeStats(BattleMap.RescueId).Ability(4)==14&&g.CurrentAnimalShapeStats(8).Ability(4)==6,"rescue and summon base mental changes remain dynamic");
        C(g.SummonAbility(g.follower,4)==6&&g.SummonSaveModifier(g.follower,4)==0&&g.PerceptionBaseBonus(8)==0,"actual summon ability/save/perception entry points use animal form");
        C(g.PerceptionBaseBonus(BattleMap.RescueId)==4,"rescue perception uses animal proficiency with its own mental ability");
        C(g.TransformationAbility(0,4)==20,"other actor transformation never changes player scores");
        bool invalid=false;try{g.TransformationAbility(0,6);}catch(ArgumentOutOfRangeException){invalid=true;}C(invalid,"ability index validated");
        Console.WriteLine("PASS: production dynamic mental inheritance across expiry/removal, beast saves/skills, unchanged duration/resources, immutable results and all actor origins");
    }
    public static void CheckShapeSizeBoundaries()
    {
        C(!SizeChangeEffect.AllFormsLegal(new[]{2,0},-1)&&!SizeChangeEffect.AllFormsLegal(new[]{2,5},1)&&SizeChangeEffect.AllFormsLegal(new[]{1,2,3},-1),"all forms checked at both size boundaries");
        C(!SizeChangeEffect.AllFormsLegal(new int[0],1)&&!SizeChangeEffect.AllFormsLegal(new[]{-1},0),"missing and invalid form sizes fail closed");
        var g=new TrainingGame();var small=g.Animal(0,"Rat",0);var wolf=g.Animal(0,"Wolf",1);
        C(g.CurrentShapeBaseSize(0)==2&&!g.SizeChangeRecoveryLegal(true,-1),"hidden Tiny form blocks Shrink despite visible Medium wolf");
        C(!small.Find(0,g.combat,1).InitialGrantOffered&&small.Expires==14400,"preflight consumes no HP eligibility or casting duration");
        small.Revert(0,g.combat,1);C(g.SizeChangeRecoveryLegal(true,-1),"voluntarily exited source is not a possible automatic recovery form");
        small.TransformAgain(0,g.combat,"Rat",true,2);g.worldRounds=14400;
        C(g.SizeChangeRecoveryLegal(true,-1),"expired hidden source no longer blocks later casts");
        g=new TrainingGame();g.Poly(true,"Rat",0);
        C(g.SizeChangeRecoveryLegal(true,-1)&&g.CurrentShapeBaseSize(0,false)==2,"new player concentration projects end of old Polymorph before size check");
        g.Wild("Rat",0,20);C(!g.SizeChangeRecoveryLegal(true,-1),"ongoing Wild Shape survives new concentration and remains checked");
        g=new TrainingGame();g.monsterProfile.SizeIndex=5;g.Animal(-1,"Wolf",0);
        C(!g.SizeChangeRecoveryLegal(false,1),"Gargantuan original blocks enlarge even when current beast is Medium");
        C(g.ShapeRecoverySpaces(false,2,-1)==4&&g.ShapeRecoveryWithoutSizeChange(false)==4,"size spell and its expiry preserve full original Gargantuan recovery footprint");
        g=new TrainingGame();g.sizeChange.Begin(true,-1,0);g.Wild("Rat",0,20);
        C(g.NewShapeBoundaryError(0,2,replacingWild:true)=="","replacing Wild Shape excludes the obsolete prior form");g.wildForm=null;
        C(g.NewShapeBoundaryError(0,0)!=""&&g.NewShapeBoundaryError(0,2)=="","active Shrink guards new transformations");
        var cast=g.Animal(0,"Wolf",0);var changes=new[]{new AnimalShapesSession.Change(0,g.combat,"Rat",true)};
        var combat=g.combat;
        C(!cast.TransformBatch(changes,0,all=>g.AnimalBatchBoundaryError(cast,all)=="",combat.TryUseMagicAction)&&combat.MagicActionAvailable&&cast.Find(0,combat,0).Form=="Wolf","invalid form batch rejected before native action and source mutation");
        g.worldRounds=10;C(g.NewShapeBoundaryError(0,0)=="","expired size spell does not leave stale boundary restrictions");
        g=new TrainingGame();g.sizeChange.Begin(true,-1,0);cast=g.Animal(0,"Rat",0);
        changes=new[]{new AnimalShapesSession.Change(0,g.combat,"Wolf",true)};
        C(g.AnimalBatchBoundaryError(cast,changes)==""&&cast.Find(0,g.combat,0).Form=="Rat","preview replaces obsolete form of same casting without mutating source");
        g.Animal(0,"Rat",0);C(g.AnimalBatchBoundaryError(cast,changes)!="","another cast's hidden Tiny form remains checked during retransform");
        Console.WriteLine("PASS: production size-boundary preflight for original/suppressed/expired/reverted/projected forms, concentration replacement and native batch action atomicity");
    }
    public static void CheckShapeChanges()
    {
        var g=new TrainingGame();g.Wild("Wolf",0,6000);
        g.Top(ShapeChangeKind.WildShape,"Wolf","wild shape initially visible");
        var cast=g.Animal(0,"Bear",0);long animalStamp=cast.Find(0,g.combat,0).AppliedOrder;
        g.Top(ShapeChangeKind.AnimalShapes,"Bear","animal shape covers earlier wild shape in same round");
        int hp;C(g.TakeCurrentAnimalShapeGrant(0,out hp)&&hp==34,"first visible form grants HP once");
        g.Poly(true,"Rat",0);g.Top(ShapeChangeKind.Polymorph,"Rat","later polymorph covers animal shape in same round");
        C(g.CurrentTransformation(0).AppliedOrder>animalStamp&&!g.AnimalShapeVisible(0)&&!g.TakeCurrentAnimalShapeGrant(0,out hp),"query does not reorder sources or grant hidden HP");
        C(cast.Expires==14400&&g.polymorph.Expires==600&&g.wildShapeEndsAt==6000,"covered effects keep original expiry clocks");
        var bodies=new AnimalShapeBody(g.AnimalShapeLayers,name=>new AnimalShapeBody.Form(3,400));
        C(!bodies.ResolveVisible(0,g.combat,0,g.CurrentTransformation(0),()=>new AnimalShapeBody.View(0,new BodyWeight(2))).Shaped,"animal body projection respects newer polymorph");
        g.worldRounds=600;g.Top(ShapeChangeKind.AnimalShapes,"Bear","polymorph expiry reveals unexpired animal shape");
        C(bodies.ResolveVisible(0,g.combat,600,g.CurrentTransformation(0),()=>new AnimalShapeBody.View(2,new BodyWeight(150,10))).Shaped,"reactivated animal body projects merged equipment");
        C(!g.TakeCurrentAnimalShapeGrant(0,out hp),"uncovering previous form never grants fresh temporary HP");
        g.worldRounds=14400;C(g.CurrentTransformation(0)==null,"expired hidden wild shape cannot reappear when animal shape ends");

        g=new TrainingGame();g.Wild("Wolf",0,6000);cast=g.Animal(0,"Bear",0);g.Poly(true,"Rat",0);
        var target=cast.Find(0,g.combat,0);long oldOrder=target.AppliedOrder;
        C(!cast.TransformBatch(new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},0,b=>false,g.combat.TryUseMagicAction)&&target.AppliedOrder==oldOrder&&g.combat.MagicActionAvailable,"rejected geometry changes neither order nor action");
        C(!cast.TransformBatch(new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},0,b=>true,()=>false)&&target.AppliedOrder==oldOrder,"failed action payment never raises covered effect");
        C(cast.TransformBatch(new[]{new AnimalShapesSession.Change(0,g.combat,"Camel",true)},0,b=>true,g.combat.TryUseMagicAction),"successful later magic action");
        g.Top(ShapeChangeKind.AnimalShapes,"Camel","later magic action raises animal shape above polymorph");
        C(target.AppliedOrder>oldOrder&&cast.Started==0&&cast.Expires==14400,"retransformation updates operation order without changing original casting age or duration");
        var top=g.CurrentTransformation(0);
        C(g.CurrentTransformation(0,top.AppliedOrder).Kind==ShapeChangeKind.Polymorph,"underlying query excludes visible layer");
        C(g.AnimalShapeLayers.RevertAll(0,g.combat,0,()=>true,g.combat.TryUseBonusAction),"one native bonus action leaves all animal forms");
        g.Top(ShapeChangeKind.Polymorph,"Rat","voluntary exit uncovers still-active polymorph");
        g.polymorph.Clear();g.Top(ShapeChangeKind.WildShape,"Wolf","cleared polymorph uncovers still-active wild shape");
        C(cast.Active(0)&&cast.Expires==14400,"voluntary exit preserves animal spell link");

        g=new TrainingGame();var high=g.Animal(0,"Bear",0);g.Poly(true,"Rat",0);var low=g.Animal(0,"Camel",0);
        g.Top(ShapeChangeKind.Polymorph,"Rat","new lower-CR cast cannot replace winning animal cast to bypass polymorph order");
        C(g.AnimalShapeLayers.Resolve(0,g.combat,0).Session==high,"cross-type precedence never overrides same-name CR priority");
        high.Revert(0,g.combat,0);g.Top(ShapeChangeKind.AnimalShapes,"Camel","revealed winning animal source uses its own application order");
        C(low.TransformAgain(0,g.combat,"Camel",true,1),"successful same-form reapplication still counts as transformation");
        g.worldRounds=1;g.Top(ShapeChangeKind.AnimalShapes,"Camel","same-form re-entry updates order without granting HP twice");

        g=new TrainingGame();cast=g.Animal(0,"Bear",0);g.Poly(true,"Rat",0);
        C(!g.TakeCurrentAnimalShapeGrant(0,out hp)&&!cast.Find(0,g.combat,0).InitialGrantOffered,"cross-type suppression does not reserve first grant");
        g.polymorph.Clear();C(g.TakeCurrentAnimalShapeGrant(0,out hp)&&hp==34&&!g.TakeCurrentAnimalShapeGrant(0,out hp),"first actual activation after another type ends grants exactly once");
        g.combat.KillPlayer();C(g.AnimalShapeVisible(0),"confirmed animal corpse policy survives actual native death");
        C(g.combat.Revive(true,1,false)&&g.AnimalShapeVisible(0)&&!g.TakeCurrentAnimalShapeGrant(0,out hp),"native revival preserves remaining form and consumed grant");
        g.Poly(false,"Rat",0);C(g.CurrentTransformation(-1).Kind==ShapeChangeKind.Polymorph&&g.AnimalShapeVisible(0),"player and monster isolated even though identity object is shared");
        C(ShapeChangeOrder.Resolve(0,new object(),0,new[]{g.CurrentTransformation(0)})==null,"new actor identity cannot inherit old transformation");
        C(ShapeChangeOrder.Resolve(0,g.combat,0,new[]{g.CurrentTransformation(-1)})==null,"actor ID checked separately from reference identity");

        g=new TrainingGame();cast=new AnimalShapesSession();
        C(cast.Begin(new[]{new AnimalShapesSession.Target(0,g.combat,"Wolf",11),new AnimalShapesSession.Target(-1,g.combat,"Wolf",11)},0)&&g.AnimalShapeLayers.Register(cast,0),"multi-target source");
        long monsterOrder=cast.Find(-1,g.combat,0).AppliedOrder;
        C(cast.TransformAgain(0,g.combat,"Bear",true,0)&&cast.Find(-1,g.combat,0).AppliedOrder==monsterOrder,"changing one target never reorders another target");
        long successful=cast.Find(0,g.combat,0).AppliedOrder;
        C(!cast.TransformAgain(0,g.combat,"Bear",false,0)&&cast.Find(0,g.combat,0).AppliedOrder==successful,"unwilling attempt preserves order");
        cast.Clear();C(g.CurrentTransformation(0)==null&&g.CurrentTransformation(-1)==null,"clearing source removes all live candidates");
        Console.WriteLine("PASS: production cross-form selector, same-round ordering, CR priority, native resource atomicity, expiry/reversion, body visibility, first HP grant and actor isolation");
    }
}
class ShapeChangeOrderChecks { static void Main(){TrainingGame.CheckPolymorphRetirementPreparation();TrainingGame.CheckFixedBodyBreath();TrainingGame.CheckAnimalRestoration();TrainingGame.CheckAnimalConfirmation();TrainingGame.CheckAnimalPreparation();TrainingGame.CheckAnimalCarryBuilders();TrainingGame.CheckRecoverySizeMasks();TrainingGame.CheckAnimalPhysicalPreviews();TrainingGame.CheckBodyBreathing();TrainingGame.CheckAuxiliaryPhysicalHooks();TrainingGame.CheckCommunicationInheritance();TrainingGame.CheckCoveredRetirement();TrainingGame.CheckVisiblePhysicalBody();TrainingGame.CheckShapeChanges();TrainingGame.CheckDynamicAnimalStats();TrainingGame.CheckShapeSizeBoundaries();} }

public sealed partial class BattleMap {public const int RescueId=7;}

static class Mathf {public static int Max(int a,int b)=>Math.Max(a,b);}

static class CreatureProfile {public static int SpacesForSize(int size)=>size<=2?1:size==3?2:size==4?3:4;}

public struct Vector2Int {public static Vector2Int zero=>default(Vector2Int);}
