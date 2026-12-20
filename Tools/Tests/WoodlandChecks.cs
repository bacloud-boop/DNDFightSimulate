using UnityEngine;
public sealed partial class TrainingGame
{
    static void CheckWoodland()
    {
        var g=WallGame();
        int before=g.combat.Hp;
        g.results.Enqueue(20);
        for(int i=0;i<6;i++)g.results.Enqueue(1);
        g.RunHide(g.CastStorm(g.map.Monster,1,6));
        AssertHide(g.combat.Hp==before-2&&g.ActorBlinded(-1)&&g.ActorDeafened(-1)&&!g.ActorBlinded(0),"storm splits odd half damage, sensory conditions on success");
        AssertHide(!g.StormEndAvailable(-1),"no second storm save on turn of cast");
        g.terrainTurn++;
        g.ObserveStorm(-1,new Vector2Int(3,0),g.map.Monster,1,1,false);
        g.QueueStorm(-1);
        AssertHide(g.startStatuses.Count==1,"single storm entry");
        g.results.Enqueue(1);
        for(int i=0;i<6;i++)g.results.Enqueue(2);
        g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==before-14&&!g.StormEndAvailable(-1),"storm full damage");
        g.EndConcentration("test");
        AssertHide(!g.ActorBlinded(-1)&&!g.ActorDeafened(-1),"no lingering blindness");
        g=MindGame();
        g.CastWoodland(1,5,true);
        int hp=g.combat.Hp;
        AssertHide(g.startStatuses.Count==1&&!g.WoodlandCanDisengage&&g.concentrationExpiresWorld==10,"regal aura distinct from woodland disengage");
        var choice=g.ResolveWoodland(-1,g.woodlandRevision);
        g.startStatuses.Clear();
        g.results.Enqueue(1);
        for(int i=0;i<4;i++)g.results.Enqueue(2);
        while(choice.MoveNext()){
            if(choice.Current is System.Collections.IEnumerator nested){
                if(nested.GetType().Name.Contains("ChooseRegalPush")){
                    AssertHide(nested.MoveNext()&&g.regalPrompt,"push optional");
                    g.regalFeet=10;
                }
                g.RunHide(nested);
            }else if(g.woodlandPrompt)g.woodlandChoice=1;
            else throw new System.Exception("unexpected royal choice");
        }
        AssertHide(g.combat.Hp==hp-8&&g.combat.MonsterProne&&g.map.Monster.x==3&&!g.WoodlandEligible(-1),"regal damage, prone, push and one save per turn");
        g=new TrainingGame();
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
