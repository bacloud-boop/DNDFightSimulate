using Creation=AnimateDeadControl.Creation;
using System;
public sealed class AnimatedUndeadRules
{
    public bool Skeleton {get;}
    public Creation Kind {get;}
    static readonly int[][] scores={
        new[]{10,16,15,8,6,5},new[]{13,6,16,6,3,5},
        new[]{13,15,10,10,7,6},new[]{16,17,10,10,11,8},
        new[]{15,14,16,13,10,15},new[]{16,8,15,12,6,12}
    };
    // Score order follows PlayerAttributes (Wisdom before Intelligence).
    static readonly string[] names={"骷髅","僵尸","食尸鬼","妖鬼","尸妖","木乃伊"};
    static readonly int[] armor={14,8,12,13,14,11},hp={13,15,22,36,82,58};
    static readonly int[] speed={30,20,30,30,30,20},crEighths={2,2,8,16,24,24};
    static readonly int[] hitDice={2,2,5,8,11,9};
    int Index=>Skeleton?0:(int)Kind+1;
    public string Name=>names[Index];
    public int Ability(int index)=>scores[Index][index];
    public int Save(int index)
    {
        if(index==3){
            if(Index==1)return 0;
            if(Kind==Creation.Ghast||Kind==Creation.Mummy)return AcidSplash.Modifier(Ability(index))+2;
        }
        return AcidSplash.Modifier(Ability(index));
    }
    public int Armor=>armor[Index];
    public int MaxHp=>hp[Index];
    public int Speed=>speed[Index];
    public int HitDice=>hitDice[Index];
    public AnimatedUndeadRules(bool bones){Skeleton=bones;}
    public AnimatedUndeadRules(Creation kind)
    {
        if(kind<Creation.Ghoul||kind>Creation.Mummy)throw new ArgumentOutOfRangeException(nameof(kind));
        Kind=kind;
    }
    public SummonedUnit Create(int actor,int size=2)
    {
        if(size!=2&&(size!=1||Kind!=Creation.Mummy))throw new ArgumentOutOfRangeException(nameof(size));
        int attacks=Kind==Creation.Ghoul||Kind==Creation.Wight||Kind==Creation.Mummy?2:1;
        var unit=new SummonedUnit(actor,Name,MaxHp,Armor,Speed,size,attacks,breathesAir:true,breathesWater:true);
        unit.CreatureType=13;
        unit.ChallengeEighths=crEighths[Index];
        unit.ExhaustionImmune=true;
        unit.NoSleep=true;
        unit.IntrinsicImmunity=t=>t==9||t==8&&Kind==Creation.Mummy;
        unit.IntrinsicVulnerability=t=>Skeleton&&t==0||Kind==Creation.Mummy&&t==5;
        if(Kind!=Creation.None){
            unit.IntrinsicResistance=t=>t==8&&(Kind==Creation.Ghast||Kind==Creation.Wight);
            unit.PoisonImmune=true;
            unit.CharmImmune=Kind!=Creation.Wight;
            unit.FearImmune=unit.ParalysisImmune=Kind==Creation.Mummy;
        }
        return unit;
    }
    public bool FortitudeEligible(int damage,long[] types,bool critical)=>Kind==Creation.None&&!Skeleton&&damage>0&&!critical&&(types==null||types.Length<=11||types[11]==0);
    public static long FortitudeDc(int damage)=>5L+damage;
}
