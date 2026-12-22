using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {public struct Vector2 {public static Vector2 zero=>default(Vector2);}}

// Run real player movement and NPC pursuit coroutines with native maps, combat budgets and leap gates.
public sealed partial class TrainingGame
{
 bool Dominated(int actor)=>false; bool CanOrderReaction(int actor)=>true; bool SpendOrderReaction(int actor)=>true;
    void AllowPillarMovement(){}
    sealed class HasteHost {public bool Disengaged=>false;}
    readonly HasteHost haste=new HasteHost();
    object monsterWallTarget;
    bool HasSolidWalls=>false;
    bool HasPursuitObstacles=>false;
    bool PhysicalWall(Vector2Int a,Vector2Int b,int spaces)=>false;
    IEnumerator ChaseAroundWalls(int reach,bool weapon){throw new InvalidOperationException("unexpected detour");}

    CreatureCover.Body? monsterOpportunityTarget;
    bool MonsterShellAttackAllowed(int actor,CreatureCover.Body? targetAt=null)=>true;
    int NearestMonsterShellVictim(Vector2Int cell,int? reachOverride=null){int value=map.NearestEnemyInReach(!combat.PlayerDead,MonsterAttackReach);return value<0?-2:value;}

    sealed class BeastRecord {public string name;public BeastRecord(string value){name=value;}}
    readonly Dictionary<int,string> forms=new Dictionary<int,string>{{0,"Frog"},{-1,"Frog"}};
    BeastRecord CurrentBeastBody(int actor){string name;return forms.TryGetValue(actor,out name)?new BeastRecord(name):null;}
    readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();readonly RescueCarrier rescueCarrier=new RescueCarrier();
    readonly JumpEffect jumpEffect=new JumpEffect();
    bool PlayerTurnAllowed=true,RescueTurnAllowed;bool rolling,reactionPending,reactionForPlayer,summonActing;int reactionDecision,reactionRange=5;string reactionActorLabel="";
    bool PlayerInBeastForm=>CurrentBeastBody(0)!=null;BeastRecord PlayerBeast=>CurrentBeastBody(0);
    bool MonsterInBeastForm=>CurrentBeastBody(-1)!=null;
    bool PlayerWeaponReactionReady=true,MonsterCanCastAttack=true;int PlayerMeleeReach=>BeastAttack.Find(CurrentBeastBody(0)?.name)?.Reach??5;int MonsterAttackReach=>5;int MonsterTurnReach=>5;
    bool CalmMonsterIdle=>false;bool CommandMoving(int actor)=>false;bool MonsterAvoidsTarget(int actor)=>false;
    int? opportunitySenseDistance,playerSightOverride,monsterSightOverride,playerAttackCoverOverride,monsterAttackCoverOverride;
    CreatureCover.Body? playerOpportunityTarget;string page="battle",movementMessage="",dice="";Vector2 logScroll;
    readonly List<string> history=new List<string>();long worldRounds=0;int terrainActor=0;long terrainTurn=1;
    readonly Weapon selectedWeapon=Weapon.Available[0];readonly PlayerClasses classes=new PlayerClasses();readonly PlayerAttributes attributes=new PlayerAttributes();
    sealed class Ground {public bool Dropped;}readonly Ground monsterGroundWeapon=new Ground();
    sealed class Pack {public void NoticePlayerMovement(long turn,long now){}}readonly Pack animalPack=new Pack();
    int drains,greaseChecks,landings,airEvents,reactions,pending,decision=2;Action onReaction;
    int PendingTerrainCount=>pending;
    SummonedUnit FindSummon(int id){foreach(var unit in map.Summons)if(unit.Id==id)return unit;return null;}
    bool JumpEnvironmentAllowed(bool player)=>JumpEffect.EnvironmentAllowed((player?map.PlayerAquatic:map.MonsterAquatic).Submerged,false,true,player?combat.PlayerProne:combat.MonsterProne);
    bool CanUseJump(bool player,Vector2Int cell,bool tactical=false)=>JumpEnvironmentAllowed(player)&&jumpEffect.Available(player,worldRounds,combat.Round)&&map.CanJump(player,cell,tactical);
    bool GreasePathNeeded(bool player,Vector2Int target){greaseChecks++;return false;}
    IEnumerator MoveThroughGrease(bool player,Vector2Int target,bool tactical,bool busy){yield break;}
    IEnumerator ResolveMonsterMoveSummonReactions(Vector2Int from,Vector2Int to){yield break;}
    sealed class Area {public bool Any(long now)=>false;public bool Active(long now)=>false;}
    readonly Area grease=new Area(),spikeGrowth=new Area(),web=new Area(),cloudDaggers=new Area();
    BeastAttack SummonNaturalAttack(SummonedUnit unit)=>BeastAttack.Find(CurrentBeastBody(unit.Id)?.name);
    CreatureCover.Body MovingBodyAt(Vector2Int from,Vector2Int to,int spaces,double at)=>new CreatureCover.Body(from.x+(to.x-from.x)*at,from.y+(to.y-from.y)*at,spaces);
    int VisibilityBetween(bool viewer,double ax,double ay,int n,double bx,double by,int m)=>0;
    IEnumerator ResolveMonsterSpiritAttack(SummonedUnit unit,CreatureCover.Body body){reactions++;onReaction?.Invoke();yield break;}
    IEnumerator MoveSpiritThroughGrease(SummonedUnit unit,Vector2Int target){greaseChecks++;yield break;}
    bool OpportunitySight(bool movingPlayer,Vector2Int from,Vector2Int to,int reach,out int a,out int b){a=b=0;return true;}
    void SnapshotOpportunityCover(bool player,Vector2Int from,Vector2Int to,int reach){}
    IEnumerator RollNaturalAttack(bool player,bool alter){yield break;}
    bool UseAlterNatural=>false;
    IEnumerator Roll(Weapon weapon,int modifier,int proficiency,string text,bool advantage,string caption,bool opportunity){yield break;}
    IEnumerator Counterattack(bool end){reactions++;onReaction?.Invoke();yield break;}
    IEnumerator AnimateMonsterMovement(Vector2Int from,Vector2Int to){yield break;}
    IEnumerator RecoverMonsterWeapon(){yield break;}
    void SyncTimedBuffs(){}void ObserveWaterBreathing(){}
    IEnumerator DrainGreaseEntries(){drains+=pending;pending=0;yield break;}
    TrainingGame(Vector2Int? player=null,Vector2Int? monster=null)
    {
        C(map.Place(true,player??V(1,0))&&map.Place(false,monster??V(0,0))&&map.Lock(),"runtime deployment");InitializeNativeLeap();
        map.MovementObserved=(actor,a,b,n,o,landing)=>{landings++;if(map.MovementIsJump&&landing)airEvents++;pending++;};
    }
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool value,string message){if(!value)throw new Exception(message);}
    void Run(IEnumerator coroutine)
    {
        var stack=new Stack<IEnumerator>();stack.Push(coroutine);int iterations=0;
        while(stack.Count>0){if(++iterations>10000)throw new Exception("Coroutine failed to finish");var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(reactionPending)reactionDecision=decision;var nested=top.Current as IEnumerator;if(nested!=null)stack.Push(nested);}
    }
    public static void Checks()
    {
        var g=new TrainingGame();g.jumpEffect.Grant(true,0);g.decision=1;
        g.Run(g.ResolveMovement(true,V(3,0),false,nativeLeap:true));
        C(g.map.Player==V(3,0)&&g.reactions==1&&!g.combat.MonsterReactionAvailable&&g.map.MovementRemaining==20&&g.combat.ActionAvailable&&g.combat.BonusActionAvailable,"native leap triggers paid OA before spending only actual movement");
        C(g.airEvents==1&&g.landings==1&&g.drains==1&&g.greaseChecks==0&&!g.rolling&&g.jumpEffect.Available(true,0,g.combat.Round),"native airborne movement skips ground stepping, drains landing effects once and leaves Jump spell use untouched");
        g.Run(g.ResolveMovement(true,V(4,0),false,nativeLeap:true));C(g.map.MovementRemaining==15&&g.reactions==1,"second native leap same turn uses no new reaction or turn charge");
        g.Run(g.ResolveMovement(true,V(5,0),false,jumping:true));C(g.map.MovementRemaining==5&&!g.jumpEffect.Available(true,0,g.combat.Round),"separate magical jump still consumes its own once-per-turn allowance and ten movement");
        g.Run(g.ResolveMovement(true,V(6,0),false,nativeLeap:true));C(g.map.Player==V(6,0)&&g.map.MovementRemaining==0&&g.combat.ActionAvailable&&g.combat.BonusActionAvailable,"native jump remains usable after magical jump until movement is exhausted");
        g=new TrainingGame();g.decision=2;g.Run(g.ResolveMovement(true,V(3,0),false,nativeLeap:true));C(g.map.Player==V(3,0)&&g.combat.MonsterReactionAvailable&&g.reactions==0,"declining OA preserves reaction and continues native leap");
        g=new TrainingGame();g.map.GrantTacticalMovement();g.Run(g.ResolveMovement(true,V(3,0),true,nativeLeap:true));C(g.map.TacticalMovementRemaining==5&&g.map.MovementRemaining==30&&g.reactions==0&&g.combat.MonsterReactionAvailable,"tactical native jump preserves OA immunity and independent movement pool");
        g=new TrainingGame();g.decision=1;g.onReaction=()=>g.combat.KillPlayer();g.Run(g.ResolveMovement(true,V(3,0),false,nativeLeap:true));C(g.map.Player==V(1,0)&&g.map.MovementRemaining==30&&g.landings==0,"lethal OA stops jump before takeoff without charging movement");
        g=new TrainingGame();g.decision=1;g.onReaction=()=>g.forms[0]="Wolf";g.Run(g.ResolveMovement(true,V(3,0),false,nativeLeap:true));C(g.map.Player==V(1,0)&&g.map.MovementRemaining==30&&g.landings==0,"losing native leap form during reaction revalidates before movement and payment");
        g=new TrainingGame(player:V(0,0),monster:V(5,0));g.forms.Remove(0);g.map.Remains.Add(0,4,0,1,"obstacle",new BodyWeight(20),0,false);g.Run(g.ChasePlayer());
        C(g.map.DistanceFeet<=5&&g.airEvents>=1&&g.map.MonsterMovementRemaining==10&&g.combat.MonsterActionAvailable&&g.combat.MonsterBonusActionAvailable,"actual monster pursuit uses native leap over blocking remains then continues with remaining movement without spending actions");
        g=new TrainingGame(monster:V(0,1));var unit=new SummonedUnit(8,"frog ally",20,10,30,2,1);C(g.map.AddSummon(unit,V(1,1))&&unit.BeginTurn(1),"native summon runtime setup");g.landings=g.pending=0;g.forms[8]="Frog";g.decision=1;
        g.Run(g.MoveSpiritWithReactions(unit,V(3,1),nativeLeap:true));
        C(unit.X==3&&unit.MovementRemaining==20&&unit.ActionAvailable&&unit.BonusAvailable&&g.map.MovementRemaining==30&&g.reactions==1&&!g.combat.MonsterReactionAvailable&&g.airEvents==1&&!g.summonActing,"actual summon leap preserves owner resources and existing OA selection while dispatching airborne landing");
        g=new TrainingGame(monster:V(0,1));unit=new SummonedUnit(8,"frog ally",20,10,30,2,1);C(g.map.AddSummon(unit,V(1,1))&&unit.BeginTurn(1),"changed summon setup");g.forms[8]="Frog";g.decision=1;g.onReaction=()=>g.forms[8]="Wolf";
        g.Run(g.MoveSpiritWithReactions(unit,V(3,1),nativeLeap:true));C(unit.X==1&&unit.MovementRemaining==30,"summon losing native form during OA cannot charge or execute stale leap");
        g=new TrainingGame();g.RescueTurnAllowed=true;g.forms[BattleMap.RescueId]="Frog";C(g.rescueCarrier.Configure(12,2,30,150,0)&&g.rescueCarrier.BeginTurn(1)&&g.map.DeployRescue(V(0,4),1,false),"native rescue runtime setup");g.landings=g.pending=0;
        g.Run(g.ResolveRescueNativeLeap(V(2,4)));C(g.map.RescuePosition.Value==V(2,4)&&g.rescueCarrier.MovementRemaining==20&&g.rescueCarrier.ActionsRemaining==1&&g.rescueCarrier.BonusActionAvailable&&!g.rolling&&g.airEvents==1,"actual rescue leap consumes only rescue movement and drains landing effects");
        Console.WriteLine("PASS: actual movement/pursuit coroutines, native versus magical allowances, OA accept/decline/lethal/form change, tactical immunity, landing dispatch and native NPC route continuation");
        Console.WriteLine("PASS: actual summon/rescue native jump dispatch, independent resources, existing OA selection, shape-change revalidation and landing queues");
    }
}
class NativeLeapRuntimeChecks {static void Main(){TrainingGame.Checks();}}
