using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public sealed partial class TrainingGame
{
 readonly SanctuaryEffects sanctuaryEffects=new SanctuaryEffects();bool sanctuaryChoosing;int sanctuaryDecision;string sanctuaryScope;readonly List<int> sanctuaryOptions=new List<int>();int sanctuarySaveCalls;readonly Queue<int> sanctuaryReplies=new Queue<int>();
 int SpellTargetDistance(int a,int b){Vector2Int p,q;int n,m;return CommandBody(a,out p,out n)&&CommandBody(b,out q,out m)?BattleMap.BodyDistance(p,n,q,m):int.MaxValue;}
 bool MonsterHostileTo(int actor)=>actor!=-1;
 // Saving throw presentation is a boundary here; native mapped saves are covered in -Sanctuary.
 IEnumerator RollMappedAbilitySave(int target,int source,long dc,HashSet<int> failed,string name,int ability){sanctuarySaveCalls++;if(UnityEngine.Random.Range(1,21)<dc)failed.Add(target);yield break;}
 static void RunWardOrb(TrainingGame g,IEnumerator routine){var stack=new Stack<IEnumerator>();stack.Push(routine);int ticks=0;while(stack.Count>0){if(++ticks>10000)throw new Exception("orb ward stalled");var e=stack.Peek();if(!e.MoveNext()){stack.Pop();continue;}if(g.orbBouncePending){g.orbToEnvironment=g.orbDecisions.Count==0;if(!g.orbToEnvironment){g.orbBounceTarget=g.orbDecisions.Dequeue();C(g.orbBounceOptions.Contains(g.orbBounceTarget),"bounce target must be offered");}g.orbBounceReady=true;}
 if(g.sanctuaryChoosing){C(g.sanctuaryReplies.Count>0,"unexpected ward retarget modal");int id=g.sanctuaryReplies.Dequeue();g.sanctuaryDecision=id==int.MaxValue?0:g.sanctuaryOptions.IndexOf(id)+1;C(g.sanctuaryDecision>0||id==int.MaxValue,"retarget must be offered");}if(e.Current is IEnumerator)stack.Push((IEnumerator)e.Current);}}
 public static void CheckSanctuaryOrb(){
  var g=OrbGame();g.map.SceneSummons.Add(new Unit{Id=7,X=6,Y=0});g.sanctuaryEffects.Add(7,7,30,0);g.orbDecisions.Enqueue(7);g.sanctuaryReplies.Enqueue(int.MaxValue);RunWardOrb(g,g.ResolveChromaticOrb(1,1,-1,3));C(g.damage==24&&g.hitTargets.SequenceEqual(new[]{-1})&&g.sanctuarySaveCalls==1&&!g.sanctuaryChoosing&&!g.orbBouncePending&&g.outcomeDeferDepth==0,"later protected bounce failure preserves first damage and ends remaining chain, modal cleanup");
  g=OrbGame();g.map.SceneSummons.Add(new Unit{Id=7,X=6,Y=0});g.sanctuaryEffects.Add(7,7,30,0);g.orbDecisions.Enqueue(7);g.sanctuaryReplies.Enqueue(0);RunWardOrb(g,g.ResolveChromaticOrb(1,1,-1,3));C(g.damage==48&&g.hitTargets.SequenceEqual(new[]{-1,0})&&g.sanctuarySaveCalls==1,"failed late bounce redirects to legal actor0, never damages protected target");
  g=OrbGame();g.sanctuaryEffects.Add(-1,7,30,0);g.sanctuaryReplies.Enqueue(int.MaxValue);RunWardOrb(g,g.ResolveChromaticOrb(1,1,-1,3));C(g.damage==0&&g.hitTargets.Count==0&&g.sanctuarySaveCalls==1,"initial protected target rejected before any orb hit or damage");
  g=OrbGame();g.sanctuaryEffects.Add(-1,7,1,0);RunWardOrb(g,g.ResolveChromaticOrb(1,1,-1,3));C(g.damage==24&&g.sanctuarySaveCalls==1,"initial protected target passes once, no duplicate check inside shared attack helper");
  Console.WriteLine("PASS: actual Chromatic Orb + actual Sanctuary preflight preserve prior damage on late cancellation, valid late retarget, no protected hit, initial whole-cast rejection and single save per impact");
 }
}
class SanctuaryOrbChecksMain {static void Main(){TrainingGame.CheckChromaticOrb();TrainingGame.CheckSanctuaryOrb();}}
