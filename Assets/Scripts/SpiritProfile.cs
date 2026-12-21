using System;

// Data shared by summoning previews, actual creatures and their combat actions.
public enum SpiritKind { Beholderkin, MindFlayer, Slaad, Avenger, Defender, Clay, Metal, Stone, Dragon }

public sealed class SpiritProfile : ISummonedSpiritRules
{
    public sealed class Template
    {
        public readonly SpiritKind Kind;
        public readonly string Name,Attack;
        public readonly int Range,Type,Count,Sides,Bonus;
        public Template(SpiritKind kind,string name,string attack,int range,int type,int count,int sides,int bonus)
        {
            Kind=kind;Name=name;Attack=attack;Range=range;Type=type;Count=count;Sides=sides;Bonus=bonus;
        }
    }

    public static readonly Template[] Aberrations={
        new Template(SpiritKind.Beholderkin,"眼魔眷族","眼射线",150,10,1,8,3),
        new Template(SpiritKind.MindFlayer,"夺心魔","心灵猛击",5,10,1,8,3),
        new Template(SpiritKind.Slaad,"史拉蟾","爪击",5,2,1,10,3)
    };
    public static readonly Template[] Celestials={
        new Template(SpiritKind.Avenger,"复仇者","光耀弓",600,11,2,6,2),
        new Template(SpiritKind.Defender,"守护者","光耀锤",5,11,1,10,3)
    };
    public static readonly Template[] Constructs={
        new Template(SpiritKind.Clay,"黏土","猛击",5,0,1,8,4),
        new Template(SpiritKind.Metal,"金属","猛击",5,0,1,8,4),
        new Template(SpiritKind.Stone,"石质","猛击",5,0,1,8,4)
    };
    public static readonly Template[] Dragons={new Template(SpiritKind.Dragon,"巨龙","撕裂",10,1,1,6,4)};
    static readonly int[] dragonScores={19,14,17,14,10,14};
    public static bool DragonResistance(int type)=>type==3||type==4||type==5||type==7||type==9;
    public readonly int BreathType,SharedType;
    static readonly int[] constructScores={18,10,18,11,14,5};
    static readonly int[] aberrationScores={16,10,15,10,16,6};
    static readonly int[] celestialScores={16,14,16,14,10,16};
    public readonly Template Form;
    public readonly int Slot;
    public readonly long Dc;
    public SpiritKind Kind=>Form.Kind;
    public bool Construct=>Kind==SpiritKind.Clay||Kind==SpiritKind.Metal||Kind==SpiritKind.Stone;
    public bool Celestial=>Kind==SpiritKind.Avenger||Kind==SpiritKind.Defender;
    public bool Dragon=>Kind==SpiritKind.Dragon;
    public int Spaces=>Celestial||Dragon?2:1;
    public int Armor=>11+Slot+(Dragon?3:Construct||Kind==SpiritKind.Defender?2:0);
    public int Hp=>40+(Construct?15:10)*(Slot-(Celestial?5:4));
    public int Range=>Form.Range;
    public bool Ranged=>Kind==SpiritKind.Avenger||Kind==SpiritKind.Beholderkin;
    public int AttackBonus {get;}
    public int FixedDamage=>Form.Bonus+Slot;
    public int StrikeSides=>Form.Sides;
    public int StrikeDice=>Form.Count;
    public string StrikeName=>Form.Attack;
    public int StrikeType=>Form.Type;
    public int Ability(int index)=>(Dragon?dragonScores:Construct?constructScores:Celestial?celestialScores:aberrationScores)[index];
    public bool HealingSpent;
    public SpiritProfile(Template form,int slot,int attackBonus,long dc,int breathType=5,int sharedType=5)
    {
        Form=form??throw new ArgumentNullException(nameof(form));
        if(slot<(Celestial||Dragon?5:4)||slot>9)throw new ArgumentOutOfRangeException(nameof(slot));
        if(Dragon&&(!DragonResistance(breathType)||!DragonResistance(sharedType)))throw new ArgumentException("Unknown dragon damage type");
        BreathType=breathType;SharedType=sharedType;
        Slot=slot;AttackBonus=attackBonus;Dc=dc;
    }
    public SummonedUnit CreateUnit(int id)
    {
        var unit=new SummonedUnit(id,Form.Name+"灵魄",Hp,Armor,30,Spaces==2?3:2,Slot/2,Dragon?30:0)
            {CreatureType=Dragon?4:Construct?3:Celestial?2:0,NativeToTraining=false};
        if(Dragon){
            unit.CharmImmune=unit.FearImmune=unit.PoisonImmune=true;
            unit.IntrinsicResistance=DragonResistance;
        }else if(Construct){
            unit.CharmImmune=unit.FearImmune=unit.ExhaustionImmune=unit.PoisonImmune=unit.ParalysisImmune=true;
            unit.IntrinsicResistance=type=>type==9;
        }else if(Celestial){
            unit.CharmImmune=unit.FearImmune=true;
            unit.IntrinsicResistance=type=>type==11;
        }else unit.IntrinsicImmunity=type=>type==10;
        return unit;
    }
}
