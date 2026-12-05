using System.Collections.Generic;

public sealed partial class TrainingGame
{
    const string ShapeSizeBoundaryMessage="原形或仍可能恢复的形态会超出微型至超巨型的体型边界，不能施放；不消耗动作。";
    int OriginalShapeSize(int actor)=>actor==0?NaturalPlayerSize:actor==-1?monsterProfile.SizeIndex:
        actor==BattleMap.RescueId?rescueCarrier.BaseSize:FindSummon(actor)?.BaseSize??-1;
    int CurrentShapeBaseSize(int actor,bool includePolymorph=true)
    {
        var current=CurrentTransformation(actor,includePolymorph:includePolymorph);
        return current==null?OriginalShapeSize(actor):BeastSizeIndex(FindBeast(current.Form));
    }
    IReadOnlyList<string> PossibleBeastForms(int actor,bool includePolymorph=true,AnimalShapesSession projected=null,
        IReadOnlyList<AnimalShapesSession.Change> changes=null,bool includeWild=true,bool includeAnimal=true)
    {
        var names=new HashSet<string>();
        if(includeWild&&actor==0&&wildForm!=null&&worldRounds<wildShapeEndsAt&&combat.PlayerHp>0&&!combat.PlayerDead)names.Add(wildForm.name);
        if(includePolymorph&&polymorph.Active&&(polymorph.TargetPlayer?0:-1)==actor&&worldRounds<polymorph.Expires)names.Add(polymorph.Form);
        if(includeAnimal&&animalShapeLayers!=null)foreach(var name in animalShapeLayers.PossibleForms(actor,FriendsIdentity(actor),worldRounds,projected,changes))names.Add(name);
        return new List<string>(names).AsReadOnly();
    }
    IReadOnlyList<int> PossibleShapeSizes(int actor,bool includePolymorph=true,AnimalShapesSession projected=null,
        IReadOnlyList<AnimalShapesSession.Change> changes=null,bool includeWild=true,bool includeAnimal=true)
    {
        var sizes=new HashSet<int>{OriginalShapeSize(actor)};
        foreach(var name in PossibleBeastForms(actor,includePolymorph,projected,changes,includeWild,includeAnimal))
        {var form=FindBeast(name);sizes.Add(form==null?-1:BeastSizeIndex(form));}
        return new List<int>(sizes).AsReadOnly();
    }
    // Future masks exclude an obsolete form replaced by this batch, but include hidden sources and size-spell expiry.
    int AnimalRecoverySizeMask(int actor,AnimalShapesSession session=null,IReadOnlyList<AnimalShapesSession.Change> changes=null,BeastRecord initial=null,bool revertAll=false,bool includePolymorph=true)
    {
        var sizes=new List<int>(PossibleShapeSizes(actor,includePolymorph:includePolymorph,projected:session,changes:changes,includeAnimal:!revertAll));
        if(initial!=null)sizes.Add(BeastSizeIndex(initial));
        int delta=(actor==0||actor==-1)&&sizeChange.Applies(actor==0)&&worldRounds<sizeChange.Expires?sizeChange.Delta:0,mask=0;
        foreach(int size in sizes)
        {
            if(size<0||size>5)return 0;mask|=1<<size;
            if(delta==0)continue;int changed=SizeChangeEffect.ChangedSize(size,delta);if(changed<0)return 0;mask|=1<<changed;
        }
        return mask;
    }
    bool SizeChangeRecoveryLegal(bool player,int delta)=>SizeChangeEffect.AllFormsLegal(
        PossibleShapeSizes(player?0:-1,includePolymorph:false),delta);
    string NewShapeBoundaryError(int actor,int newSize,bool replacingWild=false)
    {
        int delta=(actor==0||actor==-1)&&sizeChange.Applies(actor==0)&&worldRounds<sizeChange.Expires?sizeChange.Delta:0;
        var sizes=new List<int>(PossibleShapeSizes(actor,includeWild:!replacingWild));sizes.Add(newSize);
        return SizeChangeEffect.AllFormsLegal(sizes,delta)?"":ShapeSizeBoundaryMessage;
    }
    int ShapeRecoverySpaces(bool player,int baseSize,int delta,bool replacingWild=false)
    {
        int maximum=1;var sizes=new List<int>(PossibleShapeSizes(player?0:-1,includePolymorph:false,includeWild:!replacingWild));sizes.Add(baseSize);
        foreach(int size in sizes){if(size<0||size>5)continue;maximum=System.Math.Max(maximum,CreatureProfile.SpacesForSize(size));int changed=SizeChangeEffect.ChangedSize(size,delta);if(changed>=0)maximum=System.Math.Max(maximum,CreatureProfile.SpacesForSize(changed));}
        return maximum;
    }
    int ShapeRecoveryWithoutSizeChange(bool player)
    {int maximum=1;foreach(int size in PossibleShapeSizes(player?0:-1))if(size>=0&&size<=5)maximum=System.Math.Max(maximum,CreatureProfile.SpacesForSize(size));return maximum;}
    string AnimalBatchBoundaryError(AnimalShapesSession session,IReadOnlyList<AnimalShapesSession.Change> changes)
    {
        if(changes==null||changes.Count==0)return "请选择变形目标。";
        foreach(var change in changes)
        {
            if(change==null||!change.Willing||!object.ReferenceEquals(change.Identity,FriendsIdentity(change.Actor)))return "目标资料或变形意愿已失效。";
            var form=FindBeast(change.Form);if(form==null)return "缺少形态资料。";
            int delta=(change.Actor==0||change.Actor==-1)&&sizeChange.Applies(change.Actor==0)&&worldRounds<sizeChange.Expires?sizeChange.Delta:0;
            var sizes=new List<int>(PossibleShapeSizes(change.Actor,projected:session,changes:changes));sizes.Add(BeastSizeIndex(form));
            if(!SizeChangeEffect.AllFormsLegal(sizes,delta))return ShapeSizeBoundaryMessage;
        }
        return "";
    }
}
