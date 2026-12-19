using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;
public sealed partial class TrainingGame
{
    int stoneChoice,stoneActor;
    List<Vector2Int> stoneOptions;
    Vector2 stoneScroll;
    void DrawStoneEscape()
    {
        Surface(new Rect(440,160,730,570),paperTexture);
        GUILayout.BeginArea(new Rect(470,190,670,510));
        GUILayout.Label("石墙围困 · "+TransitActorName(stoneActor)+"敏捷豁免成功",heading);
        if(GUILayout.Button("保留反应，留在原处",button))stoneChoice=-1;
        stoneScroll=GUILayout.BeginScrollView(stoneScroll);
        for(int i=0;i<stoneOptions.Count;i++)
            if(GUILayout.Button("消耗反应 · 移至列"+(stoneOptions[i].x+1)+" 行"+(stoneOptions[i].y+1),button))stoneChoice=i+1;
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    HashSet<Vector2Int> StoneOutside(WallGeometry wall,int size)
    {
        var cells=new HashSet<Vector2Int>();
        var queue=new Queue<Vector2Int>();
        int max=map.Size-size;
        for(int y=0;y<=max;y++)for(int x=0;x<=max;x++)
        {
            var p=new Vector2Int(x,y);
            if((x==0||y==0||x==max||y==max)&&!wall.Cuts(p,size)&&!WallAt(p,size)){cells.Add(p);queue.Enqueue(p);}
        }
        while(queue.Count>0)
        {
            var cell=queue.Dequeue();
            foreach(var d in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
            {
                var p=cell+d;
                if(!map.Inside(p,size)||cells.Contains(p)||wall.Cross(P.Center(cell,size),P.Center(p,size),size*.5)||PhysicalWall(cell,p,size))continue;
                cells.Add(p);queue.Enqueue(p);
            }
        }
        return cells;
    }
    IEnumerator EscapeStoneEnclosure(WallPlan plan)
    {
        foreach(int id in BreathActors())
        {
            if(!WallBody(id,out var from,out int n)||map.Riding&&id==map.RiderMountId)continue;
            var unit=FindSummon(id);
            int speed=id==0?map.PlayerSpeed:id==-1?combat.MonsterSpeed:id==BattleMap.RescueId?rescueCarrier.EffectiveSpeed:unit.EffectiveSpeed;
            bool ready=id==0?combat.PlayerReactionAvailable&&!combat.PlayerReactionsBlocked:id==-1?combat.MonsterReactionAvailable&&!combat.MonsterReactionsBlocked:id==BattleMap.RescueId?rescueCarrier.ReactionAvailable:unit.ReactionAvailable;
            if(speed<=0||!ready)continue;
            var outside=StoneOutside(plan.Wall,n);
            if(outside.Contains(plan.Moves.TryGetValue(id,out var pushed)?pushed:from))continue;
            var options=new List<Vector2Int>();
            foreach(var p in outside)
            {
                if(BattleMap.FeetBetween(from,p)>speed||!map.WallEscapeClear(id,from,p,n)||!map.CanWallShift(id,p,n))continue;
                bool occupied=false;
                foreach(var move in plan.Moves)if(move.Key!=id && map.MovementBody(move.Key,out _,out int m)&&BattleMap.Overlap(p,n,move.Value,m))occupied=true;
                if(!occupied)options.Add(p);
            }
            if(options.Count==0)continue;
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(id,0,plan.Wall.Dc,failed,"石墙术围困",1);
            if(failed.Contains(id))continue;
            options.Sort((a,b)=>BattleMap.FeetBetween(from,a).CompareTo(BattleMap.FeetBetween(from,b)));
            stoneActor=id;stoneChoice=0;stoneOptions=options;
            try{while(stoneChoice==0)yield return null;}finally{stoneOptions=null;}
            if(stoneChoice<1)continue;
            bool spent=id==0||id==-1?combat.TryUseReaction(id==0):id==BattleMap.RescueId?rescueCarrier.TryUseReaction():unit.UseReaction();
            if(spent)plan.Moves[id]=options[stoneChoice-1];
        }
    }
}
