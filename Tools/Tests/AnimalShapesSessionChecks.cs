using System;
class AnimalShapesSessionChecks {
 static void C(bool v,string s){if(!v)throw new Exception(s);}
 static void Main(){
  var session=new AnimalShapesSession();var player=new object();var monster=new object();var selected=new[]{new AnimalShapesSession.Target(0,player,"Wolf",11),new AnimalShapesSession.Target(-1,monster,"Cat",2)};
  C(!session.Begin(selected,-1)&&!session.Begin(selected,long.MaxValue-14399)&&session.Begin(selected,0),"time guard and initial cast");int hp;
  C(session.TakeInitialGrant(0,player,0,out hp)&&hp==11&&!session.TakeInitialGrant(0,player,0,out hp),"first form grant only once");C(session.Revert(0,player,1)&&!session.Find(0,player,1).Transformed,"voluntary reversion retains target link");
  C(!session.TransformAgain(0,player,"Bear",false,2)&&!session.Find(0,player,2).Transformed,"unwilling target cannot re-enter");C(session.TransformAgain(0,player,"Bear",true,2)&&session.Find(0,player,2).Transformed&&session.Find(0,player,2).FirstForm=="Wolf"&&session.Expires==14400,"willing re-entry preserves first form and original expiry");C(!session.TakeInitialGrant(0,player,2,out hp),"re-entry never grants a second temp HP pool");
  C(session.Find(-1,monster,2).Transformed&&session.TakeInitialGrant(-1,monster,2,out hp)&&hp==2,"targets independent");C(session.Find(-1,new object(),2)==null,"reused identity rejected");C(!session.Begin(new[]{selected[0],selected[0]},4)&&session.Find(0,player,4).Form=="Bear","invalid batch doesn't mutate current session");C(session.Active(14399)&&!session.Active(14400)&&!session.TransformAgain(0,player,"Wolf",true,14400),"exact24h expiry");
  C(session.Begin(selected,long.MaxValue-14400)&&session.Active(long.MaxValue-1)&&!session.Active(long.MaxValue),"upper clock bound");session.Clear();C(!session.Active(0),"reset clears original target links");
  var policy=new MonsterActionPolicy();C(policy.AnimalFormExit==AnimalFormExitPolicy.KeepForm&&!policy.ShouldExitAnimalForm(true,true,true,true),"default keeps form");C(policy.SetAnimalFormExit(1)&&policy.ShouldExitAnimalForm(true,true,true,true),"configured auto-revert decision");C(!policy.ShouldExitAnimalForm(true,true,false,true)&&!policy.ShouldExitAnimalForm(true,false,true,true)&&!policy.ShouldExitAnimalForm(true,true,true,false),"no bonus, incapacitation or invalid restoration blocks exit");C(policy.Copy().AnimalFormExit==AnimalFormExitPolicy.RevertWhenPossible&&!policy.SetAnimalFormExit(2),"copy retains valid policy");
  Console.WriteLine("PASS: Animal Shapes24h links, willing re-entry, once-only first-form HP, independent identities, atomic validation and copied monster exit policy");
 }
}
