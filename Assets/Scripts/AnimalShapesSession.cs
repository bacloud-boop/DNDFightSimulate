using System;
using System.Collections.Generic;
// Original targets remain linked after voluntary reversion. Form statistics and placement are runtime responsibilities.
public sealed class AnimalShapesSession
{
 public const long Duration=14400;
 public sealed class Target
 {
  public int Actor{get;}public object Identity{get;}public string FirstForm{get;}public int FirstTemporaryHp{get;}
  public string Form{get;internal set;}public bool Transformed{get;internal set;}public bool InitialGrantOffered{get;internal set;}
  public Target(int actor,object identity,string firstForm,int hp){Actor=actor;Identity=identity;FirstForm=firstForm;FirstTemporaryHp=hp;Form=firstForm;Transformed=true;}
 }
 readonly Dictionary<int,Target> targets=new Dictionary<int,Target>();
 public IEnumerable<Target> Targets=>targets.Values;public long Started{get;private set;}=-1;public long Expires{get;private set;}=-1;
 public bool Active(long now)=>targets.Count>0&&now>=Started&&now<Expires;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-Duration;
 public bool Begin(IEnumerable<Target> selected,long now){if(selected==null||!ValidTime(now))return false;var copy=new Dictionary<int,Target>();foreach(var t in selected){if(t==null||t.Identity==null||string.IsNullOrEmpty(t.FirstForm)||t.FirstTemporaryHp<1||copy.ContainsKey(t.Actor))return false;copy.Add(t.Actor,new Target(t.Actor,t.Identity,t.FirstForm,t.FirstTemporaryHp));}if(copy.Count==0)return false;targets.Clear();foreach(var t in copy)targets.Add(t.Key,t.Value);Started=now;Expires=now+Duration;return true;}
 public Target Find(int actor,object identity,long now){Target t;return Active(now)&&identity!=null&&targets.TryGetValue(actor,out t)&&ReferenceEquals(identity,t.Identity)?t:null;}
 public bool TakeInitialGrant(int actor,object identity,long now,out int amount){amount=0;var t=Find(actor,identity,now);if(t==null||t.InitialGrantOffered)return false;t.InitialGrantOffered=true;amount=t.FirstTemporaryHp;return true;}
 public bool Revert(int actor,object identity,long now){var t=Find(actor,identity,now);if(t==null||!t.Transformed)return false;t.Transformed=false;return true;}
 public bool TransformAgain(int actor,object identity,string form,bool willing,long now){var t=Find(actor,identity,now);if(t==null||!willing||string.IsNullOrEmpty(form))return false;t.Form=form;t.Transformed=true;return true;}
 public void Clear(){targets.Clear();Started=Expires=-1;}
}
