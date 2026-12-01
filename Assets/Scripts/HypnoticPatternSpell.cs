using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 const string HypnoticName="Hypnotic Pattern",HypnoticTitle="催眠图纹";bool hypnoticCasting;long hypnoticVersion;
 bool Hypnotized(int actor)=>!CharmConditionImmune(actor)&&charms.Pattern(actor,worldRounds);
 bool HypnoticSpeedZero(int actor)=>Hypnotized(actor)&&!MovementFreedom(actor);
 bool OwnHypnotic(){foreach(var e in charms.Entries)if(e.Hypnotic&&e.Source==0&&worldRounds>=e.Started&&worldRounds<e.Expires)return true;return false;}
 void EndHypnotic(){hypnoticVersion++;foreach(var e in new List<CharmEffects.Entry>(charms.Entries))if(e.Hypnotic&&e.Source==0)charms.End(e);}
 void RefreshHypnotic(){if(!hypnoticCasting&&concentrationSpell==HypnoticTitle&&!OwnHypnotic())EndConcentration("催眠图纹目标均已解除或到期");}
 static bool HypnoticCovers(Vector2Int p,int x,int y,int n)=>x<p.x+6&&x+n>p.x&&y<p.y+6&&y+n>p.y;
 string HypnoticError(){Vector2Int p;if(!VisionPoint(out p)||map.SceneOf(0)!=0)return "请选择训练场内的立方区域起点。";if(map.DistanceToCell(true,p)>120)return "区域起点超出120尺。";if(map.IsContained(true)&&!BattleMap.Overlap(p,1,map.Monster,map.MonsterSpaces))return "体内施放时，起点须位于吞咽者内部。";return charms.CanAdd(worldRounds,Math.Max(1,new List<int>(BreathActors()).Count),10)?"":"世界时间或效果编号超出范围。";}
 List<int> HypnoticTargets(Vector2Int p,bool inside){var actors=new List<int>();foreach(int actor in BreathActors()){Vector2Int b;int n;string name;if(!LaughterAlive(actor)||!HealingHandsTarget(actor,out b,out n,out name)||map.SceneOf(actor)!=0)continue;if(inside?actor!=0:(actor==0||actor==-1)&&map.IsContained(actor==0))continue;if(HypnoticCovers(p,b.x,b.y,n)&&HypnoticVisible(actor,p,inside))actors.Add(actor);}return actors;}
 void DrawHypnoticChoices(){visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);GUILayout.Label("120尺内30尺立方（平面6×6格），图案仅出现一瞬。只有施放时在范围内且看得见图案的生物感知豁免；失败魅惑并失能、速度0，专注1分钟，无后续入场触发或重复豁免。目标受正数伤害，或其他生物用1动作摇醒，解除该目标。",small);GUILayout.Label("体内施放仅体内生物按视觉判断；吞咽者及体外不受影响。失能不额外导致倒地或掉落。行动自如只抵消魔法降速，不能免疫此失能。",small);Vector2Int p;if(VisionPoint(out p)){var names=new List<string>();foreach(int actor in HypnoticTargets(p,map.IsContained(true)))names.Add(TransitActorName(actor)+(CharmConditionImmune(actor)?"（魅惑免疫）":""));GUILayout.Label("当前视觉预览："+(names.Count==0?"无目标（结束旧专注可能改变可见性）":string.Join("、",names)),small);}DrawHypnoticWakeChoices(0);}
 IEnumerator CastHypnotic(Vector2Int p,int caster){EndConcentration("开始新的专注法术");if(HypnoticError()!=""){history.Insert(0,"催眠图纹施放时目标位置已不合法，动作已消耗。");yield break;}bool inside=map.IsContained(true);var targets=HypnoticTargets(p,inside);long version=hypnoticVersion;long dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);concentrationSpell=HypnoticTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;hypnoticCasting=true;var failed=new HashSet<int>();
  try{foreach(int actor in targets){if(concentrationSpell!=HypnoticTitle||hypnoticVersion!=version)yield break;if(CharmConditionImmune(actor)){history.Insert(0,TransitActorName(actor)+"免疫魅惑，不受催眠图纹影响。");continue;}yield return RollMappedAbilitySave(actor,0,dc,failed,HypnoticTitle,3,avoidsCharmed:true);}
   if(concentrationSpell!=HypnoticTitle||hypnoticVersion!=version)yield break;foreach(int actor in targets)if(failed.Contains(actor)&&LaughterAlive(actor)&&!CharmConditionImmune(actor))charms.Add(HypnoticTitle,0,actor,worldRounds,10,false,false,true);
  }finally{hypnoticCasting=false;}
  RefreshWildShape();SyncTimedBuffs();RefreshConcentration();RefreshHypnotic();SyncTimedBuffs();history.Insert(0,"催眠图纹完成，图案已消失；受影响者受伤或被其他生物动作摇醒后解除。没有友善态度、结束知情、自动倒地或掉落。");}
 void DrawHypnoticArea(Rect board){Vector2Int p;if(panel!="spells"||selectedSpellName!=HypnoticName||!VisionPoint(out p))return;bool inside=map.IsContained(true);for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if(HypnoticCovers(p,x,y,1)&&(!inside||BattleMap.Overlap(new Vector2Int(x,y),1,map.Monster,map.MonsterSpaces)))Fill(CellRect(board,new Vector2Int(x,y)),new Color(.65f,.25f,.8f,.35f));}
 string HypnoticStatus(int actor)=>Hypnotized(actor)?" · 催眠失能"+(HypnoticSpeedZero(actor)?"／速度0":"／行动自如抵消降速"):charms.Pattern(actor,worldRounds)?" · 催眠被抑制":"";
}
