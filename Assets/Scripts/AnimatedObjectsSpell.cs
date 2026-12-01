using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 const string AnimatedTitle="活化物件";
 sealed class AnimationPlan {public int Object;public Vector2Int Cell;public AnimatedObjectRules Rules;public SummonedUnit Unit;}
 sealed class AnimatedEquipment {public EquipmentObjectRecord Item;public AnimatedObjectRules Rules;public SummonedUnit Unit;public GroundWeaponState Ground;}
 readonly Dictionary<int,AnimatedEquipment> animatedObjects=new Dictionary<int,AnimatedEquipment>();
 readonly Dictionary<int,Vector2Int> animationChoices=new Dictionary<int,Vector2Int>();
 int animationSelected;string animationColumn="1",animationRow="1";
 AnimatedEquipment Animated(SummonedUnit u){AnimatedEquipment a;return u!=null&&animatedObjects.TryGetValue(u.Id,out a)?a:null;}
 GroundWeaponState AnimationGround(EquipmentObjectRecord item){if(item==null||item.Kind!=EquipmentObjectKind.Weapon)return null;if(item.Follower.HasValue){UndeadFollower f;if(undeadFollowers.TryGetValue(item.Follower.Value,out f))foreach(var i in f.Items)if(i.Object==item)return i.Ground;return null;}return item.Owner==0?carriedWeapons.Find(item.InventoryKey)?.Ground:item.Owner==-1?monsterGroundWeapon:null;}
 bool AnimationObjectReady(EquipmentObjectRecord item){EquipmentPose pose;var ground=AnimationGround(item);return item!=null&&!item.Destroyed&&!item.AnimatedActor.HasValue&&!WeaponObjectMagical(item.Id)&&ground!=null&&ground.Dropped&&!ground.Unavailable&&!ground.ContainedBy.HasValue&&EquipmentObjectPose(item,out pose)&&pose.Scene==map.SceneOf(0)&&!pose.Hidden&&!pose.Melded&&!pose.Carrier.HasValue&&!item.Covered&&HeatDistance(pose)<=120&&EffectiveObjectSize(item,pose)<=4&&VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,pose.X/5,pose.Y/5,1)<2;}
 bool AnimationPlans(int caster,int slot,out List<AnimationPlan> plans,out string error){plans=new List<AnimationPlan>();error="";SyncEquipmentObjects();int mod=AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),used=0;
  if(map.IsContained(true)){error="吞咽内部不能活化外部物件。";return false;}
  if(slot<5||slot>9||worldRounds<0||worldRounds>long.MaxValue-10||animationChoices.Count==0||nextSummonId>int.MaxValue-animationChoices.Count){error="请选择物件，检查五至九环、世界时间和单位编号。";return false;}
  foreach(var choice in animationChoices){var item=equipmentObjects.Find(choice.Key);EquipmentPose pose;if(!AnimationObjectReady(item)||!EquipmentObjectPose(item,out pose)){error="所选物件必须可见、非魔法、未穿戴或携带、未毁坏，且在120尺内。";return false;}int size=EffectiveObjectSize(item,pose);var rules=new AnimatedObjectRules(size,slot,classes.ProficiencyBonus+mod,mod);var u=rules.Create(nextSummonId+plans.Count,item.Name);used+=rules.Cost;
   if(!AnimatedObjectRules.Overlaps(pose.X/5,pose.Y/5,u.Spaces,choice.Value.x,choice.Value.y)||!map.CanAddSummon(u,choice.Value)){error="活化占地必须与原物件重叠，且完整落位合法、不阻挡形态恢复。";return false;}foreach(var p in plans)if(BattleMap.Overlap(p.Cell,p.Unit.Spaces,choice.Value,u.Spaces)){error="所选活化物件之间不能重叠。";return false;}plans.Add(new AnimationPlan{Object=item.Id,Cell=choice.Value,Rules=rules,Unit=u});}
  if(used>mod){error="物件额度超出施法属性调整值："+used+" / "+mod+"；中型及以下1、大型2、巨型3。";return false;}
  if(!map.CanAddSummonGroup(plans.ConvertAll(p=>p.Unit),plans.ConvertAll(p=>p.Cell))){error="这些落位合并后会阻挡形态恢复。";return false;}return true;
 }
 string AnimateObjectsError(int caster,int slot){List<AnimationPlan> p;string error;AnimationPlans(caster,slot,out p,out error);return error;}
 void DrawAnimateObjectsChoices(){SyncEquipmentObjects();GUILayout.Label("120尺内非魔法、未穿戴／携带的物件；当前可用实体为落地武器。物件额度＝施法属性调整值，中型以下1／大型2／巨型3，超巨型不合法。选择重叠的合法落位，无合法落位不消耗动作。",small);
  foreach(var item in equipmentObjects.Objects)if(AnimationObjectReady(item)&&GUILayout.Button((animationSelected==item.Id?"✓ ":"")+item.Name+(animationChoices.ContainsKey(item.Id)?" · 已选择":""),button)){animationSelected=item.Id;Vector2Int p;if(animationChoices.TryGetValue(item.Id,out p)){animationColumn=(p.x+1).ToString();animationRow=(p.y+1).ToString();}}
  animationColumn=IntegerField(animationColumn,false);animationRow=IntegerField(animationRow,false);int x,y;if(GUILayout.Button("添加／更新所选物件落位",button)&&int.TryParse(animationColumn,out x)&&int.TryParse(animationRow,out y))animationChoices[animationSelected]=new Vector2Int(x-1,y-1);
  foreach(var key in new List<int>(animationChoices.Keys))if(GUILayout.Button("移除："+(equipmentObjects.Find(key)?.Name??"已失效物件")+" @ "+(animationChoices[key].x+1)+","+(animationChoices[key].y+1),button))animationChoices.Remove(key);
  GUILayout.Label("专注1分钟。活化物件AC15、速度30尺、盲视30尺；中型以下HP10、大型20、巨型40。附赠动作可精神命令500尺内一组物件，旧指令保留；未下令时闪避避险。",small);
 }
 void CastAnimateObjects(int caster,int slot){List<AnimationPlan> plans;string error;if(!AnimationPlans(caster,slot,out plans,out error)){history.Insert(0,"活化物件未能完成："+error);return;}EndConcentration("开始活化物件专注");
  foreach(var p in plans){var item=equipmentObjects.Find(p.Object);var a=new AnimatedEquipment{Item=item,Rules=p.Rules,Unit=p.Unit,Ground=AnimationGround(item)};animatedObjects.Add(p.Unit.Id,a);item.AnimatedActor=p.Unit.Id;a.Ground.Unavailable=true;p.Unit.Aquatic.TrySetSubmerged(a.Ground.Submerged,map.WaterCells(p.Cell,p.Unit.Spaces),p.Unit.Spaces*p.Unit.Spaces);if(!map.AddSummon(p.Unit,p.Cell))throw new InvalidOperationException("Validated animation placement failed");p.Unit.DamageApplied+=packet=>OnAnimatedDamage(a);nextSummonId++;}
  concentrationSpell=AnimatedTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;history.Insert(0,"活化物件："+plans.Count+"件，尚无精神指令；原物件HP保留，0HP复原并结算溢出伤害。");
 }
 void DrawAnimationPreview(Rect board){if(panel!="spells"||selectedSpellName!="Animate Objects")return;foreach(var choice in animationChoices){EquipmentPose pose;var item=equipmentObjects.Find(choice.Key);if(item==null||!EquipmentObjectPose(item,out pose))continue;int spaces=CreatureProfile.SpacesForSize(EffectiveObjectSize(item,pose));Fill(BodyRect(board,choice.Value,spaces),new Color(.7f,.5f,.1f,.35f));}}
}
