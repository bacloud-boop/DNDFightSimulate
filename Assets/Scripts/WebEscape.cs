using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    void DrawPlayerWebEscape()
    {
        DrawVineEscape(0);
        DrawMazeEscape(0);
        DrawDanceEscape(0);
        DrawBreakIce(0);
        DrawTentaclesEscape(0);
        if(MovementFreedom(0)||!Webbed(0))return;bool old=GUI.enabled;
        GUI.enabled=old&&!rolling&&!reactionPending&&!spellTargeting&&(combat.Aftermath?combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerFeignDeath&&!combat.PlayerParalyzed&&combat.ActionsRemaining>0:combat.ActionAvailable);
        if(GUILayout.Button("挣脱蛛网 · 力量（运动）DC "+WebEscapeDc(0)+"（1动作）",button)){panel="";StartCoroutine(RollSkillCheck((int)WebEscapeDc(0),true));}
        GUI.enabled=old;GUILayout.Label("只解除蛛网造成的束缚；不需要先完成背景／技能配置，也不修改手动检定DC。",small);
    }
    void DrawRescueWebEscape()
    {
        DrawDanceEscape(BattleMap.RescueId);
        DrawBreakIce(BattleMap.RescueId);
        DrawGlobeControls(BattleMap.RescueId);
        DrawTentaclesEscape(BattleMap.RescueId);
        if(MovementFreedom(BattleMap.RescueId)||!Webbed(BattleMap.RescueId))return;bool old=GUI.enabled;
        GUI.enabled=old&&!rolling&&rescueCarrier.Conscious&&rescueCarrier.TurnActive&&rescueCarrier.ActionsRemaining>0;
        if(GUILayout.Button("挣脱蛛网（救援者动作） · DC "+WebEscapeDc(BattleMap.RescueId),button))StartCoroutine(EscapeRescueWeb());GUI.enabled=old;
    }
    IEnumerator EscapeRescueWeb()
    {
        if(MovementFreedom(BattleMap.RescueId)||!Webbed(BattleMap.RescueId)||!rescueCarrier.UseAction())yield break;
        bool busy=rolling;string saved=panel;rolling=true;panel="";
        try{
            long modifier=AcidSplash.Modifier(rescueCarrier.Strength)+(long)rescueCarrier.SkillTier(0)*rescueCarrier.ProficiencyBonus+rescueCarrier.RevivalPenalty;
            int staticDie=StaticPenalty(BattleMap.RescueId);
            if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(BattleMap.RescueId,staticDie);}
            var roll=RollSavingThrowDice(Foresight(BattleMap.RescueId),CursedAbility(BattleMap.RescueId,0));int raw=roll.Value;yield return PresentRoll(20,roll.Dice,"救援者挣脱蛛网 · 力量（运动）："+raw+" + "+modifier+" / DC "+WebEscapeDc(BattleMap.RescueId));
            if(raw+modifier>=WebEscapeDc(BattleMap.RescueId)){Unweb(BattleMap.RescueId);SyncTimedBuffs();history.Insert(0,"救援者挣脱蛛网，消耗1动作；已用移动力不返还。");}else history.Insert(0,"救援者未挣脱蛛网，消耗1动作。");
        }finally{rolling=busy;panel=saved;}
    }
}
