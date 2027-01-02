using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityEngine {
 public struct Rect {public Rect(float a,float b,float c,float d){}}
 public struct Color {public Color(float a,float b,float c,float d){}}
}
public sealed partial class TrainingGame
{
 bool HasSolidWalls=>false;
 bool HutHere=>false;
 bool HutTravel(int actor,Vector2Int from,Vector2Int to,int n)=>true;
 bool HutStopsReach(int actor,AntilifeShellEffect.Body from,AntilifeShellEffect.Body to)=>false;
 bool OrbBarrier(int actor,int target)=>false;
 const string SphereName="Otiluke’s Resilient Sphere",KinesisName="Telekinesis",BigbyName="Bigby’s Hand";
 bool WallTouchBlocked(int actor,AntilifeShellEffect.Body target,Vector2Int? origin)=>false;
 bool WallSpellBlocked(int actor,int target,string spell)=>false;
 bool WallAttackBlocked(int actor,int target,CreatureCover.Body? at=null,CreatureCover.Body? source=null)=>false;
 bool MonsterLocatedEnemy(int actor)=>MonsterHostileTo(actor);
 readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();readonly CreatureProfile monsterProfile=new CreatureProfile();readonly RescueCarrier rescueCarrier=new RescueCarrier();
 readonly List<string> history=new List<string>();long worldRounds,concentrationExpiresWorld;int concentrationExpiresRound;string concentrationSpell="";bool MonsterInBeastForm;
 int MonsterAttackReach=>combat.MonsterAttackRange;bool MonsterMeleeAttack=>combat.MonsterAttackIsMelee;
 SummonedUnit FindSummon(int id)=>map.Summons.FirstOrDefault(u=>u.Id==id&&u.Alive);
 IEnumerable<int> BreathActors()=>new[]{0,-1,BattleMap.RescueId}.Concat(map.Summons.Select(u=>u.Id));
 int DivineCreatureType(int id)=>id==0?9:id==-1?(MonsterInBeastForm?1:monsterProfile.TypeIndex):FindSummon(id)?.CreatureType??9;
 bool BanishLiving(int id)=>id==0?!combat.PlayerDead:id==-1?combat.Hp>0:id==BattleMap.RescueId?!rescueCarrier.Dead:FindSummon(id)!=null;
 bool MonsterHostileTo(int id)=>id!=-1;
 SpellMetadata SpellInfo(string name)=>new SpellMetadata{range=name=="Inflict Wounds"||name=="Cure Wounds"?"接触":"60尺"};
 void EndConcentration(string reason){concentrationSpell="";EndAntilifeShell();history.Add(reason);}
 void Fill(Rect r,Color c){}Rect CellRect(Rect r,Vector2Int v)=>r;
 static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
 static AntilifeShellEffect.Body B(double x,double y,int n=1)=>new AntilifeShellEffect.Body(x,y,n);
 static void C(bool ok,string message){if(!ok)throw new Exception(message);}
 static TrainingGame New(int monsterX=8,int monsterY=4,int type=9)
 {
  var g=new TrainingGame();C(g.map.Place(true,V(4,4))&&g.map.Place(false,V(monsterX,monsterY))&&g.map.Lock(),"deploy shell fixture");g.monsterProfile.TryApply(type,2);
  g.InitializeAntilifeShell();g.map.MovementObserved=g.ObserveShellMovement;g.ApplyAntilifeShell();return g;
 }
 public static void Main()
 {
  var e=new AntilifeShellEffect();C(e.Begin(B(4,4),0,0)&&e.Active(599)&&!e.Active(600),"one-hour duration");
  C(e.Crosses(8,4,5,4)&&e.Crosses(5,4,8,4),"both directions through boundary blocked");
  C(!e.Crosses(5,4,5,5)&&!e.Crosses(8,4,8,7),"free movement wholly inside or outside");
  C(e.Crosses(0,4,8,4)&&!e.Crosses(0,6,8,6),"outside-to-outside chord blocked, exact tangent is not passage");
  C(e.CrossesBody(B(8,4,2),B(6,4,2)),"any occupied cell crossing blocks large body");
  C(e.CasterCrosses(B(5,4),new[]{B(7,4)})&&!e.CasterCrosses(B(4,5),new[]{B(9,9)}),"caster movement checked in relative coordinates");
  C(!e.AllowsReach(B(7,4),B(6,4),5)&&e.AllowsReach(B(7,4),B(6,4),5,reachWeapon:true)&&e.AllowsReach(B(7,4),B(6,4),5,ranged:true),"normal reach blocked, Reach and ranged weapons bypass");
  C(e.AllowsReach(B(5,4),B(4,4),5)&&e.AllowsReach(B(7,4),B(8,4),5),"attacks on same side allowed");
  C(!e.Begin(B(4,4),0,long.MaxValue)&&e.Expires==600,"overflow rejected atomically");
  C(AntilifeShellEffect.ExemptType(3)&&AntilifeShellEffect.ExemptType(13)&&!AntilifeShellEffect.ExemptType(9),"only construct/undead exemption");
  var g=New();int budget=g.map.MonsterMovementRemaining;C(!g.map.CanMoveMonsterTo(V(6,4))&&!g.map.MoveMonster(V(6,4))&&g.map.Monster==V(8,4)&&g.map.MonsterMovementRemaining==budget,"native map rejects crossing before movement/resource mutation");
  C(g.map.MoveMonster(V(7,4))&&g.ShellActive,"can approach outermost legal cell");C(!g.map.ForceWindStep(-1,V(6,4)),"forced wind cannot cross shell");
  C(g.map.ForceMoveToward(false,g.map.Player,1,20)==0,"forced pull stops at shell");
  g=New(5);C(g.map.Monster==V(5,4)&&g.ShellActive,"initial overlap allowed without pushing or ending spell");C(g.map.CanMoveMonsterTo(V(5,5))&&!g.map.CanMoveMonsterTo(V(7,4)),"already-inside unit can move within but cannot leave through boundary");C(g.map.ForceMoveAway(false,g.map.Player,1,20)==5&&g.map.Monster==V(6,4),"push from interior stops on last legal boundary cell without collision damage");
  g=New(7,4,3);C(g.map.MoveMonster(V(6,4)),"construct ignores movement barrier");g=New(7,4,13);C(g.map.MoveMonster(V(6,4)),"undead ignores barrier");
  g=New(7);g.combat.UpdateMonsterAttackRange(30);C(!g.MonsterShellAttackAllowed(0)&&g.NearestMonsterShellVictim(g.map.Monster)==-2,"long attack distance alone cannot bypass shell and is filtered before AI payment");
  g.combat.MonsterWeaponReach=true;g.combat.MonsterWeaponIsHeld=true;C(g.MonsterShellAttackAllowed(0)&&g.NearestMonsterShellVictim(g.map.Monster)==0,"explicit held Reach weapon permits legal attack");g.MonsterInBeastForm=true;C(!g.MonsterShellAttackAllowed(0),"natural beast reach never borrows held weapon property");g.MonsterInBeastForm=false;g.combat.MonsterWeaponIsHeld=false;C(!g.MonsterShellAttackAllowed(0),"natural custom weapon does not borrow Reach toggle");g.combat.MonsterAttackIsMelee=false;C(g.MonsterShellAttackAllowed(0),"ranged attacks pass");
  g=New(7);var ally=new SummonedUnit(1,"ally",10,10,30,1,1);C(g.map.AddSummon(ally,V(6,4)),"touch test ally");C(!g.ShellTouchAllowed(-1,1)&&g.ShellSpellError(-1,1,"Inflict Wounds")!=""&&g.ShellSpellError(-1,1,"Fire Bolt")=="","Touch cannot reach through, other spells may pass");
  g=New(5);g.combat.UpdateMonsterAttackRange(20);C(g.MonsterShellAttackAllowed(0,new CreatureCover.Body(1,4,1))&&g.ShellActive,"OA after shell would already collapse is allowed without mutating preview");
  g=New(8);g.combat.UpdateMonsterAttackRange(30);C(!g.MonsterShellAttackAllowed(0,new CreatureCover.Body(2,4,1))&&g.ShellActive,"OA before any shell collapse uses aura at caster's projected position");C(g.MonsterShellAttackAllowed(0,new CreatureCover.Body(6,4,1))&&g.ShellActive,"approaching caster collapses shell before later reaction point");
  g=New(7);C(g.map.CanMoveTo(V(5,4))&&g.ShellActive,"caster preview must not end concentration");C(g.map.MovePlayer(V(5,4))&&!g.ShellActive&&g.concentrationSpell==""&&g.map.Player==V(5,4),"committed caster movement ends shell while allowing movement");
  g=New(7);C(g.map.TeleportPlayer(V(8,4),30)&&g.ShellActive&&g.antilifeShell.Origin.X==8,"teleport does not traverse physical path; aura follows destination");
  g=New(7);budget=g.map.MonsterMovementRemaining;C(!g.map.CanJump(false,V(5,5))&&g.map.MonsterMovementRemaining==budget,"flat-map jump cannot bypass physical shell");g.map.NativeLeapRange=id=>30;g.map.NativeLeapEnvironmentAllowed=id=>true;C(!g.map.CanNativeLeap(-1,V(5,5)),"native leap uses same physical guard");
  g=New();g.map.SetActorScene(-1,1);C(g.ShellMoveAllowed(-1,V(8,4),V(5,4),1),"other plane unaffected");g.map.SetActorScene(-1,0);g.worldRounds=600;C(g.map.CanMoveMonsterTo(V(6,4)),"expiry removes movement barrier");
  g=New();g.combat.KillPlayer();C(g.map.CanMoveMonsterTo(V(6,4)),"caster death immediately ceases blocking");
  g=New(6);g.combat.KillMonster();C(g.map.DeployRescue(V(9,4),1,true)&&g.map.MoveRescue(V(7,4),cost=>true),"rescue outside shell");C(!g.map.CanAttachRescueCorpse(false),"corpse pickup cannot reach through shell even though corpse itself is exempt");
  g=New(8);g.combat.KillMonster();C(g.map.DeployRescue(V(9,4),1,true)&&g.map.CanAttachRescueCorpse(false),"same-side rescue pickup remains available");
  g=New(7);var dropped=new GroundWeaponState(-1);dropped.Drop(6,4,1);C(!g.ShellObjectTouchAllowed(-1,dropped),"ground weapon cannot be reached across shell");g.monsterProfile.TryApply(3,2);C(g.ShellObjectTouchAllowed(-1,dropped),"construct can reach ground weapon through shell");
  g=New();g.EndConcentration("manual end");C(!g.ShellActive&&g.map.CanMoveMonsterTo(V(6,4)),"ending concentration removes guard without discarding config");
  Console.WriteLine("PASS: native Antilife Shell geometry, initial overlap, tangent/chord, multigrid, preflight atomicity, walking/forced movement/jumps, caster movement/teleport, physical Reach versus natural range, Touch/spells, AI selection, scenes/expiry/death/concentration");
 }
}
