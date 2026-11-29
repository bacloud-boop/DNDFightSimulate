using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 Action enthrallDuringRoll;
 static void EC(TrainingGame g,List<int> targets,bool engaged=false){var fighting=g.CaptureEnthrallFighting(targets,engaged);CR(g,g.CastEnthrall(targets,5,fighting));}
 public static void CheckEnthrall()
 {
  var g=Charmer();g.map.Monster=new Vector2Int(12,0);g.charmTrait=true;g.calmEmotions.Begin(0,12);g.calmEmotions.Add(-1,true,null);bool before=g.combat.BattleStarted;var selected=new List<int>{-1,0};var fighting=g.CaptureEnthrallFighting(selected,before);C(g.combat.TryUseMagicAction(),"one action paid");CR(g,g.CastEnthrall(selected,5,fighting));C(g.enthrall.Active(-1,0)&&g.enthrall.Active(0,0)&&g.enthrall.Count==2,"first action snapshot applies independent target effects within sixty feet");C(g.calmRolls.Count==2&&g.calmRolls[0].Length==1&&!g.charmTraitFlags[0],"ordinary Wisdom saves, no Charmed trait advantage and no immunity block");C(!g.CharmedBy(-1,0)&&g.enthrall.Expires==10&&g.concentrationSpell==EnthrallTitle,"not Charmed or Friendly, one minute concentration");
  g.combat.ApplyDamage(3,sourceActor:0);g.worldRounds=9;g.RefreshEnthrall();C(g.enthrall.Active(-1,9),"damage, combat and leaving sight/range do not end attached effect");g.map.Monster=new Vector2Int(18,0);g.visible=false;g.RefreshEnthrall();C(g.enthrall.Active(-1,9),"no maintenance sight or range requirement");g.worldRounds=10;g.RefreshEnthrall();C(g.enthrall.Count==0&&g.concentrationSpell=="","exact expiry ends concentration");
  g=Charmer();EC(g,new List<int>{-1},true);C(g.calmRolls.Count==0&&g.enthrall.Count==0&&g.concentrationSpell=="","already fighting enemy automatically succeeds without consuming dice");
  g=Charmer();g.calmEmotions.Begin(0,12);g.calmEmotions.Add(-1,false,new[]{0});selected=new List<int>{-1};fighting=g.CaptureEnthrallFighting(selected,true);C(!fighting.Contains(-1),"indifferent target not fighting before cast");CR(g,g.CastEnthrall(selected,5,fighting));C(g.enthrall.Active(-1,0)&&!g.CalmIndifferent(-1,0),"old concentration ends but cannot retroactively change snapshotted fighting status");
  g=Charmer();g.monsterProfile.IsHumanoid=false;EC(g,new List<int>{-1});C(g.enthrall.Active(-1,0),"non-Humanoid allowed");g=Charmer();g.visible=false;C(!g.CharmCanSelect(-1,"Enthrall",60),"must see targets");g.visible=true;g.map.Monster=new Vector2Int(13,0);C(!g.CharmCanSelect(-1,"Enthrall",60),"outside range rejected");g.map.Monster=new Vector2Int(6,0);g.map.PlayerScene=1;C(!g.CharmCanSelect(-1,"Enthrall",60),"cannot target other scene");
  g=Charmer();EC(g,new List<int>{-1,0});g.combat.ApplyDamage(1000);g.RefreshEnthrall();C(!g.enthrall.Active(-1,0)&&g.enthrall.Active(0,0),"death removes only affected target; another keeps concentration");g.charms.Add("person",0,0,0);g.EndConcentration("test");C(g.enthrall.Count==0&&g.CharmedBy(0,0),"ending concentration removes Enthrall, preserves unrelated nonconcentration charm");
  g=Charmer();g.enthrallDuringRoll=()=>g.EndConcentration("interrupted");EC(g,new List<int>{-1,0});C(g.enthrall.Count==0&&g.concentrationSpell=="","yielded save cannot re-add effects after concentration interruption");
  Console.WriteLine("PASS: production Enthrall pre-cast combat snapshot, auto successes, ordinary saves, visible sixty-foot targets, no Charmed linkage, independent attachment, damage/range persistence, one-minute cleanup and coroutine interruption");
 }
}
class EnthrallChecksMain {static void Main()=>TrainingGame.CheckEnthrall();}
