using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine
{
    public struct Rect {public Rect(float x,float y,float w,float h){}}
    public static class GUILayout {public static bool Button(string s,object style)=>false;public static void Label(string s,object style){}public static void BeginArea(Rect rect){}public static void EndArea(){}}
}
public sealed partial class TrainingGame
{
    void EndRepulsion(int actor){}
    void EndGhostFear(int actor){}

    void RemoveWeirdFear(int actor){}
    readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();readonly RescueCarrier rescueCarrier=new RescueCarrier();
    readonly SensoryAfflictions sensory=new SensoryAfflictions();readonly CharmEffects charms=new CharmEffects();readonly FearEffect fearSpell=new FearEffect();readonly WrathfulSmiteEffects wrathfulSmite=new WrathfulSmiteEffects();
    readonly Dictionary<int,int> steedFears=new Dictionary<int,int>();readonly HashSet<int> auxiliaryPoison=new HashSet<int>(),auxiliaryStun=new HashSet<int>();
    readonly List<string> history=new List<string>();string dice="";long worldRounds;
    object button=new object(),small=new object(),label=new object(),heading=new object(),paperTexture=new object();
    bool visible=true;int prompts,decision=2,bondHealed,bondLevel;Action onPrompt;
    void Surface(Rect r,object texture){}
    IEnumerable<int> BreathActors(){yield return 0;yield return -1;if(map.RescuePosition.HasValue)yield return BattleMap.RescueId;foreach(var u in map.Summons)yield return u.Id;}
    string TransitActorName(int id)=>id==0?"player":id==-1?"monster":id==BattleMap.RescueId?"rescue":"summon";
    SummonedUnit FindSummon(int id){foreach(var u in map.Summons)if(u.Id==id&&u.Alive)return u;return null;}
    bool ConjuredTargetVisible(bool player,int id)=>visible;
    void EndCharm(CharmEffects.Entry e,string why){charms.End(e);}
    int EndAuxiliaryCondition(int actor,int condition,long now){if(condition==3)return auxiliaryPoison.Remove(actor)?1:0;if(condition==4)return auxiliaryStun.Remove(actor)?1:0;return 0;}
    void RefreshFearSpell(){}void RefreshHypnotic(){}void RefreshFriends(){}void SyncFeignDeath(){}void SyncTimedBuffs(){}void ObserveDeaths(){}void RefreshConcentration(){}
    void ApplySteedLifeBond(int healed,int level){bondHealed=healed;bondLevel=level;}
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool ok,string message){if(!ok)throw new Exception(message);}
    TrainingGame(){C(map.Place(false,V(1,0))&&map.Lock(),"deploy word heal test");}
    void Run(IEnumerator r)
    {
        var stack=new Stack<IEnumerator>();stack.Push(r);int ticks=0;bool offered=false;
        while(stack.Count>0){if(++ticks>300)throw new Exception("stalled healing coroutine");if(powerHealStandPending&&!offered){offered=true;prompts++;onPrompt?.Invoke();powerHealStandChoice=decision;}var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(top.Current is IEnumerator)stack.Push((IEnumerator)top.Current);}
    }
    void Afflict(int actor)
    {
        charms.Add("old charm",0,actor,0);charms.Add("suppressed charm",-1,actor,0);fearSpell.Begin(0,15);fearSpell.Add(actor);steedFears[actor]=2;wrathfulSmite.Add(actor,12,0);wrathfulSmite.Add(actor,18,0);auxiliaryPoison.Add(actor);auxiliaryStun.Add(actor);
        if(actor==0||actor==-1){combat.ApplyPoison(actor==0);if(actor==0)combat.PlayerParalyzed=true;else combat.MonsterParalyzed=true;}
    }
    public static void CheckPowerHeal()
    {
        var g=new TrainingGame();g.combat.ApplyDamage(300);g.Afflict(-1);g.charms.Add("other target",0,0,0);g.fearSpell.Add(0);g.wrathfulSmite.Add(0,20,0);g.sensory.Add(false,true,15,0);g.sensory.Add(false,false,15,0);g.combat.MonsterSleepStage=2;g.Run(g.ResolvePowerWordHeal(-1));
        C(g.combat.Hp==g.combat.MaxHp&&!g.combat.MonsterPoisoned&&!g.combat.MonsterParalyzed&&!g.auxiliaryPoison.Contains(-1)&&!g.auxiliaryStun.Contains(-1),"full HP recovery and all designated condition routes");
        C(!g.charms.Active(-1,0,0)&&!g.charms.Active(-1,-1,0)&&g.charms.Active(0,0,0)&&!g.fearSpell.Active(-1,0)&&g.fearSpell.Active(0,0)&&!g.wrathfulSmite.Active(-1,0)&&g.wrathfulSmite.Active(0,0),"removes all selected target sources including suppressed effects, preserves other targets");
        C(g.combat.MonsterSleepStage==2&&g.sensory.Pending(false,0).Count==2&&g.prompts==0,"sleep blindness deafness retained, no reaction while asleep");
        g=new TrainingGame();g.combat.ApplyDamage(100);g.combat.BlockHealing(false);g.Afflict(-1);g.Run(g.ResolvePowerWordHeal(-1));C(g.combat.Hp==900&&!g.combat.MonsterPoisoned&&!g.combat.MonsterParalyzed&&!g.charms.Active(-1,0,0),"healing block does not block independent condition removal");
        g=new TrainingGame();g.Afflict(-1);g.Run(g.ResolvePowerWordHeal(-1));C(g.combat.Hp==1000&&!g.combat.MonsterPoisoned,"full-health target still receives cures");
        g=new TrainingGame();g.combat.ApplyPlayerDamage(5);g.combat.PlayerProne=true;g.decision=1;g.map.SpendPlayerMovement(30);int spent=g.map.MovementSpent;g.Run(g.ResolvePowerWordHeal(0));C(g.combat.PlayerHp==g.combat.PlayerMaxHp&&!g.combat.PlayerProne&&!g.combat.PlayerReactionAvailable&&g.prompts==1&&g.map.MovementSpent==spent&&g.combat.ActionAvailable&&g.combat.BonusActionAvailable&&g.bondHealed==5&&g.bondLevel==9,"player healed, voluntary reaction stand with exhausted movement, no action/bonus/movement charge and life bond");
        g=new TrainingGame();g.combat.ApplyPlayerDamage(10);g.Run(g.ResolvePowerWordHeal(0));C(g.combat.PlayerHp==g.combat.PlayerMaxHp&&!g.combat.PlayerDead&&!g.combat.PlayerReactionAvailable&&g.prompts==0,"healing a downed player does not replenish an unavailable reaction");
        g=new TrainingGame();g.combat.MonsterRestrained=true;g.combat.MonsterProne=true;g.decision=1;g.Run(g.ResolvePowerWordHeal(-1));C(g.combat.MonsterRestrained&&g.combat.MonsterProne&&g.combat.MonsterReactionAvailable&&g.prompts==0,"remaining restraint leaves monster Speed0 and prevents stand, without removing restraint");
        g=new TrainingGame();g.combat.PlayerProne=true;g.Run(g.ResolvePowerWordHeal(0));C(g.combat.PlayerProne&&g.combat.PlayerReactionAvailable&&g.prompts==1,"decline preserves reaction and prone");
        g=new TrainingGame();g.combat.PlayerProne=true;g.map.SetPlayerSpeed(0);g.Run(g.ResolvePowerWordHeal(0));C(g.prompts==0&&g.combat.PlayerProne&&g.combat.PlayerReactionAvailable,"confirmed Speed0 restriction offers no stand and spends nothing");
        g=new TrainingGame();g.combat.PlayerProne=true;g.decision=1;g.onPrompt=()=>g.map.SetPlayerSpeed(0);g.Run(g.ResolvePowerWordHeal(0));C(g.combat.PlayerProne&&g.combat.PlayerReactionAvailable&&!g.powerHealStandPending,"revalidate speed after prompt before paying reaction");
        g=new TrainingGame();g.combat.Aftermath=true;g.combat.PlayerProne=true;g.decision=1;g.Run(g.ResolvePowerWordHeal(0));C(!g.combat.PlayerProne&&!g.combat.PlayerReactionAvailable,"reaction stand works in aftermath without requiring a normal combat action");
        g=new TrainingGame();C(g.map.DeployRescue(V(2,0),1,false),"deploy rescue");g.rescueCarrier.TakeDamage(5);g.rescueCarrier.Prone=true;g.decision=1;g.Run(g.ResolvePowerWordHeal(BattleMap.RescueId));C(g.rescueCarrier.Hp==10&&!g.rescueCarrier.Prone&&!g.rescueCarrier.ReactionAvailable&&g.rescueCarrier.MovementSpent==0,"injured rescue heals and may stand without turn or movement charge");
        g=new TrainingGame();var u=new SummonedUnit(7,"ally",30,10,30,2,1);C(g.map.AddSummon(u,V(2,0)),"deploy ally");u.Damage(15);u.Prone=true;bool available=u.ActionAvailable;g.decision=1;g.Run(g.ResolvePowerWordHeal(7));C(u.Hp==30&&!u.Prone&&!u.ReactionAvailable&&!u.TurnActive&&u.ActionAvailable==available,"summon heals and stands outside its turn without gaining an action");
        g=new TrainingGame();g.visible=false;g.combat.ApplyDamage(100);g.Run(g.ResolvePowerWordHeal(-1));C(g.combat.Hp==900&&g.prompts==0,"lost visibility rejects resolution");g.visible=true;g.map.SetActorScene(-1,1);C(g.PowerHealTargetError(-1)!="","other scene rejected");
        g=new TrainingGame();g.combat.KillPlayer();C(g.PowerHealTargetError(0)!="","dead target cannot be resurrected");
        Console.WriteLine("PASS: native Power Word Heal, full/blocked/zero healing, target-scoped source removal, unrelated conditions, optional reaction stand, Speed0/race checks, aftermath, rescue/summon and no extra movement/actions");
    }
}
class PowerWordHealChecks {static void Main(){TrainingGame.CheckPowerHeal();}}
