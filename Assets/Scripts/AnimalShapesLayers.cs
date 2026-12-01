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
 public Winner Resolve(int actor,object identity,long now)=>Select(actor,identity,now,null,null);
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
 // Ended sessions remain available to their runtime owner for source-specific cleanup.
 public void Forget(AnimalShapesSession session){casts.RemoveAll(c=>c.Session==session);}
 public void Clear(){casts.Clear();nextOrder=0;}
}
