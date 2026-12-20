using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityEngine {
 public struct Rect {public Rect(float a,float b,float c,float d){}}
 public static class GUI {public static bool enabled=true;public static void Label(Rect r,string s,object style){}}
 public static class GUILayout {public static void Label(string s,object style){}public static bool Toggle(bool b,string s,object style)=>b;public static bool Button(string s,object style)=>false;public static void BeginArea(Rect r){}public static void EndArea(){}}
}
public sealed partial class TrainingGame
{
    readonly System.Collections.Generic.HashSet<int> dustBodies=new System.Collections.Generic.HashSet<int>();
 bool MonsterLocatedEnemy(int actor)=>MonsterHostileTo(actor);
 bool LocationKnown(int viewer,int target)=>true;
 sealed class Classes {public int ProficiencyBonus=2;}
 sealed class Bestial {public bool Active;public SummonedUnit Unit;}
 readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();readonly Classes classes=new Classes();readonly Bestial bestialSpirit=new Bestial();
 readonly PlayerAttributes attributes=new PlayerAttributes();readonly CreatureProfile monsterProfile=new CreatureProfile();readonly RescueCarrier rescueCarrier=new RescueCarrier();
 readonly AcidArrowResidue acidArrows=new AcidArrowResidue();readonly WeaponInventory carriedWeapons=new WeaponInventory(Weapon.Available.Select(w=>w.Name),Weapon.Available[0].Name);readonly GroundWeaponState monsterGroundWeapon=new GroundWeaponState(-1);
 readonly SensoryAfflictions sensory=new SensoryAfflictions();readonly List<string> history=new List<string>();readonly HashSet<int> saves=new HashSet<int>();readonly Queue<int> orders=new Queue<int>();
 readonly CorpseClock playerCorpse=new CorpseClock(),monsterCorpse=new CorpseClock();
 long worldRounds,concentrationExpiresWorld;int concentrationExpiresRound,directSlotLevel=7,outcomeDeferDepth,saveCount,lastAbility;bool rescueDropMode,IsWildShaped,PlayerPolymorphed,MonsterPolymorphed;string concentrationSpell="",dice="";object small,centered,label,button,heading,paperTexture;
 bool ReplacementPoint(int actor,out Vector2Int cell){cell=Vector2Int.zero;return true;}int SpellAbilityIndex(int caster)=>4;bool CanSeeOwnBody()=>true;bool PlayerSeesMonster=>true;int VisibilityAt(bool p,Vector2Int cell,int n)=>0;
 bool InRadianceStorm(int actor)=>false;
 int MagicalType(int id)=>id==0&&(IsWildShaped||PlayerPolymorphed)||id==-1&&MonsterPolymorphed?1:id==-1?monsterProfile.TypeIndex:FindSummon(id)?.CreatureType??9;
 SummonedUnit FindSummon(int id)=>map.Summons.FirstOrDefault(u=>u.Id==id&&u.Alive);
 bool AcidArrowIsolated(int a,int b)=>AcidArrowResidue.CrossesBoundary(a,b,map.IsContained(true),map.IsContained(false));
 string TransitActorName(int actor)=>actor.ToString();List<int> BreathActors()=>new[]{0,-1,BattleMap.RescueId}.Concat(map.Summons.Select(u=>u.Id)).ToList();
 int PowerWordTargetHp(int actor)=>actor==0?combat.PlayerHp:actor==-1?combat.Hp:actor==BattleMap.RescueId?rescueCarrier.Hp:FindSummon(actor)?.Hp??-1;
 object CurrentAnimalShapeStats(int actor)=>null;
 bool CharmSafeTargets(int source,IEnumerable<int> ids)=>true;bool CharmBlocksHarm(int source,int id)=>false;const string CharmTargetError="charmed";bool MonsterHostileTo(int id)=>id!=-1;
 sealed class SanctuaryPlan {public List<int> Targets;public bool Accepted;public SanctuaryPlan(IEnumerable<int> ids,string text){Targets=new List<int>(ids);}}
 bool sanctuaryAccepted=true;
 IEnumerator CheckSanctuary(int source,SanctuaryPlan plan,Func<int,int,bool> legal,bool automatic=false,bool redirect=true){plan.Accepted=sanctuaryAccepted;yield break;}
 IEnumerator RollMappedAbilitySave(int actor,int source,long dc,HashSet<int> failed,string title,int ability,bool otherPurityCondition=false){saveCount++;lastAbility=ability;if(!saves.Contains(actor))failed.Add(actor);yield break;}
 void Surface(Rect r,object texture){}void ObserveForcedSharedStop(int actor){}
 void ObserveWaterBreathing(){}void SyncTimedBuffs(){divineWord.Expire(worldRounds);}void RefreshConcentration(){}
 void ObserveDeaths(){playerCorpse.Observe(combat.PlayerDead,9,worldRounds);monsterCorpse.Observe(combat.Hp==0,monsterProfile.TypeIndex,worldRounds);rescueCarrier.ObserveLife(worldRounds);}
 void CheckBattleOutcome(){ObserveDeaths();}
 static void C(bool b,string message){if(!b)throw new Exception(message);}
 static void Run(TrainingGame game,IEnumerator routine){var stack=new Stack<IEnumerator>();stack.Push(routine);int steps=0;while(stack.Count>0){if(++steps>10000)throw new Exception("coroutine hung");var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(top.Current is IEnumerator nested)stack.Push(nested);else if(game.divineOrderPending)game.divineOrderChoice=game.orders.Count>0?game.orders.Dequeue():1;}}
 static TrainingGame New(int hp=1000,int type=9,bool native=true){var g=new TrainingGame();g.map.Lock();bool shared;g.map.RestoreSceneBody(-1,0,new Vector2Int(1,0),out shared);g.combat.ApplyDamage(1000-hp);g.monsterProfile.TryApply(type,2);g.monsterProfile.NativeToTraining=native;g.map.PlaneEntryAllowed=(a,p)=>g.divineWord.CanEnter(a,p,g.worldRounds);return g;}
 public static void Main()
 {
  var d=new DivineWordEffects();C(!d.AddConditions(-1,20,0)&&!d.AddConditions(-1,51,0),"death and >50 do not become status branches");
  foreach(int hp in new[]{21,30,31,40,41,50}){d.Clear();C(d.AddConditions(-1,hp,0)&&d.Has(-1,1,0),"inclusive HP thresholds");C(d.Has(-1,0,0)==(hp<=40)&&d.Has(-1,4,0)==(hp<=30),"simultaneous condition masks");long duration=hp<=30?600:hp<=40?100:10;C(d.Has(-1,1,duration-1)&&!d.Has(-1,1,duration),"exact 6-second round expiry");}
  d.Clear();d.AddConditions(-1,21,0);d.AddConditions(-1,31,10);d.AddConditions(0,41,0);C(d.EndCondition(-1,0,10)==2&&!d.Has(-1,0,10)&&d.Has(-1,1,10)&&d.Has(-1,4,10),"restoration clears all blindness sources, keeps deafness/stun");C(d.EndCondition(-1,4,10)==1&&d.Has(-1,1,10),"Power Word Heal stun removal keeps deafness");
  C(DivineWordEffects.PlanarType(2)&&DivineWordEffects.PlanarType(5)&&DivineWordEffects.PlanarType(6)&&DivineWordEffects.PlanarType(7)&&!DivineWordEffects.PlanarType(0),"Divine Word excludes aberrations unlike Banishment");
  C(d.ProhibitReturn(-1,0,3)&&!d.CanEnter(-1,0,14402)&&d.CanEnter(-1,0,14403)&&d.CanEnter(0,0,3)&&d.CanEnter(-1,1,3),"24-hour return ban is actor/plane scoped and expires exactly");C(!d.ProhibitReturn(-1,0,long.MaxValue)&&!d.AddConditions(-1,30,-1),"clock overflow rejected");
  var g=New(30);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.lastAbility==5&&g.saveCount==1&&g.DivineBlind(-1)&&g.DivineDeaf(-1)&&g.DivineStunned(-1)&&g.combat.Hp==30,"production CHA failure applies three conditions without damage");
  g=New(20);g.combat.DeathWardGuard=p=>!p;Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.combat.Hp==20&&!g.DivineStunned(-1),"ward prevents direct death, no replacement HP branch");
  g=New(20);g.saves.Add(-1);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.combat.Hp==20&&!g.monsterCorpse.Dead,"successful save prevents every effect");
  g=New(20);g.sanctuaryAccepted=false;Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.combat.Hp==20&&g.saveCount==0,"failed Sanctuary cancels effects before CHA save");
  g=New(20,7,false);g.orders.Enqueue(1);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.combat.Hp==0&&g.map.SceneOf(-1)==0&&g.monsterCorpse.Dead&&g.divineWord.CanEnter(-1,0,0),"death first keeps corpse and does not impose creature expulsion");
  g=New(20,7,false);g.orders.Enqueue(2);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.combat.Hp==0&&g.map.SceneOf(-1)<0&&g.monsterCorpse.Dead&&!g.map.OnScene(-1)&&!g.divineWord.CanEnter(-1,0,0),"expel first records death/corpse off training plane");C(g.MissingBodyError("Revivify",-1,true)!=""&&g.MissingBodyError("True Resurrection",-1,true)!="","external revival cannot duplicate an off-plane corpse");
  g=New(20,7,false);g.combat.DeathWardGuard=p=>!p;g.orders.Enqueue(1);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.combat.Hp==20&&g.map.SceneOf(-1)<0&&!g.monsterCorpse.Dead,"ward survival still permits subsequent expulsion");
  g=New(100,7,true);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.map.SceneOf(-1)==0&&!g.combat.MonsterDeparted,"already-native fiend stays, HP>50 receives no status");
  g=New(100,7,false);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.map.SceneOf(-1)<0&&g.combat.MonsterDeparted&&g.combat.Hp==100,"otherworldly fiend expelled irrespective of HP");bool co;C(!g.map.RestoreSceneBody(-1,0,new Vector2Int(1,0),out co)&&!g.map.SetActorScene(-1,0)&&g.map.SceneOf(-1)<0,"both map transition APIs enforce return prohibition");g.worldRounds=14400;C(g.map.RestoreSceneBody(-1,0,new Vector2Int(1,0),out co),"return can be placed after restriction expires, no automatic return");
  g=New(21,2,true);g.map.SetActorScene(0,1);g.map.SetActorScene(-1,1);g.map.ViewScene(1);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));C(g.map.SceneOf(-1)==0&&g.DivineStunned(-1)&&!g.divineWord.CanEnter(-1,1,0),"native training-plane celestial returns from demiplane and retains timed status");
  g=New(20,7,false);g.orders.Enqueue(2);Run(g,g.ResolveDivineWord(0,18,new[]{-1,0}));C(g.combat.PlayerDead&&g.combat.Hp==0&&g.map.SceneOf(-1)<0,"caster death does not cancel other targets of same instantaneous spell");
  g=New(100,7,false);C(g.map.BeginContainment(true),"swallowed passenger setup");Run(g,g.ResolveDivineWord(-1,18,new[]{-1}));C(g.map.SceneOf(0)<0&&g.map.SceneOf(-1)<0&&g.combat.PlayerDeparted&&!g.divineWord.CanEnter(-1,0,0)&&g.divineWord.CanEnter(0,0,0),"host carries unselected passenger without applying passenger return ban");
  g=New(100,7,false);C(g.BeginBanishmentTrip(1,4,new[]{new BanishmentEffect.Target(-1,7)},"放逐术",true),"existing planar trip setup");g.map.SetActorScene(0,g.map.SceneOf(-1));g.map.ViewActorScene(0);Run(g,g.ResolveDivineWord(0,18,new[]{-1}));g.EndBanishment();C(g.map.SceneOf(-1)<0&&!g.combat.MonsterBanished&&g.planarHomes.Count==0,"a second expulsion supersedes an older demiplane return and incapacity");
  g=New(100,7,false);g.BeginBanishmentTrip(1,4,new[]{new BanishmentEffect.Target(-1,7)},"放逐斩",false);g.divineWord.ProhibitReturn(-1,0,0);g.EndBanishment();C(g.map.SceneOf(-1)>0&&!g.banishment.Away(-1)&&g.planarHomes.Count==0,"blocked return ends old spell without trapping a permanent Returning entry");
  var spirit=new BestialSpiritRules(2,5);C(!spirit.CreateLandUnit(1).NativeToTraining&&!spirit.CreateWaterUnit(2).NativeToTraining&&!new OtherworldlySteedRules(2,SteedKind.Fey).CreateUnit(3).NativeToTraining,"otherworldly factories supply non-native origin");
  g=New();g.rescueCarrier.Configure(10,2,30,150,0);g.rescueCarrier.Kill();C(g.rescueCarrier.Dead&&g.rescueCarrier.Hp==0&&!g.rescueCarrier.NeedsDeathSave,"rescue direct death skips dying saves");
  g.divineWord.ProhibitReturn(-1,0,0);g.divineWord.Clear();C(g.map.SetActorScene(-1,0),"reset clears planar restrictions");
  Console.WriteLine("PASS: Divine Word native coroutine, all HP boundaries, fixed concurrent conditions, source-scoped cures, CHA/save/Sanctuary, direct death/ward/order/corpse scene, native-plane origin, 24h guarded return, demiplane return, swallowed companion and rescue death");
 }
}
