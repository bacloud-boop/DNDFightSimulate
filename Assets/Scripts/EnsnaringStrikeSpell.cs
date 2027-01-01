using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly EnsnaringStrikeEffect ensnare=new EnsnaringStrikeEffect();
    sealed class EnsnaringHit {public bool Cast,Before,Resolved;public int Target,Slot;public long Revision;}
    bool ensnaringPromptPending,ensnaringBefore=true;int ensnaringDecision,ensnaringSlot=1;
    bool EnsnaringReady=>classes[2]>0&&terrainActor==0&&!summonTurns.Active&&combat.PlayerCanAct&&combat.BonusActionAvailable&&playerResurrectionCaster.CanCast&&CanCastInCurrentForm&&ArmorSpellAllowed("Ensnaring Strike")&&SpellVoiceAllowed(true,"Ensnaring Strike")&&EnsnaringStrikeEffect.ValidTime(worldRounds);
    bool Ensnared(int actor)=>ensnare.Restrained(actor,worldRounds)&&!MovementFreedom(actor);
    void EndEnsnaring(){ensnare.Clear();SyncEntangleActors();}
    void RefreshEnsnaring(){if(concentrationSpell=="捕获打击"&&(!ensnare.Active(worldRounds)||!HitDiceActorAlive(ensnare.Target)))EndConcentration("捕获打击到期或目标死亡");}
    void DrawEnsnaringInfo(){GUILayout.Label("武器命中后立即消耗附赠动作施放，专注至多1分钟；声音。力量豁免失败束缚，大型及以上在初始豁免有优势。无初始追加伤害；束缚期间目标回合开始每环1d6穿刺，不因原攻击暴击翻倍。自己或附近生物可用动作进行力量（运动）检定，成功结束。",small);DrawEnsnaringControls();}
    void DrawEnsnaringPrompt()
    {
        Surface(new Rect(420,180,760,570),paperTexture);GUILayout.BeginArea(new Rect(450,210,700,510));GUILayout.Label("武器命中 · 捕获打击",heading);
        GUILayout.Label("附赠动作，专注1分钟；初始力量豁免失败后束缚，大型及以上在这次豁免有优势。无初始伤害；之后在目标回合开始每环1d6穿刺。声音成分，不需要空手；会结束旧专注。",label);
        var slots=new string[9];for(int i=0;i<9;i++)slots[i]=(i+1).ToString();ensnaringSlot=GUILayout.SelectionGrid(ensnaringSlot-1,slots,9,button)+1;
        ensnaringBefore=GUILayout.SelectionGrid(ensnaringBefore?0:1,new[]{"先判定诱捕束缚，再结算原武器伤害","先结算原武器伤害，再判定诱捕束缚"},1,button)==0;
        if(GUILayout.Button("施放捕获打击（附赠动作）",button))ensnaringDecision=1;
        if(GUILayout.Button("跳过此法术，继续原攻击／其他命中特性",button))ensnaringDecision=2;GUILayout.EndArea();
    }
    IEnumerator OfferEnsnaringStrike(int target,EnsnaringHit hit)
    {
        if(!EnsnaringReady||!HitDiceActorAlive(target))yield break;
        ensnaringDecision=0;ensnaringPromptPending=true;try{while(ensnaringDecision==0)yield return null;}finally{ensnaringPromptPending=false;}
        if(ensnaringDecision!=1||!EnsnaringReady||!combat.TryUseBonusAction())yield break;
        // Reserve the bonus action, then resolve the spell at the chosen
        // damage-order point. The original hit's existing riders are computed
        // before replacing concentration; they were already triggered by it.
        hit.Cast=true;hit.Before=ensnaringBefore;hit.Target=target;hit.Slot=ensnaringSlot;
    }
    int EnsnareSize(int actor)=>actor==0?EffectiveCreatureSize(true):actor==-1?EffectiveCreatureSize(false):actor==BattleMap.RescueId?rescueCarrier.Size:FindSummon(actor)?.Size??2;
    IEnumerator ResolveEnsnaringHit(EnsnaringHit hit)
    {
        if(!hit.Cast||hit.Resolved)yield break;hit.Resolved=true;
        if(!PlayerCanSustainCast||!playerResurrectionCaster.CanCast||!ArmorSpellAllowed("Ensnaring Strike")||!SpellVoiceAllowed(true,"Ensnaring Strike"))yield break;
        spellCastSequence++;EndConcentration("开始新的专注法术：捕获打击");PlayerCastWhileSubmerged("Ensnaring Strike");
        var stopped=new SpellInterruption();yield return TryInterruptSpell(true,"Ensnaring Strike",stopped,castLevel:hit.Slot);
        if(stopped.Cancelled){history.Insert(0,"捕获打击被反制，附赠动作已消耗，原武器命中仍继续。");yield break;}
        var sanctuary=new SanctuaryPlan(hit.Target,"本次捕获打击");yield return PrepareSanctuary(0,sanctuary,int.MaxValue,redirect:false);if(!sanctuary.Accepted)yield break;
        if(!ensnare.Begin(hit.Target,hit.Slot,8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(2)]),worldRounds))yield break;
        concentrationSpell="捕获打击";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=ensnare.Expires;hit.Revision=ensnare.Revision;
        int target=ensnare.Target;if(!HitDiceActorAlive(target)){RefreshEnsnaring();yield break;}
        var failed=new HashSet<int>();yield return RollMappedAbilitySave(target,0,ensnare.Dc,failed,"捕获打击初始",0,advantage:EnsnareSize(target)>=3);
        if(hit.Revision!=ensnare.Revision||!ensnare.Active(worldRounds))yield break;
        if(failed.Contains(target)){ensnare.Bind();SyncEntangleActors();SyncTimedBuffs();history.Insert(0,TransitActorName(target)+(Ensnared(target)?"被诱捕藤蔓束缚；目标回合开始受伤，可用动作脱困。":"豁免失败，但行动自如暂时抑制束缚及其持续伤害。"));}
        else EndConcentration("目标通过初始力量豁免，诱捕藤蔓消退");
    }
    void QueueEnsnaringStart(int actor){if(Ensnared(actor)&&ensnare.ClaimStart(actor,terrainTurn,worldRounds))startStatuses.Add(new StartStatus{Actor=actor,Kind=9,Revision=ensnare.Revision});}
    IEnumerator ResolveEnsnaringStart(int actor,long revision)
    {
        if(revision!=ensnare.Revision||!Ensnared(actor)||!HitDiceActorAlive(actor))yield break;
        int raw=0;var rolls=new int[ensnare.Slot];for(int i=0;i<rolls.Length;i++){rolls[i]=UnityEngine.Random.Range(1,7);raw+=rolls[i];}
        dice="捕获打击 · 回合开始穿刺";yield return PresentRoll(6,rolls,rolls.Length+"d6 = "+raw+"，不再进行豁免，暴击不翻倍");
        var reduced=new RayDamage();yield return ReduceRayDamage(true,raw,"穿刺","捕获打击",reduced);
        int actual=ApplyMappedAreaDamage(actor,0,reduced.Amount,1,"捕获打击");yield return MaintainConcentration(actor==0?actual:0);RefreshEnsnaring();ReconcileFallenRescue();RefreshBestialSpirit();CheckBattleOutcome();
    }
    bool CanHelpEnsnaring(int actor)
    {
        if(!ensnare.Active(worldRounds)||!ensnare.Bound||!HitDiceActorAlive(ensnare.Target)||!HealingHandsCanTouch(actor,ensnare.Target))return false;
        if(actor==0)return !rolling&&PlayerTurnAllowed&&(combat.Aftermath?combat.AftermathActionAvailable:combat.ActionAvailable);
        if(actor==BattleMap.RescueId)return !rolling&&RescueTurnAllowed&&rescueCarrier.Conscious&&rescueCarrier.TurnActive&&rescueCarrier.ActionsRemaining>0;
        var unit=FindSummon(actor);return unit!=null&&unit.TurnActive&&unit.ActionAvailable&&!summonActing&&(summonTurns.Active&&summonTurns.Current==unit||unit==steed&&ControlledSteed);
    }
    void DrawEnsnaringHelpButton(int actor)
    {
        if(!ensnare.Active(worldRounds)||!ensnare.Bound)return;bool old=GUI.enabled;GUI.enabled=old&&CanHelpEnsnaring(actor);
        if(GUILayout.Button(TransitActorName(actor)+"解除"+TransitActorName(ensnare.Target)+"的诱捕藤蔓（动作，触及5尺）",button))StartCoroutine(HelpEnsnaring(actor));GUI.enabled=old;
    }
    void DrawEnsnaringControls(){if(!ensnare.Active(worldRounds)||!ensnare.Bound)return;GUILayout.Label("捕获打击："+TransitActorName(ensnare.Target)+" · 力量（运动）DC "+ensnare.Dc+" · 剩余"+(ensnare.Expires-worldRounds)*6+"秒",small);DrawEnsnaringHelpButton(0);if(map.RescuePosition.HasValue)DrawEnsnaringHelpButton(BattleMap.RescueId);}
    IEnumerator HelpEnsnaring(int actor)
    {
        if(!CanHelpEnsnaring(actor))yield break;long revision=ensnare.Revision;
        if(actor==0){yield return RollSkillCheck((int)ensnare.Dc,true,success=>{if(success&&ensnare.Revision==revision)EndConcentration("力量（运动）检定成功，解除诱捕藤蔓");});yield break;}
        var unit=actor>0?FindSummon(actor):null;
        if(actor==BattleMap.RescueId?!rescueCarrier.UseAction():unit==null||!unit.TryUseAction())yield break;
        bool busy=rolling,wasSummonActing=summonActing;rolling=true;summonActing=unit!=null;
        try{
            bool disadvantage=CursedAbility(actor,0)||HeatDisadvantage(actor)||MentalDisadvantage(actor)||(unit!=null&&unit.Poisoned!=null&&unit.Poisoned());
            bool advantage=Foresight(actor);int first=UnityEngine.Random.Range(1,21),second=advantage!=disadvantage?UnityEngine.Random.Range(1,21):0,value=second==0?first:advantage?Math.Max(first,second):Math.Min(first,second);
            long modifier=actor==BattleMap.RescueId?rescueCarrier.SkillCheckModifier(0,0):AcidSplash.Modifier(SummonAbility(unit,0))+unit.Breathing.D20Penalty;
            int staticDie=StaticPenalty(actor);
            if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(actor,staticDie);}
            yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},TransitActorName(actor)+"解除诱捕藤蔓 · 力量（运动） "+value+" + "+modifier+" / DC "+ensnare.Dc);
            if(revision==ensnare.Revision&&(long)value+modifier>=ensnare.Dc)EndConcentration("附近生物力量（运动）检定成功，解除诱捕藤蔓");
        }finally{rolling=busy;summonActing=wasSummonActing;}
    }
}
