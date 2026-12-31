using UnityEngine;
public sealed partial class TrainingGame
{
 const string SanctuaryName="Sanctuary",SanctuaryTitle="庇护术";
 readonly SanctuaryEffects sanctuaryEffects=new SanctuaryEffects();int sanctuaryTarget;
 void EndSanctuary(int actor,string reason){if(sanctuaryEffects.End(actor)>0)history.Insert(0,TransitActorName(actor)+"的庇护术结束："+reason+"。");}
 void NoteSanctuaryDamage(int? source,int amount,int? target=null){if(source==0&&amount>0)ObserveStoppedTarget(0,target);NoteDuelDamage(source,amount,target);NoteFriendsSourceDamage(source,amount);if(amount>0&&source.HasValue)EndSanctuary(source.Value,"造成伤害");}
 void NoteSanctuaryAttack(int source,int? target=null){ObserveStoppedTarget(source,target);RevealHiding(source,"进行攻击检定");NoteDuelAttack(source,target);NoteFriendsAttack(source);EndSanctuary(source,"进行攻击检定");}
 bool SanctuaryCastTarget(int actor)=>SanctuaryLegal(0,actor,30,false,false,true,harmful:false);
 string SanctuaryError()=>!sanctuaryEffects.CanAdd(worldRounds)?"世界时间或效果编号超出范围。":SanctuaryCastTarget(sanctuaryTarget)?"":"请选择30尺内可指定的存活生物。";
 void DrawSanctuaryChoices(){foreach(int actor in BreathActors())if(GUILayout.Toggle(sanctuaryTarget==actor,TransitActorName(actor)+(SanctuaryCastTarget(actor)?"":"（不可指定）"),label))sanctuaryTarget=actor;GUILayout.Label("附赠动作 · 30尺 · 声音、姿势，无需专注，持续1分钟。攻击或以伤害法术指定受护者前须通过感知豁免；失败须重选合法目标或失去该攻击／整次法术，已用资源不返还。范围效果不受阻。受护者进行攻击检定、施放任何法术或造成伤害即结束。",small);}
 void CastSanctuary(int target,int caster,int slot=1){if(!SanctuaryCastTarget(target)||sanctuaryEffects.Add(target,0,8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),worldRounds,slot)==null){history.Insert(0,"庇护术目标已不合法，资源已消耗。");return;}history.Insert(0,"庇护术保护"+TransitActorName(target)+"1分钟，无需专注；不改变AC，不阻止范围效果。");}
 string SanctuaryStatus(int actor)=>sanctuaryEffects.Active(actor,worldRounds)!=null?" · 庇护术":"";
}
