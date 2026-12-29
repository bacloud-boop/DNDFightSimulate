using System;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
 // Geometry/conditions are production; unused spell-UI selection inputs are explicit host fields.
 const string BestowName="Bestow Curse",ScrySpell="Scrying",MassSuggestion="Mass Suggestion";
 int greaterTarget,bestowTarget,curseTarget,scryActor,orderListener,befuddlementTarget,killerChoice;
 bool scryLocation;
 readonly HashSet<int> slowTargets=new HashSet<int>(),weirdTargets=new HashSet<int>(),massListeners=new HashSet<int>();
 readonly List<Vector2Int> meteorPoints=new List<Vector2Int>();
 bool IsOrder(string name)=>name=="Geas"||name=="Suggestion"||name==MassSuggestion;
 Vector2Int SelectedSpellPoint()=>Vector2Int.zero;
 List<int> MeteorTargets(int actor,List<Vector2Int> points)=>new List<int>();
 List<int> SurfaceTargets(Vector2Int center)=>new List<int>();
 int GreaseLand(Vector2Int p)=>15;bool PlayerBurningTemplate(out BreathTemplate t,int size=15){t=default(BreathTemplate);return false;}bool PlayerLightningTemplate(out BreathTemplate t,int size=100){t=default(BreathTemplate);return false;}bool PlayerBarrageTemplate(out BreathTemplate t){t=default(BreathTemplate);return false;}
 readonly HashSet<int> volleySelected=new HashSet<int>(),barrageSelected=new HashSet<int>(),destructiveTargets=new HashSet<int>(),chainSecondary=new HashSet<int>(),burstHealSummons=new HashSet<int>(),commandTargets=new HashSet<int>(),selectedWaterBreathingSummons=new HashSet<int>(),waterWalkTargets=new HashSet<int>(),freedomTargets=new HashSet<int>();
 readonly List<FireStormRules.Block> fireStormBlocks=new List<FireStormRules.Block>();readonly Dictionary<int,string> massHealAllocation=new Dictionary<int,string>();
 int chainFirst=-1,orbTarget=-1,acidArrowTarget=-1,whispersTarget=-1,starryTarget=-1,feignTarget,healTarget,bondTarget;bool burstHealMonster,waterBreathingMonster,directBothTargets;string fortifyMonsterInput="0";
 List<int> ConjuredTargets(bool player,bool volley,BreathTemplate t,Vector2Int c,ISet<int> selected)=>new List<int>(selected);
 sealed partial class MapStub {public int RiderMountId;}
 static TrainingGame DuelGame(int target=-1){var g=Friendly();g.map.Units.Add(new Unit{Id=8,X=2,Y=0,CreatureType=3,CharmImmune=true,FearImmune=true});C(g.combat.TryUseBonusAction(),"Duel caller pays native bonus action");CR(g,g.CastDuel(target,9));return g;}
 public static void CheckDuel(){
  var effect=new CompelledDuelEffect();C(!effect.Begin(-1,-1)&&!effect.Begin(-1,long.MaxValue-9)&&effect.Begin(-1,long.MaxValue-10),"duration overflow guarded");C(effect.Active(long.MaxValue-1)&&!effect.Active(long.MaxValue),"exact one-minute expiry");
  var g=DuelGame();C(g.DuelActive&&g.compelledDuel.Target==-1&&g.concentrationExpiresWorld==10&&!g.combat.BonusActionAvailable&&!g.charmTraitFlags[0],"actual WIS cast sets minute concentration, no Charmed saving context");C(g.EvilGoodAttackPenalty(-1,8)&&!g.EvilGoodAttackPenalty(-1,0),"target attacks others with disadvantage, caster exempt");g.map.Monster=new Vector2Int(6,0);int rolls=g.calmRolls.Count;C(g.DuelMoveAllowed(-1,new Vector2Int(6,0))&&!g.DuelMoveAllowed(-1,new Vector2Int(7,0))&&g.DuelMoveAllowed(8,new Vector2Int(9,9))&&g.calmRolls.Count==rolls,"30ft boundary only for target, no legacy leave-range saving throw");
  var attackGame=DuelGame();UnityEngine.Random.Dice.Enqueue(20);UnityEngine.Random.Dice.Enqueue(1);var hit=new SpellAttackResult();CR(attackGame,attackGame.RollMappedSpellAttack(-1,8,0,"duel other",hit,melee:true));C(!hit.Hit&&attackGame.calmRolls[attackGame.calmRolls.Count-1].Length==2,"actual mapped attack against other creature takes lower die");UnityEngine.Random.Dice.Enqueue(20);hit=new SpellAttackResult();CR(attackGame,attackGame.RollMappedSpellAttack(-1,0,0,"duel caster",hit,melee:true));C(hit.Hit&&hit.Critical&&attackGame.calmRolls[attackGame.calmRolls.Count-1].Length==1,"actual attack against caster has no Duel disadvantage");
  g.map.Monster=new Vector2Int(7,0);g.RefreshDuel();g.EndDuelCasterTurn(-1);C(g.DuelActive,"temporary forced separation doesn't end duel during other's turn or per frame");g.map.Player=new Vector2Int(1,0);g.EndDuelCasterTurn(0);C(g.DuelActive,"caster returns within30 before own end");g.map.Player=new Vector2Int(0,0);g.EndDuelCasterTurn(0);C(!g.DuelActive&&g.concentrationSpell=="","caster own end at35ft ends concentration");
  g=DuelGame();g.NoteSanctuaryAttack(0,-1);C(g.DuelActive,"caster attack original target preserves duel");g.NoteSanctuaryAttack(0,8);C(!g.DuelActive,"actual target-aware attack event ends duel on any other creature including ally");
  g=DuelGame();g.combat.ApplyDamage(1,sourceActor:0);C(g.DuelActive,"caster damage target doesn't count as ally damage");g.combat.ApplyDamage(1,sourcePlayer:null);C(g.DuelActive,"environment damage doesn't count as ally");g.neutral.Add(8);g.combat.ApplyDamage(1,sourceActor:8);C(g.DuelActive,"neutral uncontrolled undead is not caster ally");g.neutral.Clear();g.combat.ApplyDamage(1,sourceActor:8);C(!g.DuelActive,"actual composed damage callback detects ally hit on duel target");
  g=DuelGame(8);C(g.DuelActive&&g.calmRolls.Count==1,"construct/charm-fear immunity does not block Duel");g.NoteDuelCast(DirectSpell.Find("Mirror Image"),false,2);C(g.DuelActive,"self spell not accidentally enemy cast from stale UI flag");g.NoteDuelCast(DirectSpell.Find("Cure Wounds"),false,1);C(!g.DuelActive,"beneficial spell targeting another enemy also ends duel");
  g=DuelGame(8);g.visionColumn="2";g.visionRow="1";g.NoteDuelCast(DirectSpell.Find("Fireball"),true,3);C(!g.DuelActive,"area covering other enemy ends duel at declaration before damage/counterspell");g=DuelGame();g.visionColumn="2";g.visionRow="1";g.NoteDuelCast(DirectSpell.Find("Fireball"),true,3);C(g.DuelActive,"area only covering original enemy and allies doesn't end via enemy-cast condition");
  g=DuelGame();g.map.Contained=true;g.map.Player=g.map.Monster;C(g.DuelMoveAllowed(-1,new Vector2Int(20,0)),"swallowing duel target carries caster, no false movement radius restriction");g.EndDuelCasterTurn(0);C(g.DuelActive,"contained caster remains distance0 from target");
  g=DuelGame(8);g.map.RiderMountId=8;C(g.DuelMoveAllowed(8,new Vector2Int(20,0)),"mount carrying caster moves with caster");g.worldRounds=10;g.RefreshDuel();C(!g.DuelActive&&g.concentrationSpell=="","exact expiry clears effects");
  g=Friendly();UnityEngine.Random.Dice.Enqueue(20);C(g.combat.TryUseBonusAction(),"pay successful save cast");CR(g,g.CastDuel(-1,9));C(!g.DuelActive&&!g.combat.BonusActionAvailable,"successful save doesn't refund bonus or start ongoing effect");
  Console.WriteLine("PASS: actual Duel initial save/bonus/concentration, type independence, attack penalties,30ft constraint and no extra saves, turn-end separation, own/ally/environment ownership, target-aware spell/attack endings, carrying/mount and expiry");
 }
}
class DuelChecksMain {static void Main()=>TrainingGame.CheckDuel();}
