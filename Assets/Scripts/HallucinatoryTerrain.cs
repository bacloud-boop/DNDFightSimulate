using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string TerrainImageName="Hallucinatory Terrain";
    static readonly string[] terrainCorners={"右下","左下","右上","左上"};
    static readonly string[] terrainDisguises={"草地","水域","山石","其他自然地形"};
    int terrainCorner,terrainLook;
    bool terrainObvious;
    string terrainDetail="",terrainSound="";
    sealed class Landscape
    {
        public readonly HashSet<Vector2Int> Cells=new HashSet<Vector2Int>();
        public int Look,Corner;
        public bool Obvious;
        public bool Covers(Vector2Int p,int size)
        {
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)if(Cells.Contains(p+new Vector2Int(x,y)))return true;
            return false;
        }
    }
    void DrawLandscapeChoices()
    {
        DrawSurveyPoint("150尺方形的起始格");
        terrainCorner=GUILayout.SelectionGrid(terrainCorner,terrainCorners,4,button);
        terrainLook=GUILayout.SelectionGrid(terrainLook,terrainDisguises,2,button);
        GUILayout.Label("伪装后的自然地形、气味和细节",small);
        terrainDetail=GUILayout.TextField(terrainDetail,120,fieldStyle);
        GUILayout.Label("环境声音（可留空）",small);
        terrainSound=GUILayout.TextField(terrainSound,80,fieldStyle);
        terrainObvious=GUILayout.Toggle(terrainObvious,"接触时有明显触感差异，可直接识破",label);
        GUILayout.Label("仅改变感知。玩家视角显示半透明的伪装，不改变实际水域、建筑或生物。",small);
    }
    Projection CaptureLandscape()=>new Projection{Name=TerrainImageName,Size=1,Cell=SelectedSpellPoint(),
        Scene=map.SceneOf(0),Description=terrainDisguises[terrainLook]+" · "+terrainDetail.Trim(),
        Sound=terrainSound.Trim(),Continuous=true,
        Land=new Landscape{Look=terrainLook,Corner=terrainCorner,Obvious=terrainObvious}};
    bool ValidTerrainOrigin(int scene,Vector2Int cell)=>scene==map.SceneOf(0)&&map.OnScene(0)&&!map.IsContained(true)&&
        map.Inside(cell,1)&&map.DistanceToCell(true,cell)<=300&&!WallBetween(map.Player,map.PlayerSpaces,cell,1);
    string LandscapeError()
    {
        if(minuteCast?.Name==TerrainImageName)return "幻景正在施法。";
        if(worldRounds>long.MaxValue-14500)return "世界时间超出范围。";
        if(terrainLook==3&&string.IsNullOrWhiteSpace(terrainDetail))return "请说明自然地形的外观。";
        return VisionPoint(out var cell)&&ValidTerrainOrigin(map.SceneOf(0),cell)?"":"请选择300尺内施法路径畅通的起始格。";
    }
    void PrepareLandscape(Projection image)
    {
        int dx=(image.Land.Corner&1)==0?1:-1,dy=image.Land.Corner<2?1:-1;
        image.Land.Cells.Clear();
        for(int y=0;y<30;y++)for(int x=0;x<30;x++){
            var p=image.Cell+new Vector2Int(x*dx,y*dy);
            if(map.Inside(p,1)&&!WallBetween(image.Cell,1,p,1))image.Land.Cells.Add(p);
        }
    }
    IEnumerator CastLandscape(Projection image,int caster)
    {
        if(!ValidTerrainOrigin(image.Scene,image.Cell)){history.Insert(0,"幻景失败，起始格已不可达。");yield break;}
        PrepareLandscape(image);
        image.Dc=RouteSaveDc(caster);image.Expires=worldRounds+14400;
        projections.Add(image);
        RevealImageContact(image);
        history.Insert(0,"幻景 · "+image.Description+" · 场内覆盖"+image.Land.Cells.Count+"格，持续24小时。");
        yield break;
    }
    bool CanStudyLandscape(int actor,Projection image)
    {
        if(actor==-1&&senses.TrueSight(false,worldRounds)&&map.DistanceToCell(false,image.Cell)<=120)return false;
        var unit=FindSummon(actor);
        foreach(var p in image.Land.Cells){
            if(actor==-1?VisibilityAt(false,p,1)<2:unit!=null&&SpiritSeesAt(unit,actor,unit.X,unit.Y,p.x,p.y,1,pointTarget:true))return true;
        }
        return image.Audible&&HearsImage(actor,image);
    }
    void DrawLandscape(Rect board,Projection image,bool preview)
    {
        var shade=image.Land.Look==0?new Color(.23f,.72f,.38f,.29f):image.Land.Look==1?new Color(.12f,.64f,.92f,.3f):
            image.Land.Look==2?new Color(.58f,.54f,.5f,.4f):new Color(.67f,.38f,.91f,.32f);
        if(preview)shade=new Color(.76f,.53f,.97f,.3f);
        foreach(var p in image.Land.Cells)Fill(CellRect(board,p),shade);
        GUI.Label(CellRect(board,image.Cell),"景",centered);
    }
    void DrawLandscapePreview(Rect board)
    {
        if(panel!="spells"||selectedSpellName!=TerrainImageName||!VisionPoint(out var p)||!ValidTerrainOrigin(map.SceneOf(0),p))return;
        var draft=CaptureLandscape();PrepareLandscape(draft);DrawLandscape(board,draft,true);
    }
}
