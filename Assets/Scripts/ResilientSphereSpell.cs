using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string SphereName="Otiluke’s Resilient Sphere";
    sealed class OrbPlan
    {
        public int Actor;
        public bool Willing;
        public EquipmentObjectRecord Item;
    }
    sealed class Orb:ForceCarrier
    {
        public override string Label=>"欧提路克弹力法球";
        public override int Spaces=>Size;
        public int Size,Actor;
        public object Identity;
        public EquipmentObjectRecord Item;
        public int? Carrier;
        public bool MonsterOrder;
        public override void Release(TrainingGame g)
        {
            if(g.orb!=this)return;
            g.DropOrb(true);
            g.UnsealOrb();
            if(g.concentrationSpell==Label)g.EndConcentration("弹力法球消失");
        }
    }
    Orb orb;
    bool InOrb(int id)=>orb!=null&&orb.Item==null&&orb.Actor==id&&worldRounds<orb.Until;
    bool OrbBarrier(int a,int b)=>a!=b&&(InOrb(a)||InOrb(b));
    bool OrbBlocksDamage(int target,int? source)=>InOrb(target)&&source!=target||source.HasValue&&InOrb(source.Value)&&target!=source.Value;
    bool OrbCreature(int id)=>MotionTarget(id,out var p,out int n)&&EnsnareSize(id)<=3&&
        InSpellPath(p,n,30,false)&&!CharmBlocksHarm(0,id);
    string OrbError(OrbPlan plan)
    {
        if(nextForce==int.MaxValue||worldRounds>long.MaxValue-10)return "时间或编号超出范围。";
        if(plan.Item!=null)return MovableBySpell(plan.Item,30,3,out var pose,out _)&&
            !pose.Carrier.HasValue&&LooseGround(plan.Item)?.AccessibleFrom(null)==true?"":"请选择30尺内未被携带的大型或更小物件。";
        return plan.Actor!=int.MaxValue&&OrbCreature(plan.Actor)?"":"请选择30尺内大型或更小的生物。";
    }
    IEnumerator CastOrb(OrbPlan plan,int caster)
    {
        if(OrbError(plan)!="")yield break;
        var sphere=new Orb{Actor=plan.Actor,Item=plan.Item,Scene=map.Scene,Serial=++nextForce,Until=worldRounds+10};
        if(plan.Item==null){
            if(!plan.Willing){
                var failed=new HashSet<int>();yield return RollMappedAbilitySave(plan.Actor,0,RouteSaveDc(caster),failed,"弹力法球",1);
                if(!failed.Contains(plan.Actor))yield break;
            }
            if(!MotionTarget(plan.Actor,out sphere.Cell,out sphere.Size))yield break;
            sphere.Identity=FriendsIdentity(plan.Actor);
        }else{
            if(!MovableBySpell(plan.Item,30,3,out var pose,out sphere.Cell))yield break;
            sphere.Size=CreatureProfile.SpacesForSize(EffectiveObjectSize(plan.Item,pose));
            LooseGround(plan.Item).Unavailable=true;
        }
        orb=sphere;forceCarriers.Add(sphere);StartMotionFocus(sphere.Label,10);
        ObserveWaterBreathing();history.Insert(0,"弹力法球包裹"+(plan.Item?.Name??TransportName(plan.Actor))+"，隔绝内外攻击和法术。");
    }
    void UnsealOrb()
    {
        if(orb==null)return;
        DropOrb(true);
        if(orb.Item!=null){
            var ground=LooseGround(orb.Item);
            if(ground!=null&&ground.Dropped){ground.Unavailable=false;MoveLooseItem(orb.Item,orb.Cell);}
        }
        forceCarriers.Remove(orb);orb=null;map.OrbPassenger=null;
        map.SyncWaterPositions();
    }
    bool OrbAction(int id)
    {
        if(id==0)return MotionReady&&combat.TryUseObjectAction();
        if(id==-1)return combat.TryUseMonsterAction();
        if(id==BattleMap.RescueId)return RescueTurnAllowed&&rescueCarrier.UseAction();
        var u=FindSummon(id);
        return u!=null&&summonTurns.Current==u&&!summonActing&&u.TryUseAction();
    }
    bool LiftOrb(int id)
    {
        if(orb==null||orb.Carrier.HasValue||InOrb(id)||map.Scene!=orb.Scene||!TransportFree(id)||
            !MotionTarget(id,out var from,out int n)||BattleMap.BodyDistance(from,n,orb.Cell,orb.Size)>5||
            WallBetween(from,n,orb.Cell,orb.Size)||!OrbAction(id))return false;
        orb.Carrier=id;
        if(orb.Item==null)map.OrbPassenger=orb.Actor;
        PositionOrb(from);
        history.Insert(0,TransportName(id)+"拿起弹力法球，球及内容物合计0磅。");return true;
    }
    void PositionOrb(Vector2Int p)
    {
        orb.Cell=p;
        if(orb.Item!=null){
            var g=LooseGround(orb.Item);
            if(g!=null&&g.Dropped&&g.Unavailable)g.MoveReserved(p.x,p.y,orb.Scene,false);
        }else if(orb.Carrier.HasValue)map.FollowOrb(orb.Actor,p);
    }
    void ObserveOrb(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(orb==null||n<=0)return;
        if(orb.Carrier==id){orb.Scene=map.SceneOf(id);PositionOrb(to);}
        else if(orb.Item==null&&orb.Actor==id&&!orb.Carrier.HasValue){
            orb.Cell=to;orb.Size=n;orb.Scene=map.SceneOf(id);
        }
    }
    void RefreshOrb()
    {
        if(orb==null)return;
        if(orb.Item==null&&(!ReferenceEquals(orb.Identity,FriendsIdentity(orb.Actor))||!map.BodyPresent(orb.Actor))||
            orb.Item!=null&&LooseGround(orb.Item)?.Dropped!=true){EndForce(orb,"目标已离场");return;}
        if(orb.Carrier.HasValue){
            int id=orb.Carrier.Value;
            if(!LaughterAlive(id)||!map.SceneBody(id,out var p,out _)||id==0&&combat.PlayerHelpless||
                id==-1&&combat.MonsterHelpless||id==BattleMap.RescueId&&!rescueCarrier.Conscious)DropOrb(true);
            else if(p!=orb.Cell)PositionOrb(p);
        }
    }
    bool DropOrb(bool forced=false)
    {
        if(orb==null||!orb.Carrier.HasValue)return false;
        int carrier=orb.Carrier.Value,view=map.Scene;
        map.ViewScene(orb.Scene);
        try{
            var origin=orb.Cell;
            if(!map.SceneBody(carrier,out _,out int width))width=1;
            bool Free(int x,int y){
                var p=new Vector2Int(x,y);
                if(!forced&&(BattleMap.BodyDistance(origin,width,p,orb.Size)>5||WallBetween(origin,width,p,orb.Size)))return false;
                return map.CanPlaceSummon(p,orb.Size,orb.Item==null?orb.Actor:0);
            }
            bool found=DismountPlacement.FindNearest(map.Size,origin.x,origin.y,width,orb.Size,Free,out int x,out int y);
            if(!found&&!forced)return false;
            var dest=found?new Vector2Int(x,y):new Vector2Int(Mathf.Clamp(origin.x,0,map.Size-orb.Size),Mathf.Clamp(origin.y,0,map.Size-orb.Size));
            PositionOrb(dest);
            map.OrbPassenger=null;orb.Carrier=null;map.SyncWaterPositions();
            if(orb.Item==null){
                if(!found)ObserveForcedSharedStop(orb.Actor);
                map.MovementObserved?.Invoke(orb.Actor,origin,dest,orb.Size,orb.Size,true);
            }
            history.Insert(0,"弹力法球已放下。");return true;
        }finally{map.ViewScene(view);}
    }
    int OrbBudget(int id)=>Math.Max(0,PhantomRiderSpeed(id)/2);
    IEnumerator RollOrb(int actor,Vector2Int goal)
    {
        if(!InOrb(actor)||orb.Carrier.HasValue||!map.Inside(goal,orb.Size)||!map.MovementBody(actor,out var from,out int n)||
            from==goal||BattleMap.FeetBetween(from,goal)>OrbBudget(actor)||!OrbAction(actor))yield break;
        bool busy=rolling;rolling=true;var shell=orb;
        try{
            foreach(var to in BattleMap.MovementAnchors(from,goal)){
                if(orb!=shell||!MotionStep(actor,to))break;
                shell.Cell=to;
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            }
        }finally{rolling=busy;}
    }
    void MonsterOrbInteraction()
    {
        if(orb==null||!orb.MonsterOrder)return;
        orb.MonsterOrder=false;
        if(orb.Carrier==-1)DropOrb();else LiftOrb(-1);
    }
    IEnumerator MonsterOrbTurn()
    {
        var best=map.Monster;
        int gap=int.MaxValue;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            if(BattleMap.FeetBetween(map.Monster,p)>OrbBudget(-1)||!map.SlidePlatform(new[]{-1},p-map.Monster,false))continue;
            int d=BattleMap.BodyDistance(p,map.MonsterSpaces,map.Player,map.PlayerSpaces);
            if(d<gap){gap=d;best=p;}
        }
        if(!orb.Carrier.HasValue&&best!=map.Monster)yield return RollOrb(-1,best);
    }
}
