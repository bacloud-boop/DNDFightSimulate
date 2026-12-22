using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
 bool Dominated(int actor)=>false; bool CanOrderReaction(int actor)=>true; bool SpendOrderReaction(int actor)=>true;
    bool CanSpiritOpportunity(SummonedUnit unit)=>true;
    bool WallAttackBlocked(int source,int target,CreatureCover.Body? at)=>false;

    bool MonsterShellAttackAllowed(int actor,CreatureCover.Body? targetAt=null)=>true;
    bool ShellAttackAllowed(int actor,int target,int range,bool ranged=false,bool reachWeapon=false,CreatureCover.Body? targetAt=null,CreatureCover.Body? sourceAt=null)=>true;

    sealed class BeastRecord {public string name;}
    readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();
    readonly BeastRecord PlayerBeast=new BeastRecord{name="Giant Venomous Snake"};
    bool UseAlterNatural,PlayerWeaponReactionReady=true,ControlledSteed,PlayerInBeastForm=true,rolling,reactionForPlayer,reactionPending;
    int reactionRange,reactionDecision,opportunityChoice=-1,attacks,observedReach;
    int? playerSightOverride,monsterSightOverride,opportunitySenseDistance;
    CreatureCover.Body? playerOpportunityTarget;
    string reactionActorLabel="";
    List<SummonOpportunity> opportunityChoices;
    readonly List<string> history=new List<string>();
    readonly Weapon selectedWeapon=Weapon.Available[0];readonly PlayerAttributes attributes=new PlayerAttributes();readonly PlayerClasses classes=new PlayerClasses();
    SummonedUnit FindSummon(int id){foreach(var u in map.Summons)if(u.Id==id)return u;return null;}
    bool IsSteed(SummonedUnit unit)=>false;
    int UndeadOpportunityReach(SummonedUnit unit)=>10;
    bool SpiritSeesAt(SummonedUnit unit,int id,double x,double y,double tx,double ty,int n)=>true;
    bool InvisibleWithFaerie(bool player)=>false;
    int VisibilityBetween(bool viewer,double ax,double ay,int n,double bx,double by,int m,bool invisible=false)=>0;
    CreatureCover.Body MovingBodyAt(Vector2Int from,Vector2Int to,int n,double at)=>new CreatureCover.Body(from.x+(to.x-from.x)*at,from.y+(to.y-from.y)*at,n);
    IEnumerator RollNaturalAttack(bool opportunity,bool altered){C(opportunity,"reaction is single natural attack");attacks++;observedReach=opportunitySenseDistance??0;C(playerOpportunityTarget.HasValue,"native opportunity stores moving target body");yield break;}
    IEnumerator Roll(Weapon weapon,int mod,int pb,string text,bool advantage,string title,bool opportunity){throw new Exception("unexpected ordinary weapon attack");}
    IEnumerator ResolveSpiritAttack(SummonedUnit unit,int id,bool opportunity,CreatureCover.Body target){attacks++;observedReach=reactionRange;C(opportunity&&SummonGeometry.Distance(new CreatureCover.Body(unit.X,unit.Y,unit.Spaces),target)==10,"summon reacts at actual ten-foot reach exit");yield break;}
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool ok,string message){if(!ok)throw new Exception(message);}
    TrainingGame(Vector2Int monster){C(map.Place(false,monster)&&map.Lock(),"deploy native reach test");}
    void Run(IEnumerator routine)
    {
        var stack=new Stack<IEnumerator>();stack.Push(routine);int ticks=0;
        while(stack.Count>0){if(++ticks>200)throw new Exception("stalled reach coroutine");if(reactionPending)reactionDecision=1;if(opportunityChoices!=null)opportunityChoice=0;var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(top.Current is IEnumerator)stack.Push((IEnumerator)top.Current);}
    }
    public static void CheckReach()
    {
        var g=new TrainingGame(V(1,0));g.Run(g.ResolveMonsterMoveSummonReactions(V(1,0),V(2,0)));C(g.attacks==0&&g.combat.PlayerReactionAvailable,"leaving five feet without leaving native ten-foot reach triggers no reaction");
        g=new TrainingGame(V(2,0));g.Run(g.ResolveMonsterMoveSummonReactions(V(2,0),V(3,0)));C(g.attacks==1&&g.observedReach==10&&!g.combat.PlayerReactionAvailable&&g.opportunitySenseDistance==null&&g.playerOpportunityTarget==null,"ten-foot exit snapshots reach, consumes exactly one reaction and clears overrides");
        g=new TrainingGame(V(2,0));g.UseAlterNatural=true;g.Run(g.ResolveMonsterMoveSummonReactions(V(2,0),V(3,0)));C(g.attacks==0,"choosing Alter Self natural weapon uses its own five-foot reach");
        g=new TrainingGame(V(1,0));g.UseAlterNatural=true;g.Run(g.ResolveMonsterMoveSummonReactions(V(1,0),V(2,0)));C(g.attacks==1&&g.observedReach==5,"shorter selected natural weapon still reacts at five-foot exit");
        g=new TrainingGame(V(2,1));g.PlayerWeaponReactionReady=false;var unit=new SummonedUnit(7,"snake ally",20,10,40,2,1);C(g.map.AddSummon(unit,V(0,1)),"deploy long-reach ally");g.Run(g.ResolveMonsterMoveSummonReactions(V(2,1),V(3,1)));C(g.attacks==1&&g.observedReach==10&&!unit.ReactionAvailable,"summon ten-foot reach travels through original reaction flow");
        Console.WriteLine("PASS: production native reach reaction discovery, exact trigger positions, attack-mode isolation, single reaction payment and override cleanup");
    }
}
class NaturalReachChecks {static void Main(){TrainingGame.CheckReach();}}
