using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 sealed partial class MapStub {public Vector2Int? RescuePosition;public int MovementRefreshes;public void StartMonsterMovementTurn(int speed){MovementRefreshes++;}}
 sealed partial class Unit {public string Name="盟友";public int Size=2;public bool TurnActive=true,ActionAvailable=true;public Func<bool> Poisoned;public bool TryUseAction(){if(!ActionAvailable)return false;ActionAvailable=false;return true;}}
 sealed partial class Rescue {public int Size=2,ActionsRemaining=1;public bool TurnActive=true;public bool Conscious=>!Dead&&Hp>0;public bool UseAction(){if(!Conscious||ActionsRemaining==0)return false;ActionsRemaining--;return true;}}
 sealed class Turns {public bool Active;public Unit Current;}readonly Turns summonTurns=new Turns();Unit steed;bool ControlledSteed;
 sealed class Caster {public bool CanCast=true;}readonly Caster playerResurrectionCaster=new Caster();
 bool CanCastInCurrentForm=true,freedom,interrupted,skillSuccess=true,summonActing,RescueTurnAllowed=true;
 bool PlayerCanSustainCast=>combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerParalyzed&&CanCastInCurrentForm;
 int spellCastSequence,monsterSize=2,playerSize=2;object label=new object();readonly Breath monsterBreathing=new Breath();
 readonly List<int> ensnaringShownSides=new List<int>();readonly List<int[]> ensnaringShownDice=new List<int[]>();readonly List<string> ensnaringOrder=new List<string>();
 bool HitDiceActorAlive(int actor)=>actor==0?!combat.PlayerDead:actor==-1?combat.Hp>0:actor==BattleMap.RescueId?!rescueCarrier.Dead:FindSummon(actor)?.Alive==true;
 int EffectiveCreatureSize(bool player)=>player?playerSize:monsterSize;int EffectiveMonsterAbility(int n)=>10;int EffectiveMonsterSkillTier(int n)=>0;bool MonsterPolymorphed;
 sealed class Poly {public int Skill(int skill,int ability)=>0;}readonly Poly polymorph=new Poly();
 sealed class Buff {public bool Advantage(bool p,int a,long now)=>false;}readonly Buff checkBuff=new Buff();
 sealed class Mark {public bool CheckDisadvantage(bool p,int a)=>false;}readonly Mark mark=new Mark();
 sealed class Bindings {public long Dc=12;public bool Restrained(int actor,long now)=>false;public void Release(int actor){}}readonly Bindings entangle=new Bindings(),web=new Bindings();
 bool MovementFreedom(int actor)=>freedom;bool HeatDisadvantage(int actor)=>false;bool MentalDisadvantage(bool player)=>false;bool MentalDisadvantage(int actor)=>false;
 bool SizeStrengthAdvantage(bool p,int a)=>false;bool SizeStrengthDisadvantage(bool p,int a)=>false;bool RayStrengthDisadvantage(bool p,int a)=>false;bool ArmorD20Disadvantage(bool p,int a)=>false;
 bool ArmorSpellAllowed(string name)=>true;bool SpellVoiceAllowed(bool p,string name)=>true;void PlayerCastWhileSubmerged(string name){}
 sealed class SpellInterruption {public bool Cancelled;}IEnumerator TryInterruptSpell(bool p,string name,SpellInterruption result){ensnaringOrder.Add("cast");result.Cancelled=interrupted;yield break;}
 void SyncEntangleActors(){combat.MonsterRestrained=Ensnared(-1);}void SyncTimedBuffs(){}
 void EndConcentration(string reason){EndEnsnaring();concentrationSpell="";}
 bool HealingHandsCanTouch(int actor,int target){Vector2Int a;int n;if(actor==0){a=map.Player;n=map.PlayerSpaces;}else if(actor==BattleMap.RescueId){a=map.RescuePosition??new Vector2Int(-100,-100);n=1;}else {var u=FindSummon(actor);if(u==null)return false;a=new Vector2Int(u.X,u.Y);n=u.Spaces;}Vector2Int p=target==0?map.Player:map.Monster;int m=target==0?map.PlayerSpaces:map.MonsterSpaces;return BattleMap.BodyDistance(a,n,p,m)<=5;}
 int SummonAbility(Unit u,int ability)=>10;
 IEnumerator RollSkillCheck(int dc,bool athletics=false,Action<bool> resolved=null){C(athletics&&resolved!=null,"helper uses shared Athletics check path");if(!combat.TryUseAction())yield break;resolved(skillSuccess);yield break;}
 sealed class HailHit {public bool Before;}IEnumerator ResolveHailThorns(HailHit hit){yield break;}
 static TrainingGame ReadyEnsnare(){var g=new TrainingGame();g.map.Monster=new Vector2Int(3,0);g.combat.DamageReceived=(p,s,n)=>{if(!p)g.ensnaringOrder.Add("weapon");};return g;}
 static void EnsnaringRun(TrainingGame g,IEnumerator routine,bool accept=true)
 {
  int ticks=0;var stack=new Stack<IEnumerator>();stack.Push(routine);while(stack.Count>0){C(++ticks<10000,"ensnaring coroutine terminates");var r=stack.Peek();if(!r.MoveNext()){stack.Pop();continue;}if(g.ensnaringPromptPending)g.ensnaringDecision=accept?1:2;if(r.Current is IEnumerator)stack.Push((IEnumerator)r.Current);}
 }
 static TrainingGame BoundEnsnare(int slot=1)
 {
  var g=ReadyEnsnare();g.ensnaringSlot=slot;var hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));EnsnaringRun(g,g.ResolveEnsnaringHit(hit));return g;
 }
 public static void CheckEnsnaring()
 {
  UnityEngine.Random.D20=1;var g=ReadyEnsnare();g.concentrationSpell="old rider";var hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));C(hit.Cast&&!g.combat.BonusActionAvailable&&g.concentrationSpell=="old rider"&&!g.ensnare.Active(0),"offer reserves one bonus action while preserving the original hit's existing rider calculation");EnsnaringRun(g,g.ResolveEnsnaringHit(hit));C(g.Ensnared(-1)&&g.combat.MonsterRestrained&&g.combat.MonsterSpeed==0&&g.combat.Hp==1000&&g.concentrationSpell=="捕获打击","failed initial STR save restrains with no added initial damage");C(g.ensnare.Dc==12&&g.ensnare.Expires==10,"Ranger WIS DC and one-minute concentration");
  g.QueueEnsnaringStart(-1);EnsnaringRun(g,g.DrainGreaseEntries());C(g.combat.Hp==994,"start-turn1d6 piercing");g.QueueEnsnaringStart(-1);C(g.startStatuses.Count==0,"duplicate start callback does not repeat damage");g.terrainTurn++;g.QueueEnsnaringStart(-1);EnsnaringRun(g,g.DrainGreaseEntries());C(g.combat.Hp==988,"next turn damage repeats without another saving throw");
  g=BoundEnsnare(3);g.QueueEnsnaringStart(-1);EnsnaringRun(g,g.DrainGreaseEntries());C(g.combat.Hp==982&&g.ensnaringShownDice[g.ensnaringShownDice.Count-1].Length==3,"upcast3d6 ongoing damage is not doubled by original weapon critical");
  UnityEngine.Random.D20=20;g=BoundEnsnare();C(!g.Ensnared(-1)&&g.concentrationSpell=="","initial save success ends entire spell");UnityEngine.Random.D20=1;
  g=ReadyEnsnare();g.monsterSize=3;hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));UnityEngine.Random.Dice.Enqueue(1);UnityEngine.Random.Dice.Enqueue(20);EnsnaringRun(g,g.ResolveEnsnaringHit(hit));C(!g.Ensnared(-1)&&g.ensnaringShownDice[0].Length==2,"Large initial STR save rolls with advantage");
  g=ReadyEnsnare();hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit),false);C(!hit.Cast&&g.combat.BonusActionAvailable,"declining keeps bonus action for Hail/smites");g.terrainActor=-1;C(!g.EnsnaringReady,"cannot use bonus action on other actor turn");
  g=ReadyEnsnare();g.interrupted=true;hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));EnsnaringRun(g,g.ProductionEnsnaringOrder(hit,5));C(g.combat.Hp==995&&!g.Ensnared(-1)&&!g.combat.BonusActionAvailable,"countered spell spends bonus, preserves original weapon hit");
  foreach(bool before in new[]{true,false}){g=ReadyEnsnare();g.ensnaringBefore=before;hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));EnsnaringRun(g,g.ProductionEnsnaringOrder(hit,5));C(g.ensnaringOrder.Count==2&&g.ensnaringOrder[0]==(before?"cast":"weapon")&&g.combat.Hp==995,"actual weapon resolution fragment follows player-selected order");}
  g=ReadyEnsnare();g.ensnaringBefore=false;hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));EnsnaringRun(g,g.ProductionEnsnaringOrder(hit,1000));C(!g.Ensnared(-1)&&g.concentrationSpell==""&&!g.combat.BonusActionAvailable,"weapon-first death leaves no invalid restraint or extra save");
  g=BoundEnsnare();g.freedom=true;g.SyncEntangleActors();g.QueueEnsnaringStart(-1);C(!g.combat.MonsterRestrained&&g.startStatuses.Count==0&&g.ensnare.Bound,"Freedom of Movement suppresses restraint and while-restrained damage");g.freedom=false;g.SyncEntangleActors();C(g.combat.MonsterRestrained,"raw binding resumes if protection is removed before expiry");
  g=BoundEnsnare();g.combat.StartMonsterTurn();UnityEngine.Random.D20=20;EnsnaringRun(g,g.EscapeMonsterEntangle());C(!g.Ensnared(-1)&&!g.combat.MonsterActionAvailable&&g.map.MovementRefreshes==1,"monster's actual escape path spends action, ends spell and restores movement");UnityEngine.Random.D20=1;g=BoundEnsnare();g.combat.StartMonsterTurn();EnsnaringRun(g,g.EscapeMonsterEntangle());C(g.Ensnared(-1)&&!g.combat.MonsterActionAvailable,"failed escape still consumes action and retains restraint");
  g=BoundEnsnare();C(!g.CanHelpEnsnaring(0),"helper must be in touch reach");g.map.Monster=new Vector2Int(1,0);C(g.CanHelpEnsnaring(0),"nearby player can help even when not the restrained target");EnsnaringRun(g,g.HelpEnsnaring(0));C(!g.Ensnared(-1)&&!g.combat.ActionAvailable,"shared player skill callback ends vines after successful Athletics, spending helper action");
  g=BoundEnsnare();g.map.Monster=new Vector2Int(1,0);g.map.RescuePosition=new Vector2Int(2,0);g.combat.Aftermath=true;UnityEngine.Random.D20=20;EnsnaringRun(g,g.HelpEnsnaring(BattleMap.RescueId));C(!g.Ensnared(-1)&&g.rescueCarrier.ActionsRemaining==0,"rescuer helper spends own action");
  UnityEngine.Random.D20=1;g=BoundEnsnare();g.map.Units.Add(new Unit{Id=8,X=2,Y=0});g.map.Monster=new Vector2Int(1,0);g.summonTurns.Active=true;g.summonTurns.Current=g.map.Units[0];UnityEngine.Random.D20=20;EnsnaringRun(g,g.HelpEnsnaring(8));C(!g.Ensnared(-1)&&!g.map.Units[0].ActionAvailable,"summon helper spends own action in own phase");
  UnityEngine.Random.D20=1;g=BoundEnsnare();g.QueueEnsnaringStart(-1);g.EndConcentration("cancel");EnsnaringRun(g,g.DrainGreaseEntries());C(g.combat.Hp==1000&&!g.combat.MonsterRestrained,"ending concentration cancels pending ongoing restraint damage");g=BoundEnsnare();g.worldRounds=10;g.RefreshEnsnaring();C(g.concentrationSpell==""&&!g.Ensnared(-1),"exact minute expiry clears binding");
  foreach(bool before in new[]{true,false}){g=ReadyEnsnare();g.ensnaringBefore=before;g.neutralSanctuaryBlock=true;hit=new EnsnaringHit();EnsnaringRun(g,g.OfferEnsnaringStrike(-1,hit));EnsnaringRun(g,g.ProductionEnsnaringOrder(hit,5));C(!g.Ensnared(-1)&&g.concentrationSpell==""&&!g.combat.BonusActionAvailable&&g.combat.Hp==995,"Sanctuary blocks paid vines but preserves original5 weapon damage in either player-selected order");}
  Console.WriteLine("PASS: production Ensnaring hit offer/bonus reservation, actual weapon ordering, STR/large advantage, restraint/speed, no initial damage, ongoing/upcast dice, Freedom, counterspell, action escape/help, death and concentration expiry");
 }
}
class EnsnaringChecksMain {static void Main()=>TrainingGame.CheckEnsnaring();}
