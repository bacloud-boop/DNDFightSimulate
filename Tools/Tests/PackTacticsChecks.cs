using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class BeastRecord {public string[] actionNames;}
    readonly Dictionary<int,BeastRecord> forms=new Dictionary<int,BeastRecord>();
    BeastRecord CurrentBeastBody(int id){BeastRecord body;return forms.TryGetValue(id,out body)?body:null;}
    readonly BattleMap map=new BattleMap();readonly CombatState combat=new CombatState();readonly RescueCarrier rescueCarrier=new RescueCarrier();
    readonly HashSet<int> neutral=new HashSet<int>();bool NeutralUndead(int id)=>neutral.Contains(id);
    readonly List<string> history=new List<string>();
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool value,string message){if(!value)throw new Exception(message);}
    TrainingGame(){C(map.Place(false,V(4,0))&&map.Lock(),"deploy pack test");forms[0]=new BeastRecord{actionNames=new[]{"Pack Tactics"}};}
    public static void CheckPack()
    {
        var g=new TrainingGame();C(!g.BeastPackTactics(0,-1),"attacker never supplies its own ally");
        var ally=new SummonedUnit(5,"ally",20,10,30,2,1);C(g.map.AddSummon(ally,V(3,0)),"deploy ally at exact five feet");
        C(g.BeastPackTactics(0,-1),"actual body trait grants advantage with capable ally within five feet");
        g.forms[0].actionNames=new string[0];C(!g.BeastPackTactics(0,-1),"a newer body without trait cannot inherit hidden form's tactics");g.forms[0].actionNames=new[]{"Pack Tactics"};
        g.map.SetActorScene(5,1);C(!g.BeastPackTactics(0,-1),"offscene ally does not provide tactics from stale map coordinates");g.map.SetActorScene(5,0);
        g.neutral.Add(5);C(!g.BeastPackTactics(0,-1),"uncontrolled neutral creature is not an ally");g.neutral.Clear();
        ally.SleepStage=1;C(!g.BeastPackTactics(0,-1),"incapacitated ally does not help");ally.SleepStage=0;ally.FeignDeath=true;C(!g.BeastPackTactics(0,-1),"feigned-death incapacitated ally does not help");ally.FeignDeath=false;ally.Prone=true;C(g.BeastPackTactics(0,-1),"prone alone does not incapacitate an ally");
        g.playerOpportunityTarget=new CreatureCover.Body(5,0,1);C(!g.BeastPackTactics(0,-1),"opportunity attack checks actual reach-exit target position, not pre-move square");g.playerOpportunityTarget=null;
        C(!g.PackSupport(5,5)&&!g.PackSupport(-1,0),"target/self excluded and solo enemy cannot borrow player's party");
        ally.SleepStage=1;C(g.map.DeployRescue(V(4,1),1,false)&&g.BeastPackTactics(0,-1),"conscious rescue actor may supply adjacent ally");g.rescueCarrier.TakeDamage(10);C(!g.BeastPackTactics(0,-1),"downed rescue actor cannot supply advantage");
        g.rescueCarrier.Heal(1);C(g.BeastPackTactics(0,-1),"recovering consciousness restores support without action/turn requirement");
        g.map.SetActorScene(0,2);C(!g.BeastPackTactics(0,-1),"attacker and target must share scene even when helper geometry overlaps");
        Console.WriteLine("PASS: production pack tactics, exact range, actual body trait, independent scenes, neutral/incapacitated exclusions, prone/awake rescue and opportunity target geometry");
    }
}
class PackTacticsChecks {static void Main(){TrainingGame.CheckPack();}}
