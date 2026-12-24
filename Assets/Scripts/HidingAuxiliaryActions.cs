using System;
using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool AuxiliaryHideReady(int actor)
    {
        if(rolling||spellTargeting||reactionPending||!HidingObserverAwake(actor))return false;
        if(actor==BattleMap.RescueId)return RescueTurnAllowed&&rescueCarrier.TurnActive&&rescueCarrier.ActionsRemaining>0;
        var unit=FindSummon(actor);return unit!=null&&!NeutralUndead(actor)&&unit.ControllerReady&&unit.TurnActive&&unit.ActionAvailable&&!summonActing&&(summonTurns.Active&&summonTurns.Current==unit||unit==steed&&ControlledSteed);
    }
    bool PayAuxiliaryHideAction(int actor)=>actor==BattleMap.RescueId?rescueCarrier.UseAction():FindSummon(actor)?.TryUseAction()==true;
    long AuxiliaryStealthBonus(int actor)
    {
        var animal=CurrentAnimalShapeStats(actor);if(animal!=null)return animal.Skill(3)+(actor==BattleMap.RescueId?rescueCarrier.RevivalPenalty+rescueCarrier.Breathing.D20Penalty:FindSummon(actor)?.Breathing.D20Penalty??0);
        if(actor==BattleMap.RescueId)return rescueCarrier.SkillCheckModifier(3,1);
        var body=CurrentBeastBody(actor);var unit=FindSummon(actor);if(unit==null)return 0;
        return (body!=null&&body.skillModifiers!=null&&body.skillModifiers.Length==18&&body.skillModifiers[3]>-999?body.skillModifiers[3]:AcidSplash.Modifier(SummonAbility(unit,1)))+unit.Breathing.D20Penalty;
    }
    IEnumerator HideAuxiliary(int actor,Func<bool> payment=null)
    {
        if(!(payment!=null?HasteReady(actor):AuxiliaryHideReady(actor))||HideError(actor)!=""||!(payment!=null?payment():PayAuxiliaryHideAction(actor)))yield break;
        bool oldBusy=rolling,oldActing=summonActing;rolling=true;if(actor>0)summonActing=true;
        try{
            bool advantage=Foresight(actor),disadvantage=CursedAbility(actor,1)||HeatDisadvantage(actor)||MentalDisadvantage(actor)||actor==BattleMap.RescueId&&rescueCarrier.RevivalPenalty<0||FindSummon(actor)?.Poisoned?.Invoke()==true;
            int a=UnityEngine.Random.Range(1,21),b=advantage!=disadvantage?UnityEngine.Random.Range(1,21):0,die=SkillCheckRules.SelectDie(a,b,advantage,disadvantage);
            long bonus=AuxiliaryStealthBonus(actor)+passTrace.CheckBonus(actor,1,3,BeaconHopeTarget(actor),worldRounds);
            int staticDie=StaticPenalty(actor);
            if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(actor,staticDie);}
            dice=TransitActorName(actor)+"躲藏 · 敏捷（隐匿）";yield return PresentRoll(20,b==0?new[]{a}:new[]{a,b},"采用 "+die+" + "+bonus+" = "+(die+bonus)+" / DC15");
            CompleteHide(actor,(long)die+bonus>=15,(long)die+bonus);
        }finally{rolling=oldBusy;summonActing=oldActing;}
    }
    IEnumerator AuxiliarySearch(int actor)
    {
        if(!AuxiliaryHideReady(actor))yield break;bool busy=summonActing;if(actor>0)summonActing=true;
        try{yield return SearchForHidden(actor,()=>PayAuxiliaryHideAction(actor));}finally{summonActing=busy;}
    }
    void DrawAuxiliaryHiding(int actor)
    {
        bool old=GUI.enabled;string error=HideError(actor);GUI.enabled=old&&AuxiliaryHideReady(actor)&&error=="";
        if(GUILayout.Button("躲藏（1动作，隐匿DC15）",button))StartCoroutine(HideAuxiliary(actor));
        GUI.enabled=old&&AuxiliaryHideReady(actor);if(GUILayout.Button("搜寻（1动作，察觉）",button))StartCoroutine(AuxiliarySearch(actor));
        GUI.enabled=old&&!rolling&&hiding.Hidden(actor);if(GUILayout.Button("主动显露位置（免费）",button))RevealHiding(actor,"主动显露");GUI.enabled=old;
        DrawAuxiliaryHaste(actor);
        if(hiding.Hidden(actor))GUILayout.Label(HidingStatus(actor),small);
    }
}
