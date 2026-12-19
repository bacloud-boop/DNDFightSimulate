using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 const string CharmTargetError="魅惑限制：不能攻击魅惑者，或主动将其纳入伤害效果。";
 bool CharmBlocksHarm(int source,int target)=>CharmedBy(source,target);
 bool CharmSafeTargets(int source,IEnumerable<int> targets){foreach(int target in targets)if(CharmBlocksHarm(source,target))return false;return true;}
 bool CharmSafeArea(int source,Func<int,int,int,bool> covers)
 {
  foreach(var entry in charms.Entries)if(entry.Target==source&&CharmedBy(source,entry.Source)&&map.SameScene(source,entry.Source)){Vector2Int p;int n;string name;if(HealingHandsTarget(entry.Source,out p,out n,out name)&&!((entry.Source==0||entry.Source==-1)&&entry.Source!=source&&map.IsContained(entry.Source==0))&&covers(p.x,p.y,n))return false;}return true;
 }
 bool CharmSafeCircle(int source,Vector2Int center,int spaces,int radius)=>CharmSafeArea(source,(x,y,n)=>BattleMap.BodyDistance(center,spaces,new Vector2Int(x,y),n)<=radius);
 bool CharmSafePath(int source,Vector2Int from,Vector2Int to,int areaSpaces,int radius){foreach(var p in BattleMap.MovementAnchors(from,to))if(!CharmSafeCircle(source,p,areaSpaces,radius))return false;return true;}
 string CharmDamageSpellError(DirectSpell spell,bool targetPlayer,int slot=-1)
 {
  // An existing automatic effect never calls this validator. It checks only
  // new casts and explicit subsequent targeting/movement before payment.
  bool affected=false;foreach(var e in charms.Entries)if(e.Target==0&&CharmedBy(0,e.Source)){affected=true;break;}if(!affected||spell.Healing||IsCharmSpell(spell.Name))return "";
  slot=slot<0?directSlotLevel:slot;string name=spell.Name;Vector2Int center;VisionPoint(out center);bool safe=true;BreathTemplate cone;
  if(name=="Burning Hands"||(name=="Cone of Cold"||name=="Prismatic Spray"))safe=!PlayerBurningTemplate(out cone,(name=="Cone of Cold"||name=="Prismatic Spray")?60:15)||CharmSafeArea(0,cone.Intersects);
  else if(name=="Incendiary Cloud"||name=="Cloudkill"||name=="Insect Plague")safe=CharmSafeTargets(0,SurfaceTargets(center));
  else if(name=="Sunbeam")safe=!PlayerLightningTemplate(out cone,60)||CharmSafeTargets(0,BreathTargets(0,cone));
  else if(name=="Lightning Bolt")safe=!PlayerLightningTemplate(out cone)||CharmSafeArea(0,cone.Intersects);
  else if(name=="Conjure Barrage"||name=="Conjure Volley"){bool volley=name=="Conjure Volley";cone=default(BreathTemplate);if(!volley)PlayerBarrageTemplate(out cone);safe=CharmSafeTargets(0,ConjuredTargets(true,volley,cone,center,volley?volleySelected:barrageSelected));}
  else if(name=="Meteor Swarm")safe=CharmSafeTargets(0,MeteorTargets(0,meteorPoints));
  else if(name=="Fire Storm")safe=CharmSafeArea(0,(x,y,n)=>FireStormRules.Covers(fireStormBlocks,x,y,n));
  else if(name=="Ice Knife")safe=CharmSafeCircle(0,targetPlayer?map.Player:map.Monster,targetPlayer?map.PlayerSpaces:map.MonsterSpaces,5);
  else if(name=="Chain Lightning")safe=!CharmBlocksHarm(0,chainFirst)&&CharmSafeTargets(0,chainSecondary);
  else if(name=="Divine Word")safe=CharmSafeTargets(0,divineTargets);
  else if(name=="Destructive Wave")safe=CharmSafeTargets(0,destructiveTargets);
  else if(name=="Hunger of Hadar"||name=="Spike Growth")safe=CharmSafeCircle(0,center,1,20);
  else if(name=="Moonbeam")safe=CharmSafeArea(0,(x,y,n)=>MoonbeamEffect.Covers(center.x,center.y,x,y,n));
  else if(name=="Cloud of Daggers")safe=CharmSafeArea(0,(x,y,n)=>BattleMap.Overlap(center,1,new Vector2Int(x,y),n));
  else if(name=="Conjure Animals")safe=CharmSafeCircle(0,center,2,10);
  else if(name=="Flaming Sphere")safe=CharmSafeCircle(0,center,1,5);
  else if(name=="Weird")safe=CharmSafeTargets(0,weirdTargets);
  else if(spell.BurstRadius>0&&!spell.Healing)safe=CharmSafeCircle(0,center,1,spell.BurstRadius);
  else if(spell.EmanationRadius>0)safe=CharmSafeTargets(0,emanationSelf?new[]{0,-1}:new[]{-1});
  else if(SpiritualWeaponEffect.ValidSpell(name))safe=(!spiritualAttack&&name!=SpiritualWeaponEffect.Sword)||!CharmBlocksHarm(0,spiritualTarget);
  else if(name=="Befuddlement")safe=!CharmBlocksHarm(0,befuddlementTarget);
  else if(name=="Phantasmal Killer")safe=!CharmBlocksHarm(0,killerChoice);
  else if(name=="Starry Wisp")safe=!CharmBlocksHarm(0,starryTarget);
  else if(name=="Magic Missile"||name=="Scorching Ray"||name=="Eldritch Blast"){int count=name=="Magic Missile"?2+slot:name=="Scorching Ray"?1+slot:AcidSplash.DiceCount(classes.TotalLevel);for(int i=0;i<count;i++)if(CharmBlocksHarm(0,missileTargetsPlayer[i]?0:-1))safe=false;}
  else if(name=="Dissonant Whispers")safe=!CharmBlocksHarm(0,whispersTarget);
  else if(name=="Witch Bolt")safe=!CharmBlocksHarm(0,witchTarget);
  else if(name=="Vampiric Touch")safe=!CharmBlocksHarm(0,vampiricTarget);
  else if(name=="Chromatic Orb")safe=!CharmBlocksHarm(0,orbTarget);
  else if(name=="Melf’s Acid Arrow")safe=!CharmBlocksHarm(0,acidArrowTarget);
  else if(spell.Attack||!string.IsNullOrEmpty(spell.DamageType)||name=="Power Word Kill"||name=="Harm"||name=="Finger of Death"||name=="Mind Spike")safe=!CharmBlocksHarm(0,targetPlayer?0:-1);
  return safe?"":CharmTargetError;
 }
}
