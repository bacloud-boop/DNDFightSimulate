using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    // Keep the channel pool separate from Paladin Channel Divinity in multiclass builds.
    int clericChannelsSpent;
    int ClericChannels=>Math.Max(0,(classes[6]>=18?4:classes[6]>=6?3:classes[6]>=2?2:0)-clericChannelsSpent);
    readonly Dictionary<int,string> preserveAllocation=new Dictionary<int,string>();
    bool SupremeHealing=>SubclassActive(6,0,17);
    int DiscipleBonus(int slot)=>slot>0&&SubclassActive(6,0)?2+(wishCasting?9:slot):0;
    int LifeHealingAmount(int actor,int amount,long maximum,int slot)
    {
        int baseHealing=RollHealingAmount(actor,amount,maximum);
        if(baseHealing<=0)return 0;
        return (int)Math.Min(int.MaxValue,(long)baseHealing+DiscipleBonus(slot));
    }
    void BlessedHealer(int slot,bool healedOther)
    {
        if(slot<1||!healedOther||!SubclassActive(6,0,6))return;
        int actual=combat.HealPlayer(DiscipleBonus(slot));
        history.Insert(0,"生命领域 · 神佑医者恢复 "+actual+" HP。");
    }
    int PreserveCapacity(int id)
    {
        if(!AuraVitalityTarget(id)||!map.SameScene(0,id))return 0;
        int hp,max;
        if(id==0){hp=combat.PlayerHp;max=combat.PlayerMaxHp;}
        else if(id==-1){hp=combat.Hp;max=combat.MaxHp;}
        else if(id==BattleMap.RescueId){hp=rescueCarrier.Hp;max=rescueCarrier.MaxHp;}
        else{
            var u=FindSummon(id);
            if(u==null||!u.Alive)return 0;
            hp=u.Hp;max=u.MaxHp;
        }
        return Math.Max(0,max/2-hp);
    }
    string PreserveError(out int total)
    {
        total=0;
        foreach(var pair in preserveAllocation){
            if(!int.TryParse(pair.Value,out int n)||n<0)return "请输入非负整数。";
            if(n>PreserveCapacity(pair.Key))return "目标超出范围或分配超过其生命上限的一半。";
            if(n>5*classes[6]-total)return "分配总量超过本次上限。";
            total+=n;
        }
        if(total==0)return "请给30尺内生命低于上限一半的生物分配治疗。";
        if(!SubclassActive(6,0)||ClericChannels<=0)return "没有可用的引导神力。";
        if(rolling||spellTargeting||!PlayerTurnAllowed||summonTurns.Active||
            !(combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable))return "需要可用的魔法动作。";
        return "";
    }
    bool PreserveLife()
    {
        if(PreserveError(out _)!=""||!combat.TryUseAftermathMagicAction())return false;
        clericChannelsSpent++;
        foreach(var pair in preserveAllocation){
            int n=int.Parse(pair.Value);if(n==0)continue;
            int healed=HealRegenerationTarget(pair.Key,n);
            history.Insert(0,"维持生命 · "+TransitActorName(pair.Key)+"恢复 "+healed+" HP。");
        }
        preserveAllocation.Clear();
        return true;
    }
    void DrawPreserveLife()
    {
        GUILayout.Label("维持生命 · 引导神力剩余 "+ClericChannels+" 次",label);
        GUILayout.Label("使用1个魔法动作，在30尺内分配至多 "+5*classes[6]+" HP，每名目标最多恢复到生命上限的一半。",small);
        var actors=new HashSet<int>(BreathActors()){0,-1};
        foreach(int id in new List<int>(preserveAllocation.Keys))actors.Add(id);
        foreach(int id in actors){
            int room=PreserveCapacity(id);
            if(room<=0){preserveAllocation.Remove(id);continue;}
            GUILayout.BeginHorizontal();
            GUILayout.Label(TransitActorName(id)+" · 可恢复 "+room,small);
            preserveAllocation[id]=IntegerField(preserveAllocation.TryGetValue(id,out string value)?value:"0",false);
            GUILayout.EndHorizontal();
        }
        string error=PreserveError(out int total);
        if(error!="")GUILayout.Label(error,small);
        bool was=GUI.enabled;GUI.enabled=was&&error=="";
        if(GUILayout.Button("使用引导神力 · 分配 "+total+" HP",button)&&PreserveLife())panel="";
        GUI.enabled=was;
    }
}
