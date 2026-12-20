using System;

public sealed class ElementalSpiritRules : ISummonedSpiritRules
{
    public enum Form {Air,Earth,Fire,Water}
    public static readonly string[] Names={"气","土","火","水"};
    static readonly int[] scores={18,15,17,10,4,16};
    static readonly int[] types={7,0,5,4};
    public Form Element {get;}
    public int Slot {get;}
    public int AttackBonus {get;}
    public int MaxHp=>50+10*(Slot-4);
    public int Armor=>11+Slot;
    public int Attacks=>Slot/2;
    public int FixedDamage=>4+Slot;
    public int StrikeSides=>10;
    public int StrikeDice=>1;
    public string StrikeName=>"元素猛击";
    public int StrikeType=>types[(int)Element];
    public int Ability(int index)=>scores[index];

    public ElementalSpiritRules(Form element,int slot,int attackBonus)
    {
        if((uint)element>=Names.Length)throw new ArgumentOutOfRangeException(nameof(element));
        if(slot<4||slot>9)throw new ArgumentOutOfRangeException(nameof(slot));
        Element=element;
        Slot=slot;
        AttackBonus=attackBonus;
    }
    bool Resistant(int type)
    {
        switch(Element){
            case Form.Air:return type==7||type==12;
            case Form.Earth:return type==1||type==2;
            case Form.Water:return type==3;
            default:return false;
        }
    }
    public SummonedUnit CreateUnit(int id)
    {
        return new SummonedUnit(id,Names[(int)Element]+"元素灵魄",MaxHp,Armor,40,2,Attacks,
            swimSpeed:Element==Form.Water?40:0){
            CreatureType=5,NativeToTraining=false,IntrinsicResistance=Resistant,
            IntrinsicImmunity=type=>type==9||Element==Form.Fire&&type==5,
            ExhaustionImmune=true,ParalysisImmune=true,PetrificationImmune=true,PoisonImmune=true
        };
    }
}
