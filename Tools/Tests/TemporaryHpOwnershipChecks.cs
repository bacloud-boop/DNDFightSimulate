using System;
using System.Collections.Generic;
public static class BattleMap {public const int RescueId=int.MinValue;}
public sealed partial class TrainingGame {
 readonly CombatState combat=new CombatState();readonly RescueCarrier rescueCarrier=new RescueCarrier();readonly Dictionary<int,SummonedUnit> units=new Dictionary<int,SummonedUnit>();
 SummonedUnit FindSummon(int id){SummonedUnit u;return units.TryGetValue(id,out u)?u:null;}
 object FriendsIdentity(int id)=>id==0||id==-1?(object)combat:id==BattleMap.RescueId?(object)rescueCarrier:FindSummon(id);
 int ActorTemporaryHp(int id)=>id==0?combat.PlayerTemporaryHp:id==-1?combat.MonsterTemporaryHp:id==BattleMap.RescueId?rescueCarrier.TemporaryHp:FindSummon(id)?.TemporaryHp??0;
 void ChooseActorTemporaryHp(int id,int amount,bool take){if(id==0||id==-1)combat.ChooseTemporaryHp(id==0,amount,take);else if(id==BattleMap.RescueId)rescueCarrier.ChooseTemporaryHp(amount,take);else FindSummon(id)?.ChooseTemporaryHp(amount,take);}
 void Damage(int id,int n){if(id==0)combat.ApplyPlayerDamage(n);else if(id==-1)combat.ApplyDamage(n);else if(id==BattleMap.RescueId)rescueCarrier.TakeDamage(n);else FindSummon(id).Damage(n);}
 static void C(bool p,string text){if(!p)throw new Exception(text);}
 public static void Checks(){
  var g=new TrainingGame();g.units[7]=new SummonedUnit(7,"unit",50,10,30,2,1);
  foreach(int id in new[]{0,-1,BattleMap.RescueId,7}){
   g.ChooseActorTemporaryHp(id,20,true);var lease=g.CaptureTemporaryHp(id);g.Damage(id,6);C(g.ActorTemporaryHp(id)==14&&g.ActorTemporaryHpRevision(id)==lease.Revision,"absorbing damage preserves source revision");C(g.ClearOwnedTemporaryHp(lease)&&g.ActorTemporaryHp(id)==0,"end removes own remaining HP only");
   g.ChooseActorTemporaryHp(id,30,true);lease=g.CaptureTemporaryHp(id);g.ChooseActorTemporaryHp(id,10,false);C(g.ClearOwnedTemporaryHp(lease),"keeping existing pool preserves ownership");
   g.ChooseActorTemporaryHp(id,20,true);lease=g.CaptureTemporaryHp(id);g.ChooseActorTemporaryHp(id,20,true);C(!g.ClearOwnedTemporaryHp(lease)&&g.ActorTemporaryHp(id)==20,"equal value from replacement is a new source");
   g.ChooseActorTemporaryHp(id,15,true);lease=g.CaptureTemporaryHp(id);g.ChooseActorTemporaryHp(id,5,true);C(!g.ClearOwnedTemporaryHp(lease)&&g.ActorTemporaryHp(id)==5,"new smaller chosen pool is protected");
   g.Damage(id,5);C(!g.ClearOwnedTemporaryHp(lease),"exhausted pool cannot be cleared again");
  }
  g.ChooseActorTemporaryHp(7,20,true);var old=g.CaptureTemporaryHp(7);g.units[7]=new SummonedUnit(7,"new",50,10,30,2,1);g.ChooseActorTemporaryHp(7,20,true);C(!g.ClearOwnedTemporaryHp(old)&&g.ActorTemporaryHp(7)==20,"reused actor ID with same revision doesn't inherit ownership");
  g.combat.ChooseTemporaryHp(true,20,true);old=g.CaptureTemporaryHp(0);g.combat.GrantPlayerTemporaryHp(10);C(g.ClearOwnedTemporaryHp(old),"weaker max-only grant keeps old source");g.combat.GrantPlayerTemporaryHp(20);old=g.CaptureTemporaryHp(0);g.combat.GrantPlayerTemporaryHp(25);C(!g.ClearOwnedTemporaryHp(old),"stronger max-only grant replaces source");
  old=g.CaptureTemporaryHp(0);g.combat.ResetBattle();g.combat.GrantPlayerTemporaryHp(25);C(!g.ClearOwnedTemporaryHp(old),"battle reset invalidates old leases");C(!g.ClearOwnedTemporaryHp(null),"no lease when player retains an unrelated pool");
  Console.WriteLine("PASS: all four actor pools retain source through damage, protect old/replaced/equal pools, identity reuse/reset and max-only grants");
 }
}
class TemporaryHpOwnershipChecksMain {static void Main()=>TrainingGame.Checks();}
