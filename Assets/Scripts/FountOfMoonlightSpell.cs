using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int MoonlightGroup=12;
    readonly Queue<int> moonDamage=new Queue<int>();
    long moonDc;
    int moonSlot,moonChoice,moonTarget;
    bool moonPrompt;
    bool MoonlightActive=>concentrationSpell=="月光涌泉"&&worldRounds<concentrationExpiresWorld;

    void CastMoonlight(int caster,int slot)
    {
        moonDc=RouteSaveDc(caster);
        moonSlot=slot;
        concentrationSpell="月光涌泉";
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+100;
        RefreshMoonlight();
        history.Insert(0,"月光涌泉 · 获得光耀抗性，近战命中额外造成2d6光耀伤害。");
    }
    void RefreshMoonlight()
    {
        if(!MoonlightActive)return;
        if(map.Scene!=map.SceneOf(0)||map.IsContained(true)){vision.HideLightGroup(MoonlightGroup);return;}
        double x=(map.Player.x+(map.PlayerSpaces-1)*.5)*5,y=(map.Player.y+(map.PlayerSpaces-1)*.5)*5;
        vision.SetLightGroup(MoonlightGroup,new[]{new[]{x,y}},20,40,moonSlot,concentrationExpiresWorld,worldRounds);
    }
    void ResetMoonlight()
    {
        vision.ClearLightGroup(MoonlightGroup);
        moonDamage.Clear();
        moonPrompt=false;
    }
    IEnumerator AddMoonlightDamage(bool critical,long[] packet)
    {
        if(!MoonlightActive)yield break;
        var rolls=new int[critical?4:2];
        int total=0;
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,7);total+=rolls[i];}
        packet[11]+=total;
        dice="月光涌泉 · 光耀附伤";
        yield return PresentRoll(6,rolls,rolls.Length+"d6 = "+total);
    }
    bool MoonlightCanReact(int source)=>MoonlightActive&&combat.CanPlayerDamageReact&&
        !combat.ConditionIncapacitated(true)&&map.SameScene(0,source)&&
        HellishTarget(source,out int range,out bool visible)&&visible&&range<=60&&!WallAttackBlocked(0,source,spell:true);
    void QueueMoonlight(bool player,int? source,int amount)
    {
        if(player&&amount>0&&source.HasValue&&MoonlightCanReact(source.Value))moonDamage.Enqueue(source.Value);
    }
    IEnumerator ResolveMoonlight(int source)
    {
        if(!MoonlightCanReact(source))yield break;
        moonTarget=source;
        moonChoice=0;
        moonPrompt=true;
        try{while(moonChoice==0&&moonPrompt)yield return null;}
        finally{moonPrompt=false;}
        if(moonChoice!=1||!MoonlightCanReact(source)||!combat.TryUseDamageReaction())yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(source,0,moonDc,failed,"月光涌泉",2,otherPurityCondition:true);
        if(failed.Contains(source)&&turnConditions.Add(0,source,0,worldRounds,terrainActor==0))
            history.Insert(0,"月光涌泉 · "+TransitActorName(source)+"目盲至玩家下回合结束。");
    }
    void DrawMoonlightPrompt()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.93f));
        Surface(new Rect(440,210,720,480),paperTexture);
        GUILayout.BeginArea(new Rect(470,240,660,420));
        GUILayout.Label("月光涌泉 · 受伤反应",heading);
        GUILayout.Label(TransitActorName(moonTarget)+"对你造成伤害。令其进行体质豁免（DC "+moonDc+"），失败则目盲至你下回合结束。",label);
        if(GUILayout.Button("消耗反应 · 尝试致盲",button))moonChoice=1;
        if(GUILayout.Button("放弃，保留反应",button))moonChoice=2;
        GUILayout.EndArea();
    }
}
