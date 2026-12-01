using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly CalmEmotionsEffect calmEmotions=new CalmEmotionsEffect();
 readonly Dictionary<int,int> calmModes=new Dictionary<int,int>();readonly Dictionary<int,HashSet<int>> calmToward=new Dictionary<int,HashSet<int>>();readonly HashSet<int> calmWilling=new HashSet<int>();bool calmCasting;
 bool CalmConditionImmune(int actor)=>calmEmotions.Immune(actor,worldRounds);
 bool FearConditionImmune(int actor)=>HeroismImmune(actor)||CalmConditionImmune(actor)||FindSummon(actor)?.FearImmune==true;
 bool CalmIndifferent(int actor,int target)=>calmEmotions.Indifferent(actor,target,worldRounds);
 bool MonsterHostileTo(int target)=>!Feigning(target)&&!NeutralUndead(target)&&!MonsterAvoidsTarget(target);
 bool MonsterDodgeAgainst(int source)=>combat.MonsterDodgeActive&&MonsterCanSeeTarget(source);
 void EndCalmEmotions()=>calmEmotions.Clear();
 void RefreshCalmEmotions(){foreach(int actor in calmEmotions.Actors())if(!LaughterAlive(actor))calmEmotions.Remove(actor);if(!calmCasting&&concentrationSpell=="安定心神"&&(calmEmotions.Count==0||worldRounds>=calmEmotions.Expires))EndConcentration("安定心神目标均结束或持续时间到期");}
 bool CalmHumanoid(int actor)=>actor==0?!PlayerPolymorphed:actor==-1?!MonsterPolymorphed&&monsterProfile.IsHumanoid:actor==BattleMap.RescueId||FindSummon(actor)?.CreatureType==9;
 bool CalmNaturallyHostile(int actor,int target)=>actor!=target&&(actor==-1?target==0||target>0&&!NeutralUndead(target):target==-1);
 List<int> CalmTargets(Vector2Int center){var targets=new List<int>();foreach(int actor in BreathActors()){Vector2Int p;int n;string name;if(!CalmHumanoid(actor)||!HealingHandsTarget(actor,out p,out n,out name)||(actor==0||actor==-1)&&map.IsContained(actor==0))continue;if(map.SameScene(0,actor)&&BattleMap.BodyDistance(center,1,p,n)<=20)targets.Add(actor);}return targets;}
 HashSet<int> CalmDraftToward(int actor){HashSet<int> result;if(calmToward.TryGetValue(actor,out result))return result;result=new HashSet<int>();foreach(int other in BreathActors())if(CalmNaturallyHostile(actor,other))result.Add(other);calmToward[actor]=result;return result;}
 string CalmError(){Vector2Int p;if(!VisionPoint(out p))return "请选择地图内的球形区域中心。";if(map.DistanceToCell(true,p)>60)return "安定心神中心超出60尺。";if(map.IsContained(true))return "吞咽内部不能在外部制造此区域。";return worldRounds<0||worldRounds>long.MaxValue-10?"世界时间超出范围。":"";}
 void DrawCalmChoices()
 {
  visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);GUILayout.Label("60尺内一点，20尺半径；只影响类人生物，魅力豁免失败后按各自选择获得免疫／抑制魅惑和恐慌，或对指定敌人漠然。专注至多1分钟，离开原区域不结束。升环不增强。",small);
  Vector2Int center;if(!VisionPoint(out center))return;foreach(int actor in CalmTargets(center)){
   GUILayout.Label(TransitActorName(actor),heading);int mode;calmModes.TryGetValue(actor,out mode);mode=GUILayout.SelectionGrid(mode,new[]{"免疫并抑制魅惑／恐慌","对指定敌人漠然"},1,button);calmModes[actor]=mode;
   bool willing=GUILayout.Toggle(calmWilling.Contains(actor),"此目标自愿失败，不投豁免骰",label);if(willing)calmWilling.Add(actor);else calmWilling.Remove(actor);
   if(mode==1){var selected=CalmDraftToward(actor);foreach(int other in BreathActors())if(CalmNaturallyHostile(actor,other)){bool value=GUILayout.Toggle(selected.Contains(other),"对"+TransitActorName(other)+"漠然",label);if(value)selected.Add(other);else selected.Remove(other);}}
  }
  GUILayout.Label("木桩不攻击、追击或借机攻击漠然对象；仍可选择其他敌人，无其他敌人时原地闪避。漠然者受伤或目睹盟友受伤时结束该目标的漠然；免疫模式不因此结束。",small);
 }
 IEnumerator CastCalmEmotions(Vector2Int center,int caster,Dictionary<int,int> modes,Dictionary<int,HashSet<int>> toward,HashSet<int> willing)
 {
  if(!calmEmotions.Begin(worldRounds,8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)])))yield break;long revision=calmEmotions.Revision;calmCasting=true;concentrationSpell="安定心神";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=calmEmotions.Expires;
  try{
   var targets=CalmTargets(center);var failed=new HashSet<int>();foreach(int actor in targets){if(willing.Contains(actor)){failed.Add(actor);history.Insert(0,"安定心神："+TransitActorName(actor)+"自愿失败魅力豁免。");}else yield return RollMappedAbilitySave(actor,0,calmEmotions.Dc,failed,"安定心神",5);}
   if(revision!=calmEmotions.Revision)yield break;foreach(int actor in failed)if(LaughterAlive(actor)){int mode;modes.TryGetValue(actor,out mode);HashSet<int> chosen;toward.TryGetValue(actor,out chosen);calmEmotions.Add(actor,mode!=1,chosen);history.Insert(0,"安定心神："+TransitActorName(actor)+(mode==1?"对选定敌人漠然。":"免疫魅惑与恐慌；已有对应状态暂时抑制，原持续时间仍流逝。"));}
  }finally{calmCasting=false;RefreshCalmEmotions();}
 }
 bool CalmMonsterIdle=>(calmEmotions.HasIndifference(-1,worldRounds)||CharmedBy(-1,0))&&map.NearestEnemyInReach(!combat.PlayerDead,int.MaxValue)<0;
 void CalmMonsterDodge(){if(CalmMonsterIdle&&combat.TryMonsterDodge())history.Insert(0,"木桩没有剩余敌对目标，使用动作原地闪避；至下回合开始，对可见攻击者的攻击检定施加劣势，敏捷豁免优势。");}
 bool CalmAllies(int a,int b)=>a!=b&&a!=-1&&b!=-1&&!NeutralUndead(a)&&!NeutralUndead(b);
 bool CalmWitness(int actor,int victim,Vector2Int p,int n,int scene)
 {
  if(map.SceneOf(actor)!=scene||!LaughterAlive(actor))return false;
  if((victim==0||victim==-1)&&map.IsContained(victim==0)&&actor!=(victim==0?-1:0))return false;
  if((actor==0||actor==-1)&&map.IsContained(actor==0)&&victim!=(actor==0?-1:0))return false;
  bool invisible=(victim==0||victim==-1)&&InvisibleWithFaerie(victim==0);
  if(actor==0||actor==-1){Vector2Int from;int spaces;if(!CommandBody(actor,out from,out spaces))return false;return VisibilityBetween(actor==0,from.x,from.y,spaces,p.x,p.y,n,invisible)<2;}
  var unit=FindSummon(actor);if(unit!=null)return SpiritSeesAt(unit,victim,unit.X,unit.Y,p.x,p.y,n);
  if(actor!=BattleMap.RescueId||!map.RescuePosition.HasValue||ActorBlinded(actor)||invisible)return false;var origin=map.RescuePosition.Value;
  for(int j=0;j<map.RescueSpaces;j++)for(int i=0;i<map.RescueSpaces;i++)for(int y=0;y<n;y++)for(int x=0;x<n;x++)if((scene>0?0:vision.Quality((origin.x+i)*5,(origin.y+j)*5,(p.x+x)*5,(p.y+y)*5,rescueCarrier.Species.Darkvision,worldRounds))<2)return true;return false;
 }
 void NoteCalmDamage(int actor,int amount){Vector2Int p;int n;if(actor==0){p=map.Player;n=map.PlayerSpaces;}else if(actor==-1){p=map.Monster;n=map.MonsterSpaces;}else if(actor==BattleMap.RescueId&&map.RescuePosition.HasValue){p=map.RescuePosition.Value;n=map.RescueSpaces;}else return;NoteCalmDamage(actor,amount,p,n,map.SceneOf(actor));}
 void NoteCalmDamage(int actor,int amount,Vector2Int p,int n,int scene)
 {
  if(amount<1||!calmEmotions.Active(worldRounds))return;calmEmotions.EndIndifference(actor);
  foreach(int witness in calmEmotions.Actors())if(CalmAllies(witness,actor)&&CalmWitness(witness,actor,p,n,scene))calmEmotions.EndIndifference(witness);RefreshCalmEmotions();
 }
 bool MonsterCalmSafe(Func<int,int,int,bool> covers){if(map.IsContained(false))return !MonsterAvoidsTarget(0);foreach(int actor in BreathActors())if(MonsterAvoidsTarget(actor)){Vector2Int p;int n;string name;if(HealingHandsTarget(actor,out p,out n,out name)&&!((actor==0||actor==-1)&&map.IsContained(actor==0))&&covers(p.x,p.y,n))return false;}return true;}
 string CalmStatus(int actor)=>CalmConditionImmune(actor)?" · 安定（魅惑／恐慌免疫）":calmEmotions.HasIndifference(actor,worldRounds)?" · 安定（漠然）":"";
 void DrawCalmArea(Rect board){Vector2Int center;if(panel!="spells"||selectedSpellName!="Calm Emotions"||!VisionPoint(out center))return;for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){long dx=(long)x-center.x,dy=(long)y-center.y;if(dx*dx+dy*dy<=16)Fill(CellRect(board,new Vector2Int(x,y)),new Color(.25f,.8f,.55f,.28f));}}
 bool MonsterCalmSafeTemplate(BreathTemplate template)=>MonsterCalmSafe(template.Intersects);
 int MonsterAreaHostiles(Vector2Int center,int radius,int spaces=1,bool sight=false)=>MonsterCalmSafe((x,y,n)=>BattleMap.BodyDistance(center,spaces,new Vector2Int(x,y),n)<=radius)?MonsterAreaTargets(center,radius,spaces,sight,true).Count:0;
}
