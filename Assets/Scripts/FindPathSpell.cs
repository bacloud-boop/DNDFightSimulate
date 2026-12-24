using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string FindPathName="Find the Path",FindPathTitle="寻路术";
    bool pathFamiliar;
    string pathPlace="";
    sealed class KnownPlace
    {
        public string Name;
        public Vector2Int Cell;
        public int Scene;
    }
    KnownPlace guidingTo;
    List<Vector2Int> pathCells=new List<Vector2Int>();
    int pathDistance;
    Vector2Int pathFrom;
    int pathSpaces;
    float nextPathUpdate;
    void ClearGuidancePath()
    {
        guidingTo=null;pathCells.Clear();pathDistance=0;nextPathUpdate=0;
    }
    string FindPathError()
    {
        if(worldRounds>long.MaxValue-14410)return "世界时间超出范围。";
        if(minuteCast?.Name==FindPathName)return "已经在持续施放寻路术。";
        if(!VisionPoint(out var cell)||!map.Inside(cell,1))return "请输入当前地图上的固定地点。";
        if(string.IsNullOrWhiteSpace(pathPlace)||!pathFamiliar)return "请为固定地点命名，并确认施法者熟悉它。";
        return "";
    }
    void DrawPathChoice()
    {
        GUILayout.Label("同一位面的固定地点 · 名称、列、行",small);
        string name=GUILayout.TextField(pathPlace,30,label);
        string col=IntegerField(visionColumn,false),row=IntegerField(visionRow,false);
        if(name!=pathPlace||col!=visionColumn||row!=visionRow)pathFamiliar=false;
        pathPlace=name;visionColumn=col;visionRow=row;
        pathFamiliar=GUILayout.Toggle(pathFamiliar,"我熟悉此固定地点",label);
        GUILayout.Label("路线按实际尺数绕过实体墙。移动的生物、地形耗费和危险不改变距离。",small);
    }
    KnownPlace CapturePlace()=>new KnownPlace{Name=pathPlace.Trim(),Cell=SelectedSpellPoint(),Scene=map.SceneOf(0)};
    IEnumerator RevealPath(KnownPlace place)
    {
        if(place.Scene!=map.SceneOf(0)||place.Scene<0||worldRounds>long.MaxValue-14400){
            history.Insert(0,"寻路术结束施法时已不在目的地所在位面，法术失败。");yield break;
        }
        guidingTo=place;concentrationSpell=FindPathTitle;
        concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+14400;
        ComputeGuidancePath();
        history.Insert(0,PathReport());
        yield break;
    }
    bool Guiding=>guidingTo!=null&&concentrationSpell==FindPathTitle&&worldRounds<concentrationExpiresWorld;
    bool SamePathScene=>Guiding&&map.OnScene(0)&&guidingTo.Scene==map.Scene;
    int PathGap(Vector2Int anchor)=>BattleMap.BodyDistance(anchor,map.PlayerSpaces,guidingTo.Cell,1);
    void ComputeGuidancePath()
    {
        pathCells.Clear();pathDistance=0;
        if(!SamePathScene)return;
        pathFrom=map.Player;pathSpaces=map.PlayerSpaces;
        if(PathGap(pathFrom)==0||map.IsContained(true))return;
        int size=map.Size;
        Vector2Int Cell(int i)=>new Vector2Int(i%size,i/size);
        int Cost(int a,int b)
        {
            var from=Cell(a);var to=Cell(b);
            if(!map.Inside(to,pathSpaces)||WallAt(to,pathSpaces)||PhysicalWall(from,to,pathSpaces))return int.MaxValue;
            return BattleMap.FeetBetween(from,to);
        }
        var route=CommandRoute.Plan(size,pathFrom.x+size*pathFrom.y,int.MaxValue,false,Cost,i=>PathGap(Cell(i)),arriveWithin:0);
        // A partial approach is useful to a combatant but cannot certify a path to a named place.
        if(route.Count==0||PathGap(Cell(route[route.Count-1]))!=0)return;
        var prior=pathFrom;
        foreach(int index in route){
            var next=Cell(index);pathDistance+=BattleMap.FeetBetween(prior,next);
            pathCells.Add(next);prior=next;
        }
    }
    void UpdateGuidancePath()
    {
        if(!SamePathScene)return;
        if(pathFrom==map.Player&&pathSpaces==map.PlayerSpaces&&Time.unscaledTime<nextPathUpdate)return;
        ComputeGuidancePath();nextPathUpdate=Time.unscaledTime+.4f;
    }
    string PathReport()
    {
        if(!Guiding)return "";
        string title=FindPathTitle+" · "+guidingTo.Name;
        if(!SamePathScene)return title+" · 当前位面无法感知目的地。";
        int gap=PathGap(map.Player);
        if(gap==0)return title+" · 已抵达。";
        string direction=Direction(guidingTo.Cell.x-map.Player.x-(map.PlayerSpaces-1)*.5,
            guidingTo.Cell.y-map.Player.y-(map.PlayerSpaces-1)*.5);
        string text=title+" · "+direction+"方 "+gap+"尺";
        if(pathCells.Count==0)return text+" · 暂无可通行路线。";
        var first=pathCells[0];
        return text+" · 最短路线 "+pathDistance+"尺 · 下一步 "+Direction(first.x-map.Player.x,first.y-map.Player.y);
    }
    void DrawPathOnMap(Rect board)
    {
        if(panel=="spells"&&selectedSpellName==FindPathName&&VisionPoint(out var draft)){
            Fill(CellRect(board,draft),new Color(.95f,.67f,.1f,.62f));return;
        }
        if(!SamePathScene)return;
        UpdateGuidancePath();
        foreach(var p in pathCells){
            var r=BodyRect(board,p,map.PlayerSpaces);
            float dot=CellRect(board,p).width*.3f;
            Fill(new Rect(r.center.x-dot*.5f,r.center.y-dot*.5f,dot,dot),new Color(1,.84f,.26f,.94f));
        }
        GUI.Label(CellRect(board,guidingTo.Cell),"终",centered);
    }
}
