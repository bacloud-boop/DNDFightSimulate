using System;
using UnityEngine;

class NativeLeapChecks
{
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool value,string text){if(!value)throw new Exception(text);}
    static BattleMap Map(Vector2Int? player=null,Vector2Int? monster=null)
    {
        var map=new BattleMap();C(map.Place(true,player??V(0,0))&&map.Place(false,monster??V(9,9))&&map.Lock(),"deploy map");
        map.NativeLeapRange=id=>BeastLeapRules.Distance("Frog");return map;
    }
    static void Main()
    {
        C(BeastLeapRules.Distance("Frog")==10&&BeastLeapRules.Distance("Giant Frog")==20&&BeastLeapRules.Distance("Giant Toad")==20&&BeastLeapRules.Distance("Wolf")==0&&BeastLeapRules.Distance(null)==0,"only confirmed native-jump forms grant ranges");
        var frog=BeastAttack.Find("Frog");C(frog!=null&&frog.HitBonus==3&&frog.Count==0&&frog.Fixed==1&&frog.DamageType=="穿刺"&&frog.Ability==1,"usable Frog body has Dexterity-based +3 bite and one fixed piercing damage");
        var map=Map(monster:V(1,0));int events=0;
        map.MovementObserved=(id,a,b,n,o,land)=>{C(id==0&&land&&map.MovementIsJump,"airborne landing notification carries jump context");events++;};
        C(!map.CanMoveTo(V(2,0))&&map.CanNativeLeap(0,V(2,0))&&map.NativeLeapCost(0,V(2,0))==10,"native leap may pass over creature while normal route is blocked");
        int before=map.MovementRemaining;C(map.CanNativeLeap(0,V(2,0))&&map.Player==V(0,0)&&map.MovementRemaining==before&&events==0,"preview has no movement/resource/terrain effects");
        C(map.NativeLeap(0,V(2,0))&&map.MovementRemaining==20&&events==1&&!map.MovementIsJump,"native leap spends actual distance and clears temporary airborne context");
        C(map.NativeLeap(0,V(3,0))&&map.MovementRemaining==15&&events==2,"second leap same turn uses remaining movement, no once-per-turn counter");
        before=map.MovementRemaining;C(!map.NativeLeap(0,map.Monster)&&!map.CanNativeLeap(0,V(5,2))&&!map.NativeLeap(0,map.Player)&&map.MovementRemaining==before,"occupied/out-of-range/same-cell landings are free rejections");
        C(map.NativeLeapCost(0,V(int.MaxValue,int.MaxValue))==int.MaxValue,"huge invalid coordinates short-circuit path enumeration");
        map=Map();map.AgainstGust=(id,a,b,n)=>true;C(map.NativeLeapCost(0,V(2,0))==20&&map.NativeLeap(0,V(2,0))&&map.MovementRemaining==10,"full inverse wind doubles actual-distance cost");
        map=Map();map.AgainstGust=(id,a,b,n)=>b.x>=2;C(map.NativeLeapCost(0,V(2,0))==15,"half inverse-wind path adds half actual distance in integer feet");map.SpendPlayerMovement(16);C(!map.NativeLeap(0,V(2,0))&&map.Player==V(0,0),"wind-adjusted budget must fit before movement");
        map=Map();map.GrantTacticalMovement();before=map.MovementRemaining;C(map.NativeLeap(0,V(2,0),true)&&map.TacticalMovementRemaining==5&&map.MovementRemaining==before,"native tactical leap consumes independent pool only");
        map=Map();map.NativeLeapEnvironmentAllowed=id=>false;C(!map.NativeLeap(0,V(1,0))&&map.MovementRemaining==30,"runtime load/life/shape environment guard is authoritative");map.NativeLeapEnvironmentAllowed=null;map.PlayerCrawling=true;C(!map.CanNativeLeap(0,V(1,0)),"prone mover must stand first");
        map=new BattleMap();map.SetWater(V(0,0),true);C(map.Place(false,V(9,9))&&map.Lock(),"water setup");map.NativeLeapRange=id=>10;
        C(map.SwitchWaterState(true,true)&&!map.CanNativeLeap(0,V(1,0)),"submerged creature must surface before native leap");C(map.SwitchWaterState(true,false)&&map.NativeLeap(0,V(1,0)),"surface restores native jump with ordinary water-switch costs retained");
        map=Map();map.NativeLeapRange=id=>20;C(map.TrySetRecoverySize(true,2)&&map.AddSummon(new SummonedUnit(5,"block",1,10,0,2,1),V(3,1))&&map.AddSummon(new SummonedUnit(6,"block",1,10,0,2,1),V(5,1)),"future body blockers");
        C(map.CanPlace(true,V(4,0))&&!map.CanNativeLeap(0,V(4,0))&&map.MovementRemaining==30,"landing must reserve legal original-body recovery despite clear current footprint");

        map=Map();var unit=new SummonedUnit(7,"shaped summon",20,10,30,2,1);C(map.AddSummon(unit,V(0,4))&&unit.BeginTurn(1),"summon turn ready");int actions=unit.ActionAvailable?1:0;
        C(map.NativeLeap(7,V(2,4))&&unit.MovementRemaining==20&&unit.ActionAvailable&&unit.BonusAvailable&&actions==1,"summon leap uses only its own movement and preserves action/bonus");unit.Restrained=true;C(!map.CanNativeLeap(7,V(3,4)),"restrained summon cannot leap");unit.Restrained=false;unit.Prone=true;C(!map.CanNativeLeap(7,V(3,4)),"prone summon cannot leap");
        map=Map();var rescue=new RescueCarrier();C(rescue.Configure(12,2,30,150,0)&&rescue.BeginTurn(1)&&map.DeployRescue(V(0,4),1,false),"rescue turn and location");map.NativeLeapMovementRemaining=id=>rescue.MovementRemaining;
        var body=map.Remains.Add(0,1,4,1,"body",new BodyWeight(20),0,false);C(rescue.PickUp(body.Id,true,body.Weight,false)&&map.AttachRescueRemains(body.Id,false),"rescue shoulder load");
        C(map.CanNativeLeap(BattleMap.RescueId,V(2,4))&&rescue.MovementRemaining==30&&body.X==0,"shoulder preview preserves carrier/cargo location and budget");
        C(!map.NativeLeap(BattleMap.RescueId,V(2,4),spendRescueMovement:cost=>false)&&map.RescuePosition.Value==V(0,4)&&body.X==0,"failed external rescue movement payment leaves entire carry relationship untouched");
        C(map.NativeLeap(BattleMap.RescueId,V(2,4),spendRescueMovement:rescue.Move)&&rescue.MovementRemaining==20&&body.X==2&&map.RescueCargoId==body.Id&&rescue.ActionsRemaining==0&&rescue.BonusActionAvailable,"rescue leap carries shoulder body without new action/bonus expense");
        C(rescue.Drop(()=>map.DropRescueCorpse(V(3,4)))&&map.AttachRescueRemains(body.Id,true)&&!map.CanNativeLeap(BattleMap.RescueId,V(4,4)),"dragging blocks native leap even with sufficient movement");
        map=Map(player:V(2,3));map.CreatureSizeIndex=id=>id==0?1:3;var mount=new SummonedUnit(8,"toad mount",20,10,30,3,1);C(map.AddSummon(mount,V(3,3))&&mount.BeginTurn(1)&&map.MountSummon(8),"mounted native-jump setup");map.NativeLeapRange=id=>20;
        C(!map.CanNativeLeap(0,V(5,3))&&map.CanNativeLeap(8,V(5,3))&&map.Player==V(3,3),"mounted rider cannot launch own leap; mount preview preserves shared location");
        C(map.NativeLeap(8,V(5,3))&&map.Riding&&map.Player==V(5,3)&&mount.MovementRemaining==20,"jumping mount moves shared rider footprint using mount budget");
        Console.WriteLine("PASS: native form ranges, repeated distance-based jumps, airborne terrain context, occupied/recovery landings, wind, tactical budget, water/prone/load gates, summons, shoulder cargo, drag and mounted shared movement");
    }
}
