using System;
using UnityEngine;

class ShapeChangeMapChecks
{
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static BattleMap.FormPlacement F(int x,int y,int n,int recovery=1)=>new BattleMap.FormPlacement(V(x,y),n,recovery);
    static void C(bool result,string message){if(!result)throw new Exception(message);}
    static BattleMap Map(Vector2Int player,Vector2Int monster,int playerSize=1,int monsterSize=1)
    {
        var map=new BattleMap();
        C(map.TrySetFootprint(true,playerSize)&&map.TrySetFootprint(false,monsterSize),"set initial bodies");
        C(map.Place(false,monster)&&map.Place(true,player),"place initial bodies");map.Lock();return map;
    }
    static void Main()
    {
        var map=Map(V(0,0),V(2,0),2,2);var player=F(1,0,2);var monster=F(3,0,1);
        C(!map.CanTransformAt(true,2,V(1,0),1),"individual placement blocked by monster's current body");
        int observed=0,payments=0;bool allCommitted=true;
        map.MovementObserved=(id,from,to,oldSize,newSize,forced)=>{observed++;allCommitted&=map.Player==V(1,0)&&map.Monster==V(3,0)&&map.PlayerSpaces==2&&map.MonsterSpaces==1;};
        C(map.CanTransformPair(player,monster)&&map.Player==V(0,0)&&map.Monster==V(2,0)&&map.PlayerSpaces==2&&map.MonsterSpaces==2&&observed==0,"joint prospective layout ignores replaced bodies and rolls back every preview");
        C(!map.TransformPair(player,F(9,0,2),()=>{payments++;return true;})&&payments==0&&map.Player==V(0,0)&&map.Monster==V(2,0),"invalid later member rejects whole batch before payment");
        C(!map.TransformPair(player,monster,()=>{payments++;return false;})&&payments==1&&map.PlayerSpaces==2&&map.MonsterSpaces==2&&observed==0,"failed payment rolls back all dimensions and positions without callbacks");
        var combat=new CombatState();
        C(map.TransformPair(player,monster,combat.TryUseMagicAction)&&!combat.MagicActionAvailable&&observed==2&&allCommitted,"one native magic action commits whole batch before any observer sees it");
        C(!map.TransformPair(F(1,0,2),F(1,0,1),()=>true)&&map.Player==V(1,0)&&map.Monster==V(3,0),"mutually overlapping final bodies cannot partially apply");

        map=Map(V(0,1),V(2,1));C(map.AddSummon(new SummonedUnit(5,"blocker",10,10,30,2,1),V(3,1)),"recovery blocker");
        C(map.TrySetRecoverySize(true,2),"player can independently recover");
        C(!map.TrySetRecoverySize(false,2),"both independently legal recovery areas cannot claim the same cells");
        C(!map.CanTransformPair(F(0,1,1,2),F(2,1,1,2)),"joint batch reserves distinct future recovery spaces");
        C(map.RestoreForm(true)&&map.PlayerSpaces==2,"rejected second recovery request does not corrupt first root");

        map=Map(V(4,0),V(9,9));var old=map.Remains.Add(0,0,0,1,"old body",new BodyWeight(20),0,false);
        C(old.ArchiveAnimalForm("Rat",0,new BodyWeight(20),5,new BodyWeight(150),10,t=>t<10),"archive root");
        C(!map.CanTransformAt(true,2,V(3,0),1)&&!map.CanResizePlayerAt(2,V(3,0)),"single transformation and wild-shape resize preserve old corpse recovery");
        C(map.CanTransformAt(true,2,V(4,0),1)&&map.Player==V(4,0)&&map.PlayerSpaces==1,"legal transformation preflight remains read-only");

        map=Map(V(0,0),V(9,9));C(map.TrySetRecoverySize(true,4),"large live recovery root");
        C(!map.CanDeployRescue(V(3,0),1,false)&&map.DeployRescue(V(5,0),1,false),"rescue placement respects live recovery even without archived corpses");
        C(!map.CanMoveRescue(V(3,0))&&map.RescuePosition.Value==V(5,0),"rescue path guards active live recovery roots");
        Console.WriteLine("PASS: native paired transformation geometry, resource and observer atomicity, joint live/archive recovery, wild resize and rescue guards");
    }
}
