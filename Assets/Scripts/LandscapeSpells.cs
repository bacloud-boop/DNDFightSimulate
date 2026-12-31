using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Point=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string MirageName="Mirage Arcane",MoveEarthName="Move Earth";
    enum Relief {Flat,Rough,Barrier}
    static readonly string[] reliefNames={"平坦","崎岖","障碍"};
    static readonly string[] soilNames={"石质","泥土","沙地","黏土"};
    sealed class LandPlan
    {
        public Vector2Int At;
        public int Width,Height,Scene,Slot,Serial;
        public Relief Surface;
        public string Description;
        public bool Illusion;
        public long End;
        public readonly HashSet<Vector2Int> Cells=new HashSet<Vector2Int>();
        public bool Contains(Vector2Int cell)=>cell.x>=At.x&&cell.y>=At.y&&cell.x<At.x+Width&&cell.y<At.y+Height;
        public IEnumerable<Vector2Int> Area()
        {
            for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)yield return new Vector2Int(x+At.x,y+At.y);
        }
    }
    readonly GridInput soilOrigin=new GridInput(),landOrigin=new GridInput();
    int soilChoice,mirageSerial;
    bool soilSetup,earthPanel;
    string soilWidth="1",soilHeight="1",landWidth="1",landHeight="1",landText="林间小径";
    Relief landMode;
    readonly Dictionary<Vector2Int,Relief> earthworks=new Dictionary<Vector2Int,Relief>();
    readonly List<LandPlan> mirages=new List<LandPlan>();
    LandPlan excavation;
    long nextExcavation;
    bool EarthActive=>concentrationSpell=="地动术"&&worldRounds<concentrationExpiresWorld;
    bool HasRelief=>mirages.Count>0||earthworks.Count>0;
    void ResetLandscape()
    {
        earthworks.Clear();mirages.Clear();excavation=null;nextExcavation=0;mirageSerial=0;
    }
    static int LandNumber(string s)=>int.TryParse(s,out int n)&&n>0&&n<=20?n:0;
    bool LandBounds(LandPlan p,int max)
    {
        return p.Width>0&&p.Height>0&&p.Width<=max&&p.Height<=max&&map.Inside(p.At,1)&&
            p.At.x+p.Width<=map.Size&&p.At.y+p.Height<=map.Size;
    }
    LandPlan SoilArea()=>new LandPlan{At=soilOrigin.Cell,Width=LandNumber(soilWidth),Height=LandNumber(soilHeight)};
    void DrawLandBox(GridInput point,ref string width,ref string height,string title)
    {
        DrawGridInput(point,title+"左上角");
        GUILayout.Label("宽 / 高（格）",small);
        GUILayout.BeginHorizontal();width=IntegerField(width,false);height=IntegerField(height,false);GUILayout.EndHorizontal();
    }
    void DrawSoilSetup()
    {
        soilSetup=GUILayout.Toggle(soilSetup,"设置陆地表层",label);
        if(!soilSetup||combat.BattleStarted)return;
        DrawLandBox(soilOrigin,ref soilWidth,ref soilHeight,"地表");
        soilChoice=GUILayout.SelectionGrid(soilChoice,soilNames,4,button);
        var p=SoilArea();
        if(!LandBounds(p,map.Size))GUILayout.Label("请圈定地图内的矩形。",small);
        else if(GUILayout.Button("设置表层 · 跳过水域",button))foreach(var c in p.Area())map.SetSoil(c,soilChoice);
    }
    LandPlan CaptureLandPlan(bool illusion)=>new LandPlan{At=landOrigin.Cell,Width=LandNumber(landWidth),Height=LandNumber(landHeight),
        Illusion=illusion,Scene=map.SceneOf(0),Description=landText.Trim(),Surface=landMode,Slot=directSlotLevel};
    string LandError(LandPlan p)
    {
        if(!LandBounds(p,p.Illusion?map.Size:8))return p.Illusion?"请在地图内选择区域。":"请选择地图内不超过8×8格的区域。";
        if(map.SceneOf(0)!=p.Scene||map.IsContained(true)||!map.OnScene(0))return "施法位置不可用。";
        if(worldRounds>long.MaxValue-(p.Illusion?144600:1200))return "世界时间超出范围。";
        if(p.Illusion){
            if(p.Description.Length==0)return "请描述地形的外观、声音或气味。";
            if(!InSpellPath(p.At,1,1500))return "海市蜃楼的起始格须可见且施法路径畅通。";
        }else if(p.Scene!=0)return "只有训练场有可改变的土壤。";
        bool changeable=false;
        foreach(var cell in p.Area()){
            if(!p.Illusion){
                if(map.DistanceToCell(true,cell)>120)return "整片地形须在120尺内。";
                if(!map.SoftGround(cell))continue;
                if(p.Surface!=Relief.Flat&&EarthRayBlocked(map.Player,cell))return "塑形区域被实体障碍阻挡。";
            }
            if(p.Surface!=Relief.Barrier||FreeForRelief(cell))changeable=true;
        }
        return changeable?"":"区域内没有可塑造的格子。地动术不能改变石质或水域，障碍也不能覆盖现有棋子。";
    }
    bool FreeForRelief(Vector2Int c)=>map.CanPlaceSummon(c,1)&&!WallAt(c,1);
    bool EarthRayBlocked(Vector2Int a,Vector2Int b)=>WallBlocks(Point.Center(a,1),Point.Center(b,1));
    void DrawLandscape(bool illusion)
    {
        DrawLandBox(landOrigin,ref landWidth,ref landHeight,illusion?"幻景":"塑形区");
        landMode=(Relief)GUILayout.SelectionGrid((int)landMode,reliefNames,3,button);
        if(illusion){
            GUILayout.Label("地貌、声音和气味。触感改变通行，不改变实际水域和呼吸。",small);
            landText=GUILayout.TextField(landText,fieldStyle);
        }else GUILayout.Label("最大8×8格。10分钟后完成，石质与水域保持原状，专注期间可继续塑形。",small);
        if(landMode==Relief.Barrier)GUILayout.Label("占用格不生成障碍。实体障碍阻挡移动、攻击和视线，真实视觉能看穿幻景。",small);
    }
    IEnumerator CastMirage(LandPlan p)
    {
        string error=LandError(p);
        if(error!=""){history.Insert(0,error);yield break;}
        foreach(var cell in p.Area())if(p.Surface!=Relief.Barrier||FreeForRelief(cell))p.Cells.Add(cell);
        p.Serial=++mirageSerial;p.End=worldRounds+144000;
        mirages.Add(p);
        history.Insert(0,"海市蜃楼 #"+p.Serial+" · "+p.Description+" · "+reliefNames[(int)p.Surface]+" · "+p.Cells.Count+"格，持续10天。");
    }
    void StartEarth(LandPlan p)
    {
        StartMotionFocus("地动术",1200);
        excavation=p;nextExcavation=worldRounds+100;
        history.Insert(0,"地动术 · 10分钟后完成首片塑形。");
    }
    void TickLandscape()
    {
        if(mirages.Count>0)mirages.RemoveAll(s=>worldRounds>=s.End);
        if(excavation==null||worldRounds<nextExcavation||concentrationSpell!="地动术")return;
        var p=excavation;excavation=null;
        // Apply a batch simultaneously. A newly raised bank must not shadow the cells behind it.
        foreach(var c in p.Area()){
            if(!map.SoftGround(c)||p.Surface==Relief.Barrier&&!FreeForRelief(c))continue;
            p.Cells.Add(c);
        }
        foreach(var c in p.Cells){
            if(p.Surface==Relief.Flat)earthworks.Remove(c);
            else earthworks[c]=p.Surface;
        }
        history.Insert(0,"地动术 · "+reliefNames[(int)p.Surface]+"塑形完成，共"+p.Cells.Count+"格。");
    }
    void DrawLandscapeStatus()
    {
        foreach(var p in mirages)if(map.Scene==p.Scene&&p.End>worldRounds)
            GUILayout.Label("海市蜃楼 #"+p.Serial+" · "+p.Description+" · "+reliefNames[(int)p.Surface]+" · 剩余"+(p.End-worldRounds)+"轮",small);
        if(!EarthActive)return;
        if(excavation!=null){GUILayout.Label("地动术 · 距塑形完成 "+(nextExcavation-worldRounds)+"轮",small);return;}
        if(concentrationExpiresWorld-worldRounds<100)return;
        earthPanel=GUILayout.Toggle(earthPanel,"地动术 · 选择下一片区域",label);
        if(!earthPanel)return;
        DrawLandscape(false);
        var plan=CaptureLandPlan(false);string error=LandError(plan);
        if(error!="")GUILayout.Label(error,small);
        else if(!rolling&&PlayerTurnAllowed&&!summonTurns.Active&&GUILayout.Button("继续塑形10分钟",button)){
            excavation=plan;nextExcavation=worldRounds+100;earthPanel=false;
        }
    }
    Relief ReliefAt(Vector2Int cell,out bool image)
    {
        image=false;
        if(map.Scene==0&&earthworks.TryGetValue(cell,out var ground)&&ground==Relief.Barrier)return ground;
        LandPlan best=null;
        foreach(var p in mirages)if(p.Scene==map.Scene&&p.End>worldRounds&&p.Cells.Contains(cell)&&
            (best==null||p.Slot>=best.Slot))best=p;
        if(best!=null&&!AntiCell(map.Scene,cell,1)){image=true;return best.Surface;}
        return map.Scene==0&&earthworks.TryGetValue(cell,out var surface)?surface:Relief.Flat;
    }
    bool ReliefRough(int x,int y)=>HasRelief&&ReliefAt(new Vector2Int(x,y),out _)==Relief.Rough;
    bool ReliefBlocks(Vector2Int p,int n)
    {
        if(!HasRelief)return false;
        for(int x=0;x<n;x++)for(int y=0;y<n;y++)
            if(ReliefAt(new Vector2Int(p.x+x,p.y+y),out _)==Relief.Barrier)return true;
        return false;
    }
    bool ReliefLine(Point a,Point b,int width=0,bool trueSight=false)
    {
        if(!HasRelief)return false;
        double margin=width*.5-.00001;
        int minX=Math.Max(0,(int)Math.Floor(Math.Min(a.X,b.X)-margin)),minY=Math.Max(0,(int)Math.Floor(Math.Min(a.Y,b.Y)-margin));
        int maxX=Math.Min(map.Size-1,(int)Math.Floor(Math.Max(a.X,b.X)+margin)),maxY=Math.Min(map.Size-1,(int)Math.Floor(Math.Max(a.Y,b.Y)+margin));
        for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++){
            if(ReliefAt(new Vector2Int(x,y),out bool image)!=Relief.Barrier||image&&trueSight)continue;
            double enter=0,exit=1;
            if(ImageSlab(a.X,b.X,x-margin,x+1+margin,ref enter,ref exit)&&
                ImageSlab(a.Y,b.Y,y-margin,y+1+margin,ref enter,ref exit))return true;
        }
        return false;
    }
    void DrawGroundOverlay(Rect board)
    {
        LandPlan preview=null;
        if(panel=="spells"&&(selectedSpellName==MoveEarthName||selectedSpellName==MirageName))
            preview=CaptureLandPlan(selectedSpellName==MirageName);
        if(!HasRelief&&preview==null&&excavation==null&&(!soilSetup||combat.BattleStarted))return;
        if(preview!=null&&!LandBounds(preview,preview.Illusion?map.Size:8))preview=null;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);var r=CellRect(board,cell);
            if(map.Scene==0&&map.SoftGround(cell)&&(soilSetup&&!combat.BattleStarted||preview!=null&&!preview.Illusion))GUI.Label(r,soilNames[map.Soil(cell)].Substring(0,1),centered);
            var mode=ReliefAt(cell,out bool image);
            if(mode!=Relief.Flat||image){
                Fill(r,image?new Color(.52f,.34f,.95f,.28f):new Color(.53f,.29f,.14f,.54f));
                GUI.Label(r,mode==Relief.Barrier?"障":mode==Relief.Rough?"难":"平",centered);
            }
            if(preview!=null&&preview.Contains(cell)&&(preview.Illusion||map.SoftGround(cell))||
                excavation!=null&&excavation.Contains(cell)&&map.SoftGround(cell))Fill(r,new Color(.4f,.9f,.52f,.28f));
        }
    }
}
