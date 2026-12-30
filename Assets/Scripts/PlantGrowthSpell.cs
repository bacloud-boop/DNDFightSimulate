using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly Dictionary<int,HashSet<Vector2Int>> plantAreas=new Dictionary<int,HashSet<Vector2Int>>();
    readonly HashSet<Vector2Int> plantExcluded=new HashSet<Vector2Int>();
    bool PlantOvergrowth(Vector2Int cell,int size)
    {
        if(!plantAreas.TryGetValue(map.Scene,out var cells))return false;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            if(!cells.Contains(new Vector2Int(cell.x+x,cell.y+y)))return false;
        return true;
    }
    bool PlantCell(Vector2Int center,Vector2Int cell)=>!map.IsWater(cell)&&BattleMap.FeetBetween(center,cell)<=100&&!plantExcluded.Contains(cell)&&!WallBetween(center,1,cell,1);
    string PlantError()=>!VisionPoint(out var p)||map.DistanceToCell(true,p)>150?"请选择150尺内的生长中心。":
        map.IsContained(true)||WallBlocks(Pivot(map.Player,map.PlayerSpaces),Pivot(p,1))?"生长中心被阻挡。":"";
    static WallGeometry.Point Pivot(Vector2Int p,int n)=>WallGeometry.Point.Center(p,n);
    void GrowPlants(Vector2Int center,HashSet<Vector2Int> excluded)
    {
        if(!plantAreas.TryGetValue(map.Scene,out var cells))plantAreas[map.Scene]=cells=new HashSet<Vector2Int>();
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if(!map.IsWater(p)&&BattleMap.FeetBetween(center,p)<=100&&!excluded.Contains(p)&&!ExcludedCell(p)&&!WallBetween(center,1,p,1))cells.Add(p);
        }
        history.Insert(0,"植物滋长 · 茂密植物持续至战斗重置，重复覆盖不再增加消耗。");
    }
    void DrawPlantChoices()
    {
        GUILayout.Label("指定中心列、行。点击预览图标记无植物或排除的格子，再次点击恢复。",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        if(GUILayout.Button("清空排除项",button))plantExcluded.Clear();
        var rect=GUILayoutUtility.GetRect(320,320,GUILayout.ExpandWidth(false));
        DrawMap(rect,false);
        var e=Event.current;
        if(e.type!=EventType.MouseDown||e.button!=0||!rect.Contains(e.mousePosition))return;
        var p=new Vector2Int((int)((e.mousePosition.x-rect.x)*map.Size/rect.width),(int)((e.mousePosition.y-rect.y)*map.Size/rect.height));
        if(!plantExcluded.Add(p))plantExcluded.Remove(p);
        e.Use();
    }
    void DrawPlants(Rect board)
    {
        var center=Vector2Int.zero;
        bool preview=panel=="spells"&&selectedSpellName=="Plant Growth"&&VisionPoint(out center);
        if(!preview&&!plantAreas.ContainsKey(map.Scene))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if(PlantOvergrowth(p,1))Fill(CellRect(board,p),new Color(.24f,.55f,.09f,.35f));
            if(preview&&PlantCell(center,p))Fill(CellRect(board,p),new Color(.44f,.85f,.23f,.32f));
        }
    }
}
