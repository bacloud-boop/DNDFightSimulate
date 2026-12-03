using System;
using System.Collections.Generic;
// CR uses eighths, preserving 1/8,1/4,1/2 without floating-point ranking.
public sealed class AnimalShapesLayers
{
 sealed class Cast {public AnimalShapesSession Session;public long Generation,Started,Order;}
 public sealed class Winner
 {
  public AnimalShapesSession Session{get;}public string Form{get;}public int ChallengeEighths{get;}
  internal Winner(AnimalShapesSession session,string form,int cr){Session=session;Form=form;ChallengeEighths=cr;}
 }
 readonly List<Cast> casts=new List<Cast>();readonly Func<string,int> challenge;long nextOrder;
 public AnimalShapesLayers(Func<string,int> challengeEighths){challenge=challengeEighths??throw new ArgumentNullException(nameof(challengeEighths));}
 public bool Register(AnimalShapesSession session,long now){if(session==null||!session.Active(now)||nextOrder==long.MaxValue)return false;foreach(var c in casts)if(c.Session==session&&c.Generation==session.Generation)return false;foreach(var t in session.Targets){int cr=challenge(t.Form);if(cr<0||cr>32)return false;}casts.Add(new Cast{Session=session,Generation=session.Generation,Started=session.Started,Order=++nextOrder});return true;}
 public bool ValidForm(string form){if(string.IsNullOrEmpty(form))return false;int cr=challenge(form);return cr>=0&&cr<=32;}
 // A fresh cast wins equal CR because its original casting time/order is newest, not because of a preview stamp.
 public bool NewCastWouldWin(int actor,object identity,string form,long now){if(identity==null||now<0||!ValidForm(form))return false;var current=Resolve(actor,identity,now);return current==null||challenge(form)>=current.ChallengeEighths;}
 public Winner Resolve(int actor,object identity,long now)=>Select(actor,identity,now,null,null);
 public ShapeChangeLayer Candidate(int actor,object identity,long now){var winner=Resolve(actor,identity,now);if(winner==null)return null;var target=winner.Session.Find(actor,identity,now);return new ShapeChangeLayer(actor,identity,winner.Session,ShapeChangeKind.AnimalShapes,winner.Form,target.AppliedOrder,target.AppliedAt,winner.Session.Expires);}
 public IReadOnlyList<string> PossibleForms(int actor,object identity,long now,AnimalShapesSession projected=null,IReadOnlyList<AnimalShapesSession.Change> changes=null){
  var forms=new List<string>();var seen=new HashSet<string>();
  foreach(var cast in casts){if(cast.Generation!=cast.Session.Generation)continue;var target=cast.Session.Find(actor,identity,now);if(target==null)continue;string form=target.Transformed?target.Form:null;
   if(cast.Session==projected&&changes!=null)foreach(var change in changes)if(change!=null&&change.Actor==actor&&ReferenceEquals(change.Identity,identity)&&change.Willing){form=change.Form;break;}
   if(string.IsNullOrEmpty(form))continue;int cr=challenge(form);if(cr>=0&&cr<=32&&seen.Add(form))forms.Add(form);
  }return forms.AsReadOnly();
 }
 // Used by a whole-batch placement check; this never changes session state, cast age, or grant flags.
 public Winner PreviewChange(AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Change> proposed,int actor,object identity,long now)=>Select(actor,identity,now,session,proposed);
 Winner Select(int actor,object identity,long now,AnimalShapesSession projected,IReadOnlyList<AnimalShapesSession.Change> proposed){
  Cast best=null;string form=null;int bestCr=-1;
  foreach(var c in casts){if(c.Generation!=c.Session.Generation)continue;var target=c.Session.Find(actor,identity,now);if(target==null)continue;string candidate=target.Transformed?target.Form:null;
   if(c.Session==projected&&proposed!=null)foreach(var change in proposed)if(change!=null&&change.Actor==actor&&ReferenceEquals(change.Identity,identity)&&change.Willing){candidate=change.Form;break;}
   if(string.IsNullOrEmpty(candidate))continue;int cr=challenge(candidate);if(cr<0||cr>32)continue;
   if(best==null||cr>bestCr||cr==bestCr&&(c.Started>best.Started||c.Started==best.Started&&c.Order>best.Order)){best=c;form=candidate;bestCr=cr;}
  }
  return best==null?null:new Winner(best.Session,form,bestCr);
 }
 // A suppressed source cannot grant HP. Only the first actually applied form supplies its pool.
 public bool TakeVisibleGrant(AnimalShapesSession source,int actor,object identity,long now,Func<string,int> hitPoints,out int amount){amount=0;var winner=Resolve(actor,identity,now);if(winner==null||winner.Session!=source||hitPoints==null)return false;var target=source.Find(actor,identity,now);if(target==null||target.InitialGrantOffered)return false;return source.TakeInitialGrant(actor,identity,now,winner.Form,hitPoints(winner.Form),out amount);}
 public bool CanRevertAll(int actor,object identity,long now){foreach(var cast in casts){if(cast.Generation!=cast.Session.Generation)continue;var target=cast.Session.Find(actor,identity,now);if(target!=null&&target.Transformed)return true;}return false;}
 public bool RevertAll(int actor,object identity,long now,Func<bool> restorationLegal,Func<bool> spendBonus){
  if(restorationLegal==null||spendBonus==null)return false;var active=new List<AnimalShapesSession>();foreach(var c in casts){if(c.Generation!=c.Session.Generation)continue;var target=c.Session.Find(actor,identity,now);if(target!=null&&target.Transformed)active.Add(c.Session);}
  if(active.Count==0||!restorationLegal()||!spendBonus())return false;foreach(var session in active)session.Revert(actor,identity,now);return true;
 }
 // Ended sessions remain available to their runtime owner for source-specific cleanup.
 public void Forget(AnimalShapesSession session){casts.RemoveAll(c=>c.Session==session);}
 public void Forget(AnimalShapesSession session,long generation){casts.RemoveAll(c=>c.Session==session&&c.Generation==generation);}
 public void Clear(){casts.Clear();nextOrder=0;}
}
