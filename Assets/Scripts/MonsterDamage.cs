using System;
using System.Text;
public sealed class MonsterDamage
{
    public static readonly int[] Sides = {4,6,8,10,12};
    public readonly int[] Counts = new int[5];
    public int Bonus;
    // A natural attack can roll the same die size for two different damage types.
    internal int ExtraCount,ExtraSides,ExtraType;
    public readonly int[] Types=new int[6];
    // The animation previews two dice per group. A replay needs all of them.
    internal int[] LastRolls {get;private set;}
    public long[] LastRawTypedDamage {get;private set;}=new long[13];
    public int[] LastTypedDamage {get;private set;}=new int[13];
    public int Roll(out string details, bool critical = false, Action<int,int[],int> observe = null)
    {
        var typed=new long[DamageTypes.Names.Length];typed[Types[5]]=Bonus;var text=new StringBuilder();
        int baseCount=ExtraCount;
        foreach(int count in Counts)baseCount+=count;
        LastRolls=baseCount<=32?new int[baseCount*(critical?2:1)]:null;
        int recorded=0;
        void RollGroup(int sides,int number,int type)
        {
            if(number==0)return;
            long subtotal=0;
            int count=number*(critical?2:1);
            int[] preview=new int[Math.Min(count,2)];
            for(int n=0;n<count;n++) {
                int value=UnityEngine.Random.Range(1,sides+1);subtotal+=value;
                if(LastRolls!=null)LastRolls[recorded++]=value;
                if(n<preview.Length)preview[n]=value;
            }
            observe?.Invoke(sides,preview,count);
            typed[type]+=subtotal;
            text.Append(count+"d"+sides+"="+subtotal+" "+DamageTypes.Names[type]+"，");
        }
        for(int i=0;i<Sides.Length;i++)RollGroup(Sides[i],Counts[i],Types[i]);
        RollGroup(ExtraSides,ExtraCount,ExtraType);
        LastRawTypedDamage=typed;LastTypedDamage=DamageTypes.Resolve(typed);
        int damage=DamageTypes.Total(LastTypedDamage);
        details=text+"固定加值 "+Bonus+" "+DamageTypes.Names[Types[5]]+"，分类结算："+DamageTypes.Describe(LastTypedDamage)+"，总伤害 "+damage;
        return damage;
    }
}
