using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    enum RestorationChoice { Exhaustion, Charm, Curse, MaximumHp, Befuddlement, Petrification, Geas, Contact, Bestow }
    static readonly string[] greaterRestorationLabels={"力竭降低1级","解除魅惑","解除脆弱诅咒","恢复生命上限","解除摧心术","解除石化","解除指使术","解除异界探知失能","解除当前降咒"};
    int greaterTarget;
    RestorationChoice greaterChoice;
    string GreaterError(int actor)=>HealingHandsCanTouch(0,actor)?"":"须接触同一场景中尚未死亡的目标（5尺内）。";
    void DrawGreaterChoices()
    {
        foreach(int actor in BreathActors()){
            bool near=GreaterError(actor)=="";
            if(GUILayout.Toggle(greaterTarget==actor,TransitActorName(actor)+(near?"":" · 无法接触"),label))greaterTarget=actor;
        }
        greaterChoice=(RestorationChoice)GUILayout.SelectionGrid((int)greaterChoice,greaterRestorationLabels,2,button);
        GUILayout.Label("每次只解除一项，恢复上限不会恢复当前生命。无匹配效果仍会消耗动作。当前训练场尚无属性值削减和诅咒物件同调来源。",small);
    }
    int EndTargetCharms(int actor,string reason)
    {
        int count=0;
        foreach(var entry in new List<CharmEffects.Entry>(charms.Entries))
            if(entry.Target==actor&&entry.Expires>worldRounds){EndCharm(entry,reason);count++;}
        return count;
    }
    void ApplyGreaterRestoration(int actor,RestorationChoice choice,bool wish=false)
    {
        if(!wish&&GreaterError(actor)!=""){history.Insert(0,"高等复原术：目标已不能接触。");return;}
        RestoreMemory(actor,"高等复原术");
        bool primary=actor==0||actor==-1;
        bool changed=false;
        switch(choice)
        {
            case RestorationChoice.Petrification:
                changed=RestoreStone(actor);SyncTimedBuffs();break;
            case RestorationChoice.Exhaustion:
                var breath=actor==0?playerBreathing:actor==-1?monsterBreathing:
                    actor==BattleMap.RescueId?rescueCarrier.Breathing:FindSummon(actor)?.Breathing;
                changed=breath?.ReduceExhaustion()==true;
                break;
            case RestorationChoice.Charm:
                changed=EndTargetCharms(actor,"高等复原术解除魅惑")>0;
                break;
            case RestorationChoice.Curse:
                changed=primary&&mark.RemoveCurse(actor==0);
                if(changed&&concentrationSpell=="脆弱诅咒")EndConcentration("高等复原术解除诅咒");
                break;
            case RestorationChoice.Contact:
                if(actor==0&&contactIncapacitated){contactIncapacitated=false;changed=true;}
                break;
            case RestorationChoice.Bestow:
                changed=mummyRot.Remove(actor)||RemoveBestow(actor,false);break;
            case RestorationChoice.Geas:
                changed=LiftGeas(actor,"高等复原术");
                break;
            case RestorationChoice.MaximumHp:
                changed=primary&&combat.RestoreMaxHp(actor==0)>0;
                break;
            case RestorationChoice.Befuddlement:
                changed=ClearBefuddlement(actor)>0;
                break;
        }
        SyncTimedBuffs();
        if(wish)return;
        dice="高等复原术 · "+TransitActorName(actor)+" · "+(changed?greaterRestorationLabels[(int)choice]:"无匹配效果");
        history.Insert(0,dice+"。");
    }
}
