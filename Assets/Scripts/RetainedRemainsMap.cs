using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    long shapeNotificationEpoch;bool shapeNotificationPending;
    public readonly RemainsArchive Remains=new RemainsArchive();
    readonly Dictionary<int,int> auxiliaryRecoverySpaces=new Dictionary<int,int>();
    readonly Dictionary<int,object> shapeRecoveryProfiles=new Dictionary<int,object>();
    public System.Func<int,bool> CarriedActorNeedsGroundOnRestore;
    bool recoveryIgnoreCarrierFootprint;
    partial void CheckConditionalHeldRecovery(Vector2Int player,Vector2Int monster,ref bool handled,ref bool valid);
    readonly Dictionary<int,int> recoverySizeIndices=new Dictionary<int,int>();
    readonly Dictionary<int,int> recoverySizeMasks=new Dictionary<int,int>();
    int RecoverySizeMask(int actor)
    {
        int mask;if(recoverySizeMasks.TryGetValue(actor,out mask))return mask;
        int current=actor==riderMountId&&RiderMount!=null?RiderMount.Size:CreatureSizeIndex!=null?CreatureSizeIndex(actor):actor==0?(playerBodySpaces<=1?2:playerBodySpaces==2?3:playerBodySpaces==3?4:5):2;
        return (1<<RecoverySizeIndex(actor))|(1<<current);
    }
    static int HighestRecoverySize(int mask,int ceiling=5){for(int size=ceiling;size>=0;size--)if((mask&(1<<size))!=0)return size;return -1;}

    int RecoverySizeIndex(int actor){int size;if(recoverySizeIndices.TryGetValue(actor,out size))return size;int n=actor==0?playerRecoverySpaces:actor==-1?monsterRecoverySpaces:auxiliaryRecoverySpaces.TryGetValue(actor,out size)?size:0;if(n>0)return n<=1?2:n==2?3:n==3?4:5;if(actor==riderMountId&&RiderMount!=null)return RiderMount.Size;if(CreatureSizeIndex!=null)return CreatureSizeIndex(actor);return actor==0?(playerBodySpaces<=1?2:playerBodySpaces==2?3:playerBodySpaces==3?4:5):2;}
    bool RiderStaysOnRecovery=>Riding&&RecoverySizeIndex(riderMountId)>RecoverySizeIndex(0);
    RetainedRemains pendingRemains;int pendingRemainsRecovery;
    public System.Func<RetainedRemains,bool> RemainsNeedsGroundOnRestore;
    IEnumerable<RetainedRemains> AllRemains(){foreach(var body in Remains.Bodies)yield return body;if(pendingRemains!=null)yield return pendingRemains;}
    public int RemainsSpaces(RetainedRemains body)=>!OnScene(body.Id)||RescueCargoId==body.Id&&!RescueCargoDragging?0:body.Spaces;
    bool RemainsFootprintClear(Vector2Int anchor,int spaces,int exceptId=0)
    {
        foreach(var body in AllRemains())if(body.Id!=exceptId&&Overlap(anchor,spaces,new Vector2Int(body.X,body.Y),RemainsSpaces(body)))return false;
        return true;
    }
    bool CrossesRemains(Vector2Int from,Vector2Int to,int spaces,int exceptId=0)
    {
        foreach(var body in AllRemains())if(body.Id!=exceptId&&!Overlap(from,spaces,new Vector2Int(body.X,body.Y),RemainsSpaces(body))&&SegmentCrossesBody(from,to,spaces,new Vector2Int(body.X,body.Y),RemainsSpaces(body)))return true;
        return false;
    }
    sealed class RemainsRecoveryGroup {public int Actor,Spaces;public readonly List<Vector2Int> Cells=new List<Vector2Int>();}
    bool HasRemainsRecovery {get{foreach(var b in AllRemains())if(OnScene(b.Id)&&(b.GearMelded||b==pendingRemains&&pendingRemainsRecovery>0))return true;return false;}}
    bool NeedsRemainsGround(RetainedRemains body)=>RemainsNeedsGroundOnRestore==null||RemainsNeedsGroundOnRestore(body);
    bool PlanRemainsRecovery(Vector2Int player,Vector2Int monster,out Dictionary<int,Vector2Int> plan)
    {
        if(!Riding||!OnScene(0)||!OnScene(riderMountId))return PlanRemainsRecoveryCore(player,monster,out plan);
        int riderMask=RecoverySizeMask(0),mountMask=RecoverySizeMask(riderMountId);
        int largestRider=HighestRecoverySize(riderMask),largestMount=HighestRecoverySize(mountMask);
        int oldPlayerRoot=playerRecoverySpaces,oldRiderIndex=0,oldMountIndex=0,oldMountRoot=0;
        bool hadRider=recoverySizeIndices.TryGetValue(0,out oldRiderIndex),hadMount=recoverySizeIndices.TryGetValue(riderMountId,out oldMountIndex),hadMountRoot=auxiliaryRecoverySpaces.TryGetValue(riderMountId,out oldMountRoot);
        plan=null;
        try
        {
            // Square footprints let each class be dominated by its largest case. Keep mounted and
            // forced-dismount cases separate so a huge possible mount does not also require a rider on the ground.
            int mountedRider=HighestRecoverySize(riderMask,largestMount-1);
            if(mountedRider>=0)
            {
                playerRecoverySpaces=CreatureProfile.SpacesForSize(mountedRider);recoverySizeIndices[0]=mountedRider;
                auxiliaryRecoverySpaces[riderMountId]=CreatureProfile.SpacesForSize(largestMount);recoverySizeIndices[riderMountId]=largestMount;
                Dictionary<int,Vector2Int> check;if(!PlanRemainsRecoveryCore(player,monster,out check))return false;
            }
            int dismountMount=HighestRecoverySize(mountMask,largestRider);
            if(dismountMount>=0)
            {
                playerRecoverySpaces=CreatureProfile.SpacesForSize(largestRider);recoverySizeIndices[0]=largestRider;
                auxiliaryRecoverySpaces[riderMountId]=CreatureProfile.SpacesForSize(dismountMount);recoverySizeIndices[riderMountId]=dismountMount;
                Dictionary<int,Vector2Int> check;if(!PlanRemainsRecoveryCore(player,monster,out check))return false;
            }
        }
        finally
        {
            playerRecoverySpaces=oldPlayerRoot;
            if(hadRider)recoverySizeIndices[0]=oldRiderIndex;else recoverySizeIndices.Remove(0);
            if(hadMount)recoverySizeIndices[riderMountId]=oldMountIndex;else recoverySizeIndices.Remove(riderMountId);
            if(hadMountRoot)auxiliaryRecoverySpaces[riderMountId]=oldMountRoot;else auxiliaryRecoverySpaces.Remove(riderMountId);
        }
        return PlanRemainsRecoveryCore(player,monster,out plan);
    }
    bool PlanRemainsRecoveryCore(Vector2Int player,Vector2Int monster,out Dictionary<int,Vector2Int> plan){
        plan=new Dictionary<int,Vector2Int>();var groups=new List<RemainsRecoveryGroup>();
        foreach(var body in AllRemains()){
            if(!OnScene(body.Id)||!(body.GearMelded||body==pendingRemains&&pendingRemainsRecovery>0))continue;
            bool carried=RescueCargoId==body.Id&&!RescueCargoDragging;if(carried&&!NeedsRemainsGround(body))continue;
            int n=body==pendingRemains&&pendingRemainsRecovery>0?pendingRemainsRecovery:body.AnimalRestorationSpaces;var group=new RemainsRecoveryGroup{Actor=body.Id,Spaces=n};var origin=new Vector2Int(body.X,body.Y);
            int minX=System.Math.Max(0,carried?RescuePosition.Value.x-n:body.X-n+1),maxX=System.Math.Min(Size-n,carried?RescuePosition.Value.x+RescueSpaces:body.X+body.Spaces-1),minY=System.Math.Max(0,carried?RescuePosition.Value.y-n:body.Y-n+1),maxY=System.Math.Min(Size-n,carried?RescuePosition.Value.y+RescueSpaces:body.Y+body.Spaces-1);
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++){
                var cell=new Vector2Int(x,y);bool fits=carried?RescuePosition.HasValue&&BodyDistance(cell,n,RescuePosition.Value,RescueSpaces)<=5:n>=body.Spaces?x<=body.X&&y<=body.Y&&x+n>=body.X+body.Spaces&&y+n>=body.Y+body.Spaces:x>=body.X&&y>=body.Y&&x+n<=body.X+body.Spaces&&y+n<=body.Y+body.Spaces;
                if(!fits||!SummonFootprintClear(cell,n,body.Id)||Overlap(cell,n,player,OccupiedSpaces(true))||Overlap(cell,n,monster,OccupiedSpaces(false)))continue;group.Cells.Add(cell);
            }
            group.Cells.Sort((a,b)=>{double ax=a.x+n*.5-origin.x-body.Spaces*.5,ay=a.y+n*.5-origin.y-body.Spaces*.5,bx=b.x+n*.5-origin.x-body.Spaces*.5,by=b.y+n*.5-origin.y-body.Spaces*.5;int d=(ax*ax+ay*ay).CompareTo(bx*bx+by*by);return d!=0?d:a.y!=b.y?a.y.CompareTo(b.y):a.x.CompareTo(b.x);});
            if(group.Cells.Count==0)return false;groups.Add(group);
        }
        int playerRoot=Riding&&!RiderStaysOnRecovery&&playerRecoverySpaces==0?playerBodySpaces:playerRecoverySpaces;
        if(!AddActorRecovery(groups,0,player,PlayerSpaces,playerRoot,player,monster)||!AddActorRecovery(groups,-1,monster,MonsterSpaces,monsterRecoverySpaces,player,monster))return false;
        foreach(var root in auxiliaryRecoverySpaces){Vector2Int cell;int spaces;if(OnScene(root.Key)&&MovementBody(root.Key,out cell,out spaces)&&!AddActorRecovery(groups,root.Key,cell,spaces,root.Value,player,monster))return false;}
        if(Riding&&!RiderStaysOnRecovery&&!auxiliaryRecoverySpaces.ContainsKey(riderMountId)&&!AddActorRecovery(groups,riderMountId,new Vector2Int(RiderMount.X,RiderMount.Y),RiderMount.Spaces,RiderMount.Spaces,player,monster))return false;
        var available=new HashSet<int>();int required=0;foreach(var g in groups){required+=g.Spaces*g.Spaces;foreach(var c in g.Cells)for(int dy=0;dy<g.Spaces;dy++)for(int dx=0;dx<g.Spaces;dx++)available.Add(c.x+dx+(c.y+dy)*Size);}if(required>available.Count)return false;
        groups.Sort((a,b)=>a.Cells.Count!=b.Cells.Count?a.Cells.Count.CompareTo(b.Cells.Count):b.Spaces.CompareTo(a.Spaces));return PackRemainsRecovery(groups,0,plan);
    }
    bool AddActorRecovery(List<RemainsRecoveryGroup> groups,int actor,Vector2Int origin,int occupied,int recovery,Vector2Int player,Vector2Int monster){
        if(!OnScene(actor)||(actor==0||actor==-1)&&IsContained(actor==0))return true;
        bool carried=(actor==0||actor==-1)&&IsCarried(actor==0);
        if(carried&&(CarriedActorNeedsGroundOnRestore==null||!CarriedActorNeedsGroundOnRestore(actor)))return true;
        if(recovery==0){if(!carried)return true;recovery=occupied;}
        if(actor==0&&Riding&&RiderStaysOnRecovery)return true;
        bool dismount=actor==0&&Riding;
        bool freeLanding=dismount||carried;
        var group=new RemainsRecoveryGroup{Actor=actor,Spaces=recovery};
        int minX=freeLanding?0:System.Math.Max(0,origin.x-recovery+1),maxX=freeLanding?Size-recovery:System.Math.Min(Size-recovery,origin.x+occupied-1),minY=freeLanding?0:System.Math.Max(0,origin.y-recovery+1),maxY=freeLanding?Size-recovery:System.Math.Min(Size-recovery,origin.y+occupied-1);
        for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++){
            var cell=new Vector2Int(x,y);bool fits=freeLanding?true:recovery>=occupied?x<=origin.x&&y<=origin.y&&x+recovery>=origin.x+occupied&&y+recovery>=origin.y+occupied:x>=origin.x&&y>=origin.y&&x+recovery<=origin.x+occupied&&y+recovery<=origin.y+occupied;
            if(!fits||!SummonFootprintClear(cell,recovery,carried&&recoveryIgnoreCarrierFootprint?RescueId:actor==0?riderMountId:actor)||actor!=0&&actor!=riderMountId&&Overlap(cell,recovery,player,OccupiedSpaces(true))||actor!=-1&&Overlap(cell,recovery,monster,OccupiedSpaces(false)))continue;group.Cells.Add(cell);
        }
        group.Cells.Sort((a,b)=>{double ax=a.x+recovery*.5-origin.x-occupied*.5,ay=a.y+recovery*.5-origin.y-occupied*.5,bx=b.x+recovery*.5-origin.x-occupied*.5,by=b.y+recovery*.5-origin.y-occupied*.5;int d=(ax*ax+ay*ay).CompareTo(bx*bx+by*by);return d!=0?d:a.y!=b.y?a.y.CompareTo(b.y):a.x.CompareTo(b.x);});
        if(group.Cells.Count==0)return false;groups.Add(group);return true;
    }
    bool PackRemainsRecovery(List<RemainsRecoveryGroup> groups,int index,Dictionary<int,Vector2Int> plan){if(index==groups.Count)return true;var group=groups[index];foreach(var cell in group.Cells){bool clear=true;for(int j=0;j<index;j++){var other=groups[j];if(Overlap(cell,group.Spaces,plan[other.Actor],other.Spaces)){clear=false;break;}}if(!clear)continue;plan[group.Actor]=cell;if(PackRemainsRecovery(groups,index+1,plan))return true;plan.Remove(group.Actor);}return false;}
    bool RemainsRecoverySafe(Vector2Int player,Vector2Int monster){if(!HasRemainsRecovery&&playerRecoverySpaces==0&&monsterRecoverySpaces==0&&auxiliaryRecoverySpaces.Count==0)return true;bool handled=false,valid=false;CheckConditionalHeldRecovery(player,monster,ref handled,ref valid);if(handled)return valid;Dictionary<int,Vector2Int> plan;return PlanRemainsRecovery(player,monster,out plan);}
    public bool RestoreRemainsAnimalForm(int id,long now){int viewed=Scene;try{Scene=SceneOf(id);return RestoreRemainsAnimalFormInScene(id,now);}finally{Scene=viewed;}}
    bool RestoreRemainsAnimalFormInScene(int id,long now){
        var body=Remains.Find(id);if(body==null||!body.AnimalRestorationDue(now))return false;Dictionary<int,Vector2Int> plan;if(!PlanRemainsRecovery(Player,Monster,out plan))return false;
        var from=new Vector2Int(body.X,body.Y);int oldSpaces=body.Spaces;bool detach=RescueCargoId==id&&NeedsRemainsGround(body);Vector2Int anchor;if(!plan.TryGetValue(id,out anchor))anchor=from;
        if(!body.RestoreAnimalForm(now,n=>true))return false;body.X=anchor.x;body.Y=anchor.y;if(detach){RescueCargoId=null;RescueCargoDragging=false;}else if(RescueCargoId==id&&RescueCargoDragging&&RescuePosition.HasValue)rescueCargoOffset=new Vector2Int(anchor.x-RescuePosition.Value.x,anchor.y-RescuePosition.Value.y);
        SyncWaterPositions();MovementObserved?.Invoke(id,from,anchor,oldSpaces,body.Spaces,true);return true;
    }
    bool PreviewRescueRecovery(Vector2Int cell,int spaces,int mode=0,int attachId=0,bool dragging=false){
        if(!HasRemainsRecovery&&playerRecoverySpaces==0&&monsterRecoverySpaces==0&&auxiliaryRecoverySpaces.Count==0)return true;var oldRescue=RescuePosition;int oldSpaces=RescueSpaces;var oldCargo=RescueCargoId;bool oldDrag=RescueCargoDragging;var oldOffset=rescueCargoOffset;int? movedCargo=mode==1?(int?)attachId:oldCargo;Vector2Int oldBody=Vector2Int.zero;int ignored;if(movedCargo.HasValue&&!CargoBody(movedCargo.Value,out oldBody,out ignored))return false;
        try{RescuePosition=cell;RescueSpaces=spaces;if(mode==1){RescueCargoId=attachId;RescueCargoDragging=dragging;rescueCargoOffset=new Vector2Int(oldBody.x-cell.x,oldBody.y-cell.y);if(!dragging)SetCargoBody(attachId,cell);}else if(mode==2){SetCargoBody(oldCargo.Value,cell);RescueCargoId=null;RescueCargoDragging=false;RescuePosition=oldRescue;RescueSpaces=oldSpaces;}else if(oldCargo.HasValue)SetCargoBody(oldCargo.Value,cell+(oldDrag?oldOffset:Vector2Int.zero));return RecoverySafe(Player,Monster);}
        finally{RescuePosition=oldRescue;RescueSpaces=oldSpaces;RescueCargoId=oldCargo;RescueCargoDragging=oldDrag;rescueCargoOffset=oldOffset;if(movedCargo.HasValue)SetCargoBody(movedCargo.Value,oldBody);}
    }
    bool RescueRecoveryPathSafe(Vector2Int from,Vector2Int to){if(!HasRemainsRecovery&&playerRecoverySpaces==0&&monsterRecoverySpaces==0&&auxiliaryRecoverySpaces.Count==0)return true;foreach(var cell in MovementAnchors(from,to))if(!PreviewRescueRecovery(cell,RescueSpaces))return false;return true;}
    void SetReincarnationBody(int actor,Vector2Int anchor,int spaces){if(actor==0){Player=anchor;PlayerSpaces=spaces;}else if(actor==-1){Monster=anchor;MonsterSpaces=spaces;}else{RescuePosition=anchor;RescueSpaces=spaces;}}
    public bool CanReincarnateAt(bool player,Vector2Int anchor,int spaces)=>CanReincarnateAt(player?0:-1,anchor,spaces);
    public bool CanReincarnateAt(int actor,Vector2Int anchor,int spaces,int retainedRecoverySpaces=0,bool clone=false)
    {
        Vector2Int old;int oldSpaces;if((actor!=0&&actor!=-1&&actor!=RescueId)||!CargoBody(actor,out old,out oldSpaces))return false;
        if(retainedRecoverySpaces<0||retainedRecoverySpaces>4||!Locked||!Remains.CanAdd||spaces<1||spaces>4||(actor==0||actor==-1)&&IsContained(actor==0)||RescueCargoId==actor||actor==0&&Riding||!Inside(anchor,spaces)||!clone&&BodyDistance(old,oldSpaces,anchor,spaces)>5||Overlap(old,oldSpaces,anchor,spaces)||!SummonFootprintClear(anchor,spaces,actor==RescueId?RescueId:0))return false;
        if(actor!=0&&Overlap(anchor,spaces,Player,OccupiedSpaces(true))||actor!=-1&&Overlap(anchor,spaces,Monster,OccupiedSpaces(false)))return false;
        int recovery=actor==0?playerRecoverySpaces:actor==-1?monsterRecoverySpaces:0;
        pendingRemains=new RetainedRemains(Remains.NextId,actor,old.x,old.y,oldSpaces,"待保留躯体",new BodyWeight(),0,false);
        pendingRemainsRecovery=retainedRecoverySpaces;int pendingScene=SceneOf(pendingRemains.Id);SetActorScene(pendingRemains.Id,SceneOf(actor));
        try{SetReincarnationBody(actor,anchor,spaces);if(actor==0)playerRecoverySpaces=0;else if(actor==-1)monsterRecoverySpaces=0;return RecoverySafe(Player,Monster);}
        finally{SetReincarnationBody(actor,old,oldSpaces);if(actor==0)playerRecoverySpaces=recovery;else if(actor==-1)monsterRecoverySpaces=recovery;SetActorScene(pendingRemains.Id,pendingScene);pendingRemains=null;pendingRemainsRecovery=0;}
    }
    public RetainedRemains ReincarnateAt(bool player,Vector2Int anchor,int spaces,string name,BodyWeight former,int armorIndex,bool shield)=>ReincarnateAt(player?0:-1,anchor,spaces,name,former,armorIndex,shield);
    public RetainedRemains ReincarnateAt(int actor,Vector2Int anchor,int spaces,string name,BodyWeight former,int armorIndex,bool shield,int retainedRecoverySpaces=0,bool clone=false)
    {
        if(former==null||!former.Known||!CanReincarnateAt(actor,anchor,spaces,retainedRecoverySpaces,clone))return null;Vector2Int old;int oldSpaces;CargoBody(actor,out old,out oldSpaces);
        var body=Remains.Add(actor,old.x,old.y,oldSpaces,name,former,armorIndex,shield);if(body==null)return null;
        SetActorScene(body.Id,SceneOf(actor));SetReincarnationBody(actor,anchor,spaces);if(actor==0)playerRecoverySpaces=0;else if(actor==-1)monsterRecoverySpaces=0;
        SyncWaterPositions();MovementObserved?.Invoke(actor,old,anchor,oldSpaces,spaces,true);return body;
    }
}
