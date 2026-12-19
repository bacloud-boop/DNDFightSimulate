using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckWoodland()
    {
        var g=new TrainingGame();
        g.page="battle";
        g.map.Select(2);
        AssertHide(g.map.Place(false,new Vector2Int(2,0)) && g.map.Lock(),"woodland map");
        g.map.MovementObserved+=g.ObserveWoodlandMovement;
        g.CastWoodland(2,5);
        AssertHide(!g.WhispersSafeCell(-1,g.map.Monster,1),"forced escape avoids the aura");
        AssertHide(g.startStatuses.Count==1 && g.combat.MonsterSpeed==30,"visible initial target, no slow");
        var prompt=g.ResolveWoodland(-1,g.woodlandRevision);
        AssertHide(prompt.MoveNext() && g.woodlandPrompt,"may decline");
        g.woodlandChoice=2;
        g.RunHide(prompt);
        g.startStatuses.Clear();
        AssertHide(g.WoodlandEndAvailable(-1),"decline does not spend save");
        g.vision.BaseLight=2;
        AssertHide(!g.WoodlandEndAvailable(-1),"cannot see target");
        g.vision.BaseLight=0;
        AssertHide(g.map.TeleportPlayer(new Vector2Int(6,0),30) && g.map.TeleportPlayer(new Vector2Int(4,0),30) && g.startStatuses.Count==1,"moving aura enters target");
        prompt=g.ResolveWoodland(-1,g.woodlandRevision);
        AssertHide(prompt.MoveNext(),"entry prompt");
        g.woodlandChoice=1;
        g.results.Enqueue(20);
        for(int i=0;i<6;i++)g.results.Enqueue(3);
        g.RunHide(prompt);
        AssertHide(g.combat.Hp==991 && !g.WoodlandEndAvailable(-1),"upcast half damage, limit per turn");
        g.terrainTurn++;
        AssertHide(g.WoodlandEndAvailable(-1),"new turn available");
        g.WoodlandDisengage();
        AssertHide(!g.combat.BonusActionAvailable && g.combat.ActionAvailable && g.haste.Disengaged,"bonus disengage");
        g.EndConcentration("test");
        AssertHide(g.startStatuses.Count==0 && !g.WoodlandActive && g.haste.Disengaged,"disengage lasts after focus ends");
        g.ApplySharedTurnEnd(0);
        AssertHide(!g.haste.Disengaged,"expires at turn end");
        System.Console.WriteLine("PASS: Woodland spirit visibility, choice, movement, damage, limit and disengage");
    }
}
