using System;

public enum SummonCommandKind {None,AssistCombat,Dodge}
public struct SummonCommand : IEquatable<SummonCommand>
{
    public SummonCommandKind Kind {get;}
    SummonCommand(SummonCommandKind kind){Kind=kind;}
    public static SummonCommand AssistCombat=>new SummonCommand(SummonCommandKind.AssistCombat);
    public static SummonCommand Dodge=>new SummonCommand(SummonCommandKind.Dodge);
    public bool Equals(SummonCommand other)=>Kind==other.Kind;
    public override bool Equals(object obj)=>obj is SummonCommand&&Equals((SummonCommand)obj);
    public override int GetHashCode()=>(int)Kind;
}

// A summon owns its resources; spending them never spends its caster's action or movement.
public sealed class SummonedUnit
{
    public bool NativeToTraining=true;
    public int Id {get;}
    public string Name {get;}
    int baseMaximum;
    public int MaxHp=>(int)Math.Max(0,Math.Min(int.MaxValue,(long)baseMaximum+FeastHp));
    public void DrainMaximum(int amount){
        if(amount<=0)return;
        baseMaximum=Math.Max(-FeastHp,baseMaximum-amount);
        Hp=Math.Min(Hp,MaxHp);
    }
    public int FeastHp {get;private set;}
    public void SetFeast(int amount)
    {
        int gain=amount-FeastHp;FeastHp=amount;
        if(gain>0)Heal(gain);else Hp=Math.Min(Hp,MaxHp);
    }
    public int Hp {get;private set;}
    int temporaryHp;public long TemporaryHpRevision {get;private set;}
    public int TemporaryHp {get=>temporaryHp;private set{if(value==0)TemporaryHpRevision++;temporaryHp=value;}}
    public void ChooseTemporaryHp(int amount,bool takeNew){if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));if(Alive&&takeNew){TemporaryHpRevision++;TemporaryHp=amount;}}
    public Func<int> BaseArmorOverride;public Func<bool> ControllerAllows;
    public bool MagicAbsent {get;internal set;}
    public bool Suspended;
    public bool ControllerReady=>!MagicAbsent&&!Suspended&&(ControllerAllows==null||ControllerAllows());
    public Func<bool> FormStatisticsReplaced;
    bool ReplacedStatistics=>FormStatisticsReplaced?.Invoke()==true;
    public Func<bool> StoneBody,MindWard;
    public Func<int,bool> FormDamageResistance;
    public bool IsDamageImmune(int type)=>type==10&&MindWard?.Invoke()==true||type==9&&StoneBody?.Invoke()==true||!ReplacedStatistics&&IntrinsicImmunity?.Invoke(type)==true;
    public Func<int,bool> SiteVulnerability;
    public bool IsDamageVulnerable(int type)=>SiteVulnerability?.Invoke(type)==true||!ReplacedStatistics&&IntrinsicVulnerability?.Invoke(type)==true;
    public Func<int,bool> IntrinsicImmunity,IntrinsicVulnerability,IntrinsicResistance;public Func<int,long[],bool,bool> LethalGuard;
    readonly int baseArmor;public Func<int?> FormArmorOverride,FormSpeedOverride,FormSwimSpeedOverride,FormAttacksPerActionOverride;
    public int Armor=>(FormArmorOverride?.Invoke()??(BaseArmorOverride==null?baseArmor:BaseArmorOverride()))+(WardBonus==null?0:WardBonus())+(ExtraArmor?.Invoke()??0);
    public Func<int> ExtraArmor;public Func<int> WardBonus;public Action<long[]> DamageApplied;
    readonly int baseSpeed;public int BaseSpeed=>baseSpeed;public int Speed=>FormSpeedOverride?.Invoke()??baseSpeed;
    public int BaseSize {get;}
    internal int? ShapeSizeOverride {get;set;}
    public int Size=>ShapeSizeOverride??BaseSize;
    public int X {get;internal set;}
    public int Y {get;internal set;}
    public bool IsPhantom,PhantomFading;
    public bool OccupiesSpace=>!MagicAbsent&&(Alive||PhantomFading);
    public int MountedSpaces;
    public int Spaces=>Math.Max(MountedSpaces,CreatureProfile.SpacesForSize(Size));
    bool banished;public bool Banished {get=>banished;set{banished=value;if(value){Dodging=false;AttacksRemaining=0;}}}
    public bool Alive=>Hp>0;
    public bool TurnActive {get;private set;}
    public System.Func<bool> SpellConfusion;
    public System.Func<bool> SpellSlow;
    public bool Slowed=>SpellSlow?.Invoke()==true;
    bool reactionAvailable;public bool ReactionAvailable {get=>!IsPhantom&&reactionAvailable&&SpellConfusion?.Invoke()!=true&&!Slowed&&!ConditionIncapacitated;private set=>reactionAvailable=value;}
    long movementSpent;
    int dashes;
    public bool FeignDeath,FeignBlind;
    public Func<bool> MovementFreedom;
    bool HasMovementFreedom=>MovementFreedom!=null&&MovementFreedom();
    public void SetFeignDeath(bool active,bool blind){FeignDeath=active;FeignBlind=blind;if(active){Dodging=false;AttacksRemaining=0;}}
    public bool ResistsType(int type)=>type==9&&FeastHp>0||StoneBody?.Invoke()==true||type>=0&&((!ReplacedStatistics&&IntrinsicResistance?.Invoke(type)==true)||(FormDamageResistance?.Invoke(type)==true)||(WardBonus!=null&&WardBonus()>0)||FeignDeath&&type!=10||Stoneskin&&type<=2);
    public int SleepStage {get;set;}
    public int SleepRepeatRound {get;set;}
    public bool Stoneskin {get;set;}
    bool petrificationImmune;
    public bool PetrificationImmune {get=>!ReplacedStatistics&&petrificationImmune;set=>petrificationImmune=value;}
    bool magicResistance;
    public bool MagicResistance {get=>!ReplacedStatistics&&magicResistance;set=>magicResistance=value;}
    bool charmImmune,fearImmune,paralysisImmune,poisonImmune;
    public bool CharmImmune {get=>!ReplacedStatistics&&charmImmune;set=>charmImmune=value;}
    public bool FearImmune {get=>FeastHp>0||!ReplacedStatistics&&fearImmune;set=>fearImmune=value;}
    public bool ParalysisImmune {get=>!ReplacedStatistics&&paralysisImmune;set=>paralysisImmune=value;}
    public bool PoisonImmune {get=>FeastHp>0||StoneBody?.Invoke()==true||!ReplacedStatistics&&poisonImmune;set=>poisonImmune=value;}
    public bool NoSleep {get;set;}
    public bool ExhaustionImmune {get;set;}
    public Func<bool> ExtraIncapacitated,ExtraProne,ExtraStunned,ExtraUnconscious;
    public Func<bool> ExtraParalysis;
    public bool Paralyzed=>!ParalysisImmune&&!HasMovementFreedom&&ExtraParalysis?.Invoke()==true;
    public bool Helpless=>ExtraUnconscious?.Invoke()==true||Suspended||Paralyzed||SleepStage==2;
    public bool Stunned=>Paralyzed||ExtraStunned!=null&&ExtraStunned();public Action<int> ConditionDamageReceived;
    public bool ConditionIncapacitated=>Suspended||Paralyzed||ExtraIncapacitated!=null&&ExtraIncapacitated();
    public bool ConditionProne=>Suspended||ExtraProne!=null&&ExtraProne();
    bool prone;public bool Prone {get=>prone||ConditionProne;set=>prone=value;}
    public bool Stand(){int cost=EffectiveSpeed/2;if(ConditionProne||!Prone||!Alive||!TurnActive||EffectiveSpeed<=0||MovementRemaining<cost)return false;movementSpent+=cost;Prone=false;return true;}
    public bool Restrained {get;set;}
    public int LoadSpeedLimit {get;set;}=int.MaxValue;
    public Func<int,int> SpeedTransform;
    public int EffectiveSpeed=>SpeedTransform==null?UnmodifiedEffectiveSpeed:Math.Max(0,SpeedTransform(UnmodifiedEffectiveSpeed));
    public int UnmodifiedEffectiveSpeed=>!ControllerReady||FeignDeath&&!HasMovementFreedom||Restrained||Helpless?0:Math.Max(0,Math.Min(Speed,LoadSpeedLimit)-Breathing.SpeedPenalty);
    public int MovementRemaining=>Alive&&TurnActive?(int)Math.Max(0,Math.Min(int.MaxValue,(long)EffectiveSpeed*(1+dashes)-movementSpent)):0;
    public int AttacksRemaining {get;private set;}
    // Some creatures have one additional effect as part of their multiattack.
    bool multiattackStarted,extraStrikeUsed;
    public bool CanUseMultiattackExtra=>TurnActive&&Alive&&ControllerReady&&!Banished&&!FeignDeath&&SleepStage==0&&
        !ActionsBlocked&&!extraStrikeUsed&&(multiattackStarted||ActionAvailable);
    bool StartMultiattack()
    {
        if(multiattackStarted)return true;
        if(!TryUseAction())return false;
        multiattackStarted=true;
        AttacksRemaining=AttacksPerAction;
        return true;
    }
    public bool UseMultiattackExtra()
    {
        if(!CanUseMultiattackExtra||!StartMultiattack())return false;
        extraStrikeUsed=true;
        return true;
    }
    readonly int baseAttacksPerAction;public int BaseAttacksPerAction=>baseAttacksPerAction;public int AttacksPerAction=>Slowed?1:FormAttacksPerActionOverride?.Invoke()??baseAttacksPerAction;
    bool actionAvailable;
    public Func<bool> ActionBlock,Poisoned;bool ActionsBlocked=>ConditionIncapacitated||ActionBlock!=null&&ActionBlock();
    public bool ActionAvailable=>(!Slowed||bonusAvailable)&&!ActionsBlocked&&!Banished&&ControllerReady&&actionAvailable&&!FeignDeath&&SleepStage==0;
    bool dodging;
    public bool WaitingForRider;
    public bool Dodging {get=>dodging||WaitingForRider&&Alive&&!ConditionIncapacitated;private set=>dodging=value;}
    public void CancelDodge(){Dodging=false;}
    public bool Disengaged {get;private set;}
    bool bonusAvailable;public bool BonusAvailable {get=>bonusAvailable&&SpellConfusion?.Invoke()!=true&&(!Slowed||actionAvailable)&&!ActionsBlocked;private set=>bonusAvailable=value;}
    public bool TryUseBonus(){if(Banished||!ControllerReady||!Alive||!TurnActive||FeignDeath||SleepStage>0||!BonusAvailable)return false;BonusAvailable=false;return true;}
    public bool Disengage(){if(!TryUseAction())return false;GrantDisengage();return true;}
    public void GrantDisengage(){Disengaged=true;}
    public SummonCommand Orders {get;private set;}
    public bool HasVerbalOrders=>Orders.Kind!=SummonCommandKind.None;
    public void ClearOrders(){Orders=default(SummonCommand);}
    public bool ReceiveVerbalOrders(SummonCommand command,out bool changed)
    {
        changed=false;
        if(ExtraUnconscious?.Invoke()==true||Suspended||FeignDeath||SleepStage==2)return false;
        if(Banished||!Alive||(command.Kind!=SummonCommandKind.AssistCombat&&command.Kind!=SummonCommandKind.Dodge))return false;
        changed=!Orders.Equals(command);if(changed)Orders=command;
        return true;
    }
    public int CreatureType {get;set;}=1;public int? ChallengeEighths {get;set;}
    // Spirits have no CR; independent animated undead retain their printed CR.
    public bool CanBePolymorphTarget=>Alive&&PolymorphEffect.TargetChallengeLimit(ChallengeEighths,0)>=0;
    readonly int baseSwimSpeed;public int BaseSwimSpeed=>baseSwimSpeed;public int SwimSpeed=>FormSwimSpeedOverride?.Invoke()??baseSwimSpeed;
    public bool BreathesAir {get;}
    public bool BreathesWater {get;}
    public long WaterBreathingExpires {get;set;}
    public readonly AquaticState Aquatic=new AquaticState();
    public readonly BreathingState Breathing=new BreathingState();
    public SummonedUnit(int id,string name,int hp,int armor,int speed,int size,int attacks,int swimSpeed=0,bool breathesAir=true,bool breathesWater=false)
    {
        if(id<1||string.IsNullOrEmpty(name)||hp<1||armor<0||speed<0||swimSpeed<0||size<0||size>5||attacks<1)throw new ArgumentException("Invalid summon");
        baseSwimSpeed=swimSpeed;BreathesAir=breathesAir;BreathesWater=breathesWater;
        ReactionAvailable=true;Id=id;Name=name;baseMaximum=Hp=hp;baseArmor=armor;baseSpeed=speed;BaseSize=size;baseAttacksPerAction=attacks;
    }
    long lastTurn=-1;
    public bool BeginTurn(long sequence,bool notify=true){if(MagicAbsent||!Alive||TurnActive||sequence<=lastTurn)return false;lastTurn=sequence;multiattackStarted=extraStrikeUsed=false;TurnActive=true;ReactionAvailable=true;movementSpent=0;dashes=0;actionAvailable=true;AttacksRemaining=0;Dodging=Disengaged=false;BonusAvailable=true;if(notify)TurnStarted?.Invoke();return true;}
    public Action TurnEnded,TurnStarted,FireExposure;
    public void EndTurn(){bool active=TurnActive;BonusAvailable=false;TurnActive=false;actionAvailable=false;AttacksRemaining=0;if(active)TurnEnded?.Invoke();}
    public bool CanSpendMovement(int cost)=>Alive&&TurnActive&&cost>0&&cost<=MovementRemaining;
    public bool SpendMovement(int cost){if(!CanSpendMovement(cost))return false;movementSpent+=cost;return true;}
    public bool SwitchWaterState(bool submerged,int waterCells)=>Aquatic.TrySwitch(submerged,waterCells,Spaces*Spaces,SpendMovement);
    public void FinishMultiattack(){AttacksRemaining=0;}
    public bool Attack()
    {
        if(IsPhantom||ActionsBlocked||Banished||!ControllerReady||!Alive||FeignDeath||SleepStage>0||!TurnActive)return false;
        if(!StartMultiattack()||AttacksRemaining==0)return false;
        AttacksRemaining--;return true;
    }
    public bool Dodge(){if(Banished||!ControllerReady||!Alive||!TurnActive||!ActionAvailable)return false;actionAvailable=false;Dodging=true;return true;}
    public bool Dash(){if(Banished||!ControllerReady||!Alive||!TurnActive||!ActionAvailable)return false;actionAvailable=false;GrantDash();return true;}
    public void GrantDash(){dashes++;}
    public bool TryUseAction(){if(Banished||!ControllerReady||!Alive||!TurnActive||!ActionAvailable)return false;actionAvailable=false;return true;}
    public bool UseReaction(){if(Banished||!ControllerReady||!Alive||FeignDeath||SleepStage>0||!ReactionAvailable)return false;ReactionAvailable=false;return true;}
    public void Dismiss(){Hp=0;TemporaryHp=0;EndTurn();ReactionAvailable=false;Dodging=false;movementSpent=0;dashes=0;}
    public Func<long[],long[]> IncomingDamage;
    public long[] PrepareIncomingDamage(long[] raw){if(Alive&&raw.Length>5&&raw[5]>0)FireExposure?.Invoke();return !Alive||IncomingDamage==null?raw:IncomingDamage(raw);}
    public int LastDamageReceived{get;private set;}public int LastDamageOverflow{get;private set;}
    public Action<int?,int> SourceDamageReceived;
    public int Damage(int amount,int type=-1,long[] resolvedTypes=null,bool critical=false,bool prepared=false,int? sourceActor=null){
        if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));LastDamageReceived=LastDamageOverflow=0;bool wasAlive=Alive;
        if(resolvedTypes!=null&&!prepared&&(type==5||resolvedTypes.Length>5&&resolvedTypes[5]>0))FireExposure?.Invoke();
        long[] packet;
        if(resolvedTypes!=null){packet=(long[])resolvedTypes.Clone();long sum=0;for(int i=0;i<packet.Length;i++){long v=Math.Max(0,packet[i]);if(IsDamageImmune(i))v=0;else if(IsDamageVulnerable(i))v=(v>int.MaxValue/2?int.MaxValue:v*2);packet[i]=Math.Min(int.MaxValue-sum,v);sum+=packet[i];}amount=(int)sum;}
        else {var raw=new long[14];int index=type>=0&&type<13?type:13;raw[index]=amount;raw=PrepareIncomingDamage(raw);amount=(int)Math.Min(int.MaxValue,Math.Max(0,raw[index]));if(IsDamageImmune(type))amount=0;else {if(ResistsType(type)||type==5&&Aquatic.Submerged)amount/=2;if(IsDamageVulnerable(type))amount=(int)Math.Min(int.MaxValue,(long)amount*2);}packet=new long[14];packet[type>=0&&type<13?type:13]=amount;}
        LastDamageReceived=amount;if(amount>0)SleepStage=0;int received=amount,absorbed=Math.Min(amount,TemporaryHp);TemporaryHp-=absorbed;amount-=absorbed;int before=Hp;
        bool guarded=before>0&&amount>=before&&!ReplacedStatistics&&LethalGuard!=null&&LethalGuard(received,packet,critical);
        LastDamageOverflow=guarded?0:(int)Math.Max(0,(long)amount-before);Hp=guarded?1:Math.Max(0,Hp-amount);if(!Alive){TemporaryHp=0;EndTurn();ReactionAvailable=false;Dodging=false;movementSpent=0;dashes=0;}
        if(wasAlive&&received>0){SourceDamageReceived?.Invoke(sourceActor,received);ConditionDamageReceived?.Invoke(received);DamageApplied?.Invoke(packet);}return before-Hp;
    }
    public Func<int,bool> SpiritHealingBlocked;
    public bool IsSnowCopy {get;internal set;}
    internal int RepairCopy(int amount)
    {
        if(!IsSnowCopy||!Alive||amount<1)return 0;
        int restored=Math.Min(amount,MaxHp-Hp);Hp+=restored;return restored;
    }
    public int Heal(int amount){if(IsSnowCopy||!Alive||amount<=0||SpiritHealingBlocked?.Invoke(Id)==true)return 0;int before=Hp;Hp=(int)Math.Min(MaxHp,(long)Hp+amount);return Hp-before;}
}
