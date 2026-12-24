using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly Queue<(int Actor,int[] Rolls)> curseRolls=new Queue<(int,int[])>();
    bool CurseDamageReady(int target)=>bestowEffects.Count!=0&&LeadingCurse(target)?.Mode==CurseMode.Damage;
    // Preview passive defenses only. Incoming-damage reactions still resolve once, on the combined packet.
    bool CurseCanDamage(int actor,long[] raw)
    {
        if(!LaughterAlive(actor))return false;
        if(actor==0||actor==-1)return PacketAmount(combat.ResolveTypedPacket(actor==0,raw))>0;
        var unit=FindSummon(actor);
        for(int i=0;i<raw.Length;i++){
            if(raw[i]<=0)continue;
            if(actor==BattleMap.RescueId){
                if(!rescueCarrier.ResistsType(i)||raw[i]>1)return true;
            }else if(unit!=null&&!unit.IsDamageImmune(i)&&
                (!(unit.ResistsType(i)||i==5&&unit.Aquatic.Submerged)||raw[i]>1))return true;
        }
        return false;
    }
    long[] WithCurseDamage(int actor,long[] raw,bool critical=false)
    {
        if(!CurseDamageReady(actor)||!CurseCanDamage(actor,raw))return raw;
        var packet=(long[])raw.Clone();
        int[] rolls=new int[critical?2:1];
        int amount=0;
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,9);amount+=rolls[i];}
        int type=DamageTypes.Index("死灵");
        packet[type]=System.Math.Min(long.MaxValue-amount,packet[type])+amount;
        curseRolls.Enqueue((actor,rolls));
        history.Insert(0,"降咒 · 对"+TransitActorName(actor)+"追加"+amount+"点死灵伤害，随本次伤害一同结算。");
        return packet;
    }
    static long[] SingleSpellPacket(int damage,int type)
    {
        var packet=new long[DamageTypes.Names.Length];
        packet[type]=System.Math.Max(0,damage);
        return packet;
    }
    int AdjustCasterDamage(bool player,int damage,int type)
    {
        if(!CurseDamageReady(player?0:-1))return combat.AdjustIncomingTypedDamage(player,damage,type);
        return combat.AdjustIncomingDamagePacket(player,WithCurseDamage(player?0:-1,SingleSpellPacket(damage,type)));
    }
    IEnumerator ShowCurseRolls()
    {
        while(curseRolls.Count>0){
            var roll=curseRolls.Dequeue();
            dice="降咒 · "+TransitActorName(roll.Actor)+" · "+roll.Rolls.Length+"d8";
            yield return PresentRoll(8,roll.Rolls,"追加死灵伤害");
        }
    }
}
