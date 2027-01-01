using System;
using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
 const string ForesightName="Foresight",ForesightTitle="预警术";
 readonly ForesightEffect foresight=new ForesightEffect();int foresightTarget;bool foresightWilling;
 sealed class ForesightChannel {public int Target;public object Identity;public AnimateDeadCasting Clock;}
 ForesightChannel foresightChannel;
 bool Foresight(int actor)=>!AntiActor(actor)&&foresight.Active(actor,FriendsIdentity(actor),worldRounds);
 bool ForesightAttackPenalty(int source,int target)=>source!=target&&Foresight(target);
 string ForesightStatus(int actor)=>(PowerBenefits(actor)?" · 原力法阵":"")+(PurityBenefits(actor)?" · 净化灵光":"")+(HolyAura(actor)?" · 圣洁灵光":"")+DanceStatus(actor)+(Foresight(actor)?" · 预警术／D20优势":"");
 string ForesightTargetError(int actor){if(Nondetected(actor))return "目标受到预言防护。";if(!LaughterAlive(actor)||!HealingHandsCanTouch(0,actor))return "需要接触同场景中存活且自愿的目标（5尺内）。";if(bestialSpirit.Active&&actor==bestialSpirit.Unit.Id)return "持续施法需要专注，会使该灵魄消失。";return "";}
 string ForesightError()=>foresightChannel!=null?"预警术正在持续施法，请继续或取消。":!foresightWilling?"请确认目标自愿接受预警术。":!ForesightEffect.ValidTime(worldRounds)||worldRounds>long.MaxValue-ForesightEffect.Duration-10?"世界时间超出范围。":ForesightTargetError(foresightTarget);
 void DrawForesightChoices(){foreach(int actor in BreathActors())if(GUILayout.Toggle(foresightTarget==actor,TransitActorName(actor)+(ForesightTargetError(actor)==""?"":"（不可接触）"),label))foresightTarget=actor;foresightWilling=GUILayout.Toggle(foresightWilling,"确认目标自愿接受法术",label);GUILayout.Label("接触、声音与姿势，持续施法1分钟，每回合须花魔法动作并保持专注。完成后无需专注，持续8小时：目标所有D20检定具有优势，其他生物对它的攻击具有劣势；与反向效果正常抵消。再次开始施放预警术就结束旧效果，被反制也不保留旧效果。",small);DrawForesightChannel();}
 void BeginForesight(int target){if(ForesightTargetError(target)!="")return;EndConcentration("开始预警术的持续施法");foresightChannel=new ForesightChannel{Target=target,Identity=FriendsIdentity(target),Clock=new AnimateDeadCasting(combat.PlayerRound,worldRounds)};concentrationSpell=ForesightTitle+"（施法中）";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=foresightChannel.Clock.Finish+1;history.Insert(0,"开始预警术：每回合须继续施法，完成后目标的预警效果持续8小时。");}
 void DrawForesightChannel(){if(foresightChannel==null)return;GUILayout.Label("预警术施法中 · 剩余 "+Math.Max(0,foresightChannel.Clock.Finish-worldRounds)*6+"秒",small);bool old=GUI.enabled;GUI.enabled=old&&!rolling&&foresightChannel.Clock.PaidRound!=combat.PlayerRound;if(GUILayout.Button("继续预警术（魔法动作）",button))StartCoroutine(ContinueForesight());GUI.enabled=old;if(GUILayout.Button("取消预警术施法",button))EndConcentration("主动取消预警术");}
 IEnumerator ContinueForesight(){var channel=foresightChannel;if(channel==null||rolling||!PlayerTurnAllowed||!PlayerCanSustainCast||!CanCastInCurrentForm||!playerResurrectionCaster.CanCast||!SpellVoiceAllowed(true,ForesightName)||!ArmorSpellAllowed(ForesightName)||!channel.Clock.CanContinue(combat.PlayerRound,worldRounds))yield break;if(!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))yield break;channel.Clock.Continue(combat.PlayerRound,worldRounds);rolling=true;PlayerCastWhileSubmerged(ForesightName);try{var stopped=new SpellInterruption();yield return TryInterruptSpell(true,ForesightName,stopped,castLevel:0);if(stopped.Cancelled)EndConcentration("预警术持续施法被反制");}finally{rolling=false;}}
 void EndForesightCastingTurn(){if(foresightChannel!=null&&!foresightChannel.Clock.EndTurn(combat.PlayerRound))EndConcentration("本回合未消耗魔法动作继续预警术");}
 void RefreshForesight(){if(foresightChannel!=null&&!rolling&&worldRounds>=foresightChannel.Clock.Finish)StartCoroutine(FinishPendingForesight());}
 IEnumerator FinishPendingForesight(){var channel=foresightChannel;if(channel==null||worldRounds<channel.Clock.Finish)yield break;foresightChannel=null;EndConcentration("预警术持续施法完成");if(!channel.Clock.Ready(worldRounds)||!PlayerCanSustainCast||!CanCastInCurrentForm||!playerResurrectionCaster.CanCast||ForesightTargetError(channel.Target)!=""||!ReferenceEquals(channel.Identity,FriendsIdentity(channel.Target))||!foresight.Begin(channel.Target,channel.Identity,worldRounds)){history.Insert(0,"预警术未完成：施法中断或目标已不合法。");yield break;}history.Insert(0,TransitActorName(channel.Target)+"获得预警术，持续8小时，无需专注。");}
}
