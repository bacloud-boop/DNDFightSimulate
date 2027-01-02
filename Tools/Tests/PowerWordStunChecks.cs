using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {public static class GUILayout {public static bool Button(string s,object style)=>false;public static void Label(string s,object style){}}}
public sealed partial class TrainingGame
{
    // This fixture has no resilient sphere, stopped time, polarities or storm.
    bool OrbBarrier(int source,int target)=>false;
    void ObserveStoppedTarget(int source,int target){}
    void ScanInfluences(){}
    bool TempestDeaf(int id)=>false;
    sealed class StormFixture {public readonly HashSet<int> Deaf=new HashSet<int>();}
    readonly StormFixture tempest=new StormFixture();
    bool SymbolDisables(int id)=>false;
    bool SymbolAsleep(int id)=>false;
    void WakeSymbol(int id){}
    bool DreamingMessenger(int id)=>false;
    bool MemoryFixated(int actor)=>false;
    void ContinueServants(){}
    void StartBestowTurn(int actor){}
    void StartTruth(int actor){}
    void QueueNimbus(int actor){}
    bool NimbusAdvantage(int target,int source)=>false;
    bool PowerBenefits(int actor)=>false;
    bool PurityBenefits(int actor)=>false;
    bool ContagionPenalty(int actor,int ability)=>false;
    void QueueInfections(int actor,bool cure){}
 bool DancePenalty(int actor)=>false;

    readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();readonly RescueCarrier rescueCarrier=new RescueCarrier();
    readonly DivineWordEffects divineWord=new DivineWordEffects();bool DivineStunned(int actor)=>divineWord.Has(actor,4,worldRounds);
    readonly TurnBoundConditions turnConditions=new TurnBoundConditions();readonly FeignDeathEffect feignDeath=new FeignDeathEffect();
    sealed class Cloud {public bool ClearPoison(int actor)=>false;}readonly Cloud stinkingCloud=new Cloud();
    sealed class FaerieHost {public bool AttackAdvantage(int actor,bool sees,long now)=>false;}readonly FaerieHost faerieFire=new FaerieHost();
    readonly List<string> history=new List<string>();string dice="";long worldRounds,terrainTurn=1;
    sealed class StartStatus {public int Actor,Kind;public long Revision;}readonly List<StartStatus> startStatuses=new List<StartStatus>();
    object button=new object(),small=new object();readonly HashSet<int> freedom=new HashSet<int>();
    bool visible=true;int shown,saveDie=20,terrainActor;
    sealed class StartHost {public void StartTurn(int actor){}public void CasterTurnStarts(){}public void StartPlayerTurn(long turn){}}
    readonly StartHost acidArrows=new StartHost(),heatMetal=new StartHost(),animalPack=new StartHost();readonly WebEffect web=new WebEffect();
    bool ControlledSteed=>false;bool IsSteed(SummonedUnit u)=>false;
    void StartFingerCasterTurn(){}void RegenerationTurnStarts(int actor,long turn){}void QueueSearingStart(int actor){}void QueueEnsnaringStart(int actor){}void SyncWeb(){}
    void QueueStench(int actor){}void QueueHadar(int actor,bool start){}void QueueStinkingStart(int actor){}void QueueSleetStart(int actor){}void QueueWebEntry(int actor,bool start){}void QueueHeroismStart(int actor){}void QueueAuraVitalityStart(int actor){}

    SummonedUnit FindSummon(int id){foreach(var u in map.Summons)if(u.Id==id&&u.Alive)return u;return null;}
    IEnumerable<int> BreathActors(){yield return 0;yield return -1;yield return BattleMap.RescueId;foreach(var u in map.Summons)yield return u.Id;}
    string TransitActorName(int actor)=>actor.ToString();
    string PowerHealTargetError(int actor)=>visible?"":"not visible";
    bool ConjuredTargetVisible(bool player,int actor)=>visible;
    bool MovementFreedom(int actor)=>freedom.Contains(actor);
    bool HypnoticSpeedZero(int actor)=>false;bool GuardianAffected(int actor)=>false;
    bool ShiningOutlined(int actor)=>false;bool Laughing(int actor)=>false;bool Hypnotized(int actor)=>false;
    void QueueLaughterDamage(int actor,int amount){}void NoteRestDamage(int actor,int amount){}void NoteCalmDamage(int actor,int amount,Vector2Int? cell=null,int spaces=1,int? scene=null){}
    void NoteSanctuaryDamage(int? source,int amount,int target){}void NoteCharmDamage(int target,int? source,int amount){}
    readonly System.Collections.Generic.Dictionary<int,object> sunbeamBlind = new System.Collections.Generic.Dictionary<int,object>();
    void QueueCloudDrift(int actor){}
    bool FleshStopped(int actor)=>false;
    bool Petrified(int actor)=>false;
    void ElementStart(int actor){}
    void GuardTurnStart(int actor){}
    void HoundTurnStart(int actor){}
    void SpiritTurnStart(int actor){}
    void QueuePrismStart(int actor){}
    int ClearPrismBlind(int actor)=>0;
    int ClearSunbeamBlindness(int actor)=>sunbeamBlind.Remove(actor)?1:0;
    int ClearSunburstBlindness(int actor,long now)=>0;
    int EndBlindingSmite(int actor,long now)=>0;
    void RefreshConcentration(){}void RefreshWildShape(){}
    void SyncTimedBuffs(){powerWordStun.RemoveMissing(LaughterAlive);map.SetPlayerSpeed(GuardianSpeed(0,30));}
    sealed class RollResult {public int Value;public int[] Dice;public RollResult(int value){Value=value;Dice=new[]{value};}}
    sealed class SaveAdjustment {public int Value;}
    void NoteFriendsSave(int source){}bool EvilGoodOpposes(int target,int caster)=>false;
    RollResult RollArmorSave(bool player,int ability,bool avoidsOrEndsCharmed=false,bool avoidsOrEndsFrightened=false,bool avoidsOrEndsPoisoned=false,bool advantage=false)=>new RollResult(saveDie);
    RollResult RollRescueSave(int ability,bool advantage)=>new RollResult(saveDie);
    RollResult RollSummonSavingThrow(SummonedUnit unit,int ability,bool advantage,bool magical=true)=>new RollResult(saveDie);
    bool RescueCharmSaveAdvantage(int ability,bool avoids)=>false;
    int BondBonus(int id)=>0;int PlayerSavingThrowModifier(int ability)=>0;int MonsterSavingThrowModifier(int ability)=>0;int SummonSaveModifier(SummonedUnit unit,int ability)=>0;
    IEnumerator ApplySaveAdjustments(bool player,bool automatic,SaveAdjustment result,int ability,bool ignoreCover){yield break;}
    IEnumerator PresentRoll(int sides,int[] values,string text){shown++;yield break;}
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool ok,string message){if(!ok)throw new Exception(message);}
    TrainingGame()
    {
        C(map.Place(false,V(1,0))&&map.Lock(),"deploy stun test");InitializeLaughter();
        combat.MonsterSpeedTransform=speed=>GuardianSpeed(-1,speed);rescueCarrier.SpeedTransform=speed=>GuardianSpeed(BattleMap.RescueId,speed);
    }
    static void Run(IEnumerator r){var stack=new Stack<IEnumerator>();stack.Push(r);int ticks=0;while(stack.Count>0){if(++ticks>200)throw new Exception("stalled stun coroutine");var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(top.Current is IEnumerator)stack.Push((IEnumerator)top.Current);}}
    public static void CheckStun()
    {
        var g=new TrainingGame();g.combat.ApplyDamage(850);g.combat.GrantMonsterTemporaryHp(500);g.ApplyPowerWordStun(-1,0,15);
        C(g.ActorStunned(-1)&&g.combat.IsStunned(false)&&!g.combat.MonsterCanAct&&!g.combat.MonsterReactionAvailable&&g.combat.MonsterSpeed==30&&!g.combat.MonsterProne&&!g.combat.MonsterHelpless&&g.shown==0,"150 actual HP with temporary HP is stunned without initial save, prone, speed0 or automatic critical eligibility");
        C(g.FaerieAdvantage(-1,false),"stunned target grants attack advantage independently of visibility");
        foreach(int ability in new[]{0,1,2}){var failed=new HashSet<int>();Run(g.RollMappedAbilitySave(-1,0,-100,failed,"stun save test",ability));C(failed.Contains(-1)==(ability<2),"only Strength and Dexterity automatically fail even against negative DC");}
        g.QueuePowerStunEnd(-1);g.QueuePowerStunEnd(-1);C(g.startStatuses.Count==1,"one repeat save per source per target turn");g.saveDie=1;Run(g.RepeatPowerStunSave(g.startStatuses[0].Revision));C(g.ActorStunned(-1),"failed Constitution repeat keeps stun");g.saveDie=20;Run(g.RepeatPowerStunSave(g.startStatuses[0].Revision));C(!g.ActorStunned(-1)&&g.combat.MonsterCanAct&&g.combat.MonsterReactionAvailable,"successful own-turn-end save restores normal action/reaction availability without new resources");
        g=new TrainingGame();g.combat.ApplyDamage(849);g.ApplyPowerWordStun(-1,0,15);C(!g.ActorStunned(-1)&&g.PowerStunSpeedZero(-1)&&g.combat.MonsterCanAct&&g.combat.MonsterSpeed==0,"151HP uses only temporary speed0, never incapacitation");g.combat.ApplyDamage(100);C(!g.ActorStunned(-1),"later HP changes do not change already chosen branch");g.StartTerrainTurn(-1,true);C(g.PowerStunSpeedZero(-1),"target's turn does not end caster-bound speed lock");g.freedom.Add(-1);C(!g.PowerStunSpeedZero(-1)&&g.combat.MonsterSpeed==30,"Freedom of Movement suppresses magical speed reduction");g.freedom.Clear();g.StartTerrainTurn(0,true);C(!g.PowerStunSpeedZero(-1)&&g.combat.MonsterSpeed==30,"caster's next turn start ends speed lock");
        g=new TrainingGame();g.ApplyPowerWordStun(0,-1,15);C(g.combat.IsStunned(true)&&!g.combat.PlayerCanAct&&!g.combat.PlayerReactionAvailable&&g.combat.PlayerMovementReady&&g.map.PlayerSpeed==30,"player stun prevents actions/reactions but preserves permitted movement");
        C(g.map.DeployRescue(V(2,0),1,false),"deploy rescue");g.ApplyPowerWordStun(BattleMap.RescueId,0,15);C(g.rescueCarrier.Stunned&&g.rescueCarrier.ConditionIncapacitated&&!g.rescueCarrier.ReactionAvailable&&g.rescueCarrier.EffectiveSpeed==30,"rescue native condition hooks");
        var unit=new SummonedUnit(7,"ally",30,10,30,2,1);C(g.map.AddSummon(unit,V(3,0))&&unit.BeginTurn(1),"deploy ally");g.HookLaughterSummon(unit);g.ApplyPowerWordStun(7,0,15);C(unit.Stunned&&unit.ConditionIncapacitated&&!unit.ActionAvailable&&!unit.ReactionAvailable&&unit.MovementRemaining==30,"summon native action and reaction hooks preserve movement");
        foreach(int actor in new[]{0,BattleMap.RescueId,7})foreach(int ability in new[]{0,1}){var failed=new HashSet<int>();Run(g.RollMappedAbilitySave(actor,-1,-100,failed,"stun auxiliary",ability));C(failed.Contains(actor),"all actor origins automatically fail physical saves");}
        g=new TrainingGame();var first=g.powerWordStun.Add(0,-1,150,10);var other=g.powerWordStun.Add(-1,-1,150,25);g.saveDie=20;Run(g.RepeatPowerStunSave(first.Id));C(!g.powerWordStun.Contains(first)&&g.powerWordStun.Contains(other)&&g.ActorStunned(-1),"each overlapping source saves independently and other source remains");g.powerWordStun.Add(0,-1,151,10);C(g.EndAuxiliaryCondition(-1,4,0)==1&&!g.ActorStunned(-1)&&g.PowerStunSpeedZero(-1),"Power Word Heal removes all stun sources but does not remove independent speed-lock branch");
        g=new TrainingGame();C(g.turnConditions.Add(0,-1,4,0)&&g.ActorStunned(-1)&&g.combat.IsStunned(false),"short stun uses the same native status hooks");g.QueuePowerStunEnd(-1);C(g.startStatuses.Count==0,"short stun does not borrow Word Stun's repeat Constitution save");C(g.EndAuxiliaryCondition(-1,4,0)==1&&!g.ActorStunned(-1),"restoration removes short stun sources too");
        g.ResetPowerWordStun();C(!g.PowerStunSpeedZero(-1)&&g.startStatuses.Count==0,"reset removes sources, timing and queued repeat saves");
        g=new TrainingGame();g.visible=false;g.ApplyPowerWordStun(-1,0,15);C(!g.PowerStunSpeedZero(-1)&&!g.ActorStunned(-1),"lost sight rejects resolution");
        g=new TrainingGame();g.divineWord.AddConditions(-1,30,0);C(g.ActorStunned(-1)&&g.StunStatusText(-1).Contains("圣言"),"Divine Word feeds the shared native stun hook with its fixed duration");g.QueuePowerStunEnd(-1);C(g.startStatuses.Count==0,"Divine Word never receives Word Stun repeat saves");C(g.EndAuxiliaryCondition(-1,4,0)==1&&!g.ActorStunned(-1)&&g.divineWord.Has(-1,0,0)&&g.divineWord.Has(-1,1,0),"actual auxiliary condition removal clears only Divine Word stun and keeps blind/deaf");
        Console.WriteLine("PASS: native Power Word Stun thresholds, source-turn expiry, independent repeat saves, actual incapacitation/speed/advantage/save hooks, all actor origins, restoration and reset");
    }
}
class PowerWordStunChecks {static void Main(){TrainingGame.CheckStun();}}
