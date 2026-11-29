using System;
using System.Collections.Generic;
using UnityEngine;
class FearRouteChecks
{
 static void C(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
 static void Main()
 {
  var effect=new FearEffect();C(effect.Begin(0,13),"begin valid one-minute effect");effect.Add(-1);effect.Add(8);C(effect.Active(-1,0)&&effect.Claim(-1,1,true,0)&&!effect.Claim(-1,1,true,0)&&effect.Claim(-1,1,false,0),"flee and end-save claims are independent, each once per turn");effect.Remove(-1);C(!effect.Active(-1,0)&&effect.Active(8,0),"one target saving does not end another");long old=effect.Revision;effect.Begin(1,14);C(effect.Revision!=old&&!effect.Active(8,1),"replacement invalidates old targets");effect.Add(8);C(!effect.Active(8,11)&&!effect.Begin(long.MaxValue-9,14),"exact expiry and overflow guard");
  // Pareto labels at node1: safe/spent5 and risky/spent1. Only the latter
  // can reach the only legal farther endpoint within six movement units.
  Func<int,int,int> cost=(a,b)=>a==0&&b==4?2:a==4&&b==1?3:a==0&&b==1?1:a==1&&b==2?3:int.MaxValue;
  var path=FearRoute.Plan(4,0,6,cost,c=>c==2?10:0,(a,b)=>a==0&&b==1?1:0,c=>c==2);
  C(path.Count==2&&path[0]==1&&path[1]==2,"risk-first search retains shorter risky label that fits budget");
  path=FearRoute.Plan(4,0,10,cost,c=>c==2?10:0,(a,b)=>a==0&&b==1?1:0,c=>c==2);C(path.Count==3&&path[0]==4,"extra budget prefers safer longer route");
  path=FearRoute.Plan(4,0,10,(a,b)=>a==0&&b==1||a==1&&b==2?5:int.MaxValue,c=>c*5,(a,b)=>b==2?1:0,c=>true);C(path.Count==1&&path[0]==1,"safe closer endpoint outranks farther hazardous endpoint, but start is never chosen over all risky escapes");
  path=FearRoute.Plan(4,0,10,(a,b)=>a==0&&b==1||a==1&&b==2?5:int.MaxValue,c=>c*5,(a,b)=>1,c=>c==2);C(path.Count==2,"all dangerous routes still yield least-risk legal outward route");
  path=FearRoute.Plan(4,0,10,(a,b)=>a==0&&b==1||a==1&&b==2?5:int.MaxValue,c=>c==0?10:c==1?5:15,(a,b)=>0,c=>true);C(path.Count==0,"frightened route never temporarily approaches source");
  var map=new BattleMap();map.Place(false,V(3,0));map.Lock();int events=0;map.MovementObserved=(a,b,c,d,e,f)=>events++;int w=map.Size;var start=map.Monster;
  path=FearRoute.Plan(w,3,30,(a,b)=>map.CommandStepCost(-1,V(a%w,a/w),V(b%w,b/w)),c=>BattleMap.BodyDistance(V(c%w,c/w),1,map.Player,1),(a,b)=>b%w>=4?1:0,c=>map.CommandCanEnd(-1,V(c%w,c/w)));
  C(path.Count>0,"real map has escape");foreach(int step in path)C(step%w<4,"real map search avoids hazardous right-hand cells");C(map.Monster==start&&map.MonsterMovementRemaining==30&&events==0,"hypothetical planning never moves, spends or triggers terrain");
  var cone=default(BreathTemplate);C(BreathTemplate.TryCreate(0,0,1,0,1,9,.5,false,out cone,false,30)&&cone.Intersects(6,0,1)&&!cone.Intersects(7,0,1),"actual thirty-foot cone coverage follows cell centers");
  var combat=new CombatState();combat.Aftermath=true;combat.StartMonsterTurn(false);C(combat.TryUseCompelledMonsterAction()&&!combat.MonsterActionAvailable&&!combat.TryUseCompelledMonsterAction(),"aftermath forced Dash spends monster action once");combat.StartMonsterTurn(false);combat.MonsterParalyzed=true;C(!combat.TryUseCompelledMonsterAction()&&combat.MonsterActionAvailable,"incapacitated monster cannot pay forced Dash");
  Console.WriteLine("PASS: Fear effect lifecycle, independent turn claims, Pareto risk/movement routing, unsafe-only escape, monotonic retreat, real map nonmutation, 30ft cone and compelled Dash resources");
 }
}
