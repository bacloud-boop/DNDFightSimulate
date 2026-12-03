using System;

public sealed partial class TrainingGame
{
    // Physical data follows the visible transformation, independently of covered sources' timers.
    BeastRecord CurrentBeastBody(int actor)
    {
        var layer=CurrentTransformation(actor);
        return layer==null?null:FindBeast(layer.Form);
    }
    bool FormReplacesStatistics(int actor)
    {
        var layer=CurrentTransformation(actor);
        return layer!=null&&layer.Kind!=ShapeChangeKind.WildShape;
    }
    BeastRecord PlayerBeast=>CurrentBeastBody(0);
    BeastRecord MonsterBeast=>CurrentBeastBody(-1);
    bool PlayerInBeastForm=>PlayerBeast!=null;
    bool MonsterInBeastForm=>MonsterBeast!=null;
    BeastAttack CurrentMonsterNaturalAttack=>MonsterInBeastForm?BeastAttack.Find(MonsterBeast.name):null;
    bool CanCastInCurrentForm
    {
        get {var layer=CurrentTransformation(0);return layer==null||layer.Kind==ShapeChangeKind.WildShape&&classes[11]>=18;}
    }
    bool FormAllowsVerbalCommands(int actor,long beforeOrder=long.MaxValue)
    {
        var layer=CurrentTransformation(actor,beforeOrder);
        if(layer==null)return true;
        // Animal Shapes retains the lower layer's current communication, rather than restoring speech itself.
        return layer.Kind==ShapeChangeKind.AnimalShapes&&FormAllowsVerbalCommands(actor,layer.AppliedOrder);
    }
    int BodyWalkSpeed(int actor,int fallback)=>CurrentBeastBody(actor)?.walk??fallback;
    int BodyDarkvision(int actor,int original,int spellRange)
    {
        var form=CurrentBeastBody(actor);
        return Math.Max(form==null?original:form.darkvision,spellRange);
    }
    int BodyBlindsight(int actor)=>CurrentBeastBody(actor)?.blindsight??0;
}
