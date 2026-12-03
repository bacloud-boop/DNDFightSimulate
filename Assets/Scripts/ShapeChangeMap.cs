using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public Func<int,ShapeCarryProfile> ShapeCurrentCarryProfile;
    public Action<int,long> ShapeCargoWeightCommitted;
    public Action<int> ShapeCargoReleased;
    public bool HasShapeRecoveryProfile(int actor)=>shapeRecoveryProfiles.ContainsKey(actor);
    public ShapeCarryProfile ShapeRecoveryCarryProfile(int actor){object profile;return shapeRecoveryProfiles.TryGetValue(actor,out profile)?profile as ShapeCarryProfile:null;}
    public string ShapeLoadError{get;private set;}="";
    bool ShapeBody(int actor,out Vector2Int cell,out int spaces){if((actor==0||actor==-1)&&IsCarried(actor==0))return CargoBody(actor,out cell,out spaces);return MovementBody(actor,out cell,out spaces);}
    public bool TryGetShapeBody(int actor,out Vector2Int cell,out int spaces)=>ShapeBody(actor,out cell,out spaces);
    public sealed class ShapePlacement
    {
        public int Actor {get;}
        public Vector2Int Anchor {get;}
        public int SizeIndex {get;}
        public int RecoverySizeIndex {get;}
        public int RecoverySizeMask {get;}
        public ShapeCarryProfile CarryProfile{get;}
        public ShapeCarryProfile RecoveryCarryProfile{get;}
        public int RecoverySpaces=>CreatureProfile.SpacesForSize(RecoverySizeIndex);
        public int Spaces=>CreatureProfile.SpacesForSize(SizeIndex);
        public bool Valid=>SizeIndex>=0&&SizeIndex<=5&&RecoverySizeIndex>=0&&RecoverySizeIndex<=5&&CarryProfile?.IsRecoverySet!=true&&RecoverySizeMask>0&&(RecoverySizeMask&~63)==0&&(RecoverySizeMask&(1<<RecoverySizeIndex))!=0&&(RecoverySizeMask>>(RecoverySizeIndex+1))==0;
        public ShapePlacement(int actor,Vector2Int anchor,int sizeIndex,int recoverySizeIndex,ShapeCarryProfile carryProfile=null,ShapeCarryProfile recoveryCarryProfile=null,int recoverySizeMask=0)
        {Actor=actor;Anchor=anchor;SizeIndex=sizeIndex;RecoverySizeIndex=recoverySizeIndex;RecoverySizeMask=recoverySizeMask==0?1<<recoverySizeIndex:recoverySizeMask;CarryProfile=carryProfile;RecoveryCarryProfile=recoveryCarryProfile;}
    }

    sealed class ShapeMapSnapshot
    {
        public int Actor,Spaces;
        public Vector2Int Cell;
        public SummonedUnit Unit;
        public int? Override;
    }

    public sealed class ShapeNotificationBatch
    {
        readonly BattleMap owner;readonly long epoch;readonly Action dispatch;bool used;
        internal ShapeNotificationBatch(BattleMap owner,Action dispatch){this.owner=owner;epoch=owner.shapeNotificationEpoch;this.dispatch=dispatch;}
        public bool Dispatch(){if(used)return false;used=true;if(owner.shapeNotificationEpoch!=epoch)return false;owner.shapeNotificationPending=false;dispatch();return true;}
    }
    // Keep world actions paused until initial HP choices finish, then dispatch once.
    public bool TransformGroupDeferred(IReadOnlyList<ShapePlacement> placements,Func<bool> spendAction,Action installForms,out ShapeNotificationBatch notifications)
    {
        ShapeNotificationBatch result=null;
        bool success=EvaluateShapeGroup(placements,spendAction,installForms,true,batch=>result=batch);
        notifications=result;return success;
    }
    public bool CanTransformGroup(IReadOnlyList<ShapePlacement> placements)=>EvaluateShapeGroup(placements,null,null,false);

    // The associated form state is installed after payment and before water/terrain observers run.
    // The caller supplies a validated, synchronous commit without further resource expenditure.
    public bool TransformGroup(IReadOnlyList<ShapePlacement> placements,Func<bool> spendAction,Action installForms=null)
        =>EvaluateShapeGroup(placements,spendAction,installForms,true);

    // Mandatory expiry/reversion has no action payment. Any forced release is committed atomically with all bodies.
    public bool RestoreShapeGroupDeferred(IReadOnlyList<ShapePlacement> placements,int? releaseCargo,Action installForms,out ShapeNotificationBatch notifications)
    {
        ShapeNotificationBatch result=null;
        bool success=EvaluateShapeGroup(placements,()=>true,installForms,true,batch=>result=batch,restoring:true,releaseCargo:releaseCargo);
        notifications=result;return success;
    }

    bool EvaluateShapeGroup(IReadOnlyList<ShapePlacement> placements,Func<bool> spendAction,Action installForms,bool commit,Action<ShapeNotificationBatch> defer=null,Action<IReadOnlyList<ShapeProjection>> capture=null,bool restoring=false,int? releaseCargo=null)
    {
        ShapeLoadError="";
        if(shapeNotificationPending || !Locked || HasContainedCreature || placements==null || placements.Count==0 || commit&&spendAction==null)return false;
        if(releaseCargo.HasValue&&(!restoring||RescueCargoId!=releaseCargo||!RescuePosition.HasValue))return false;
        var snapshots=new List<ShapeMapSnapshot>();
        var ids=new HashSet<int>();
        ShapePlacement playerChange=null;
        foreach(var placement in placements)
        {
            if(placement==null || !placement.Valid || !ids.Add(placement.Actor) || !OnScene(placement.Actor))return false;
            Vector2Int cell;int spaces;
            if(!ShapeBody(placement.Actor,out cell,out spaces))return false;
            if(!(placement.Actor==0&&Riding) && placement.Actor!=releaseCargo && !Overlap(placement.Anchor,placement.Spaces,cell,spaces))return false;
            var snapshot=new ShapeMapSnapshot{Actor=placement.Actor,Cell=cell,Spaces=spaces};
            if(placement.Actor==0)playerChange=placement;
            else if(placement.Actor!=-1 && placement.Actor!=RescueId)
            {
                foreach(var unit in summons)if(unit.Id==placement.Actor && unit.Alive){snapshot.Unit=unit;break;}
                if(snapshot.Unit==null)return false;
                snapshot.Override=snapshot.Unit.ShapeSizeOverride;
            }
            snapshots.Add(snapshot);
        }
        if(releaseCargo.HasValue&&!ids.Contains(releaseCargo.Value))return false;

        ShapeCarryProfile carriedProfile=null;
        if(!releaseCargo.HasValue&&RescueCargoId.HasValue&&(ids.Contains(RescueId)||ids.Contains(RescueCargoId.Value)))
        {
            ShapeCarryProfile carrier=null;
            foreach(var placement in placements){if(placement.Actor==RescueId)carrier=placement.CarryProfile;if(placement.Actor==RescueCargoId.Value)carriedProfile=placement.CarryProfile;}
            if(!ids.Contains(RescueId))carrier=ShapeCurrentCarryProfile?.Invoke(RescueId);
            if(!ids.Contains(RescueCargoId.Value))carriedProfile=ShapeCurrentCarryProfile?.Invoke(RescueCargoId.Value);
            if(carrier==null||carriedProfile==null||!carriedProfile.TotalOunces.HasValue){ShapeLoadError="请先填写新形态的重量资料，或先放下被搬运目标；整批变形未消耗动作。";return false;}
            if(!carrier.CanHold(carriedProfile,RescueCargoDragging)){ShapeLoadError="新形态超过搬运能力，请先放下被搬运目标再变形；整批变形未消耗动作。";return false;}
        }

        var oldPlayer=Player;var oldMonster=Monster;var oldRescue=RescuePosition;
        int oldBody=playerBodySpaces,oldPlayerSpaces=PlayerSpaces,oldMonsterSpaces=MonsterSpaces,
            oldRescueSpaces=RescueSpaces,oldPr=playerRecoverySpaces,oldMr=monsterRecoverySpaces,oldMount=riderMountId;
        var oldRoots=new Dictionary<int,int>(auxiliaryRecoverySpaces);
        var oldIndices=new Dictionary<int,int>(recoverySizeIndices);
        var oldMasks=new Dictionary<int,int>(recoverySizeMasks);
        var oldProfiles=new Dictionary<int,object>(shapeRecoveryProfiles);
        var oldCargo=RescueCargoId;bool oldDrag=RescueCargoDragging;var oldOffset=rescueCargoOffset;
        Vector2Int oldCargoCell=Vector2Int.zero;int cargoSpaces=0;
        if(oldCargo.HasValue&&!CargoBody(oldCargo.Value,out oldCargoCell,out cargoSpaces))return false;
        bool keep=false;
        try
        {
            if(releaseCargo.HasValue){RescueCargoId=null;RescueCargoDragging=false;}
            for(int i=0;i<placements.Count;i++)
            {
                var placement=placements[i];var snapshot=snapshots[i];
                recoverySizeIndices[placement.Actor]=placement.RecoverySizeIndex;
                recoverySizeMasks[placement.Actor]=placement.RecoverySizeMask|(1<<placement.SizeIndex);
                shapeRecoveryProfiles[placement.Actor]=placement.RecoveryCarryProfile;
                if(placement.Actor==0){Player=placement.Anchor;playerBodySpaces=placement.Spaces;playerRecoverySpaces=placement.RecoverySpaces;}
                else if(placement.Actor==-1){Monster=placement.Anchor;MonsterSpaces=placement.Spaces;monsterRecoverySpaces=placement.RecoverySpaces;}
                else
                {
                    auxiliaryRecoverySpaces[placement.Actor]=placement.RecoverySpaces;
                    if(placement.Actor==RescueId){RescuePosition=placement.Anchor;RescueSpaces=placement.Spaces;}
                    else {snapshot.Unit.X=placement.Anchor.x;snapshot.Unit.Y=placement.Anchor.y;snapshot.Unit.ShapeSizeOverride=placement.SizeIndex;}
                }
            }
            if(oldMount!=0)
            {
                var mount=RiderMount;
                int riderSize=playerChange!=null?playerChange.SizeIndex:CreatureSizeIndex!=null?CreatureSizeIndex(0):oldBody<=1?2:oldBody==2?3:oldBody==3?4:5;
                if(mount==null)return false;
                Player=new Vector2Int(mount.X,mount.Y);
                if(mount.Size<=riderSize)
                {
                    riderMountId=0;
                    int x,y;
                    if(!DismountPlacement.FindNearest(Size,mount.X,mount.Y,mount.Spaces,playerBodySpaces,
                        (a,b)=>DismountCellLegal(new Vector2Int(a,b),playerBodySpaces),out x,out y))return false;
                    Player=new Vector2Int(x,y);
                }
            }
            if(RescueCargoId.HasValue && RescuePosition.HasValue)
            {
                var anchor=RescuePosition.Value;
                if(RescueCargoDragging)
                {
                    ShapePlacement cargoPlacement=null;foreach(var placement in placements)if(placement.Actor==RescueCargoId.Value){cargoPlacement=placement;break;}
                    if(cargoPlacement==null)anchor=new Vector2Int(anchor.x+rescueCargoOffset.x,anchor.y+rescueCargoOffset.y);
                    else {anchor=cargoPlacement.Anchor;rescueCargoOffset=new Vector2Int(anchor.x-RescuePosition.Value.x,anchor.y-RescuePosition.Value.y);}
                }
                SetCargoBody(RescueCargoId.Value,anchor);
                if(RescueCargoDragging)
                {
                    Vector2Int cargo;int spaces;
                    if(!CargoBody(RescueCargoId.Value,out cargo,out spaces) ||
                        !CargoPlacement(RescueCargoId.Value,cargo,spaces,RescuePosition.Value,true))return false;
                }
            }
            foreach(var placement in placements)
            {
                Vector2Int cell;int spaces;
                if((placement.Actor==0||placement.Actor==-1)&&IsCarried(placement.Actor==0))continue;
                if(!MovementBody(placement.Actor,out cell,out spaces) || !Inside(cell,spaces) ||
                    !SummonFootprintClear(cell,spaces,placement.Actor==0?riderMountId:placement.Actor))return false;
                if(placement.Actor!=0 && placement.Actor!=riderMountId && Overlap(cell,spaces,Player,OccupiedSpaces(true)) ||
                    placement.Actor!=-1 && Overlap(cell,spaces,Monster,OccupiedSpaces(false)))return false;
            }
            if(OccupiedSpaces(true)>0&&!Inside(Player,PlayerSpaces) || !SummonFootprintClear(Player,OccupiedSpaces(true),riderMountId) ||
                !RecoverySafe(Player,Monster))return false;
            if(capture!=null)capture(CaptureShapeProjections(placements,oldPlayer,oldPlayerSpaces,oldMount,oldCargo,oldCargoCell,cargoSpaces));
            if(!commit)return true;
            if(!spendAction())return false;
            installForms?.Invoke();
            keep=true;
        }
        finally
        {
            if(!keep)
            {
                Player=oldPlayer;Monster=oldMonster;playerBodySpaces=oldBody;MonsterSpaces=oldMonsterSpaces;
                RescuePosition=oldRescue;RescueSpaces=oldRescueSpaces;playerRecoverySpaces=oldPr;monsterRecoverySpaces=oldMr;riderMountId=oldMount;
                auxiliaryRecoverySpaces.Clear();foreach(var root in oldRoots)auxiliaryRecoverySpaces.Add(root.Key,root.Value);
                recoverySizeIndices.Clear();foreach(var index in oldIndices)recoverySizeIndices.Add(index.Key,index.Value);
                recoverySizeMasks.Clear();foreach(var mask in oldMasks)recoverySizeMasks.Add(mask.Key,mask.Value);
                shapeRecoveryProfiles.Clear();foreach(var profile in oldProfiles)shapeRecoveryProfiles.Add(profile.Key,profile.Value);
                foreach(var snapshot in snapshots)if(snapshot.Unit!=null)
                {snapshot.Unit.X=snapshot.Cell.x;snapshot.Unit.Y=snapshot.Cell.y;snapshot.Unit.ShapeSizeOverride=snapshot.Override;}
                RescueCargoId=oldCargo;RescueCargoDragging=oldDrag;rescueCargoOffset=oldOffset;
                if(oldCargo.HasValue)SetCargoBody(oldCargo.Value,oldCargoCell);
            }
        }

        if(releaseCargo.HasValue)ShapeCargoReleased?.Invoke(releaseCargo.Value);
        if(oldCargo.HasValue&&RescueCargoId==oldCargo&&carriedProfile!=null)ShapeCargoWeightCommitted?.Invoke(oldCargo.Value,carriedProfile.TotalOunces.Value);
        var events=new List<Action>();
        foreach(var snapshot in snapshots)
        {
            Vector2Int cell;int spaces;
            if(MovementBody(snapshot.Actor,out cell,out spaces))
            {var to=cell;int extent=spaces;events.Add(()=>MovementObserved?.Invoke(snapshot.Actor,snapshot.Cell,to,snapshot.Spaces,extent,true));}
        }
        if(!ids.Contains(0)&&(Player!=oldPlayer||PlayerSpaces!=oldPlayerSpaces))
        {var to=Player;int extent=PlayerSpaces;events.Add(()=>MovementObserved?.Invoke(0,oldPlayer,to,oldPlayerSpaces,extent,true));}
        shapeNotificationEpoch++;shapeNotificationPending=true;
        var notificationBatch=new ShapeNotificationBatch(this,()=>{SyncWaterPositions();foreach(var notify in events)notify();});
        if(defer!=null)defer(notificationBatch);else notificationBatch.Dispatch();
        return true;
    }
    // Mandatory expiry/reversion uses the reserved root footprint, without paying a new action.
    public bool RestoreCarriedRecoveryBody(int actor,Action installForm=null)
    {
        int viewed=Scene;try{Scene=SceneOf(actor);return RestoreCarriedRecoveryBodyInScene(actor,installForm);}finally{Scene=viewed;}
    }
    bool RestoreCarriedRecoveryBodyInScene(int actor,Action installForm)
    {
        if(shapeNotificationPending||(actor!=0&&actor!=-1)||RescueCargoId!=actor||CarriedActorNeedsGroundOnRestore==null||!CarriedActorNeedsGroundOnRestore(actor))return false;
        int spaces=actor==0?playerRecoverySpaces:monsterRecoverySpaces;
        if(spaces==0)spaces=actor==0?playerBodySpaces:MonsterSpaces;
        Dictionary<int,Vector2Int> plan;Vector2Int anchor;
        if(spaces<1||!PlanRemainsRecovery(Player,Monster,out plan)||!plan.TryGetValue(actor,out anchor))return false;
        var from=actor==0?Player:Monster;int oldSpaces=IsCarried(actor==0)?0:actor==0?PlayerSpaces:MonsterSpaces;
        if(actor==0){Player=anchor;playerBodySpaces=spaces;playerRecoverySpaces=0;}
        else{Monster=anchor;MonsterSpaces=spaces;monsterRecoverySpaces=0;}
        recoverySizeIndices.Remove(actor);recoverySizeMasks.Remove(actor);shapeRecoveryProfiles.Remove(actor);
        RescueCargoId=null;RescueCargoDragging=false;
        installForm?.Invoke();ShapeCargoReleased?.Invoke(actor);SyncWaterPositions();
        MovementObserved?.Invoke(actor,from,anchor,oldSpaces,spaces,true);return true;
    }

}
