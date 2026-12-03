using System;
class RescueBreathingChecks
{
    static void C(bool ok,string message){if(!ok)throw new Exception(message);}
    static void CheckBodyOverrides()
    {
        var rescue=new RescueCarrier();C(rescue.Configure(10,2,30,150,0),"rescue original profile");
        int? armor=null,speed=null,swim=null;rescue.FormArmorOverride=()=>armor;rescue.FormSpeedOverride=()=>speed;rescue.FormSwimSpeedOverride=()=>swim;rescue.WardBonus=()=>2;
        C(rescue.ArmorClass==12&&rescue.Speed==30&&rescue.SwimSpeed==0,"unshaped rescue preserves original profile and ward");
        C(rescue.BeginTurn(1)&&rescue.Move(5),"rescue movement spent before form");armor=13;speed=60;swim=40;
        C(rescue.ArmorClass==15&&rescue.EffectiveSpeed==60&&rescue.SwimSpeed==40&&rescue.BaseSpeed==30&&rescue.MovementRemaining==55,"rescue shape overlays physical profile without mutating original speed or movement expenditure");
        rescue.SpeedTransform=n=>n/2;C(rescue.EffectiveSpeed==30&&rescue.MovementRemaining==25,"rescue ongoing spell speed effect applies to form base");
        armor=speed=swim=null;C(rescue.ArmorClass==12&&rescue.EffectiveSpeed==15&&rescue.SwimSpeed==0&&rescue.MovementRemaining==10&&rescue.Hp==10&&rescue.ActionsRemaining==1,"reversion restores original physical profile and retains HP/actions/spent movement");
        Console.WriteLine("PASS: native rescue body armor/walk/swim overlays, independent wards/speed effects, original profile and spent-resource preservation");
    }
    static void CheckShapeAttributesAndLoad()
    {
        var rescue=new RescueCarrier();
        C(rescue.ConfigureProfile(new[]{3,12,10,10,10,10},new SpeciesProfile{Kind=Species2024.Goliath},0,2,30,150,60,10),"original Goliath equipment fits its own powerful build");
        bool shaped=true;int dexterity=16;int? save=6;
        rescue.FormAbilityOverride=i=>shaped?(int?)(i==0?20:i==1?dexterity:i==2?17:10):null;
        rescue.FormSaveOverride=i=>shaped&&i==1?save:null;rescue.FormSkillOverride=(skill,ability)=>shaped?(int?)4:null;
        rescue.FormSizeOverride=()=>shaped?(int?)1:null;rescue.FormEquipmentOuncesOverride=()=>shaped?(long?)0:null;
        C(rescue.Strength==20&&rescue.Dexterity==16&&rescue.EffectiveAbility(2)==17&&rescue.Ability(0)==3&&rescue.Ability(2)==10,"effective physical scores change without mutating original scores or recursively resolving themselves");
        C(rescue.Size==1&&rescue.BaseSize==2&&rescue.CarryingSize==1&&rescue.EquipmentOunces==0&&rescue.Weight.GearOunces==960,"animal size and melded equipment replace carrying inputs; original Goliath capacity does not leak");
        C(rescue.SkillCheckModifier(0,0)==4&&rescue.DexteritySaveModifier==6,"beast save proficiency is used once");save=null;dexterity=7;C(rescue.DexteritySaveModifier==-2,"unproficient beast save floors negative odd modifiers");
        C(rescue.BeginTurn(1)&&!rescue.PickUp(0,true,new BodyWeight(301),false)&&rescue.ActionsRemaining==1,"over-capacity form pickup rejects free rather than applying original racial capacity");
        C(rescue.PickUp(0,true,new BodyWeight(300),false)&&rescue.ActionsRemaining==0&&rescue.EffectiveSpeed==35,"exact form capacity can carry payload without counting melded equipment");
        shaped=false;
        C(rescue.Strength==3&&rescue.Dexterity==12&&rescue.Size==2&&rescue.CarryingSize==3&&rescue.EquipmentOunces==960&&rescue.DexteritySaveModifier==1,"source end restores original physical scores, racial carrying capacity, gear and save");
        C(rescue.EffectiveSpeed==0&&rescue.Load.TargetId==0&&rescue.ActionsRemaining==0&&rescue.Hp==10,"overloaded restoration stops movement and leaves reserved forced-drop handling to map without refreshing resources");
        Console.WriteLine("PASS: native rescue form scores/saves, negative rounding, original identity, melded gear, racial capacity isolation, exact pickup limits and restored overload");
    }
    static void CheckReplacedSpecies()
    {
        var rescue=new RescueCarrier();C(rescue.ConfigureProfile(new[]{10,10,10,10,10,10},new SpeciesProfile{Kind=Species2024.Aasimar},2,2,30,150,0,10)&&rescue.BeginTurn(1),"Aasimar rescue ready");
        bool shaped=true;rescue.FormStatisticsReplaced=()=>shaped;rescue.FormDamageResistance=t=>shaped&&t==9;rescue.ExtraResistance=t=>t==5;
        C(!rescue.ResistsType(8)&&!rescue.ResistsType(11)&&rescue.ResistsType(9)&&rescue.ResistsType(5),"beast replaces racial resistance and gains own resistance while spell resistance persists");
        C(!rescue.UseHealingHands(0)&&rescue.ActionsRemaining==1,"suppressed racial action rejects before action/use expenditure");
        shaped=false;C(rescue.ResistsType(8)&&rescue.ResistsType(11)&&!rescue.ResistsType(9)&&rescue.ResistsType(5)&&rescue.UseHealingHands(0),"reversion restores original racial defense and unspent limited action");
        rescue=new RescueCarrier();C(rescue.ConfigureProfile(new[]{10,10,10,10,10,10},new SpeciesProfile{Kind=Species2024.Elf,ChosenSkill=12},0,2,30,150,0,10),"elf rescue ready");rescue.FormStatisticsReplaced=()=>shaped;
        C(rescue.LongRestRounds==2400,"ordinary elven trance rest time");shaped=true;
        C(rescue.LongRestRounds==4800&&!rescue.FinishLongRest(0,2400),"beast cannot use suppressed racial four-hour rest");shaped=false;
        C(rescue.LongRestRounds==2400&&rescue.FinishLongRest(0,2400),"restoring original body restores racial rest duration");
        Console.WriteLine("PASS: native rescue replaced species resistances/actions/rest, preserved spell resistance and unspent limited resources");
    }
    static void Main()
    {
        CheckReplacedSpecies();CheckShapeAttributesAndLoad();CheckBodyOverrides();
        var rescue=new RescueCarrier();rescue.Configure(10,2,30,150,0);rescue.BeginTurn(1);
        rescue.Breathing.Observe(false,0,rescue.Ability(2));C(rescue.Breathing.BreathEndsAt==10,"constitution ten holds breath for one minute");
        C(!rescue.Breathing.EndTurn(1,9)&&rescue.Breathing.EndTurn(2,10),"suffocation starts only after hold expires");
        C(!rescue.Breathing.EndTurn(2,11)&&rescue.Breathing.SuffocationExhaustion==1,"duplicate same-turn callbacks cannot double exhaustion");
        C(rescue.EffectiveSpeed==25&&rescue.DexteritySaveModifier==-2,"exhaustion reduces rescue movement and dexterity saves");
        rescue.TakeDamage(10);C(rescue.ResolveDeathSave(12,1)&&rescue.DeathSuccesses==1,"death save includes suffocation D20 penalty");
        rescue.ResolveDeathSave(11,2);C(rescue.DeathFailures==1,"lower death-save roll fails under exhaustion");rescue.ResolveDeathSave(20,3);C(rescue.Hp==1,"natural twenty still restores one HP");
        rescue.Breathing.Observe(true,11,rescue.Ability(2));C(rescue.EffectiveSpeed==30&&rescue.DexteritySaveModifier==0,"breathing normally removes nonfatal suffocation penalties");
        rescue.Reset();rescue.BeginTurn(2);int damageEvents=0;rescue.DamageApplied=(amount,type)=>damageEvents++;rescue.ChooseTemporaryHp(20,true);
        rescue.Breathing.Observe(false,0,10,true);for(int i=1;i<=6;i++)rescue.Breathing.EndTurn(i,0);
        C(rescue.ApplyFatalSuffocation()&&rescue.Dead&&rescue.Hp==0&&rescue.TemporaryHp==0&&!rescue.TurnActive&&!rescue.ReactionAvailable,"level six directly kills, ignoring temporary HP and ending resources");
        C(damageEvents==0&&!rescue.ApplyFatalSuffocation(),"suffocation death is not damage or repeated death");rescue.ObserveLife(10);
        C(rescue.Revive(1,true)&&!rescue.ReconcileRevivalBreathing(false)&&rescue.Dead&&rescue.Breathing.SuffocationExhaustion==6,"revival underwater preserves fatal exhaustion and immediately kills again");
        rescue.ObserveLife(12);C(rescue.Corpse.Age(12)==0,"immediate re-death starts a fresh corpse clock");
        C(rescue.Revive(1,false)&&rescue.ReconcileRevivalBreathing(true)&&rescue.Conscious&&rescue.Breathing.CanBreathe&&rescue.Breathing.D20Penalty==0,"moving to breathable environment before revival clears lethal suffocation");
        C(!rescue.TurnActive&&rescue.BeginTurn(3),"revival does not grant a turn before the next own turn");rescue.Reset();C(rescue.Breathing.CanBreathe&&!rescue.Breathing.Fatal&&rescue.Breathing.SuffocationExhaustion==0,"reset removes all rescue breathing state");
        Console.WriteLine("PASS: rescue breath hold, exact turn identity, exhaustion movement/saves, direct fatality, damage isolation and breathable versus submerged revival");
    }
}
