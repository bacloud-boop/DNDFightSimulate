using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    // A terrain marker locates a trunk in a cell. It is not a separate combatant.
    sealed class LivingTree
    {
        public Vector2Int Cell;
        public int Size,Spaces=1;
        public string Kind;
        public string Label=>Kind+" · "+CreatureProfile.SizeNames[Size]+"（"+(Cell.x+1)+"，"+(Cell.y+1)+"）";
    }
    readonly Dictionary<(int,Vector2Int),LivingTree> treeMarkers=new Dictionary<(int,Vector2Int),LivingTree>();
    string brushKind="橡树";
    int brushSize=3;
    bool PaintTree(Vector2Int cell)
    {
        if(map.Locked||map.Scene!=0||!map.Inside(cell,1))return false;
        if(terrainBrush==4){treeMarkers.Remove((map.Selected,cell));return true;}
        if(map.IsWater(cell)||string.IsNullOrWhiteSpace(brushKind)||brushSize<0||brushSize>5)return false;
        treeMarkers[(map.Selected,cell)]=new LivingTree{Cell=cell,Size=brushSize,Kind=brushKind.Trim()};
        return true;
    }
    IEnumerable<LivingTree> LivingTrees()
    {
        if(map.Scene==0)
            foreach(var pair in treeMarkers)
                if(pair.Key.Item1==map.Selected&&!map.IsWater(pair.Value.Cell)&&!barrenCells.Contains(pair.Value.Cell))yield return pair.Value;
        foreach(var unit in map.SceneSummons)
        {
            var plant=NativePlant(unit);
            if(plant==null||!plant.Tree||!unit.Alive||unit.CreatureType!=12)continue;
            yield return new LivingTree{Cell=new Vector2Int(unit.X,unit.Y),Kind=plant.Kind,Size=unit.Size,Spaces=unit.Spaces};
        }
    }
    void DrawTreeBrush(bool edit)
    {
        if(Btn(new Rect(1070,245,140,48),(terrainBrush==3?"✓ ":"")+"标记活树",edit))terrainBrush=3;
        if(Btn(new Rect(1070,305,140,48),(terrainBrush==4?"✓ ":"")+"移除活树",edit))terrainBrush=4;
        if(terrainBrush!=3)return;
        GUI.Label(new Rect(1070,365,140,38),"树种",centered);
        bool enabled=GUI.enabled;GUI.enabled=edit;
        brushKind=GUI.TextField(new Rect(1070,405,140,42),brushKind,12,fieldStyle);
        GUI.enabled=enabled;
        if(Btn(new Rect(1070,460,140,48),CreatureProfile.SizeNames[brushSize]+" ↻",edit))brushSize=(brushSize+1)%6;
        GUI.Label(new Rect(1070,520,140,100),"点选陆地标记树干。树种相同才能树跃。",small);
    }
    void DrawTreeTerrain(Rect board)
    {
        if(map.Scene!=0||treeMarkers.Count==0)return;
        foreach(var pair in treeMarkers)
        {
            var tree=pair.Value;
            if(pair.Key.Item1!=map.Selected||map.IsWater(tree.Cell)||barrenCells.Contains(tree.Cell))continue;
            var r=CellRect(board,tree.Cell);
            Fill(new Rect(r.x+.17f*r.width,r.y+.17f*r.height,.66f*r.width,.66f*r.height),new Color(.08f,.34f,.14f,.78f));
            if(r.width>=20)GUI.Label(r,"木",new GUIStyle(centered){fontSize=Mathf.RoundToInt(r.width*.5f),normal={textColor=Color.white}});
            if(r.Contains(Event.current.mousePosition))GUI.Label(new Rect(board.x,board.y-28,board.width,28),tree.Label,centered);
        }
    }
}
