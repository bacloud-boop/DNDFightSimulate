using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly CharmEffects charms=new CharmEffects();readonly HashSet<int> charmTargets=new HashSet<int>{-1};
 bool checkSocial;int checkSocialTarget=-1;
 static bool IsCharmSpell(string name)=>name=="Charm Person"||name=="Charm Monster"||name=="Animal Friendship";
 bool CharmConditionImmune(int actor)=>DevotionAura(actor)||MindBlank(actor)||CalmConditionImmune(actor)||FindSummon(actor)?.CharmImmune==true;
 bool CharmedBy(int target,int source)=>!HolyShield(target,source)&&!CharmConditionImmune(target)&&charms.Active(target,source,worldRounds);
 bool CharmFriendly(int target,int source)=>!HolyShield(target,source)&&!CharmConditionImmune(target)&&charms.Friendly(target,source,worldRounds);
 bool CharmBeast(int actor)=>MagicalType(actor)==1;
 static long CharmDuration(string spell)=>spell=="Animal Friendship"?14400:600;
 bool MonsterAvoidsTarget(int target)=>target==0&&FollowingService(-1)||CalmIndifferent(-1,target)||CharmedBy(-1,target);
 partial void OnOrderEnded(CharmEffects.Entry entry);
 void EndCharm(CharmEffects.Entry entry,string reason){if(charms.End(entry)){OnOrderEnded(entry);history.Insert(0,TransitActorName(entry.Target)+"的"+entry.Spell+"结束（"+reason+"）"+(entry.RevealsCharm?"，知道自己曾被魅惑。":"。"));if(entry.Hypnotic&&entry.Source==0)RefreshHypnotic();if(FriendsEntry(entry))RefreshFriends();}}
 void RefreshCharms(){foreach(var entry in new List<CharmEffects.Entry>(charms.Entries))if(worldRounds>=entry.Expires||!LaughterAlive(entry.Target))EndCharm(entry,worldRounds>=entry.Expires?"持续时间结束":"目标死亡");}
 void NoteCharmDamage(int target,int? source,int amount){if(amount<1)return;InfluenceHarm(target,source);QueueDominationSave(target);foreach(var entry in new List<CharmEffects.Entry>(charms.Entries))if(entry.Target==target&&entry.Spell!=SympathyTitle&&entry!=domination&&entry!=crown&&entry.Spell!="奥图迷舞"&&entry.Spell!="强迫术"&&entry.Spell!="指使术"&&entry.Spell!="篡改记忆"&&(entry.Hypnotic||entry.Spell=="妖精步"||FriendsEntry(entry)||source.HasValue&&(source.Value==entry.Source||CalmAllies(source.Value,entry.Source))))EndCharm(entry,entry.Hypnotic||entry.Spell=="妖精步"||FriendsEntry(entry)?"受到伤害":"施法者或其盟友造成伤害");}
 bool CharmEngagementTarget(int target){if(target!=-1)return false;if(!combat.PlayerDead&&!CalmIndifferent(-1,0)&&!CharmFriendly(-1,0))return true;foreach(var unit in map.SceneSummons)if(unit.Alive&&!NeutralUnit(unit.Id)&&!MonsterAvoidsTarget(unit.Id))return true;return false;}
 bool CharmCanSelect(int actor,string spell,int range=30){Vector2Int p;int n;string name;if(!LaughterAlive(actor)||!HealingHandsTarget(actor,out p,out n,out name)||!map.SameScene(0,actor)||BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>range)return false;if(spell=="Charm Person"&&!CalmHumanoid(actor)||spell=="Animal Friendship"&&!CharmBeast(actor))return false;if(map.IsContained(true)&&actor!=0&&actor!=-1)return false;if((actor==0||actor==-1)&&map.IsContained(actor==0)&&!map.IsContained(true)&&actor!=0)return false;return actor==0?CanSeeOwnBody():actor==-1?PlayerSeesMonster:VisibilityAt(true,p,n)<2;}
 int CharmLimit(string name,int slot)=>Math.Max(0,slot-(name=="Charm Monster"?4:1)+1);
 string CharmError(string spell,int slot){if(charmTargets.Count<1||charmTargets.Count>CharmLimit(spell,slot))return "请选择1至"+CharmLimit(spell,slot)+"名不同目标。";foreach(int actor in charmTargets)if(!CharmCanSelect(actor,spell))return "目标必须可见、在30尺内，且符合生物类型与吞咽边界。";return charms.CanAdd(worldRounds,charmTargets.Count,CharmDuration(spell))?"":"世界时间或魅惑记录超出范围。";}
 void DrawCharmChoices(string spell){bool animal=spell=="Animal Friendship";GUILayout.Label(animal?"30尺内可见野兽，感知失败魅惑24小时，无需专注；每升环额外1目标。不追加友善态度、交战豁免优势或结束后的知情效果。":"30尺内可见"+(spell=="Charm Person"?"类人生物":"生物")+"，感知豁免失败魅惑并对施法者友善1小时，无需专注；每升环额外1目标。交战优势按扣除施法动作前的状态决定。",small);GUILayout.Label("施法者或盟友伤害该目标时结束。",small);foreach(int actor in BreathActors()){bool chosen=GUILayout.Toggle(charmTargets.Contains(actor),TransitActorName(actor)+(CharmCanSelect(actor,spell)?"":"（当前不合法）"),label);if(chosen)charmTargets.Add(actor);else charmTargets.Remove(actor);}GUILayout.Label("魅惑禁止攻击魅惑者，或以伤害效果将其设为目标；非伤害控制效果不因此一概禁止。安定心神会抑制已有魅惑。社交互动检定选择对应目标后获得优势。",small);}
 IEnumerator CastCharm(string spell,int caster,List<int> targets,bool engaged,int slot=0)
 {
  long dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);
  foreach(int actor in targets){if(!CharmCanSelect(actor,spell)||ExcludedTarget(actor))continue;if(NewCharmImmune(actor,0)){history.Insert(0,TransitActorName(actor)+"免疫魅惑，不受"+spell+"影响。");continue;}
   bool animal=spell=="Animal Friendship",fighting=!animal&&engaged&&CharmEngagementTarget(actor);var failed=new HashSet<int>();yield return RollMappedAbilitySave(actor,0,dc,failed,spell+(fighting?"（交战优势）":""),3,advantage:fighting,avoidsCharmed:true);
   if(failed.Contains(actor)&&LaughterAlive(actor)&&!NewCharmImmune(actor,0)){var added=charms.Add(animal?"化兽为友":spell=="Charm Person"?"魅惑类人":"魅惑怪物",0,actor,worldRounds,CharmDuration(spell),!animal,!animal);if(added!=null)added.Slot=slot;history.Insert(0,TransitActorName(actor)+(animal?"被魅惑24小时，不改变原态度。":"被魅惑，对施法者友善。")+"施法者与盟友伤害会解除。");}
  }
 }
 bool CharmSocialAdvantage(int target)=>target!=0&&CharmedBy(target,0);
 void DrawCharmSocialChoices(){checkSocial=GUILayout.Toggle(checkSocial,"此次检定属于与目标的社交互动",label);if(!checkSocial)return;foreach(int actor in BreathActors())if(actor!=0&&GUILayout.Button((checkSocialTarget==actor?"✓ ":"")+TransitActorName(actor)+(CharmSocialAdvantage(actor)?" · 魅惑社交优势":""),button))checkSocialTarget=actor;GUILayout.Label("仍使用手填DC并消耗1动作；魅惑仅给与该目标的社交互动检定优势，不给所有技能检定优势。",small);}
 string CharmStatus(int actor)=>(MindBlank(actor)?" · 心灵屏障":"")+(CharmedBy(actor,0)?CharmFriendly(actor,0)?" · 魅惑／对玩家友善":" · 魅惑":"")+(charms.Knows(actor,0)?" · 已知曾受玩家魅惑":"");
}
