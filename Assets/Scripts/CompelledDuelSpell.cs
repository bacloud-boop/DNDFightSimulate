using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 const string DuelName="Compelled Duel",DuelTitle="强令对决";
 readonly CompelledDuelEffect compelledDuel=new CompelledDuelEffect();int duelTarget=-1;
 bool DuelActive=>concentrationSpell==DuelTitle&&compelledDuel.Active(worldRounds);
 void EndDuel()=>compelledDuel.Clear();
 void RefreshDuel(){if(concentrationSpell==DuelTitle&&(!compelledDuel.Active(worldRounds)||!LaughterAlive(compelledDuel.Target)))EndConcentration("强令对决到期或目标死亡");}
 bool DuelAttackPenalty(int source,int victim)=>DuelActive&&compelledDuel.Disadvantage(source,victim,worldRounds);
 bool DuelOtherEnemy(int actor)=>DuelActive&&actor!=compelledDuel.Target&&LaughterAlive(actor)&&(actor==-1||actor>0&&NeutralUnit(actor));
 void NoteDuelAttack(int source,int? victim){if(source==0&&victim.HasValue&&DuelActive&&victim.Value!=compelledDuel.Target)EndConcentration("施法者攻击其他生物");}
 void NoteDuelDamage(int? source,int amount,int? victim){if(DuelActive&&amount>0&&source.HasValue&&victim==compelledDuel.Target&&CalmAllies(source.Value,0))EndConcentration("施法者的盟友伤害了对决目标");}
 partial void ObserveOtherSpellTargets(IEnumerable<int> targets);
 void NoteDuelSpellTargets(IEnumerable<int> targets){ObserveOtherSpellTargets(targets);if(!DuelActive)return;foreach(int target in targets)if(DuelOtherEnemy(target)){EndConcentration("施法者对其他敌人施法");return;}}
 void NoteDuelSpellTarget(int target)=>NoteDuelSpellTargets(new[]{target});
 bool DuelMoveAllowed(int actor,Vector2Int cell){if(!DuelActive||actor!=compelledDuel.Target||actor==0)return true;if(map.RiderMountId==actor||actor==-1&&map.IsContained(true))return true;Vector2Int p;int n;if(!CommandBody(actor,out p,out n)||!map.SameScene(0,actor))return false;return BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,n)<=30;}
 int DuelDistance(){Vector2Int a,b;int n,m;string name;return HealingHandsTarget(0,out a,out n,out name)&&HealingHandsTarget(compelledDuel.Target,out b,out m,out name)?BattleMap.BodyDistance(a,n,b,m):int.MaxValue;}
 void EndDuelCasterTurn(int actor){if(actor!=0||!DuelActive)return;if(!map.SameScene(0,compelledDuel.Target)||DuelDistance()>30)EndConcentration("施法者回合结束时距离对决目标超过30尺");}
 string DuelError()=>!CompelledDuelEffect.ValidTime(worldRounds)?"世界时间超出范围。":CharmCanSelect(duelTarget,DuelName,30)?"":"请选择30尺内可见且符合吞咽边界的存活生物。";
 void DrawDuelChoices(){foreach(int actor in BreathActors())if(GUILayout.Toggle(duelTarget==actor,TransitActorName(actor)+(CharmCanSelect(actor,DuelName,30)?"":"（不可指定）"),label))duelTarget=actor;GUILayout.Label("附赠动作、30尺、声音，专注至多1分钟。感知失败后，对施法者之外的生物攻击劣势，且不能主动移动至施法者30尺外；命令／反应移动也受限，推拉可越界。不迫使目标优先攻击施法者，也不是魅惑。",small);GUILayout.Label("施法者攻击其他生物、对其他敌人施法、盟友伤害该目标，或施法者自己回合结束时相距超过30尺，即结束。没有离开范围的重复豁免。",small);}
 IEnumerator CastDuel(int target,int caster){EndConcentration("开始新的专注法术");if(!CharmCanSelect(target,DuelName,30))yield break;var failed=new HashSet<int>();long dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);yield return RollMappedAbilitySave(target,0,dc,failed,DuelTitle,3);if(!failed.Contains(target)||!LaughterAlive(target)||!PlayerCanSustainCast||concentrationSpell!=""||!compelledDuel.Begin(target,worldRounds))yield break;concentrationSpell=DuelTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=compelledDuel.Expires;history.Insert(0,TransitActorName(target)+"受到强令对决影响：攻击其他目标劣势，主动移动受30尺限制；专注1分钟。");}
 string DuelStatus(int actor)=>DuelActive&&compelledDuel.Target==actor?" · 强令对决／30尺限制":"";
}
