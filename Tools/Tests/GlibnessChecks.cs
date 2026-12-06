using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {
 public struct Rect {public Rect(float a,float b,float c,float d){}}
 public static class GUILayout {public static void Label(string s,object style){}public static bool Button(string s,object style)=>false;public static void BeginArea(Rect r){}public static void EndArea(){}}
}
public sealed partial class TrainingGame
{
 long worldRounds;readonly List<string> history=new List<string>();string dice="";object paperTexture,heading,label,button;
 string TransitActorName(int actor)=>actor.ToString();void Surface(Rect rect,object image){}
 static void C(bool ok,string message){if(!ok)throw new Exception(message);}
 void Run(IEnumerator routine,int decision=1,Action beforeChoice=null){var stack=new Stack<IEnumerator>();stack.Push(routine);while(stack.Count>0){var e=stack.Peek();if(!e.MoveNext()){stack.Pop();continue;}if(e.Current is IEnumerator child)stack.Push(child);else {C(glibnessPending,"only the explicit choice should wait");beforeChoice?.Invoke();glibnessDecision=decision;}}}
 public static void Main()
 {
  var g=new TrainingGame();var result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,3,result));C(result.Die==3&&!result.Replaced&&!g.glibnessPending,"inactive spell never prompts or changes checks");
  g.ApplyGlibness(0);C(g.glibness.Active(0,599)&&!g.glibness.Active(0,600)&&!g.glibness.Active(-1,0),"one-hour duration and actor isolation");
  for(int ability=0;ability<5;ability++){result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(ability,1,result));C(!result.Replaced&&result.Die==1,"other five abilities never get a replacement");}
  result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,4,result));C(result.Replaced&&result.Die==15&&!g.glibnessPending&&g.glibnessOriginal=="","native choice replaces only the die and cleans modal state");C(SkillCheckRules.Success(result.Die,7,22)&&!SkillCheckRules.Success(result.Die,7,23),"modifiers still added to 15, ordinary success threshold");
  result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,20,result),2);C(result.Die==20&&!result.Replaced,"player can retain a rolled20 rather than lowering it");
  result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,20,result),1);C(result.Die==15&&result.Replaced,"replacement is a choice, not an automatic minimum floor");
  int selected=SkillCheckRules.SelectDie(2,19,false,true);result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,selected,result));C(result.Die==15,"disadvantage selects its lower die before optional replacement");
  selected=SkillCheckRules.EffectiveDie(1,true,1);result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,selected,result));C(result.Die==15,"Reliable Talent does not prevent choosing15");
  result=new GlibnessCheck();g.Run(g.ChooseGlibnessCheck(5,2,result),1,()=>g.worldRounds=600);C(!result.Replaced&&result.Die==2&&!g.glibnessPending,"effect revalidated at confirmation, no stale choice after expiry");
  g.worldRounds=0;g.ApplyGlibness(-1);C(g.glibness.MagicReportsTruthful(-1,0)&&g.GlibnessStatus(-1).Contains("测谎"),"monster self-cast stores and exposes magic truthful feedback");
  C(!g.glibness.Apply(-1,long.MaxValue)&&g.glibness.Active(-1,0),"overflow cannot corrupt prior effect");C(g.GlibnessError(false)!=""&&g.GlibnessError(true)=="","self-only preflight");
  var pending=g.ChooseGlibnessCheck(5,2,new GlibnessCheck());C(pending.MoveNext()&&g.glibnessPending,"choice active");((IDisposable)pending).Dispose();C(!g.glibnessPending&&g.glibnessOriginal=="","cancelled coroutine clears choice UI");
  g.glibness.Clear();C(!g.glibness.MagicReportsTruthful(0,0)&&!g.glibness.Active(-1,0),"reset removes effects for all actors");
  Console.WriteLine("PASS: native Glibness choice coroutine, preserve/replace20, CHA-only checks, modifiers/DC, disadvantage/Reliable Talent, independent self casts, magic truthful status, expiry/overflow/confirmation/cancellation/reset");
 }
}
