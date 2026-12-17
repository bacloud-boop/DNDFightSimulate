using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 bool LocationKnown(int viewer,int target)=>true;
 void RevealHiding(int source,string reason){}
 readonly Queue<int> sanctuaryReplies=new Queue<int>();int embeddedBeams;
 int SpellTargetDistance(int a,int b){Vector2Int p,q;int n,m;string name;return HealingHandsTarget(a,out p,out n,out name)&&HealingHandsTarget(b,out q,out m,out name)?BattleMap.BodyDistance(p,n,q,m):int.MaxValue;}
 IEnumerator OfferShield(bool attack){yield break;}
 int ResolveRayPacket(bool target,long[] raw)=>combat.AdjustIncomingDamagePacket(target,raw);
 IEnumerator ResolveDirectSpell(DirectSpell spell,bool target,int caster,int slot,bool embedded=false,bool sanctuaryChecked=false){C(sanctuaryChecked,"outer rays must be approved before embedded damage");embeddedBeams++;if(target)combat.ApplyPlayerDamage(1);else combat.ApplyDamage(1);yield break;}
 static void SR(TrainingGame g,IEnumerator routine){var stack=new Stack<IEnumerator>();stack.Push(routine);int ticks=0;while(stack.Count>0){if(++ticks>10000)throw new Exception("Sanctuary coroutine stalled");var e=stack.Peek();if(!e.MoveNext()){stack.Pop();continue;}if(g.sanctuaryChoosing){C(g.sanctuaryReplies.Count>0,"unexpected retarget request");int reply=g.sanctuaryReplies.Dequeue();g.sanctuaryDecision=reply==int.MaxValue?0:g.sanctuaryOptions.IndexOf(reply)+1;C(reply==int.MaxValue||g.sanctuaryDecision>0,"reply not a legal option");}if(e.Current is IEnumerator)stack.Push((IEnumerator)e.Current);}}
 static TrainingGame Ward(){var g=Protected();g.map.Monster=new Vector2Int(3,0);return g;}
 public static void CheckSanctuary(){
  var m=new SanctuaryEffects();var a=m.Add(-1,0,14,0);var b=m.Add(-1,8,18,1);var c=m.Add(-1,9,18,2);C(m.Active(-1,2)==c&&m.Active(-1,11)==c&&m.Active(-1,12)==null,"highest DC/latest same-name effect with independent expiry");C(m.End(-1)==3&&m.Active(-1,0)==null,"trigger ends suppressed old wards too");C(!m.CanAdd(-1)&&!m.CanAdd(long.MaxValue-9)&&m.Add(0,0,10,long.MaxValue-10).Expires==long.MaxValue,"time overflow guards");
  var g=Ward();g.charms.Add("charmed",-1,0,0);g.sanctuaryTarget=-1;C(g.SanctuaryError()=="","beneficial Sanctuary can target charmer without harmful targeting restriction");g.charms.Clear();C(g.combat.TryUseBonusAction(),"caller pays native bonus action");g.CastSanctuary(-1,6);C(g.sanctuaryEffects.Active(-1,0)!=null&&g.concentrationSpell==""&&!g.combat.BonusActionAvailable,"actual nonconcentration cast and paid bonus");g.worldRounds=10;g.sanctuaryEffects.Refresh(g.worldRounds,g.LaughterAlive);C(g.sanctuaryEffects.Active(-1,10)==null,"exact minute expiry");
  g=Ward();g.sanctuaryEffects.Add(-1,0,30,0);g.missileTargetsPlayer[0]=true;C(g.combat.TryUseMagicAction(),"paid original Magic action");g.sanctuaryReplies.Enqueue(int.MaxValue);SR(g,g.ResolveMagicMissile(3));C(g.combat.PlayerHp==10&&g.combat.Hp==1000&&!g.combat.ActionAvailable&&g.calmRolls.Count==1,"later missile target failed: no earlier dart damage, whole cast lost with resource spent");
  g=Ward();g.sanctuaryEffects.Add(-1,0,30,0);for(int i=0;i<3;i++)g.sanctuaryReplies.Enqueue(0);SR(g,g.ResolveMagicMissile(3));C(g.combat.Hp==1000&&g.combat.PlayerHp<10&&g.calmRolls.Count==4,"all three darts redirect to actor0 correctly, failed target not rolled again within one spell");
  g=Ward();g.sanctuaryEffects.Add(-1,0,30,0);g.missileTargetsPlayer[0]=true;g.sanctuaryReplies.Enqueue(int.MaxValue);SR(g,g.ResolveScorchingRays(1,2));C(g.embeddedBeams==0&&g.combat.Hp==1000&&g.combat.PlayerHp==10,"all ray gates finish before first embedded beam damage");
  g=Ward();g.sanctuaryEffects.Add(-1,0,1,0);SR(g,g.ResolveScorchingRays(1,2));C(g.embeddedBeams==3&&g.calmRolls.Count==3,"each ray has an attack roll and its own preflight save before any damage");
  g=Ward();g.sanctuaryEffects.Add(-1,0,14,0);UnityEngine.Random.Dice.Enqueue(20);UnityEngine.Random.Dice.Enqueue(20);UnityEngine.Random.Dice.Enqueue(1);g.sanctuaryReplies.Enqueue(int.MaxValue);SR(g,g.ResolveScorchingRays(1,2));C(g.embeddedBeams==0&&g.calmRolls.Count==3,"third ray fails after two successful gates: entire spell has zero damage");
  g=Ward();g.sanctuaryEffects.Add(-1,0,30,0);var plan=new SanctuaryPlan(-1);SR(g,g.PrepareSanctuary(0,plan,120,redirect:false));C(!plan.Accepted&&!g.sanctuaryChoosing,"opportunity/restricted reaction cannot redirect to unrelated creature");
  g=Ward();g.map.Units.Add(new Unit{Id=8,X=2,Y=0});g.sanctuaryEffects.Add(0,0,30,0);plan=new SanctuaryPlan(0);SR(g,g.CheckSanctuary(-1,plan,(id,index)=>id!=-1&&g.MonsterHostileTo(id)&&g.SanctuaryLegal(-1,id,60),true));C(plan.Accepted&&plan.Targets[0]==8,"monster automatically retargets nearest legal enemy");
  g=Ward();g.sanctuaryEffects.Add(0,0,30,0);g.combat.ApplyDamage(0,sourceActor:0);C(g.sanctuaryEffects.Active(0,0)!=null,"zero damage preserves source ward");g.combat.ApplyDamage(1,sourceActor:0);C(g.sanctuaryEffects.Active(0,0)==null,"actual composed source-aware primary damage callback ends source ward");g.sanctuaryEffects.Add(0,0,30,0);g.NoteSanctuaryAttack(0);C(g.sanctuaryEffects.Active(0,0)==null,"attack roll attempt ends ward even without damage");
  C(!SanctuaryPrimaryDamage(DirectSpell.Find("Thunderwave"))&&!SanctuaryPrimaryDamage(DirectSpell.Find("Fire Storm"))&&!SanctuaryPrimaryDamage(DirectSpell.Find("Fireball"))&&SanctuaryPrimaryDamage(DirectSpell.Find("Ice Knife")),"AOE bypass vs aimed Ice Knife attack classification");
  Console.WriteLine("PASS: actual Sanctuary cast/model, source damage end, paid whole-cast missile/ray preflight, per-target save memo, actor0 retarget, NPC nearest enemy, constrained reactions, expiry and area exceptions");
 }
}
class SanctuaryChecksMain {static void Main()=>TrainingGame.CheckSanctuary();}
