using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly HadarEffect hadar=new HadarEffect();bool hadarCold=true;
 void EndHadar(){hadar.Clear();startStatuses.RemoveAll(e=>e.Kind==10||e.Kind==11);}
 void InitializeHadar(){vision.AbsoluteDarkness=(x,y,now)=>FeyShadowBlocks(x,y,x,y,now)||hadar.Scene==map.Scene&&hadar.DarkCell(x/5,y/5,now);vision.DarknessPath=(ax,ay,bx,by,now)=>FeyShadowBlocks(ax,ay,bx,by,now)||hadar.Scene==map.Scene&&hadar.Blocks(ax,ay,bx,by,now);}
 bool HadarBody(int actor,out Vector2Int p,out int n){string name;return HealingHandsTarget(actor,out p,out n,out name)&&map.SceneOf(actor)==hadar.Scene&&!WishImmune(actor,"Hunger of Hadar")&&!((actor==0||actor==-1)&&map.IsContained(actor==0));}
 bool HadarBlind(int actor){Vector2Int p;int n;return HadarBody(actor,out p,out n)&&hadar.Fully(p.x,p.y,n,worldRounds);}
 bool HadarBlindAt(int scene,double x,double y,int n)=>scene==hadar.Scene&&hadar.Fully(x,y,n,worldRounds);
 bool HadarCell(int x,int y)=>hadar.Scene==map.Scene&&hadar.Cell(x,y,worldRounds);
 bool InHadar(int actor){Vector2Int p;int n;return HadarBody(actor,out p,out n)&&hadar.Intersects(p.x,p.y,n,worldRounds);}
 bool HadarEndAvailable(int actor)=>InHadar(actor)&&hadar.Available(actor,terrainTurn,false,worldRounds);
 void QueueHadar(int actor,bool start){if(InHadar(actor)&&hadar.Claim(actor,terrainTurn,start,worldRounds))startStatuses.Add(new StartStatus{Actor=actor,Kind=start?10:11,Revision=hadar.Revision});}
 string HadarError(){Vector2Int p;if(!VisionPoint(out p))return "请选择地图内的区域中心整数坐标。";if(map.DistanceToCell(true,p)>150)return "哈达之欲中心超出150尺。";if(map.IsContained(true))return "吞咽内部不能在外部制造区域。";return worldRounds<0||worldRounds>long.MaxValue-10?"世界时间超出范围。":"";}
 void DrawHadarChoices(){visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);hadarCold=GUILayout.SelectionGrid(hadarCold?0:1,new[]{"升环强化寒冷","升环强化强酸"},2,button)==0;GUILayout.Label("150尺内一点，20尺半径球状区域，专注至多1分钟。区域困难地形，任何光照都不能照亮；完全处于其中的生物目盲。回合开始2d6寒冷，无豁免；回合结束敏捷豁免失败2d6强酸，成功无伤。每升环仅所选的一种伤害增加1d6。自身与盟友均受影响，水面和潜水沿用平面球形范围。",small);}
 void CastHadar(Vector2Int p,int caster,int slot,bool cold){if(!hadar.Begin(p.x,p.y,map.SceneOf(0),slot,8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),cold,worldRounds))return;concentrationSpell="哈达之欲";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=hadar.Expires;RefreshHadar();history.Insert(0,"哈达之欲：20尺半径黑暗与困难地形，完全在内目盲；开始回合寒冷，结束回合敏捷失败受强酸。出现与单纯进入不立即伤害。");}
 void RefreshHadar(){if(!hadar.Active(worldRounds)||hadar.Slot>3||hadar.Scene!=0)return;vision.Refresh(worldRounds);foreach(var zone in vision.Zones)if(!zone.Fog&&!zone.Dark&&zone.LightGroup==0&&hadar.DarkOverlap(zone.X,zone.Y,zone.Radius)){EndHadar();if(concentrationSpell=="哈达之欲")EndConcentration("三环黑暗区域被昼明术驱散");return;}}
 IEnumerator ResolveHadar(int actor,long revision,bool cold)
 {
  if(revision!=hadar.Revision||!hadar.Active(worldRounds))yield break;
  Vector2Int p;int n;if(!HadarBody(actor,out p,out n))yield break;
  if(!cold){var failed=new HashSet<int>();yield return RollMappedAbilitySave(actor,0,hadar.Dc,failed,"哈达之欲强酸",1,new Vector2Int(hadar.X,hadar.Y));if(!failed.Contains(actor))yield break;}
  if(revision!=hadar.Revision||!hadar.Active(worldRounds))yield break;
  int count=hadar.Dice(cold),sum=0;var rolls=new int[count];for(int i=0;i<count;i++){rolls[i]=Random.Range(1,7);sum+=rolls[i];}string type=cold?"寒冷":"强酸";
  yield return PresentRoll(6,rolls,"哈达之欲："+count+"d6 = "+sum+" "+type);
  var reduced=new RayDamage();yield return ReduceRayDamage(true,sum,type,"哈达之欲",reduced);
  outcomeDeferDepth++;try{int actual=ApplyMappedAreaDamage(actor,0,reduced.Amount,cold?4:3,"哈达之欲");yield return MaintainConcentration(actor==0?actual:0);RefreshBestialSpirit();ReconcileFallenRescue();}finally{outcomeDeferDepth--;CheckBattleOutcome();}
 }
 void DrawHadarArea(Rect board){Vector2Int p=Vector2Int.zero;bool preview=panel=="spells"&&selectedSpellName=="Hunger of Hadar"&&VisionPoint(out p);for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){if(HadarCell(x,y))Fill(CellRect(board,new Vector2Int(x,y)),hadar.DarkCell(x,y,worldRounds)?new Color(.08f,.01f,.17f,.72f):new Color(.43f,.18f,.59f,.29f));long dx=(long)x-p.x,dy=(long)y-p.y;if(preview&&dx*dx+dy*dy<=16)Fill(CellRect(board,new Vector2Int(x,y)),new Color(.32f,.08f,.48f,.36f));}}
}
