using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly List<bool> charmTraitFlags=new List<bool>();bool charmTrait;int oldHellishEvents;
 bool PlayerSeesMonster=>visible&&!calmBlind;bool CanSeeOwnBody()=>visible&&!calmBlind;
 bool RescueCharmSaveAdvantage(int ability,bool charm)=>charm&&charmTrait;
 void QueueHellishDamage(bool target,int? source,int amount){oldHellishEvents++;}
 static TrainingGame Charmer(){var g=Calm();g.map.Monster=new Vector2Int(6,0);UnityEngine.Random.D20=1;UnityEngine.Random.Dice.Clear();g.InstallCharmProductionDamageHook();return g;}
 public static void CheckCharm()
 {
  var g=Charmer();bool before=g.combat.BattleStarted;C(g.combat.TryUseMagicAction()&&g.combat.BattleStarted&&!before,"casting pays action and starts battle after snapshot");CR(g,g.CastCharm("Charm Person",1,new List<int>{-1},before));C(g.CharmedBy(-1,0)&&g.calmRolls[0].Length==1&&g.charmTraitFlags[0],"first operation charm has no fighting advantage, forwards avoids-Charmed save context");
  g=Charmer();UnityEngine.Random.Dice.Enqueue(1);UnityEngine.Random.Dice.Enqueue(20);CR(g,g.CastCharm("Charm Person",1,new List<int>{-1},true));C(!g.CharmedBy(-1,0)&&g.calmRolls[0].Length==2,"already fighting enemy rolls advantage and succeeds with higher die");
  g=Charmer();g.charmTrait=true;UnityEngine.Random.Dice.Enqueue(1);UnityEngine.Random.Dice.Enqueue(20);CR(g,g.CastCharm("Charm Person",1,new List<int>{-1},false));C(g.calmRolls[0].Length==2&&!g.CharmedBy(-1,0),"species avoidance advantage works even before combat");
  g=Charmer();g.charms.Add("old charm",0,-1,0);CR(g,g.CastCharm("Charm Person",1,new List<int>{-1},true));C(g.charms.Entries.Count==2&&g.calmRolls[0].Length==1,"friendly target with no other fighting allies not treated as hostile solely due past battle start");
  g=Charmer();g.monsterProfile.IsHumanoid=false;C(!g.CharmCanSelect(-1,"Charm Person")&&g.CharmCanSelect(-1,"Charm Monster"),"person rejects non-Humanoid but monster accepts");C(g.CharmLimit("Charm Person",9)==9&&g.CharmLimit("Charm Monster",4)==1&&g.CharmLimit("Charm Monster",9)==6,"correct independent slot limits");g.monsterProfile.IsHumanoid=true;g.visible=false;C(!g.CharmCanSelect(-1,"Charm Person"),"visibility required");g.visible=true;g.map.Monster=new Vector2Int(7,0);C(!g.CharmCanSelect(-1,"Charm Person"),"exact thirty-foot range enforced");
  g=Charmer();g.calmEmotions.Begin(0,12);g.calmEmotions.Add(-1,true,null);CR(g,g.CastCharm("Charm Person",1,new List<int>{-1},false));C(g.charms.Entries.Count==0&&g.calmRolls.Count==0,"immunity prevents new charm without creating dormant future effect");
  g=Charmer();g.charms.Add("person",0,-1,0);g.calmEmotions.Begin(0,12);g.calmEmotions.Add(-1,true,null);C(!g.CharmedBy(-1,0)&&g.charms.Active(-1,0,0),"Calm suppresses existing raw charm without deleting it");g.EndCalmEmotions();C(g.CharmedBy(-1,0)&&!g.MonsterHostileTo(0)&&g.CharmSocialAdvantage(-1),"ending suppression restores friendliness, safe NPC targeting and social advantage");C(!g.CharmSocialAdvantage(0)&&!g.CharmSocialAdvantage(8),"no self-social or blanket skill bonus");
  g=Charmer();g.charms.Add("person",0,-1,0);g.NoteCharmDamage(-1,null,5);g.NoteCharmDamage(-1,-1,5);g.NoteCharmDamage(-1,0,0);C(g.CharmedBy(-1,0),"unknown/environment, enemy/self damage or zero damage do not end caster's charm");g.combat.ApplyDamage(3,sourceActor:0);C(g.combat.Hp==997&&!g.CharmedBy(-1,0)&&g.charms.Knows(-1,0)&&g.oldHellishEvents==1,"actual composed primary damage hook preserves Hellish callback and breaks charm on caster damage");
  g=Charmer();g.charms.Add("person",0,-1,0);g.charms.Add("monster",0,-1,0);g.NoteCharmDamage(-1,8,1);C(!g.CharmedBy(-1,0)&&g.charms.Entries.Count==0,"controlled ally damage ends all independent caster-owned sources on damaged target");
  g=Charmer();g.charms.Add("person",0,0,0);C(!g.CharmSafeCircle(0,new Vector2Int(0,0),1,5)&&g.CharmSafeCircle(0,new Vector2Int(4,0),1,5),"actual area validator rejects new coverage of charmer, allows safe center");C(!g.CharmSafePath(0,new Vector2Int(5,0),new Vector2Int(0,0),1,5)&&!g.CharmSafeTargets(0,new[]{0,-1}),"active swept movement and explicit multishot target list protect charmer");g.map.Contained=true;C(!g.CharmSafeCircle(0,g.map.Player,1,5),"swallowed self-charmer still protected from internal new area damage");g.map.Contained=false;g.combat.ApplyPlayerDamage(3,sourcePlayer:true,sourceActor:0);C(g.combat.PlayerHp==7&&!g.CharmedBy(0,0),"old automatic damage still resolves and breaks self-charm; no blanket damage immunity");
  g=Charmer();g.charms.Add("person",0,-1,0);g.charms.Add("monster",0,0,100);g.worldRounds=600;g.RefreshCharms();C(!g.CharmedBy(-1,0)&&g.CharmedBy(0,0)&&g.charms.Knows(-1,0),"each casting has separate exact one-hour expiry and awareness");g.charms.Clear();C(!g.charms.Knows(-1,0)&&g.charms.Entries.Count==0,"battle reset clears ongoing and remembered simulation state");
  Console.WriteLine("PASS: actual Charm Person/Monster save context and pre-payment engagement, type/range/visibility, species advantage, Calm suppression, source-aware caster/ally break with old callback, social context, new-area rejection vs old damage and independent hour expiry");
 }
}
class CharmChecksMain {static void Main()=>TrainingGame.CheckCharm();}
