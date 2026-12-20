using System;

public sealed class FeySpiritRules : ISummonedSpiritRules
{
    public enum Mood {Fuming,Mirthful,Tricksy}
    public static readonly string[] Names={"愤怒","欢愉","狡黠"};
    static readonly int[] scores={13,16,14,11,14,16};
    public Mood Temper {get;}
    public int Slot {get;}
    public int AttackBonus {get;}
    public long Dc {get;}
    public int FixedDamage=>3+Slot;
    public int StrikeSides=>6;
    public int StrikeDice=>2;
    public int StrikeType=>6;
    public string StrikeName=>"妖精刃";
    public int Ability(int index)=>scores[index];
    public FeySpiritRules(Mood mood,int slot,int hit,long dc)
    {
        if(slot<3||slot>9)throw new ArgumentOutOfRangeException(nameof(slot));
        if((uint)mood>=Names.Length)throw new ArgumentOutOfRangeException(nameof(mood));
        Temper=mood;Slot=slot;AttackBonus=hit;Dc=dc;
    }
    public SummonedUnit CreateUnit(int id)=>new SummonedUnit(id,Names[(int)Temper]+"妖精灵魄",
        30+10*(Slot-3),12+Slot,30,1,Slot/2){NativeToTraining=false,CreatureType=6,CharmImmune=true};
}
