using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    const string LightningArrowName="Lightning Arrows";
    sealed class LightningArrowHit {public bool Replaced;}
    bool lightningArrowPromptPending;int lightningArrowChoice,lightningArrowSlot=3;
    bool LightningArrowReady=>classes[2]>0&&terrainActor==0&&!summonTurns.Active&&combat.PlayerCanAct&&combat.BonusActionAvailable&&playerResurrectionCaster.CanCast&&CanCastInCurrentForm&&ArmorSpellAllowed(LightningArrowName)&&SpellVoiceAllowed(true,LightningArrowName);
    void DrawLightningArrowPrompt()
    {
        Surface(new Rect(420,190,760,520),paperTexture);GUILayout.BeginArea(new Rect(450,220,700,460));GUILayout.Label("远程武器命中或失手 · 闪电箭矢",heading);
        GUILayout.Label("附赠动作，声音、姿势，无需专注。替换此次攻击的全部原伤害与附带效果：命中4d8闪电，未命中减半；暴击仅翻倍直接伤害骰。目标周围10尺的其他生物敏捷豁免，失败2d8闪电，成功半伤。两组伤害每升环各增加1d8；不加属性或魔法武器加值。",small);
        lightningArrowSlot=GUILayout.SelectionGrid(lightningArrowSlot-3,new[]{"3","4","5","6","7","8","9"},7,button)+3;
        if(GUILayout.Button("施放闪电箭矢（附赠动作）",button))lightningArrowChoice=1;
        if(GUILayout.Button("跳过，保留原攻击结果",button))lightningArrowChoice=2;GUILayout.EndArea();
    }
    IEnumerator OfferLightningArrow(int target,bool hit,bool critical,LightningArrowHit result)
    {
        if(!LightningArrowReady)yield break;
        Vector2Int origin;int spaces;string name;if(!HealingHandsTarget(target,out origin,out spaces,out name)||!CharmSafeCircle(0,origin,spaces,10))yield break;
        lightningArrowChoice=0;lightningArrowPromptPending=true;try{while(lightningArrowChoice==0)yield return null;}finally{lightningArrowPromptPending=false;}
        if(lightningArrowChoice!=1||!LightningArrowReady||!combat.TryUseBonusAction())yield break;
        int slot=lightningArrowSlot;long dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(2)]);
        var targets=new List<int>();bool inside=map.IsContained(true)||map.IsContained(false);
        foreach(int actor in BreathActors()){
            Vector2Int p;int n;if(actor==target||map.SceneOf(actor)!=map.SceneOf(target)||!HealingHandsTarget(actor,out p,out n,out name))continue;
            if(inside){if(actor==0||actor==-1)targets.Add(actor);continue;}
            if((actor==0||actor==-1)&&map.IsContained(actor==0))continue;
            if(BattleMap.BodyDistance(origin,spaces,p,n)<=10)targets.Add(actor);
        }
        spellCastSequence++;NoteDuelSpellTarget(target);NoteDuelCircle(origin,spaces,10);PlayerCastWhileSubmerged(LightningArrowName);
        var stopped=new SpellInterruption();yield return TryInterruptSpell(true,LightningArrowName,stopped,castLevel:slot);
        if(stopped.Cancelled){history.Insert(0,"闪电箭矢被反制，附赠动作已消耗，保留原武器攻击结果。");yield break;}
        var sanctuary=new SanctuaryPlan(target,"本次闪电箭矢");yield return PrepareSanctuary(0,sanctuary,int.MaxValue,redirect:false);if(!sanctuary.Accepted)yield break;
        using(BeginSpellImpact(0,slot,name:LightningArrowName)){if(ExcludedTarget(target))yield break;ImpactTargets(targets);}
        result.Replaced=true;outcomeDeferDepth++;
        try{
            int count=(slot+1)*(hit&&critical?2:1),sum=0;var rolls=new int[count];for(int i=0;i<count;i++){rolls[i]=Random.Range(1,9);sum+=rolls[i];}
            yield return PresentRoll(8,rolls,"闪电箭矢直接伤害："+count+"d8 = "+sum+(hit?critical?"（暴击）":"":"，未命中减半"));
            var reduced=new RayDamage();yield return ReduceRayDamage(true,sum,"闪电","闪电箭矢直接伤害",reduced);
            Vector2Int p;int n;if(HealingHandsTarget(target,out p,out n,out name))ApplyMappedAreaDamage(target,0,hit?reduced.Amount:reduced.Amount/2,7,"闪电箭矢直接伤害");
            yield return MaintainConcentration(0);
            if(targets.Count>0){
                int splash=0;var burst=new int[slot-1];for(int i=0;i<burst.Length;i++){burst[i]=Random.Range(1,9);splash+=burst[i];}
                yield return PresentRoll(8,burst,"闪电箭矢溅射："+burst.Length+"d8 = "+splash+"；不包含原目标，不因暴击翻倍");
                var splashReduced=new RayDamage();yield return ReduceRayDamage(true,splash,"闪电","闪电箭矢溅射",splashReduced);int self=0;
                foreach(int actor in targets){if(!HealingHandsTarget(actor,out p,out n,out name))continue;
                    var failed=new HashSet<int>();yield return RollMappedAbilitySave(actor,0,dc,failed,"闪电箭矢溅射",1,origin,spaces);
                    int amount=failed.Contains(actor)?splashReduced.Amount:splashReduced.Amount/2;int actual=ApplyMappedAreaDamage(actor,0,amount,7,"闪电箭矢溅射",failed.Contains(actor));if(actor==0)self=actual;
                }
                yield return MaintainConcentration(self);
            }
            RefreshBestialSpirit();ReconcileFallenRescue();
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
