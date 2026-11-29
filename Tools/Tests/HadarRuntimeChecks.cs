using System;
using UnityEngine;
public sealed partial class TrainingGame
{
 sealed class EmptyTerrain {public bool Cell(int x,int y,long now,int scene=0)=>false;public bool FullFootprint(int x,int y,int n,long now)=>false;}
 readonly EmptyTerrain entangle=new EmptyTerrain(),grease=new EmptyTerrain(),spikeGrowth=new EmptyTerrain(),web=new EmptyTerrain(),iceStorm=new EmptyTerrain();
 readonly VisionState vision=new VisionState();readonly System.Collections.Generic.List<int> hadarShownSides=new System.Collections.Generic.List<int>();readonly System.Collections.Generic.List<int[]> hadarShownDice=new System.Collections.Generic.List<int[]>();
 bool SleetLandCell(int x,int y)=>false;void EndConcentration(string reason){EndHadar();concentrationSpell="";}
 static TrainingGame Hadar(int slot=3,bool cold=true){var g=new TrainingGame();g.map.Player=new Vector2Int(0,10);g.InitializeHadar();g.CastHadar(new Vector2Int(3,0),4,slot,cold);return g;}
 public static void CheckHadar()
 {
  var g=Hadar();C(g.hadar.Active(0)&&g.concentrationSpell=="哈达之欲"&&g.startStatuses.Count==0&&g.hadar.Expires==10,"creation establishes one-minute concentration but no immediate damage");
  C(g.InHadar(-1)&&g.HadarBlind(-1),"monster at exact20ft is affected and blinded");g.QueueHadar(-1,true);g.QueueHadar(-1,true);C(g.startStatuses.Count==1,"duplicate start callback claims once per actor/global turn");Run(g,g.DrainGreaseEntries());C(g.combat.Hp==988&&g.hadarShownSides.Count==1&&g.hadarShownSides[0]==6,"start pulse is2d6 cold with no saving throw");
  g.QueueHadar(-1,false);g.QueueHadar(-1,false);Run(g,g.DrainGreaseEntries());C(g.combat.Hp==976&&g.hadarShownSides[1]==20&&g.hadarShownDice[2].Length==2,"end is a separate Dexterity save and2d6 acid even after start pulse");C(!g.HadarEndAvailable(-1),"end ledger prevents duplicate end pulses");
  g=Hadar();UnityEngine.Random.D20=20;g.QueueHadar(-1,false);Run(g,g.DrainGreaseEntries());C(g.combat.Hp==1000&&g.hadarShownSides.Count==1&&g.hadarShownSides[0]==20,"successful end save causes no damage or damage roll");UnityEngine.Random.D20=1;
  foreach(bool cold in new[]{false,true}){g=Hadar(9,cold);g.QueueHadar(-1,true);Run(g,g.DrainGreaseEntries());C(g.hadarShownDice[0].Length==(cold?8:2),"upcast modifies cold only when selected");g.QueueHadar(-1,false);Run(g,g.DrainGreaseEntries());C(g.hadarShownDice[2].Length==(cold?2:8),"upcast modifies acid only when selected");}
  g=Hadar();C(g.FullDifficultTerrain(3,0,2),"whole2x2 footprint in sphere is difficult");g.map.Water.Add(new Vector2Int(3,0));C(g.FullDifficultTerrain(3,0,2),"sphere difficult terrain also covers water");C(!g.FullDifficultTerrain(6,0,2),"partial full-footprint coverage does not surcharge movement");g.map.Monster=new Vector2Int(6,0);g.map.MonsterSpaces=2;C(g.InHadar(-1)&&!g.HadarBlind(-1),"partial coverage triggers damage but not fully-inside blindness");
  g=Hadar();g.map.MonsterAquatic.Submerged=true;g.QueueHadar(-1,true);Run(g,g.DrainGreaseEntries());C(g.combat.Hp==988,"submerged targets receive sphere effects");g.map.MonsterContained=true;C(!g.HadarBlind(-1)&&!g.InHadar(-1),"swallowed body isolated from external sphere");g.map.MonsterContained=false;g.map.MonsterScene=1;C(!g.InHadar(-1),"other-plane body excluded");
  g=Hadar();g.vision.SetLightGroup(4,new[]{new[]{15.0,0.0}},60,120,4,20,0);C(g.vision.Light(15,0,0)==2&&g.vision.Quality(-10,0,40,0,120,0)==2,"neither strong magical light nor darkvision penetrates area");C(g.vision.Quality(-10,0,40,0,0,0,60)==0,"blindsight bypasses darkness within range");C(g.vision.Quality(-10,0,40,0,0,0,0,true)==0&&g.HadarBlindAt(0,3,0,1),"truesight sees through darkness but fully inside remains separately blinded");C(!g.HadarBlindAt(0,8,0,1)&&!g.HadarBlindAt(1,3,0,1),"hypothetical outside position and other scene have no area blindness");
  g=Hadar();g.vision.AddZone(false,15,0,3,0);g.RefreshHadar();C(!g.hadar.Active(0)&&g.concentrationSpell=="","Daylight dispels third-level darkness spell");g=Hadar(4);g.vision.AddZone(false,15,0,3,0);g.RefreshHadar();C(g.hadar.Active(0)&&g.vision.Light(15,0,0)==2,"fourth-level cast survives Daylight and suppresses its illumination inside");
  g=Hadar();g.vision.AddZone(false,15,0,3,0);g.CastHadar(new Vector2Int(3,0),4,3,true);C(!g.hadar.Active(0),"preexisting overlapping Daylight immediately dispels new third-level area");
  g=Hadar();g.combat.DamageResistance=(p,t)=>t==4;g.QueueHadar(-1,true);Run(g,g.DrainGreaseEntries());C(g.combat.Hp==994,"cold uses actual typed resistance pipeline");g.terrainTurn++;g.QueueHadar(-1,true);Run(g,g.DrainGreaseEntries());C(g.combat.Hp==988,"next global turn can trigger anew");
  g=Hadar();g.QueueHadar(-1,true);long revision=g.hadar.Revision;g.CastHadar(new Vector2Int(4,0),4,3,true);Run(g,g.ResolveHadar(-1,revision,true));C(g.combat.Hp==1000,"replacement revision rejects stale queued damage");g.EndHadar();C(g.startStatuses.Count==0,"ending concentration/reset removes both pulse kinds");
  g=Hadar();g.worldRounds=10;C(!g.InHadar(-1)&&!g.HadarBlind(-1)&&!g.FullDifficultTerrain(3,0,1)&&g.vision.Light(15,0,10)==0,"exact expiry removes damage eligibility, blindness, terrain and absolute darkness");
  g=Hadar();g.map.Player=new Vector2Int(3,0);g.combat.ApplyPlayerDamage(9);g.QueueHadar(0,true);g.QueueHadar(-1,true);Run(g,g.DrainGreaseEntries());C(!g.hadar.Active(0)&&g.combat.Hp==1000,"caster knocked out by first chosen pulse ends concentration and cancels later pending pulses");
  C(!new HadarEffect().Begin(0,0,0,3,10,true,long.MaxValue-9)&&!new HadarEffect().Begin(0,0,0,2,10,true,0),"invalid spell level and overflowing duration rejected");
  Console.WriteLine("PASS: production Hunger of Hadar start/end timing, no entry damage, distinct upcast choice, full-footprint blindness/terrain, underwater/planes, light/darkvision/truesight, Daylight level, resistance and concentration cleanup");
 }
}
class HadarChecksMain {static void Main()=>TrainingGame.CheckHadar();}
