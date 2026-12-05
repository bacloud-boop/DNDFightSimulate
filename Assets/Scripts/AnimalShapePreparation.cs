using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

public sealed partial class TrainingGame
{
    // An immutable proposal only: no action, source, duration or first-HP opportunity is consumed here.
    sealed class PreparedAnimalShape
    {
        public long At{get;}public long Generation{get;}public AnimalShapesSession Session{get;}
        public IReadOnlyList<AnimalShapesSession.Target> Targets{get;}
        public IReadOnlyList<AnimalShapesSession.Change> Changes{get;}
        public int? RevertActor{get;}
        public IReadOnlyDictionary<int,Vector2Int> Anchors{get;}
        public BattleMap.ShapeGroupPlan Geometry{get;}
        public PreparedAnimalShape(long at,AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Target> targets,
            IReadOnlyList<AnimalShapesSession.Change> changes,BattleMap.ShapeGroupPlan geometry,IReadOnlyDictionary<int,Vector2Int> anchors,int? revertActor=null)
        {At=at;Session=session;Generation=session?.Generation??0;Targets=targets;Changes=changes;Geometry=geometry;RevertActor=revertActor;
            var copy=new Dictionary<int,Vector2Int>();if(anchors!=null)foreach(var anchor in anchors)copy.Add(anchor.Key,anchor.Value);Anchors=new ReadOnlyDictionary<int,Vector2Int>(copy);}
    }
    bool TryPrepareAnimalGeometry(IReadOnlyDictionary<int,BeastRecord> visible,
        AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Change> changes,
        IReadOnlyList<AnimalShapesSession.Target> initial,bool revertAll,
        IReadOnlyDictionary<int,Vector2Int> anchors,out BattleMap.ShapeGroupPlan plan,out string error,bool restoring=false,int? releaseCargo=null,bool includePolymorph=true)
    {
        plan=null;error="";var desired=new List<BattleMap.ShapePlacement>();var fixedAnchors=new HashSet<int>();
        if(anchors!=null)foreach(var anchor in anchors)
        {if(!visible.ContainsKey(anchor.Key)){error="落位选择包含未选中的目标。";return false;}fixedAnchors.Add(anchor.Key);}
        foreach(var pair in visible)
        {
            Vector2Int cell;int spaces;
            if(!map.TryGetShapeBody(pair.Key,out cell,out spaces)){error="目标已离开当前场景，请重新选择。";return false;}
            if(anchors!=null&&anchors.ContainsKey(pair.Key))cell=anchors[pair.Key];
            BeastRecord added=null;
            if(initial!=null)foreach(var target in initial)if(target.Actor==pair.Key){added=FindBeast(target.InitialForm);break;}
            int mask=AnimalRecoverySizeMask(pair.Key,session,changes,added,revertAll,includePolymorph);
            var current=PreviewAnimalCarryProfile(pair.Key,pair.Value);
            var recovery=AnimalRecoveryCarryProfile(pair.Key,session,changes,added,revertAll,includePolymorph);
            if(mask==0||current==null||recovery==null){error="形态或恢复原形的资料不完整，未消耗动作。";return false;}
            int maximum=5;while(maximum>0&&(mask&(1<<maximum))==0)maximum--;
            desired.Add(new BattleMap.ShapePlacement(pair.Key,cell,current.BodySize,maximum,current,recovery,mask));
        }
        if(!(restoring?map.TryFindShapeRestoration(desired,releaseCargo,out plan):map.TryFindShapeGroup(desired,fixedAnchors,out plan)))
        {error=map.ShapeLoadError!=""?map.ShapeLoadError:"所选形态没有整批合法落位，或无法为后续复原保留空间；未消耗动作。";return false;}
        return true;
    }
    bool TryPrepareAnimalBegin(IReadOnlyList<AnimalShapesSession.Target> targets,
        IReadOnlyDictionary<int,Vector2Int> anchors,out PreparedAnimalShape prepared,out string error)
    {
        prepared=null;error="";if(targets==null){error="请选择变形目标。";return false;}
        var copy=new List<AnimalShapesSession.Target>();foreach(var target in targets)
        {if(target==null){error="目标资料已失效。";return false;}copy.Add(new AnimalShapesSession.Target(target.Actor,target.Identity,target.InitialForm,target.InitialTemporaryHp));}
        var snapshot=copy.AsReadOnly();IReadOnlyDictionary<int,BeastRecord> visible;BattleMap.ShapeGroupPlan geometry;
        if(!TryPreviewAnimalBeginForms(snapshot,out visible,out error)||!TryPrepareAnimalGeometry(visible,null,null,snapshot,false,anchors,out geometry,out error))return false;
        prepared=new PreparedAnimalShape(worldRounds,null,snapshot,null,geometry,anchors);return true;
    }
    bool TryPrepareAnimalLater(AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Change> changes,
        IReadOnlyDictionary<int,Vector2Int> anchors,out PreparedAnimalShape prepared,out string error)
    {
        prepared=null;error="";if(changes==null){error="请选择变形目标。";return false;}
        var copy=new List<AnimalShapesSession.Change>();foreach(var change in changes)
        {if(change==null){error="目标资料已失效。";return false;}copy.Add(new AnimalShapesSession.Change(change.Actor,change.Identity,change.Form,change.Willing));}
        var snapshot=copy.AsReadOnly();IReadOnlyDictionary<int,BeastRecord> visible;BattleMap.ShapeGroupPlan geometry;
        if(!TryPreviewAnimalLaterForms(session,snapshot,out visible,out error)||!TryPrepareAnimalGeometry(visible,session,snapshot,null,false,anchors,out geometry,out error))return false;
        prepared=new PreparedAnimalShape(worldRounds,session,null,snapshot,geometry,anchors);return true;
    }
    bool TryPrepareAnimalRevert(int actor,IReadOnlyDictionary<int,Vector2Int> anchors,
        out PreparedAnimalShape prepared,out string error)
    {
        prepared=null;error="";
        if(!AnimalShapeLayers.CanRevertAll(actor,FriendsIdentity(actor),worldRounds)){error="目标当前没有可主动退出的动物形态。";return false;}
        var visible=new Dictionary<int,BeastRecord>{{actor,PreviewAnimalReversionBody(actor)}};BattleMap.ShapeGroupPlan geometry;
        if(!TryPrepareAnimalGeometry(visible,null,null,null,true,anchors,out geometry,out error))return false;
        prepared=new PreparedAnimalShape(worldRounds,null,null,null,geometry,anchors,actor);return true;
    }
}
