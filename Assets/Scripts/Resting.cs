using UnityEngine;
using System.Collections;

public sealed partial class TrainingGame
{
    readonly int[] hitDiceSpent=new int[PlayerClasses.Names.Length];
    bool shortRestReady,hasLongRest;
    long worldRounds,lastLongRestStart;
    string restMessage="";
    Vector2 restScroll;
    bool OutsideCombat => PlayerTurnAllowed&&(!combat.BattleStarted||combat.BattleFinished||combat.Aftermath)&&!combat.PlayerDead&&!combat.NeedsDeathSave&&!rolling&&!spellTargeting&&!reactionPending&&draggingToken<0;
    void ResetRestResources(){prayerUsed.Remove(0);System.Array.Clear(hitDiceSpent,0,hitDiceSpent.Length);shortRestReady=false;}
    void DrawRestPanel()
    {
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,630));restScroll=GUILayout.BeginScrollView(restScroll);
        GUILayout.Label("休息 · 战斗外",heading);
        long restDuration=PlayerInBeastForm?4800:playerSpecies.LongRestRounds;
        GUILayout.Label("短休1小时；当前长休 "+(restDuration/600)+"小时。活动战斗需先结束或重置。",label);
        bool previous=GUI.enabled;GUI.enabled=OutsideCombat;
        DrawSubclassRest();
        if(GUILayout.Button("完成短休",button))StartCoroutine(RestPlayer(false));
        bool allowed=!hasLongRest||worldRounds-lastLongRestStart>=14400;
        GUI.enabled=OutsideCombat&&allowed&&combat.PlayerHp>0;
        DrawSnowRest();
        if(GUILayout.Button("完成长休",button))StartCoroutine(RestPlayer(true));
        GUI.enabled=previous;
        if(!allowed)GUILayout.Label("距下一次长休尚需 "+((14400-(worldRounds-lastLongRestStart)+599)/600)+" 小时（可通过短休推进时间）。",label);
        GUILayout.Label(restMessage,label);
        for(int i=0;i<PlayerClasses.Names.Length;i++)if(classes[i]>0){
            int index=i;GUI.enabled=OutsideCombat&&shortRestReady&&hitDiceSpent[i]<classes[i];
            if(GUILayout.Button(PlayerClasses.Names[i]+" · 生命骰 d"+classes.HitDie(i)+" 剩 "+System.Math.Max(0,classes[i]-hitDiceSpent[i])+" / "+classes[i],button)){
                StartCoroutine(SpendRestDie(index));
            }
            GUI.enabled=previous;
        }
        if(combat.Aftermath){DrawActorRestDice(-1);if(map.RescuePosition.HasValue)DrawActorRestDice(BattleMap.RescueId);foreach(var unit in map.Summons)if(unit.Alive){DrawActorRestDice(unit.Id);DrawSummonRestControls(unit.Id);}}
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    IEnumerator SpendRestDie(int index)
    {
        rolling=true;hitDiceSpent[index]++;
        int value=Random.Range(1,classes.HitDie(index)+1),modifier=AcidSplash.Modifier(attributes[2]);
        restMessage="生命骰 "+value+" + 体质 "+modifier+" = "+HitDicePool.Healing(value,modifier)+"（结果停留2秒）";
        yield return new WaitForSecondsRealtime(2);
        int rolled=HitDicePool.Healing(value,modifier),healing=RollHealingAmount(0,rolled,HitDicePool.Healing(classes.HitDie(index),modifier));
        int actual=combat.HealPlayer(healing);restMessage+=(healing!=rolled?"；希望信标按最大值 "+healing+" 治疗":"")+"，实际恢复 "+actual+"。";
        rolling=false;
    }}
