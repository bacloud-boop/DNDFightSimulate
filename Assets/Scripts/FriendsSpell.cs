using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 const string FriendsName="Friends",FriendsTitle="交友术";
 readonly FriendsCastHistory friendsHistory=new FriendsCastHistory();int friendsTarget=-1;
 object FriendsIdentity(int actor)=>actor==0||actor==-1?(object)combat:actor==BattleMap.RescueId?(object)rescueCarrier:FindSummon(actor);
 bool FriendsEntry(CharmEffects.Entry entry)=>entry.Source==0&&entry.Spell==FriendsTitle;
 bool FriendsPresent(){foreach(var entry in charms.Entries)if(FriendsEntry(entry)&&worldRounds>=entry.Started&&worldRounds<entry.Expires)return true;return false;}
 void EndFriends(){foreach(var entry in new List<CharmEffects.Entry>(charms.Entries))if(FriendsEntry(entry)){charms.End(entry);history.Insert(0,TransitActorName(entry.Target)+"的交友术结束，知道自己曾被玩家魅惑。");}}
 void RefreshFriends(){if(concentrationSpell==FriendsTitle&&!FriendsPresent())EndConcentration("交友术结束或目标死亡");}
 void NoteFriendsSave(int source){if(source==0&&concentrationSpell==FriendsTitle)EndConcentration("施法者迫使生物进行豁免");}
 void NoteFriendsAttack(int source){if(source==0&&concentrationSpell==FriendsTitle)EndConcentration("施法者进行攻击检定");}
 void NoteFriendsSourceDamage(int? source,int amount){if(amount>0&&source==0&&concentrationSpell==FriendsTitle)EndConcentration("施法者造成伤害");}
 bool BeginFriendsCast(int target){object identity=FriendsIdentity(target);bool repeated=friendsHistory.Recent(target,identity,worldRounds);friendsHistory.Record(target,identity,worldRounds);return repeated;}
 string FriendsError()=>!CharmCanSelect(friendsTarget,FriendsName,10)?"请选择10尺内可见且符合吞咽边界的存活生物。":charms.CanAdd(worldRounds,1,10)?"":"世界时间或魅惑编号超出范围。";
 void DrawFriendsChoices(){foreach(int actor in BreathActors())if(GUILayout.Toggle(friendsTarget==actor,TransitActorName(actor)+(CharmCanSelect(actor,FriendsName,10)?"":"（不可指定）")+(friendsHistory.Recent(actor,FriendsIdentity(actor),worldRounds)?" · 24小时内已施放":""),label))friendsTarget=actor;GUILayout.Label("1动作、10尺、姿势，专注至多1分钟。感知失败后魅惑，不自动友善；非类人生物、施法前已交战或24小时内被你施放过交友术者自动成功。开始施放即记录，被反制也计入。",small);GUILayout.Label("目标受到任何正数伤害，或施法者攻击、造成伤害、迫使任何生物豁免时结束；结束后目标知道曾被魅惑。首次施法的初始豁免不自我解除。",small);}
 IEnumerator CastFriends(int target,int caster,bool fighting,bool repeated){
  EndConcentration("开始新的专注法术");if(!CharmCanSelect(target,FriendsName,10))yield break;
  if(!CalmHumanoid(target)||fighting||repeated){history.Insert(0,TransitActorName(target)+"自动通过交友术豁免（非类人／已交战／24小时内重复施放）。");yield break;}
  if(NewCharmImmune(target,0)){history.Insert(0,TransitActorName(target)+"免疫魅惑，不受交友术影响。");yield break;}
  var failed=new HashSet<int>();long dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);
  yield return RollMappedAbilitySave(target,0,dc,failed,FriendsTitle,3,avoidsCharmed:true);
  if(!failed.Contains(target)||!LaughterAlive(target)||NewCharmImmune(target,0)||!PlayerCanSustainCast||concentrationSpell!="")yield break;
  if(charms.Add(FriendsTitle,0,target,worldRounds,10,false,true)==null)yield break;
  concentrationSpell=FriendsTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;history.Insert(0,TransitActorName(target)+"受到交友术魅惑，专注至多1分钟，不改变原态度；社交互动优势按已有魅惑规则处理。");
 }
}
