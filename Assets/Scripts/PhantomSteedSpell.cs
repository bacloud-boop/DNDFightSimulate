using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string PhantomName="Phantom Steed";
    sealed class PhantomPlan
    {
        public Vector2Int Cell;
        public int Rider;
        public string Appearance;
    }
    sealed class Phantom:ISummonedSpiritRules
    {
        // Riding Horse in the project's STR, DEX, CON, WIS, INT, CHA order.
        static readonly int[] scores={16,13,12,11,2,7};
        public int Ability(int index)=>scores[index];
        public int AttackBonus=>5;
        public int FixedDamage=>3;
        public int StrikeSides=>8;
        public int StrikeDice=>1;
        public string StrikeName=>"蹄击";
        public int StrikeType=>0;
        public SummonedUnit Horse;
        public int Rider;
        public bool Seated,MonsterOrder;
        public long Until,LastRide=-1;
        public Vector2Int Cell=>new Vector2Int(Horse.X,Horse.Y);
        public string Column="1",Row="1";
    }
    readonly List<Phantom> phantoms=new List<Phantom>();
    Phantom PhantomFor(SummonedUnit unit)=>unit!=null&&unit.IsPhantom?phantoms.Find(p=>p.Horse==unit):null;
    Phantom SeatOf(int actor)=>phantoms.Find(p=>p.Seated&&p.Rider==actor);
    bool PhantomRiding(int actor)=>phantoms.Count!=0&&SeatOf(actor)!=null;
    bool MonsterPhantom(int actor)=>actor>0&&phantoms.Exists(p=>p.Rider==-1&&p.Horse.Id==actor);
    bool PhantomCandidate(int actor)=>map.OnScene(actor)&&LaughterAlive(actor)&&
        (actor==0||actor==-1||actor==BattleMap.RescueId&&map.RescuePosition.HasValue||
        actor>0&&FindSummon(actor)?.IsPhantom==false);
    SummonedUnit NewPhantom(PhantomPlan plan)=>new SummonedUnit(nextSummonId,
        "魅影驹 #"+nextSummonId+" · "+plan.Appearance,13,11,100,3,1)
        {ChallengeEighths=2,IsPhantom=true,WaitingForRider=true};
    string PhantomError(PhantomPlan plan)
    {
        if(worldRounds>long.MaxValue-620||nextSummonId==int.MaxValue)return "时间或编号超出范围。";
        if(!PhantomCandidate(plan.Rider))return "须指定一位在场的骑手。";
        var p=plan.Cell;
        if(!map.Inside(p,2)||map.IsContained(true)||BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,2)>30||
            WallBetween(map.Player,map.PlayerSpaces,p,2))return "请选择30尺内有畅通路径的2×2落点。";
        for(int x=0;x<2;x++)for(int y=0;y<2;y++){
            var at=p+new Vector2Int(x,y);
            if(map.IsWater(at)&&!FrozenCell(at))return "魅影驹需要完整的地面。";
        }
        return map.CanAddSummon(NewPhantom(plan),p)?"":"落点被占用或会阻断复原。";
    }
    IEnumerator FinishPhantom(PhantomPlan plan)
    {
        string error=PhantomError(plan);
        if(error!=""){history.Insert(0,"魅影驹未成形 · "+error);yield break;}
        var h=NewPhantom(plan);
        var p=new Phantom{Rider=plan.Rider,Horse=h,Until=worldRounds+600};
        phantoms.Add(p);
        if(!map.AddSummon(h,plan.Cell)){phantoms.Remove(p);yield break;}
        nextSummonId++;
        // Mounted movement borrows the rider phase. Terrain and saves are ticked
        // exactly once in the independent passive phase.
        h.TurnEnded=null;
        h.ConditionDamageReceived+=n=>{if(n>0)FadePhantom(p,worldRounds);};
        history.Insert(0,h.Name+"成形 · 指定骑手 "+TransportName(p.Rider)+" · 速度100尺。");
    }
    void FadePhantom(Phantom p,long at)
    {
        var h=p.Horse;
        if(h.PhantomFading)return;
        // Preserve its footprint through the grace period, including lethal damage.
        h.PhantomFading=true;h.WaitingForRider=false;h.Dismiss();
        p.Until=at>long.MaxValue-10?long.MaxValue:at+10;
        history.Insert(0,h.Name+"开始消散，停在原地，10回合内可以下马。");
    }
    void LeavePhantom(Phantom p,bool separate=false)
    {
        if(!p.Seated)return;
        int id=p.Rider;
        if(!separate&&!map.PhantomExit(id,p.Horse,true))return;
        if(id==0&&map.RiderMountId==p.Horse.Id)map.SeparatePlanarRider();
        map.SetSeatSpaces(id,0);p.Seated=false;p.Horse.WaitingForRider=p.Horse.Alive;
        history.Insert(0,TransportName(id)+"离开了"+p.Horse.Name+"。");
    }
    void RemovePhantom(Phantom p)
    {
        int view=map.Scene;
        try{
            map.ViewActorScene(p.Horse.Id);
            LeavePhantom(p);
            if(p.Seated)LeavePhantom(p,true);
            map.RemoveSummon(p.Horse.Id);phantoms.Remove(p);
        }finally{map.ViewScene(view);map.SyncWaterPositions();}
    }
    void ResetPhantoms()
    {
        foreach(var p in phantoms)if(p.Seated)map.SetSeatSpaces(p.Rider,0);
        phantoms.Clear();phantomRider=0;phantomAppearance="雾白骏马";
    }
    void RefreshPhantoms()
    {
        if(phantoms.Count==0)return;
        for(int i=phantoms.Count-1;i>=0;i--){
            var p=phantoms[i];var h=p.Horse;
            if(!h.PhantomFading&&(!h.Alive||worldRounds>=p.Until))FadePhantom(p,Math.Min(worldRounds,p.Until));
            if(h.PhantomFading&&worldRounds>=p.Until){RemovePhantom(p);continue;}
            if(!p.Seated)continue;
            int id=p.Rider;
            if(!map.SameScene(id,h.Id)||!map.SceneBody(id,out var riderCell,out _)||riderCell!=p.Cell||
                id==0&&map.RiderMountId!=h.Id){LeavePhantom(p,true);continue;}
            if(!LaughterAlive(id)||!RidingState.SizeAllowed(EnsnareSize(id),h.Size)){
                LeavePhantom(p);continue;
            }
            if(id!=0)map.SetSeatSpaces(id,h.Spaces);
            if(h.PhantomFading)continue;
            long mass=TransportMass(id);
            h.LoadSpeedLimit=mass<0?0:CarryingRules.DragSpeedOunces(SummonAbility(h,0),h.Size,mass,h.Speed);
        }
    }
    int PhantomRiderSpeed(int id)=>id==0?map.PlayerSpeed:id==-1?combat.MonsterSpeed:
        id==BattleMap.RescueId?rescueCarrier.EffectiveSpeed:FindSummon(id)?.EffectiveSpeed??0;
    bool CanSeatPhantom(Phantom p,int actor)
    {
        var h=p.Horse;
        if(p.Rider!=actor||!PhantomCandidate(actor)||!map.OnScene(h.Id)||PhantomRiderSpeed(actor)<1)return false;
        if(p.Seated)return map.PhantomExit(actor,h,false);
        if(!h.Alive||h.Prone||h.Helpless||h.Aquatic.Submerged||ActorDiving(actor)||PhantomRiding(actor)||
            PlatformOf(actor)!=null||!TransportFree(actor)||!RidingState.SizeAllowed(EnsnareSize(actor),h.Size)||
            !map.SceneBody(actor,out var cell,out int n)||WallBetween(cell,n,p.Cell,h.Spaces))return false;
        long mass=TransportMass(actor);
        return mass>=0&&CarryingRules.CanCarryOunces(SummonAbility(h,0),h.Size,0,mass)&&map.PhantomSeat(actor,h,false);
    }
    bool TogglePhantom(Phantom p,int actor)
    {
        if(!CanSeatPhantom(p,actor)||!SpendTransitMovement(actor,Math.Max(1,PhantomRiderSpeed(actor)/2)))return false;
        if(p.Seated)LeavePhantom(p);
        else{
            if(!map.PhantomSeat(actor,p.Horse,true))return false;
            p.Seated=true;p.Horse.WaitingForRider=false;
            PreparePhantomTurn(p);
            history.Insert(0,TransportName(actor)+"骑上了"+p.Horse.Name+"。");
        }
        if(actor==0)combat.MarkBattleStarted();
        return true;
    }
    void PhantomMonsterTurn()
    {
        foreach(var p in phantoms)if(p.MonsterOrder){
            p.MonsterOrder=false;TogglePhantom(p,-1);
        }
        var seat=SeatOf(-1);
        if(seat==null)return;
        if(seat.Horse.PhantomFading)TogglePhantom(seat,-1);
        else PreparePhantomTurn(seat);
    }
}
