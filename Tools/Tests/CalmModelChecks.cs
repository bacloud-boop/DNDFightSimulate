using System;
using System.Collections.Generic;
using UnityEngine;
class CalmModelChecks
{
 static void C(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Main()
 {
  var calm=new CalmEmotionsEffect();C(calm.Begin(0,12),"valid concentration time");calm.Add(-1,false,new[]{0});calm.Add(0,true,null);C(calm.Indifferent(-1,0,0)&&!calm.Indifferent(-1,8,0)&&calm.Immune(0,0),"per-target modes and relation pairs independent");C(!calm.EndIndifference(0)&&calm.EndIndifference(-1)&&calm.Immune(0,0),"damage removal does not remove immunity");long rev=calm.Revision;calm.Clear();C(calm.Revision!=rev&&!calm.Immune(0,0),"concentration clear invalidates state");C(!calm.Begin(long.MaxValue-9,12),"duration overflow rejected");
  var map=new BattleMap();map.Place(false,new Vector2Int(2,0));map.Lock();C(map.AddSummon(new SummonedUnit(8,"other enemy",20,10,30,2,1),new Vector2Int(7,0)),"fixture summon");calm.Begin(0,12);calm.Add(-1,false,new[]{0});map.EnemyEligible=id=>!calm.Indifferent(-1,id,0);C(map.NearestEnemyInReach(true,100)==8,"real nearest-enemy map excludes indifferent player but retains other foe");calm.Add(-1,false,new[]{0,8});C(map.NearestEnemyInReach(true,100)==-1,"real map reports no enemies when all selected");calm.EndIndifference(-1);C(map.NearestEnemyInReach(true,100)==0,"ordinary nearest enemy restores immediately when relation ends");
  var enemies=new List<BreathBody>{new BreathBody(1,5,0,1),new BreathBody(2,0,5,1)};var cone=default(BreathTemplate);int calls=0;C(BreathWeaponRules.Choose(10,0,0,1,enemies,out cone,false,30,true,t=>{calls++;return !t.Intersects(3,0,1);}),"safe cone still finds other enemy");C(calls>0&&!cone.Intersects(3,0,1)&&cone.Intersects(0,5,1),"cone accept predicate blocks indifferent collateral");
  C(BreathWeaponRules.ChooseLine(10,0,0,1,enemies,out cone,100,t=>!t.Intersects(3,0,1))&&!cone.Intersects(3,0,1),"line planner supports same neutral safety filter");C(!BreathWeaponRules.Choose(10,0,0,1,enemies,out cone,false,30,true,t=>false),"no safe cone returns failure for normal attack fallback");
  var foes=new List<FireStormRules.Body>{new FireStormRules.Body(1,6,0,1),new FireStormRules.Body(2,0,6,1)};var plan=FireStormRules.Choose(10,new FireStormRules.Body(-1,0,0,1),foes,(x,y)=>true,b=>!b.Covers(3,0,1));C(plan.Count>0&&FireStormRules.Valid(plan,10,(x,y)=>true),"safe Fire Storm plan remains structurally valid");foreach(var block in plan)C(!block.Covers(3,0,1),"every damaging and connecting block avoids indifferent body");C(FireStormRules.Choose(10,new FireStormRules.Body(-1,0,0,1),foes,(x,y)=>true,b=>false).Count==0,"all forbidden blocks returns no plan");
  var combat=new CombatState();C(combat.TryMonsterDodge()&&!combat.MonsterActionAvailable&&combat.MonsterDodgeActive,"Dodge pays real action");combat.StartMonsterTurn(false);C(!combat.MonsterDodgeActive&&combat.MonsterActionAvailable,"new turn expires Dodge and restores action");combat.TryMonsterDodge();combat.ResetBattle();C(!combat.MonsterDodging,"battle reset clears Dodge");
  Console.WriteLine("PASS: Calm per-target relations, real nearest-enemy filtering, pure cone/line/Fire Storm neutral safety and real Dodge lifecycle");
 }
}
