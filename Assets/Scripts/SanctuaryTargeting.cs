using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 sealed class SanctuaryPlan {public readonly List<int> Targets;public bool Accepted;public string Scope;public SanctuaryPlan(int target,string scope="此次攻击／法术"){Targets=new List<int>{target};Scope=scope;}public SanctuaryPlan(IEnumerable<int> targets,string scope="整次法术"){Targets=new List<int>(targets);Scope=scope;}}
 static bool SanctuarySpellSight(string name)=>name=="Magic Missile"||name=="Mind Spike"||name=="Sacred Flame"||name=="Toll the Dead"||name=="Blight"||name=="Finger of Death"||name=="Power Word Kill"||name=="Harm";
 static bool SanctuaryPrimaryDamage(DirectSpell spell){if(MonsterSpellCatalog.IsArea(spell)||MonsterSpellCatalog.IsCone(spell)||MonsterSpellCatalog.IsLine(spell)||spell.Healing||spell.Stable||spell.Control||spell.BurstRadius>0||spell.EmanationRadius>0)return false;switch(spell.Name){case "Steel Wind Strike":case "Befuddlement":case "Phantasmal Killer":case "Thunderwave":case "Incendiary Cloud":case "Cloudkill":case "Insect Plague":case "Sunbeam":case "Meteor Swarm":case "Fire Storm":case "Destructive Wave":case "Chain Lightning":case "Magic Missile":case "Scorching Ray":case "Eldritch Blast":case "Chromatic Orb":case "Witch Bolt":case "Vampiric Touch":case "Spiritual Weapon":case "Mordenkainen’s Sword":case "Conjure Fey":case "Melf’s Acid Arrow":case "Dissonant Whispers":case "Starry Wisp":return false;}return spell.Name=="Ice Knife"||spell.Attack||!string.IsNullOrEmpty(spell.DamageType)||spell.Name=="Power Word Kill"||spell.Name=="Harm";}
 bool sanctuaryChoosing;int sanctuaryDecision;string sanctuaryScope="";readonly List<int> sanctuaryOptions=new List<int>();Vector2 sanctuaryScroll;
 bool SanctuaryLegal(int source,int target,int range,bool sight=false,bool primary=false,bool includeRescue=false,Vector2Int? from=null,int fromSpaces=1,bool harmful=true){Vector2Int a,b;int n,m;string name;if(primary&&target!=0&&target!=-1||!includeRescue&&target==BattleMap.RescueId||!LaughterAlive(target)||!LocationKnown(source,target)||!map.SameScene(source,target)||harmful&&CharmBlocksHarm(source,target)||!HealingHandsTarget(source,out a,out n,out name)||!HealingHandsTarget(target,out b,out m,out name))return false;if(source!=target&&((source==0||source==-1)&&map.IsContained(source==0)&&target!=(source==0?-1:0)||(target==0||target==-1)&&map.IsContained(target==0)&&source!=(target==0?-1:0)))return false;if(BattleMap.BodyDistance(from??a,from.HasValue?fromSpaces:n,b,m)>range)return false;if(!sight)return true;if(source==0)return target==0?CanSeeOwnBody():target==-1?PlayerSeesMonster:VisibilityAt(true,b,m)<2;if(source==-1)return target==-1||MonsterCanSeeTarget(target);var u=FindSummon(source);return u!=null&&SpiritSees(u,target,b,m);}
 IEnumerator PrepareSanctuary(int source,SanctuaryPlan plan,int range,bool sight=false,bool primary=false,bool automatic=false,bool redirect=true,Vector2Int? origin=null,int originSpaces=1,bool separateAttacks=false)=>CheckSanctuary(source,plan,(id,index)=>SanctuaryLegal(source,id,range,sight,primary,false,origin,originSpaces),automatic,redirect,separateAttacks);
 IEnumerator CheckSanctuary(int source,SanctuaryPlan plan,Func<int,int,bool> legal,bool automatic=false,bool redirect=true,bool separateAttacks=false){
  plan.Accepted=false;var passed=new Dictionary<int,long>();var rejected=new Dictionary<int,long>();int attackIndex=-1;
  for(int i=0;i<plan.Targets.Count;i++){
   if(separateAttacks&&attackIndex!=i){passed.Clear();rejected.Clear();attackIndex=i;}
   int target=plan.Targets[i];if(!legal(target,i)){history.Insert(0,plan.Scope+"的目标已不合法，已消耗资源不返还。");yield break;}
   var ward=sanctuaryEffects.Active(target,worldRounds);long memo;if(ward==null||passed.TryGetValue(target,out memo)&&memo==ward.Id)continue;
   if(!rejected.TryGetValue(target,out memo)||memo!=ward.Id){var failed=new HashSet<int>();yield return RollMappedAbilitySave(source,ward.Source,ward.Dc,failed,"庇护术 · 指定"+TransitActorName(target)+"前感知豁免",3);
   var current=sanctuaryEffects.Active(target,worldRounds);if(current==null||current.Id!=ward.Id){i--;continue;}
   if(!failed.Contains(source)){passed[target]=ward.Id;continue;}rejected[target]=ward.Id;}
   var options=new List<int>();if(redirect)foreach(int candidate in BreathActors())if((!rejected.TryGetValue(candidate,out memo)||sanctuaryEffects.Active(candidate,worldRounds)?.Id!=memo)&&legal(candidate,i)&&(!automatic||source!=-1||MonsterHostileTo(candidate)))options.Add(candidate);
   if(options.Count==0){history.Insert(0,"庇护检定失败，无合法新目标，失去"+plan.Scope+"；已消耗资源不返还。");yield break;}
   int next;if(automatic){next=options[0];foreach(int candidate in options)if(SpellTargetDistance(source,candidate)<SpellTargetDistance(source,next))next=candidate;}
   else{sanctuaryOptions.Clear();sanctuaryOptions.AddRange(options);sanctuaryScope=plan.Scope;sanctuaryDecision=-1;sanctuaryChoosing=true;try{while(sanctuaryDecision<0)yield return null;}finally{sanctuaryChoosing=false;sanctuaryOptions.Clear();}if(sanctuaryDecision==0){history.Insert(0,"庇护检定失败，放弃"+plan.Scope+"；已消耗资源不返还。");yield break;}next=options[sanctuaryDecision-1];}
   plan.Targets[i]=next;i--;
  }plan.Accepted=true;
 }
 void DrawSanctuaryRetarget(){Surface(new Rect(410,150,780,600),paperTexture);GUILayout.BeginArea(new Rect(440,180,720,540));GUILayout.Label("庇护术 · 感知豁免失败",heading);GUILayout.Label("请选择合法新目标，或放弃"+sanctuaryScope+"。尚未结算本次伤害，资源不会返还。",small);sanctuaryScroll=GUILayout.BeginScrollView(sanctuaryScroll);for(int i=0;i<sanctuaryOptions.Count;i++)if(GUILayout.Button(TransitActorName(sanctuaryOptions[i]),button))sanctuaryDecision=i+1;GUILayout.EndScrollView();if(GUILayout.Button("放弃"+sanctuaryScope,button))sanctuaryDecision=0;GUILayout.EndArea();}
}
