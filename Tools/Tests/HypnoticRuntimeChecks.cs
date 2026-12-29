using System;
using System.Collections.Generic;
using UnityEngine;
public static class BestialSpiritRules {public const int Darkvision=60;}
public sealed partial class TrainingGame
{
    bool Sequestered(int actor)=>false;
    object NativePlant(Unit unit)=>null;
    int SpiritBlindsight(Unit unit)=>unit!=null&&Animated(unit)!=null?30:0;
    bool HasDevilSight(Unit unit)=>false;
 bool ActorStunned(int actor)=>false;
 sealed class AnimationStub{}AnimationStub Animated(Unit u)=>null;bool IsSteed(Unit u)=>false;bool ActorDiving(int actor)=>false;bool ActorOtherBlinded(int actor)=>calmBlind;
 readonly HadarEffect hadar=new HadarEffect();readonly SleetStormEffect sleetStorm=new SleetStormEffect();bool cloudBlocked,freedom,shapeEnded;
 bool StinkingBlocksActor(int actor,double a,double b,double x,double y)=>cloudBlocked;bool MovementFreedom(int actor)=>freedom;bool Laughing(int actor)=>false;
 void RefreshWildShape(){if(Hypnotized(0))shapeEnded=true;}
 void RefreshConcentration(){if(combat.ConditionIncapacitated(true)||worldRounds>=concentrationExpiresWorld)EndConcentration("test host existing concentration rule");}
 void SyncTimedBuffs(){combat.MonsterSpeedTransform=s=>HypnoticSpeedZero(-1)?0:s;}
 void DrawHypnoticWakeChoices(int actor){}
 bool HypnoticWakerReady(int actor)=>actor==0&&combat.PlayerHp>0&&!combat.ConditionIncapacitated(true)&&(combat.Aftermath?combat.AftermathActionAvailable:combat.ActionAvailable);
 bool HealingHandsCanTouch(int actor,int target){Vector2Int a,b;int n,m;string name;return HealingHandsTarget(actor,out a,out n,out name)&&HealingHandsTarget(target,out b,out m,out name)&&BattleMap.BodyDistance(a,n,b,m)<=5;}
 sealed partial class Rescue{public bool UseAction()=>true;}
 sealed partial class Unit{public bool TryUseAction()=>true;}
 static TrainingGame Hypno(){var g=Charmer();g.InstallHypnoticProductionConditionHooks();g.map.Monster=new Vector2Int(3,0);return g;}
 public static void CheckHypnotic(){var g=Hypno();CR(g,g.CastHypnotic(new Vector2Int(3,0),1));C(g.Hypnotized(-1)&&g.CharmedBy(-1,0)&&!g.CharmFriendly(-1,0),"actual cast creates Charmed pattern without Friendly");C(!g.combat.MonsterCanAct&&!g.combat.MonsterReactionAvailable&&g.combat.MonsterSpeed==0&&!g.combat.MonsterProne,"actual incap/prone hook blocks actions/reaction and speed without Prone");C(g.charmTraitFlags[0]&&g.concentrationExpiresWorld==10,"avoids-Charmed save context and one-minute duration");g.worldRounds=1;g.map.Units.Add(new Unit{Id=8,X=4,Y=0});g.RefreshHypnotic();C(!g.Hypnotized(8)&&g.calmRolls.Count==1,"later arrivals never roll or gain effect");g.NoteCharmDamage(-1,null,0);C(g.Hypnotized(-1),"zero damage does not wake");g.charms.Add("old person",0,-1,0);g.combat.GrantMonsterTemporaryHp(5);g.combat.ApplyDamage(2,sourcePlayer:null);C(!g.Hypnotized(-1)&&g.combat.Hp==1000&&g.combat.MonsterTemporaryHp==3&&g.CharmFriendly(-1,0)&&!g.charms.Knows(-1,0),"environment tempHP-only damage wakes pattern, preserves unrelated charm and does not grant awareness");
 g=Hypno();g.charmTrait=true;UnityEngine.Random.Dice.Enqueue(1);UnityEngine.Random.Dice.Enqueue(20);CR(g,g.CastHypnotic(new Vector2Int(3,0),1));C(!g.Hypnotized(-1)&&g.calmRolls[0].Length==2&&g.concentrationSpell=="","species charm advantage, successful save, empty spell ends");
 g=Hypno();g.map.Monster=new Vector2Int(9,9);g.map.Units.Add(new Unit{Id=8,X=4,Y=0,CharmImmune=true});CR(g,g.CastHypnotic(new Vector2Int(3,0),1));C(!g.Hypnotized(8)&&g.calmRolls.Count==0,"construct charm immunity blocks whole linked effect without independent Incap");
 g=Hypno();g.map.Monster=new Vector2Int(1,0);C(g.combat.TryUseMagicAction(),"caller pays magic action");CR(g,g.CastHypnotic(new Vector2Int(1,0),1));C(!g.CanWakeHypnotic(0,-1),"spent action cannot also shake");g.combat.EndRound();C(g.CanWakeHypnotic(0,-1),"adjacent conscious helper can shake next turn");g.charms.Add("other charm",0,-1,0);g.WakeHypnotic(0,-1);C(!g.Hypnotized(-1)&&g.CharmedBy(-1,0)&&!g.combat.ActionAvailable,"actual wake method consumes one native action and preserves other states");
 g=Hypno();g.charms.Add(HypnoticTitle,-1,0,0,10,false,false,true);g.freedom=true;C(g.Hypnotized(0)&&!g.HypnoticSpeedZero(0)&&!g.combat.PlayerCanAct&&!g.combat.PlayerProne&&!g.CanWakeHypnotic(0,0),"Freedom negates magical zero speed, not Incap; no self wake or Prone");g.freedom=false;C(g.HypnoticSpeedZero(0),"normal linked speed zero restores when protection ends");
 g=Hypno();g.charms.Add(HypnoticTitle,0,-1,0,10,false,false,true);g.concentrationSpell=HypnoticTitle;g.calmEmotions.Begin(0,12);g.calmEmotions.Add(-1,true,null);g.RefreshHypnotic();C(!g.Hypnotized(-1)&&g.charms.Pattern(-1,0)&&g.concentrationSpell==HypnoticTitle,"immunity suppresses linked status without deleting duration or concentration");g.EndCalmEmotions();C(g.Hypnotized(-1),"effect returns when suppression ends first");g.worldRounds=10;g.RefreshCharms();C(!g.Hypnotized(-1)&&g.concentrationSpell=="","expiry ends own pattern source");
 g=Hypno();g.map.Player=g.map.Monster;g.map.Contained=true;g.calmBlind=true;C(g.HypnoticTargets(new Vector2Int(3,0),true).Count==0,"internal pattern invisible under seeded blinded vision");g.calmBlind=false;var seen=g.HypnoticTargets(new Vector2Int(3,0),true);C(seen.Count==1&&seen[0]==0,"internal visibility seeded available: only swallowed creature, not host/outside");
 g=Hypno();CR(g,g.CastHypnotic(new Vector2Int(0,0),1));C(g.shapeEnded&&!g.Hypnotized(0)&&!g.Hypnotized(-1)&&g.concentrationSpell=="","caster self Incap triggers form-loss hook before concentration ends and clears the spell");
 g=Hypno();g.map.Units.Add(new Unit{Id=8,X=4,Y=0});g.map.Monster=new Vector2Int(9,9);g.vision.BaseLight=2;C(g.HypnoticTargets(new Vector2Int(3,0),false).Contains(8),"unit darkvision sees pattern in darkness");g.cloudBlocked=true;C(!g.HypnoticTargets(new Vector2Int(3,0),false).Contains(8),"heavy cloud blocks unit pattern visibility");
 Console.WriteLine("PASS: actual Hypnotic casting, Charmed save traits/immunity, incap vs Prone, damage and wake actions, per-victim removal, Freedom/Calm, exact expiry, internal target isolation, self concentration ordering and unit vision");}
}
class HypnoticChecksMain {static void Main()=>TrainingGame.CheckHypnotic();}
