using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public sealed class ShapeProjection
    {
        public int Actor{get;}public Vector2Int Anchor{get;}public int BodySpaces{get;}public int OccupiedSpaces{get;}
        internal ShapeProjection(int actor,Vector2Int anchor,int body,int occupied){Actor=actor;Anchor=anchor;BodySpaces=body;OccupiedSpaces=occupied;}
    }
    public sealed class ShapeGroupPlan
    {
        // Placements are valid inputs. Projections describe automatic mount/cargo results and are display-only.
        public IReadOnlyList<ShapePlacement> Placements{get;}public IReadOnlyList<ShapeProjection> Projections{get;}
        internal ShapeGroupPlan(IReadOnlyList<ShapePlacement> placements,IReadOnlyList<ShapeProjection> projections){Placements=placements;Projections=projections;}
    }
    void AddShapeProjection(List<ShapeProjection> result,HashSet<int> seen,int actor)
    {
        if(!seen.Add(actor))return;Vector2Int cell;int spaces;
        if(!ShapeBody(actor,out cell,out spaces)&&!CargoBody(actor,out cell,out spaces))return;
        int body=actor==0?playerBodySpaces:spaces;
        var remains=Remains.Find(actor);
        int occupied=actor==0?OccupiedSpaces(true):actor==-1?OccupiedSpaces(false):remains!=null?RemainsSpaces(remains):spaces;
        result.Add(new ShapeProjection(actor,cell,body,occupied));
    }
    IReadOnlyList<ShapeProjection> CaptureShapeProjections(IReadOnlyList<ShapePlacement> placements,Vector2Int oldPlayer,int oldPlayerSpaces,int oldMount,int? oldCargo,Vector2Int oldCargoCell,int oldCargoSpaces)
    {
        var result=new List<ShapeProjection>();var seen=new HashSet<int>();foreach(var placement in placements)AddShapeProjection(result,seen,placement.Actor);
        if(Player!=oldPlayer||PlayerSpaces!=oldPlayerSpaces||riderMountId!=oldMount)AddShapeProjection(result,seen,0);
        if(oldCargo.HasValue&&RescueCargoId==oldCargo){Vector2Int cell;int spaces;if(CargoBody(oldCargo.Value,out cell,out spaces)&&(cell!=oldCargoCell||spaces!=oldCargoSpaces))AddShapeProjection(result,seen,oldCargo.Value);}
        return result.AsReadOnly();
    }
    public bool TryPreviewShapeGroup(IReadOnlyList<ShapePlacement> placements,out ShapeGroupPlan plan)
        =>PreviewShapeGroup(placements,false,null,out plan);
    bool PreviewShapeGroup(IReadOnlyList<ShapePlacement> placements,bool restoring,int? releaseCargo,out ShapeGroupPlan plan)
    {
        plan=null;if(placements==null)return false;var copy=new List<ShapePlacement>(placements).AsReadOnly();IReadOnlyList<ShapeProjection> projection=null;
        if(!EvaluateShapeGroup(copy,null,null,false,capture:bodies=>projection=bodies,restoring:restoring,releaseCargo:releaseCargo))return false;
        plan=new ShapeGroupPlan(copy,projection);return true;
    }
    sealed class ShapeOptions {public ShapePlacement Body;public int InputIndex;public readonly List<ShapePlacement> Candidates=new List<ShapePlacement>();}
    bool ShapeHasIndependentGround(int actor,int? releaseCargo=null)=>actor==releaseCargo||!(actor==0&&Riding)&&!((actor==0||actor==-1)&&IsCarried(actor==0));
    bool ClearOfUnchangedBodies(ShapePlacement candidate,HashSet<int> selected,HashSet<int> follows,int? releaseCargo)
    {
        if(!ShapeHasIndependentGround(candidate.Actor,releaseCargo))return true;
        foreach(var body in TransitBodies(candidate.Actor))if(!selected.Contains(body.Id)&&!follows.Contains(body.Id)&&Overlap(candidate.Anchor,candidate.Spaces,body.Cell,body.Spaces))return false;
        foreach(var body in AllRemains())if(!follows.Contains(body.Id)&&Overlap(candidate.Anchor,candidate.Spaces,new Vector2Int(body.X,body.Y),RemainsSpaces(body)))return false;
        return true;
    }
    public bool TryFindShapeGroup(IReadOnlyList<ShapePlacement> desired,out ShapeGroupPlan plan)=>TryFindShapeGroup(desired,null,out plan);
    public bool TryFindShapeGroup(IReadOnlyList<ShapePlacement> desired,ISet<int> fixedAnchors,out ShapeGroupPlan plan)
        =>FindShapeGroup(desired,fixedAnchors,false,null,out plan);
    public bool TryFindShapeRestoration(IReadOnlyList<ShapePlacement> desired,int? releaseCargo,out ShapeGroupPlan plan)
        =>FindShapeGroup(desired,null,true,releaseCargo,out plan);
    bool FindShapeGroup(IReadOnlyList<ShapePlacement> desired,ISet<int> fixedAnchors,bool restoring,int? releaseCargo,out ShapeGroupPlan plan)
    {
        plan=null;if(!Locked||HasContainedCreature||shapeNotificationPending||desired==null||desired.Count==0)return false;
        var inputs=new List<ShapePlacement>(desired);var selected=new HashSet<int>();var fixedCopy=fixedAnchors==null?new HashSet<int>():new HashSet<int>(fixedAnchors);
        foreach(var body in inputs)if(body==null||!body.Valid||!selected.Add(body.Actor)||!OnScene(body.Actor))return false;
        if(releaseCargo.HasValue&&(!restoring||RescueCargoId!=releaseCargo||!selected.Contains(releaseCargo.Value)))return false;
        foreach(int actor in fixedCopy)if(!selected.Contains(actor))return false;
        var follows=new HashSet<int>();if(Riding&&(selected.Contains(0)||selected.Contains(riderMountId)))follows.Add(0);
        if(RescueCargoId.HasValue&&selected.Contains(RescueId))follows.Add(RescueCargoId.Value);
        var options=new List<ShapeOptions>();long required=0;
        for(int i=0;i<inputs.Count;i++)
        {
            var body=inputs[i];Vector2Int old;int oldSpaces;if(!ShapeBody(body.Actor,out old,out oldSpaces))return false;
            bool independent=ShapeHasIndependentGround(body.Actor,releaseCargo),fixedAnchor=fixedCopy.Contains(body.Actor),freeLanding=body.Actor==releaseCargo;
            if(!independent&&fixedAnchor)return false;
            var option=new ShapeOptions{Body=body,InputIndex=i};
            int minX=fixedAnchor?body.Anchor.x:freeLanding?0:independent?Math.Max(0,old.x-body.Spaces+1):old.x;
            int maxX=fixedAnchor?body.Anchor.x:freeLanding?Size-body.Spaces:independent?Math.Min(Size-body.Spaces,old.x+oldSpaces-1):old.x;
            int minY=fixedAnchor?body.Anchor.y:freeLanding?0:independent?Math.Max(0,old.y-body.Spaces+1):old.y;
            int maxY=fixedAnchor?body.Anchor.y:freeLanding?Size-body.Spaces:independent?Math.Min(Size-body.Spaces,old.y+oldSpaces-1):old.y;
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)
            {
                var cell=new Vector2Int(x,y);if(independent&&(!Inside(cell,body.Spaces)||!freeLanding&&!Overlap(cell,body.Spaces,old,oldSpaces)))continue;
                var candidate=new ShapePlacement(body.Actor,cell,body.SizeIndex,body.RecoverySizeIndex,body.CarryProfile,body.RecoveryCarryProfile,body.RecoverySizeMask);
                if(ClearOfUnchangedBodies(candidate,selected,follows,releaseCargo))option.Candidates.Add(candidate);
            }
            option.Candidates.Sort((a,b)=>{long ax=2L*a.Anchor.x+a.Spaces-2L*old.x-oldSpaces,ay=2L*a.Anchor.y+a.Spaces-2L*old.y-oldSpaces,bx=2L*b.Anchor.x+b.Spaces-2L*old.x-oldSpaces,by=2L*b.Anchor.y+b.Spaces-2L*old.y-oldSpaces;int distance=(ax*ax+ay*ay).CompareTo(bx*bx+by*by);return distance!=0?distance:a.Anchor.y!=b.Anchor.y?a.Anchor.y.CompareTo(b.Anchor.y):a.Anchor.x.CompareTo(b.Anchor.x);});
            if(option.Candidates.Count==0)return false;if(independent)required+=(long)body.Spaces*body.Spaces;options.Add(option);
        }
        if(required>(long)Size*Size)return false;
        options.Sort((a,b)=>a.Candidates.Count!=b.Candidates.Count?a.Candidates.Count.CompareTo(b.Candidates.Count):a.Body.Spaces!=b.Body.Spaces?b.Body.Spaces.CompareTo(a.Body.Spaces):a.InputIndex.CompareTo(b.InputIndex));
        return SearchShapeGroup(options,0,new ShapePlacement[inputs.Count],restoring,releaseCargo,out plan);
    }
    bool SearchShapeGroup(List<ShapeOptions> options,int index,ShapePlacement[] chosen,bool restoring,int? releaseCargo,out ShapeGroupPlan plan)
    {
        plan=null;if(index==options.Count)return PreviewShapeGroup(chosen,restoring,releaseCargo,out plan);
        var option=options[index];
        foreach(var candidate in option.Candidates)
        {
            bool clear=true;
            if(ShapeHasIndependentGround(candidate.Actor,releaseCargo))foreach(var other in chosen)if(other!=null&&ShapeHasIndependentGround(other.Actor,releaseCargo)&&Overlap(candidate.Anchor,candidate.Spaces,other.Anchor,other.Spaces)){clear=false;break;}
            if(!clear)continue;chosen[option.InputIndex]=candidate;
            if(SearchShapeGroup(options,index+1,chosen,restoring,releaseCargo,out plan))return true;
            chosen[option.InputIndex]=null;
        }
        return false;
    }
}
