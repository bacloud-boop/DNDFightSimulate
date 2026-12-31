using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string DiskName="Tenser’s Floating Disk";
    const int DiskLimit=500*16;
    sealed class Disk:ForceCarrier
    {
        public override string Label=>"谭森浮碟术";
        public readonly List<HandState> Gear=new List<HandState>();
        public readonly List<int> Bodies=new List<int>();
        public readonly Dictionary<int,Vector2Int> Offset=new Dictionary<int,Vector2Int>();
        public readonly HashSet<int> Consent=new HashSet<int>();
        public bool MonsterOrder;
        public override void Release(TrainingGame game)
        {
            foreach(var h in Gear)game.MoveForceCargo(h,true,Label);
            Bodies.Clear();Gear.Clear();Offset.Clear();Consent.Clear();
            game.map.SyncWaterPositions();
        }
    }
    readonly Dictionary<int,string> transportPounds=new Dictionary<int,string>();
    bool slidingDisk;
    Disk PlatformOf(int id)=>forceCarriers.Find(f=>f is Disk disk&&disk.Bodies.Contains(id)) as Disk;
    void CastDisk(Vector2Int p,int slot=1)
    {
        if(ForcePlacement(p,false)!="")return;
        var disk=new Disk{Slot=slot,Cell=p,Scene=map.Scene,Until=worldRounds+600,Serial=++nextForce};
        forceCarriers.Add(disk);
        history.Insert(0,"谭森浮碟术 #"+disk.Serial+" · 上限500磅，随施法者移动。");
    }
    bool TransportCorpse(int id)=>map.Remains.Find(id)!=null||CurrentCorpse(id)!=null&&!LaughterAlive(id);
    string TransportName(int id)=>map.Remains.Find(id)?.Name??TransitActorName(id);
    long TransportMass(int id)
    {
        var old=map.Remains.Find(id);
        if(old!=null)return old.Weight.TotalOunces;
        if(id==0)return RiderWeight();
        var form=CurrentBeastBody(id);
        BodyWeight body=form==null?CurrentBodyWeight(id):BeastWeight(form.name).Weight;
        if(id>0&&form==null)body=Undead(FindSummon(id))?.Weight;
        if(body==null||!body.Known){
            if(!transportPounds.TryGetValue(id,out var text)||!int.TryParse(text,out int pounds)||pounds<1)return -1;
            return (long)pounds*16;
        }
        long mass=body.TotalOunces-body.GearOunces;
        if(id==-1&&sizeChange.Applies(false))mass=sizeChange.Delta>0?mass*8:Math.Max(1,mass/8);
        return mass+(form!=null?0:body.GearOunces);
    }
    long DiskWeight(Disk disk)
    {
        long total=0;
        foreach(var h in disk.Gear)total+=HandWeight(h.Item);
        foreach(int id in disk.Bodies){
            long n=TransportMass(id);
            if(n<0)return -1;
            total+=n;
        }
        return total;
    }
    void CheckDiskLoad(Disk disk)
    {
        if(!forceCarriers.Contains(disk))return;
        disk.Gear.RemoveAll(h=>h.Load==null||!h.Load.Unavailable||!h.Load.Dropped||h.Item.Destroyed&&h.Item.Integrity.Breaks.Count==0);
        foreach(int id in disk.Bodies.ToArray())if(map.SceneOf(id)!=disk.Scene||!map.PlatformBody(id,out var p,out _)||
            p!=disk.Cell+disk.Offset[id]||!TransportFree(id))ReleaseDiskBody(disk,id);
        long mass=DiskWeight(disk);
        if(mass>DiskLimit)EndForce(disk,"载荷超过500磅，所有载荷落地");
    }
    bool TransportFree(int id)
    {
        if(PrisonRooted(id)||PhantomRiding(id)||id>0&&FindSummon(id)?.IsPhantom==true)return false;
        if(map.RescueCargoId==id||playerCorpseLoad.TargetId==id||monsterCorpseLoad.TargetId==id)return false;
        if(id==0||id==-1)return !map.IsContained(id==0)&&!map.IsCarried(id==0)&&
            !(id==0?map.Riding||playerCorpseLoad.Loaded:monsterCorpseLoad.Loaded)&&!map.HasContainedCreature;
        if(id==BattleMap.RescueId)return !rescueCarrier.Load.Loaded;
        return id!=map.RiderMountId;
    }
    bool Boardable(Disk disk,int id)
    {
        if(!forceCarriers.Contains(disk)||disk.Scene!=map.Scene||worldRounds>=disk.Until||
            PlatformOf(id)!=null||Buried(id)||!TransportFree(id)||!map.PlatformBody(id,out var p,out int n)||
            BattleMap.BodyDistance(p,n,disk.Cell,1)>5||WallBetween(p,n,disk.Cell,1))return false;
        return map.Remains.Find(id)!=null||!ActorDiving(id);
    }
    bool SpendTransitMovement(int id,int feet)
    {
        if(feet<0)return false;
        if(id==0)return ForceControlReady&&combat.PlayerMovementReady&&map.SpendPlayerMovement(feet);
        if(id==-1){
            if(!combat.MonsterCanMove||map.MonsterMovementRemaining<feet)return false;
            map.SpendMonsterMovement(feet);return true;
        }
        if(id==BattleMap.RescueId)return RescueTurnAllowed&&rescueCarrier.Move(feet);
        var unit=FindSummon(id);
        return unit!=null&&unit.TurnActive&&!unit.ConditionIncapacitated&&unit.SpendMovement(feet);
    }
    bool DiskWithinReach(Disk d,int from)=>map.Scene==d.Scene&&map.SceneBody(from,out var at,out int n)&&
        BattleMap.BodyDistance(at,n,d.Cell,1)<=5&&!WallBetween(at,n,d.Cell,1)&&!ActorDiving(from);
    bool DiskEquipment(Disk d,EquipmentObjectRecord item,bool take,int from=0)
    {
        if(!forceCarriers.Contains(d)||!DiskWithinReach(d,from)||item==null||
            !(from==0?ForceControlReady:from==BattleMap.RescueId&&RescueTurnAllowed&&rescueCarrier.Conscious))return false;
        var h=d.Gear.Find(g=>g.Item==item);
        if(take){
            if(h!=null||!HandTarget(new HandPlan{Cell=d.Cell,Mode=1},item,int.MaxValue)||
                !LooseGround(item).WithinReach(from==0?map.Player.x:map.RescuePosition.Value.x,
                    from==0?map.Player.y:map.RescuePosition.Value.y,from==0?map.PlayerSpaces:map.RescueSpaces))return false;
        }else if(h==null)return false;
        if(!SpendGlobeInteraction(from))return false;
        if(take){
            h=new HandState{Item=item,Load=LooseGround(item),Cell=d.Cell,Scene=d.Scene};
            h.Load.Unavailable=true;d.Gear.Add(h);
        }else d.Gear.Remove(h);
        MoveForceCargo(h,!take,d.Label);CheckDiskLoad(d);RefreshLightSpell();return true;
    }
    void ReleaseDiskBody(Disk d,int id)
    {
        d.Bodies.Remove(id);d.Offset.Remove(id);d.Consent.Remove(id);map.SyncWaterPositions();
    }
    bool BoardDisk(Disk disk,int id,int handler=0)
    {
        if(!Boardable(disk,id)||TransportMass(id)<0||!map.PlatformBody(id,out var p,out int n))return false;
        bool dead=TransportCorpse(id);
        if(dead){
            if(!DiskWithinReach(disk,handler)||!map.SceneBody(handler,out var at,out int m)||BattleMap.BodyDistance(p,n,at,m)>5||
                WallBetween(at,m,p,n)||!(handler==0?ForceControlReady&&combat.TryUseObjectAction():
                handler==BattleMap.RescueId&&RescueTurnAllowed&&rescueCarrier.UseAction()))return false;
        }else if(!LaughterAlive(id)||!disk.Consent.Contains(id)||!SpendTransitMovement(id,5))return false;
        // Retain the actual footprint, including the offset of a second passenger.
        disk.Bodies.Add(id);disk.Offset[id]=p-disk.Cell;map.SyncWaterPositions();
        history.Insert(0,TransportName(id)+"已上浮碟 #"+disk.Serial);
        CheckDiskLoad(disk);return true;
    }
    bool UnboardDisk(Disk disk,int id,int handler=0)
    {
        if(!disk.Bodies.Contains(id))return false;
        if(TransportCorpse(id)){
            if(!DiskWithinReach(disk,handler))return false;
        }else if(!SpendTransitMovement(id,5))return false;
        ReleaseDiskBody(disk,id);
        history.Insert(0,TransportName(id)+"已离开浮碟。");return true;
    }
    void DiskMonsterTurn()
    {
        foreach(var f in forceCarriers.ToArray())if(f is Disk d&&d.MonsterOrder){
            d.MonsterOrder=false;
            if(d.Bodies.Contains(-1))UnboardDisk(d,-1);else BoardDisk(d,-1);
        }
    }
    bool DiskStepAllowed(Disk d,Vector2Int from,Vector2Int to)
    {
        if(HutHere&&hut.Boundary.Crosses(from.x,from.y,to.x,to.y))return false;
        foreach(int id in d.Bodies){
            if(!map.PlatformBody(id,out _,out int n)||PhysicalWall(from+d.Offset[id],to+d.Offset[id],n))return false;
        }
        return map.SlidePlatform(d.Bodies,to-d.Cell,false);
    }
    void FollowDisk(Disk d,Vector2Int target,int n)
    {
        if(d.Scene!=map.SceneOf(0)){EndForce(d,"施法者离开位面");return;}
        int Gap(Vector2Int at)=>BattleMap.BodyDistance(target,n,at,1);
        if(Gap(d.Cell)>100){EndForce(d,"距离超过100尺");return;}
        if(Gap(d.Cell)<=20||d.Bodies.Contains(0)||DiskWeight(d)<0)return;
        var path=ForcePath(d.Cell,1,Gap,20,(a,b)=>DiskStepAllowed(d,a,b),true);
        foreach(var to in path){
            if(!map.SlidePlatform(d.Bodies,to-d.Cell,true))break;
            d.Cell=to;
            foreach(var h in d.Gear){h.Cell=to;MoveForceCargo(h,false,d.Label);}
        }
    }
    void DiskMovement(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(slidingDisk||forceCarriers.Count==0)return;
        var passenger=PlatformOf(actor);
        if(passenger!=null&&to!=passenger.Cell+passenger.Offset[actor])ReleaseDiskBody(passenger,actor);
        if(actor!=0||n<=0)return;
        slidingDisk=true;
        try{
            foreach(var f in forceCarriers.ToArray())if(f is Disk d){
                CheckDiskLoad(d);
                if(!forceCarriers.Contains(d))continue;
                if(!landing&&oldN>0)foreach(var p in BattleMap.MovementAnchors(from,to)){
                    FollowDisk(d,p,n);
                    if(!forceCarriers.Contains(d))break;
                }
                if(forceCarriers.Contains(d))FollowDisk(d,to,n);
            }
        }finally{slidingDisk=false;}
    }
}
