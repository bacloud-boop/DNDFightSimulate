using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 bool DuelCovers(int actor,Func<int,int,int,bool> covers){Vector2Int p;int n;string name;return HealingHandsTarget(actor,out p,out n,out name)&&map.SameScene(0,actor)&&!((actor==0||actor==-1)&&map.IsContained(actor==0))&&covers(p.x,p.y,n);}
 bool DuelGreaseCovers(Vector2Int center,int x,int y,int n){int mask=GreaseLand(center);for(int dy=0;dy<2;dy++)for(int dx=0;dx<2;dx++)if((mask&(1<<(dy*2+dx)))!=0&&BattleMap.Overlap(center+new Vector2Int(dx,dy),1,new Vector2Int(x,y),n))return true;return false;}
 partial void ObserveOtherSpellCircle(Vector2Int center,int spaces,int radius);
 void NoteDuelCircle(Vector2Int center,int spaces,int radius){ObserveOtherSpellCircle(center,spaces,radius);if(!DuelActive)return;foreach(int actor in BreathActors())if(DuelOtherEnemy(actor)&&DuelCovers(actor,(x,y,n)=>BattleMap.BodyDistance(center,spaces,new Vector2Int(x,y),n)<=radius)){EndConcentration("施法者对其他敌人施法");return;}}
 void NoteDuelCast(DirectSpell spell,bool player,int slot){if(!DuelActive)return;foreach(int actor in BreathActors())if(DuelOtherEnemy(actor)&&DuelCastTouches(spell,player,slot,actor)){EndConcentration("施法者对其他敌人施法");return;}}
 bool DuelCastTouches(DirectSpell spell,bool player,int slot,int actor,bool primaryFallback=true){
  string name=spell.Name;Vector2Int center;VisionPoint(out center);BreathTemplate shape;
  if(name=="Burning Hands"||name=="Color Spray"||(name=="Cone of Cold"||name=="Prismatic Spray")||name=="Fear")return PlayerBurningTemplate(out shape,(name=="Cone of Cold"||name=="Prismatic Spray")?60:name=="Fear"?30:15)&&DuelCovers(actor,shape.Intersects);
  if(name=="Incendiary Cloud"||name=="Cloudkill"||name=="Insect Plague")return SurfaceTargets(SelectedSpellPoint()).Contains(actor);
  if(name=="Sunbeam")return PlayerLightningTemplate(out shape,60)&&DuelCovers(actor,shape.Intersects);
  if(name=="Lightning Bolt")return PlayerLightningTemplate(out shape)&&DuelCovers(actor,shape.Intersects);
  if(name=="Conjure Barrage"||name=="Conjure Volley"){bool volley=name=="Conjure Volley";shape=default(BreathTemplate);if(!volley)PlayerBarrageTemplate(out shape);return ConjuredTargets(true,volley,shape,center,volley?volleySelected:barrageSelected).Contains(actor);}
  if(name=="Meteor Swarm")return MeteorTargets(0,meteorPoints).Contains(actor);
  if(name=="Fire Storm")return DuelCovers(actor,(x,y,n)=>FireStormRules.Covers(fireStormBlocks,x,y,n));
  if(name=="Destructive Wave")return destructiveTargets.Contains(actor);
  if(name=="Chain Lightning")return chainFirst==actor||chainSecondary.Contains(actor);
  if(name=="Magic Missile"||name=="Scorching Ray"||name=="Eldritch Blast"){int count=spell.DiceCount(classes.TotalLevel,slot);for(int i=0;i<count;i++)if((missileTargetsPlayer[i]?0:-1)==actor)return true;return false;}
  if(name=="Ice Knife")return actor==(player?0:-1)||DuelCovers(actor,(x,y,n)=>BattleMap.BodyDistance(player?map.Player:map.Monster,player?map.PlayerSpaces:map.MonsterSpaces,new Vector2Int(x,y),n)<=5);
  if(spell.BurstRadius>0)return (!spell.Healing||(actor==-1?burstHealMonster:burstHealSummons.Contains(actor)))&&DuelCovers(actor,(x,y,n)=>BattleMap.BodyDistance(center,1,new Vector2Int(x,y),n)<=spell.BurstRadius);
  if(spell.EmanationRadius>0)return DuelCovers(actor,(x,y,n)=>BattleMap.BodyDistance(map.Player,map.PlayerSpaces,new Vector2Int(x,y),n)<=spell.EmanationRadius);
  if(name=="Thunderwave")return false; // Dedicated targeting UI reports its exact chosen recipients.
  if(name=="Grease")return DuelCovers(actor,(x,y,n)=>DuelGreaseCovers(center,x,y,n));
  if(IsCharmSpell(name))return charmTargets.Contains(actor);
  if(name=="Sanctuary")return sanctuaryTarget==actor;
  if(name=="Friends")return friendsTarget==actor;
  if(name=="Foresight")return foresightTarget==actor;
  if(name=="Compelled Duel")return duelTarget==actor;
  if(name=="Protection from Evil and Good")return evilGoodTarget==actor;
  if(name=="Command")return commandTargets.Contains(actor);
  if(name=="Chromatic Orb")return orbTarget==actor;
  if(name=="Melf’s Acid Arrow")return acidArrowTarget==actor;
  if(name=="Dissonant Whispers")return whispersTarget==actor;
  if(name=="Slow")return slowTargets.Contains(actor);
  if(name=="Weird")return weirdTargets.Contains(actor);
  if(name=="Greater Restoration")return actor==greaterTarget;
  if(name==BestowName)return actor==bestowTarget;
  if(name=="Remove Curse")return actor==curseTarget;
  if(name==ScrySpell)return !scryLocation&&actor==scryActor;
  if(IsOrder(name))return name==MassSuggestion?massListeners.Contains(actor):orderListener==actor;
  if(name=="Befuddlement")return actor==befuddlementTarget;
  if(name=="Phantasmal Killer")return actor==killerChoice;
  if(name=="Starry Wisp")return starryTarget==actor;
  if(name=="Feign Death")return feignTarget==actor;
  if(name=="Heal")return healTarget==actor;
  if(name=="Mass Heal"){string value;int amount;return massHealAllocation.TryGetValue(actor,out value)&&int.TryParse(value,out amount)&&amount>0;}
  if(name=="Power Word Fortify"){int amount;return actor==-1&&int.TryParse(fortifyMonsterInput,out amount)&&amount>0;}
  if(name=="Water Breathing")return actor==-1?waterBreathingMonster:selectedWaterBreathingSummons.Contains(actor);
  if(name=="Water Walk")return waterWalkTargets.Contains(actor);
  if(name=="Freedom of Movement")return freedomTargets.Contains(actor);
  if(name=="Warding Bond")return bondTarget==actor;
  if(name=="Aid"||name=="Mass Healing Word"||name=="Jump"||name=="Blindness/Deafness"||name=="Longstrider")return actor==(player?0:-1)||directBothTargets&&actor==-1;
  // Self effects and object-targeting spells don't designate an enemy creature.
  if(name=="Alter Self"||name=="Arcane Vigor"||name=="Armor of Agathys"||name=="Divine Favor"||name=="False Life"||name=="Fire Shield"||name=="Mirror Image"||name=="Misty Step"||name=="Produce Flame"||name=="See Invisibility"||name=="Shillelagh"||name=="True Strike"||name=="Daylight"||name=="Light"||name=="Continual Flame"||name=="Magic Weapon"||name=="Cordon of Arrows"||name=="Find Steed"||name=="Animate Dead"||name=="Flame Blade")return false;
  return primaryFallback&&actor==(player?0:-1);
 }
}
