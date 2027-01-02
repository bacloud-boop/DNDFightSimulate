using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    static readonly string[] HunterDefenses={"逃离围攻","多重攻击防御"};
    int hunterDefense,draftHunterDefense,nextHunterDefense;
    bool autoSlayer=true;
    long slayerTurn=-1,hunterDefenseTurn=-1;
    readonly HashSet<int> hunterAttackers=new HashSet<int>();

    void ResetHunterTurns()
    {
        hunterAttackers.Clear();
        hunterDefenseTurn=slayerTurn=-1;
        draftHunterDefense=nextHunterDefense=hunterDefense;
    }
    int ChooseHunterDefense(int current)
    {
        GUILayout.Label("猎人 · 防御战术，短休或长休后可更换",small);
        return GUILayout.SelectionGrid(current,HunterDefenses,2,new GUIStyle(button){fontSize=16,fixedHeight=34});
    }
    string HunterLore()
    {
        if(!SubclassActive(2,3)||!mark.Active||mark.Hex)return "";
        bool player=mark.TargetPlayer;
        var immune=new List<string>();
        var resistant=new List<string>();
        var vulnerable=new List<string>();
        for(int i=0;i<DamageTypes.Names.Length;i++){
            string type=DamageTypes.Names[i];
            if(combat.DamageImmunity?.Invoke(player,i)==true)immune.Add(type);
            if(combat.ResistsDamage(player,i))resistant.Add(type);
            if(combat.DamageVulnerability?.Invoke(player,i)==true)vulnerable.Add(type);
        }
        string Names(List<string> types)=>types.Count==0?"无":string.Join("、",types);
        return "猎人学识 · "+(player?"玩家":"木桩")+"\n伤害免疫 "+Names(immune)+"\n抗性 "+Names(resistant)+"\n易伤 "+Names(vulnerable);
    }

    bool SlayerReady=>SubclassActive(2,3)&&autoSlayer&&slayerTurn!=terrainTurn&&combat.Hp>0&&combat.Hp<combat.MaxHp;
    sealed class SlayerHit { public int[] Dice; }
    IEnumerator RollSlayerDamage(bool critical,int type,long[] packet,SlayerHit hit)
    {
        if(!SlayerReady)yield break;
        slayerTurn=terrainTurn;
        hit.Dice=new int[critical?2:1];
        int extra=0;
        for(int i=0;i<hit.Dice.Length;i++)extra+=hit.Dice[i]=UnityEngine.Random.Range(1,9);
        packet[type]+=extra;
        dice="猎人 · 巨像屠夫";
        yield return PresentRoll(8,hit.Dice,hit.Dice.Length+"d8 = "+extra+" "+DamageTypes.Names[type]);
        history.Insert(0,dice+"，对受伤目标额外造成 "+extra+" 点"+DamageTypes.Names[type]+"伤害，计入本次命中。");
    }
    bool HunterAttackPenalty(int source,bool opportunity=false)
    {
        if(!SubclassActive(2,3,7))return false;
        return hunterDefense==0?opportunity:hunterDefenseTurn==terrainTurn&&hunterAttackers.Contains(source);
    }
    void HunterHitBy(int source)
    {
        if(hunterDefense!=1||!SubclassActive(2,3,7))return;
        if(hunterDefenseTurn!=terrainTurn){hunterDefenseTurn=terrainTurn;hunterAttackers.Clear();}
        if(hunterAttackers.Add(source))
            history.Insert(0,"多重攻击防御 · 本回合该生物后续对你的攻击检定具有劣势。");
    }
    void DrawHunterActions()
    {
        autoSlayer=GUILayout.Toggle(autoSlayer,"巨像屠夫 · 自动用于首次符合条件的命中",label);
        GUILayout.Label(slayerTurn==terrainTurn?"本回合已使用":SlayerReady?"可触发":"等待受伤目标",small);
        string status=HunterLore();
        GUILayout.Label(status==""?"施放猎人印记后可查看目标的伤害免疫、抗性与易伤。":status,small);
    }
}
