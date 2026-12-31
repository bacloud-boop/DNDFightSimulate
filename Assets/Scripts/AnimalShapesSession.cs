using System;
using System.Collections.Generic;
// Original targets remain linked after voluntary reversion. Form statistics and placement are runtime responsibilities.
public sealed class AnimalShapesSession
{
 public const long Duration=14400;
 public sealed class Target
 {
  public int Actor{get;}public object Identity{get;}public string InitialForm{get;}public int InitialTemporaryHp{get;}
  public string FirstForm{get;internal set;}="";public int FirstTemporaryHp{get;internal set;}
  public long AppliedOrder{get;internal set;}public long AppliedAt{get;internal set;}
  public string Form{get;internal set;}public bool Transformed{get;internal set;}public bool InitialGrantOffered{get;internal set;}
  public Target(int actor,object identity,string firstForm,int hp){Actor=actor;Identity=identity;InitialForm=firstForm;InitialTemporaryHp=hp;Form=firstForm;Transformed=true;}
 }
 readonly Dictionary<int,Target> targets=new Dictionary<int,Target>();
 public long Generation{get;private set;}
 public IEnumerable<Target> Targets=>targets.Values;public long Started{get;private set;}=-1;public long Expires{get;private set;}=-1;
 public bool Active(long now)=>targets.Count>0&&now>=Started&&now<Expires;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-Duration;
 public bool Begin(IEnumerable<Target> selected,long now){if(selected==null||!ValidTime(now))return false;var copy=new Dictionary<int,Target>();foreach(var t in selected){if(t==null||t.Identity==null||string.IsNullOrEmpty(t.InitialForm)||t.InitialTemporaryHp<1||copy.ContainsKey(t.Actor))return false;copy.Add(t.Actor,new Target(t.Actor,t.Identity,t.InitialForm,t.InitialTemporaryHp));}if(copy.Count==0)return false;long order=ShapeChangeOrder.Next();Generation++;targets.Clear();foreach(var t in copy){t.Value.AppliedOrder=order;t.Value.AppliedAt=now;targets.Add(t.Key,t.Value);}Started=now;Expires=now+Duration;return true;}
 public Target Find(int actor,object identity,long now){Target t;return Active(now)&&identity!=null&&targets.TryGetValue(actor,out t)&&ReferenceEquals(identity,t.Identity)?t:null;}
 public bool TakeInitialGrant(int actor,object identity,long now,out int amount){amount=0;var t=Find(actor,identity,now);return t!=null&&t.Form==t.InitialForm&&TakeInitialGrant(actor,identity,now,t.Form,t.InitialTemporaryHp,out amount);}
 public bool TakeInitialGrant(int actor,object identity,long now,string actualForm,int actualHp,out int amount){amount=0;var t=Find(actor,identity,now);if(t==null||!t.Transformed||t.InitialGrantOffered||actualForm!=t.Form||string.IsNullOrEmpty(actualForm)||actualHp<1)return false;t.InitialGrantOffered=true;t.FirstForm=actualForm;t.FirstTemporaryHp=amount=actualHp;return true;}
 public bool Revert(int actor,object identity,long now){var t=Find(actor,identity,now);if(t==null||!t.Transformed)return false;t.Transformed=false;return true;}
 public bool TransformAgain(int actor,object identity,string form,bool willing,long now){var t=Find(actor,identity,now);if(t==null||!willing||string.IsNullOrEmpty(form)||now<t.AppliedAt)return false;t.AppliedOrder=ShapeChangeOrder.Next();t.AppliedAt=now;t.Form=form;t.Transformed=true;return true;}
 public sealed class Change
 {
  public int Actor{get;}public object Identity{get;}public string Form{get;}public bool Willing{get;}
  public Change(int actor,object identity,string form,bool willing){Actor=actor;Identity=identity;Form=form;Willing=willing;}
 }
 // Placement validation is supplied once for the entire immutable snapshot, never one target at a time.
 public bool BeginBatch(IEnumerable<Target> selected,long now,Func<IReadOnlyList<Target>,bool> placementValid,Func<bool> spendAction){
  if(selected==null||placementValid==null||spendAction==null||!ValidTime(now))return false;
  var snapshot=new List<Target>();var ids=new HashSet<int>();foreach(var t in selected){if(t==null||t.Identity==null||string.IsNullOrEmpty(t.InitialForm)||t.InitialTemporaryHp<1||!ids.Add(t.Actor))return false;snapshot.Add(new Target(t.Actor,t.Identity,t.InitialForm,t.InitialTemporaryHp));}
  if(snapshot.Count==0||!placementValid(snapshot.AsReadOnly())||!spendAction())return false;return Begin(snapshot,now);
 }
 public bool TransformBatch(IEnumerable<Change> changes,long now,Func<IReadOnlyList<Change>,bool> placementValid,Func<bool> spendAction){
  if(!Active(now)||changes==null||placementValid==null||spendAction==null)return false;
  var snapshot=new List<Change>();var entries=new List<Target>();var ids=new HashSet<int>();foreach(var change in changes){if(change==null||!change.Willing||string.IsNullOrEmpty(change.Form)||!ids.Add(change.Actor))return false;var t=Find(change.Actor,change.Identity,now);if(t==null||now<t.AppliedAt)return false;snapshot.Add(new Change(change.Actor,change.Identity,change.Form,true));entries.Add(t);}
  if(snapshot.Count==0||!placementValid(snapshot.AsReadOnly())||!spendAction())return false;
  long order=ShapeChangeOrder.Next();for(int i=0;i<entries.Count;i++){entries[i].AppliedOrder=order;entries[i].AppliedAt=now;entries[i].Form=snapshot[i].Form;entries[i].Transformed=true;}return true;
 }
 internal bool Disconnect(int actor,object identity,long now)=>Find(actor,identity,now)!=null&&targets.Remove(actor);
 public void Clear(){Generation++;targets.Clear();Started=Expires=-1;}
}
