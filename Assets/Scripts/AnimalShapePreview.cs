using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed partial class TrainingGame
{
    // Previews physical bodies only. Caster resources, range/sight and final map geometry are separate gates.
    string AnimalPreviewFormError(BeastRecord form)
    {
        if(form==null)return "缺少野兽形态资料。";
        if(BeastSizeIndex(form)>3||form.challenge<0||form.challenge>4)return "动物形态只能选择大型或更小、CR不超过4的野兽。";
        if(form.fly>0||BeastAttack.Find(form.name)==null)return "该野兽完整战斗动作尚未接入，或属于暂缓的飞行形态。";
        return "";
    }
    bool TryPreviewAnimalBeginForms(IReadOnlyList<AnimalShapesSession.Target> targets,
        out IReadOnlyDictionary<int,BeastRecord> bodies,out string error)
    {
        bodies=null;error="";
        if(!AnimalShapesLifetimeState.CanBegin(targets,worldRounds)){error="所选目标或形态已失效，死亡目标不能参与变形；不消耗动作。";return false;}
        var result=new Dictionary<int,BeastRecord>();var changes=new List<AnimalShapesSession.Change>();
        foreach(var target in targets)
        {
            var form=FindBeast(target.InitialForm);error=AnimalPreviewFormError(form);if(error!="")return false;
            if(target.InitialTemporaryHp!=form.hp){error="形态生命资料已变化，请重新选择。";return false;}
            changes.Add(new AnimalShapesSession.Change(target.Actor,target.Identity,target.InitialForm,true));
            // A weaker new same-name spell does not replace either the old winner or a newer different spell.
            result.Add(target.Actor,AnimalShapeLayers.NewCastWouldWin(target.Actor,target.Identity,target.InitialForm,worldRounds)?form:CurrentBeastBody(target.Actor));
        }
        error=AnimalBatchBoundaryError(null,changes);if(error!="")return false;
        bodies=new ReadOnlyDictionary<int,BeastRecord>(result);return true;
    }
    bool TryPreviewAnimalLaterForms(AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Change> changes,
        out IReadOnlyDictionary<int,BeastRecord> bodies,out string error)
    {
        bodies=null;error="";
        if(!AnimalShapesLifetimeState.CanTransform(session,changes,worldRounds)){error="所选目标已失效、死亡或不同意变形，整批操作未消耗动作。";return false;}
        var result=new Dictionary<int,BeastRecord>();
        foreach(var change in changes)
        {
            var selected=FindBeast(change.Form);error=AnimalPreviewFormError(selected);if(error!="")return false;
            var winner=AnimalShapeLayers.PreviewChange(session,changes,change.Actor,change.Identity,worldRounds);
            if(winner!=null&&winner.Session==session){result.Add(change.Actor,selected);continue;}
            ShapeChangeLayer animal=null;
            if(winner!=null)
            {
                var target=winner.Session.Find(change.Actor,change.Identity,worldRounds);
                if(target==null){error="形态来源已失效，请重新选择。";return false;}
                animal=new ShapeChangeLayer(change.Actor,change.Identity,winner.Session,ShapeChangeKind.AnimalShapes,
                    winner.Form,target.AppliedOrder,target.AppliedAt,winner.Session.Expires);
            }
            var visible=ResolveTransformationWithAnimal(change.Actor,animal);
            result.Add(change.Actor,visible==null?null:FindBeast(visible.Form));
        }
        error=AnimalBatchBoundaryError(session,changes);if(error!="")return false;
        bodies=new ReadOnlyDictionary<int,BeastRecord>(result);return true;
    }
    BeastRecord PreviewAnimalReversionBody(int actor)
    {
        var layer=ResolveTransformationWithAnimal(actor,null);
        return layer==null?null:FindBeast(layer.Form);
    }
}
