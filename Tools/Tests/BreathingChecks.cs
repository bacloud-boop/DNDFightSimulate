using System;
class BreathingChecks
{
 static void Check(bool v,string m){if(!v)throw new Exception(m);}
 static void Main(){
  CheckFixedBodyTiming();
  Check(BreathingState.HoldRounds(3)==5&&BreathingState.HoldRounds(10)==10&&BreathingState.HoldRounds(16)==40,"constitution modifier floors and minimum thirty seconds");
  var b=new BreathingState();b.Observe(false,0,16);b.Observe(false,20,16);
  Check(b.BreathEndsAt==40&&!b.EndTurn(1,39),"observing exposure does not refill breath");
  Check(b.EndTurn(2,40)&&b.SuffocationExhaustion==1&&!b.EndTurn(2,40),"one level at own turn end, no repeated same turn increment");
  Check(b.D20Penalty==-2&&b.SpeedPenalty==5,"2024 exhaustion penalties");
  b.Observe(true,41,16);Check(b.SuffocationExhaustion==0&&b.CanBreathe,"breathing removes suffocation exhaustion");
  b.Observe(false,42,16,true);Check(b.BreathEndsAt==42,"choking bypasses holding breath");
  for(int i=0;i<6;i++)b.EndTurn(3+i,42+i);
  Check(b.Fatal&&b.SuffocationExhaustion==6,"six levels are fatal");
  b.Observe(true,50,16);Check(b.Fatal,"fresh air cannot revive a dead creature");
  b.Reset();Check(!b.Fatal&&b.CanBreathe&&b.SuffocationExhaustion==0,"battle reset clears breath state");
  var protectedBreath=new BreathingState();var ward=new DeathWardEffect();ward.Cast(true,0);protectedBreath.Observe(false,0,10,true);
  int calls=0;Func<bool> guard=()=>{calls++;return ward.Consume(true,6);};
  for(int i=0;i<5;i++)protectedBreath.EndTurn(i,i,guard);
  Check(calls==0&&ward.Active(true,5),"ward untouched by nonfatal exhaustion");
  Check(!protectedBreath.EndTurn(5,5,guard)&&!protectedBreath.Fatal&&protectedBreath.SuffocationExhaustion==5&&!ward.Active(true,6),"ward negates sixth level and is consumed");
  Check(!protectedBreath.EndTurn(5,5,guard)&&calls==1,"same turn cannot retrigger or kill after ward protection");
  Check(protectedBreath.EndTurn(6,6,guard)&&protectedBreath.Fatal,"continued suffocation on next turn kills without ward");
  protectedBreath.Reset();protectedBreath.Observe(false,0,10,true);for(int i=0;i<5;i++)protectedBreath.EndTurn(i,i);
  protectedBreath.Observe(true,6,10);Check(!protectedBreath.EndTurn(6,6,guard)&&protectedBreath.SuffocationExhaustion==0,"regaining breath before next turn prevents further suffocation");
  var immune=new BreathingState{ExhaustionImmune=true};immune.Observe(false,0,10,true);
  Check(!immune.EndTurn(1,0,()=>{throw new Exception("immune creature must not consume ward");})&&immune.SuffocationExhaustion==0,"immunity prevents suffocation exhaustion");
  immune.ExhaustionImmune=false;for(int i=2;i<=6;i++)immune.EndTurn(i,i);
  Check(immune.SuffocationExhaustion==5,"ordinary suffocation resumes after immunity ends");immune.ExhaustionImmune=true;
  Check(immune.D20Penalty==0&&immune.SpeedPenalty==0&&!immune.EndTurn(7,7)&&immune.SuffocationExhaustion==5,"immunity suppresses existing penalties without deleting stored exhaustion");
  immune.ExhaustionImmune=false;Check(immune.D20Penalty==-10&&immune.EndTurn(8,8)&&immune.Fatal,"ending immunity restores penalties and fatal increase");
  immune.ExhaustionImmune=true;Check(immune.ReconcileRevival(false)&&!immune.Fatal&&immune.SuffocationExhaustion==6,"revival with immunity retains but suppresses fatal exhaustion");
  immune.Observe(true,9,10);immune.ExhaustionImmune=false;Check(!immune.Fatal&&immune.SuffocationExhaustion==0,"breathing after revival clears exhaustion without causing a later false death");
  Console.WriteLine("PASS: breath duration, choking, own-turn suffocation, recovery and irreversible death");
 }
 static void CheckFixedBodyTiming(){
  Check(BeastBreathRules.FixedRounds("Killer Whale")==300&&BeastBreathRules.FixedRounds("Crocodile")==600&&BeastBreathRules.FixedRounds("Hippopotamus")==100&&!BeastBreathRules.FixedRounds("Frog").HasValue,"fixed trait durations are six-second rounds, not underwater respiration");
  var b=new BreathingState();b.Observe(false,10,10);Check(b.BreathStartedAt==10&&b.BreathEndsAt==20,"native breath starts once");
  b.Observe(false,15,13,fixedHoldRounds:600);Check(b.BreathStartedAt==10&&b.BreathEndsAt==610,"longer beast duration keeps five elapsed rounds instead of refilling from now");
  b.Observe(false,16,13,fixedHoldRounds:600);Check(b.BreathEndsAt==610,"same-body repeated observations cannot refresh deadline");
  b.Observe(false,25,17,fixedHoldRounds:100);Check(b.BreathEndsAt==110,"switching fixed durations also retains original breath start");
  b.Observe(false,26,10);Check(b.BreathEndsAt==20&&b.SuffocationExhaustion==0,"shorter original body may exhaust hold immediately but does not apply out-of-turn exhaustion");
  b.Observe(false,27,13,fixedHoldRounds:600);Check(b.BreathEndsAt==20&&b.EndTurn(1,27)&&b.SuffocationExhaustion==1,"switching back cannot restart expired breath before or after first suffocation level");
  b.Observe(false,28,13,fixedHoldRounds:600);Check(b.BreathEndsAt==20&&b.SuffocationExhaustion==1,"longer form does not stop existing suffocation");
  b.Observe(true,29,13);b.Observe(false,30,13,fixedHoldRounds:600);Check(b.BreathStartedAt==30&&b.BreathEndsAt==630&&b.SuffocationExhaustion==0,"real breathable environment permits a fresh full breath");
  b.Reset();b.Observe(false,0,16,fixedHoldRounds:600);b.Observe(false,2,16,true,600);b.Observe(false,3,16,fixedHoldRounds:600);Check(b.BreathEndsAt==2&&b.EndTurn(1,3),"verbal choking cannot be undone by subsequent observation or long-hold body");
  b.Reset();b.Observe(false,0,10);b.Observe(false,10,13,fixedHoldRounds:600);Check(b.BreathEndsAt==10&&b.EndTurn(1,10),"exact expired boundary is already suffocating before a later form is applied");
  b.Reset();b.Observe(false,0,16);b.Observe(false,5,10);Check(b.BreathEndsAt==10,"constitution-based form changes follow same elapsed-time rule");
  b=new BreathingState{ExhaustionImmune=true};b.Observe(false,0,10);Check(!b.EndTurn(1,10),"exhaustion immunity stops increment");b.Observe(false,9,13,fixedHoldRounds:600);Check(b.BreathEndsAt==10,"end-turn expiry stays latched even if following observer uses coarse earlier world timestamp");
  b.ExhaustionImmune=false;Check(b.EndTurn(2,11),"removing immunity resumes suffocation without renewed breath");
  b.Reset();b.Observe(false,long.MaxValue-2,13,fixedHoldRounds:600);b.Observe(false,long.MaxValue-1,13,fixedHoldRounds:600);Check(b.BreathEndsAt==long.MaxValue,"deadline saturation never wraps around");
  b.Reset();bool rejected=false;try{b.Observe(false,0,10,fixedHoldRounds:0);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected&&b.CanBreathe&&b.BreathStartedAt==-1,"invalid fixed duration is rejected before state mutation");
  Console.WriteLine("PASS: elapsed-time body changes, fixed/default caps, no repeated refill, expiry/choking latch, turn-end timing, immunity, fresh breathing and overflow");
 }
}
