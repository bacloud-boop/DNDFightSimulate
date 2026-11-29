using System;
class CharmModelChecks
{
 static void C(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static void Main()
 {
  var effects=new CharmEffects();C(CharmEffects.ValidTime(0)&&!CharmEffects.ValidTime(long.MaxValue-599),"hour duration overflow rejected");var a=effects.Add("person",0,-1,0);var b=effects.Add("monster",0,-1,100);C(effects.Active(-1,0,599)&&effects.Active(-1,0,600),"overlapping casts preserve later expiry independently");effects.End(a);C(effects.Knows(-1,0)&&effects.Active(-1,0,600),"one spell ending records awareness even while another charm persists");effects.End(b);C(!effects.Active(-1,0,600),"final source ends separately");
  var animal=effects.Add("animal",0,8,0,14400,false,false);C(animal.Expires==14400&&effects.Active(8,0,14399)&&!effects.Active(8,0,14400)&&!effects.Friendly(8,0,0),"24-hour animal duration without Friendly");effects.End(animal);C(!effects.Knows(8,0),"animal charm does not reveal at end");C(!effects.CanAdd(long.MaxValue-14399,1,14400)&&!CharmEffects.ValidTime(0,0),"duration-specific time guards");
  var unit=new SummonedUnit(8,"target",20,10,30,2,1);unit.ChooseTemporaryHp(5,true);int? source=null;int received=0,oldTyped=0;unit.SourceDamageReceived=(id,n)=>{source=id;received=n;};unit.DamageApplied=packet=>oldTyped++;int lost=unit.Damage(3,0,sourceActor:0);C(lost==0&&unit.TemporaryHp==2&&source==0&&received==3&&oldTyped==1,"real unit source event includes tempHP damage without replacing existing typed hook");source=99;unit.Damage(1,0);C(!source.HasValue&&received==1,"unspecified environment source remains null, never guessed as caster");
  var rescue=new RescueCarrier();rescue.ChooseTemporaryHp(5,true);int callbacks=0;rescue.SourceDamageReceived=(id,n)=>{source=id;received=n;callbacks++;};rescue.TakeDamage(3,damageType:0,sourceActor:8);C(source==8&&received==3&&rescue.TemporaryHp==2&&callbacks==1,"real rescuer typed source includes tempHP absorption");var packet2=new long[13];packet2[0]=1;packet2[5]=1;rescue.TakeDamagePacket(packet2,sourceActor:-1);C(source==-1&&received==2&&callbacks==2,"mixed packet sends one source-aware damage event, not one event per type");
  var combat=new CombatState();int condition=0;combat.DamageReceived=(player,id,n)=>{source=id;received=n;};combat.ConditionDamageReceived=(player,n)=>condition++;combat.ApplyDamage(4,sourcePlayer:null,sourceActor:8);C(source==8&&received==4&&condition==1,"real primary source identity and original condition callback coexist");combat.ApplyPlayerDamage(2,sourcePlayer:null);C(!source.HasValue&&received==2&&condition==2,"real primary environment damage preserves null attribution");
  effects.Clear();C(!effects.Knows(-1,0)&&effects.Entries.Count==0,"reset clears knowledge and all casts");
  Console.WriteLine("PASS: independent Charm sources/awareness/time guards and actual primary, summon, rescuer source-aware damage with tempHP, mixed packets and preserved callbacks");
 }
}
