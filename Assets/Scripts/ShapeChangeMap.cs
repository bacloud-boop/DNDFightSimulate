using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public sealed class ShapePlacement
    {
        public int Actor {get;}
        public Vector2Int Anchor {get;}
        public int SizeIndex {get;}
        public int RecoverySizeIndex {get;}
        public int RecoverySpaces=>CreatureProfile.SpacesForSize(RecoverySizeIndex);
        public int Spaces=>CreatureProfile.SpacesForSize(SizeIndex);
        public ShapePlacement(int actor,Vector2Int anchor,int sizeIndex,int recoverySizeIndex)
        {Actor=actor;Anchor=anchor;SizeIndex=sizeIndex;RecoverySizeIndex=recoverySizeIndex;}
    }

    sealed class ShapeMapSnapshot
    {
        public int Actor,Spaces;
        public Vector2Int Cell;
        public SummonedUnit Unit;
        public int? Override;
    }

    public bool CanTransformGroup(IReadOnlyList<ShapePlacement> placements)=>EvaluateShapeGroup(placements,null,null,false);

    // The associated form state is installed after payment and before water/terrain observers run.
    // The caller supplies a validated, synchronous commit without further resource expenditure.
    public bool TransformGroup(IReadOnlyList<ShapePlacement> placements,Func<bool> spendAction,Action installForms=null)
        =>EvaluateShapeGroup(placements,spendAction,installForms,true);

    bool EvaluateShapeGroup(IReadOnlyList<ShapePlacement> placements,Func<bool> spendAction,Action installForms,bool commit)
    {
        if(!Locked || HasContainedCreature || placements==null || placements.Count==0 || commit&&spendAction==null)return false;
        var snapshots=new List<ShapeMapSnapshot>();
        var ids=new HashSet<int>();
        ShapePlacement playerChange=null;
        foreach(var placement in placements)
        {
            if(placement==null || placement.SizeIndex<0 || placement.SizeIndex>5 || placement.RecoverySizeIndex<0 ||
                placement.RecoverySizeIndex>5 || !ids.Add(placement.Actor) || !OnScene(placement.Actor))return false;
            Vector2Int cell;int spaces;
            if(!MovementBody(placement.Actor,out cell,out spaces))return false;
            if(!(placement.Actor==0&&Riding) && !Overlap(placement.Anchor,placement.Spaces,cell,spaces))return false;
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

        var oldPlayer=Player;var oldMonster=Monster;var oldRescue=RescuePosition;
        int oldBody=playerBodySpaces,oldPlayerSpaces=PlayerSpaces,oldMonsterSpaces=MonsterSpaces,
            oldRescueSpaces=RescueSpaces,oldPr=playerRecoverySpaces,oldMr=monsterRecoverySpaces,oldMount=riderMountId;
        var oldRoots=new Dictionary<int,int>(auxiliaryRecoverySpaces);
        var oldIndices=new Dictionary<int,int>(recoverySizeIndices);
        var oldCargo=RescueCargoId;bool oldDrag=RescueCargoDragging;var oldOffset=rescueCargoOffset;
        Vector2Int oldCargoCell=Vector2Int.zero;int cargoSpaces;
        if(oldCargo.HasValue&&!CargoBody(oldCargo.Value,out oldCargoCell,out cargoSpaces))return false;
        bool keep=false;
        try
        {
            for(int i=0;i<placements.Count;i++)
            {
                var placement=placements[i];var snapshot=snapshots[i];
                recoverySizeIndices[placement.Actor]=placement.RecoverySizeIndex;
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
                if(RescueCargoDragging)anchor=new Vector2Int(anchor.x+rescueCargoOffset.x,anchor.y+rescueCargoOffset.y);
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
                if(!MovementBody(placement.Actor,out cell,out spaces) || !Inside(cell,spaces) ||
                    !SummonFootprintClear(cell,spaces,placement.Actor==0?riderMountId:placement.Actor))return false;
                if(placement.Actor!=0 && placement.Actor!=riderMountId && Overlap(cell,spaces,Player,OccupiedSpaces(true)) ||
                    placement.Actor!=-1 && Overlap(cell,spaces,Monster,OccupiedSpaces(false)))return false;
            }
            if(OccupiedSpaces(true)>0&&!Inside(Player,PlayerSpaces) || !SummonFootprintClear(Player,OccupiedSpaces(true),riderMountId) ||
                !RecoverySafe(Player,Monster))return false;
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
                foreach(var snapshot in snapshots)if(snapshot.Unit!=null)
                {snapshot.Unit.X=snapshot.Cell.x;snapshot.Unit.Y=snapshot.Cell.y;snapshot.Unit.ShapeSizeOverride=snapshot.Override;}
                RescueCargoId=oldCargo;RescueCargoDragging=oldDrag;rescueCargoOffset=oldOffset;
                if(oldCargo.HasValue)SetCargoBody(oldCargo.Value,oldCargoCell);
            }
        }

        SyncWaterPositions();
        foreach(var snapshot in snapshots)
        {
            Vector2Int cell;int spaces;
            if(MovementBody(snapshot.Actor,out cell,out spaces))
                MovementObserved?.Invoke(snapshot.Actor,snapshot.Cell,cell,snapshot.Spaces,spaces,true);
        }
        if(!ids.Contains(0) && (Player!=oldPlayer || PlayerSpaces!=oldPlayerSpaces))
            MovementObserved?.Invoke(0,oldPlayer,Player,oldPlayerSpaces,PlayerSpaces,true);
        return true;
    }
}
