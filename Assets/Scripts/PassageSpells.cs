using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    readonly Dictionary<WallGeometry,StoneOpenings> stoneCuts=new Dictionary<WallGeometry,StoneOpenings>();
    WallGeometry passageTarget;
    int passageWidth=5;
    bool passageCorner;
    sealed class Passage
    {
        public WallGeometry Wall;
        public StoneOpenings.Cut Cut;
        public bool Temporary;
    }
    void ResetStonePassages()
    {
        stoneCuts.Clear();passageTarget=null;passageWidth=5;passageCorner=false;
    }
    bool PassageWall(WallGeometry w,bool temporary)=>w!=null&&LiveWall(w)&&
        (w.Name=="Wall of Stone"||temporary&&w.Prism&&w.Layer==3)&&w.Edges.Exists(e=>!e.Panel.Broken);
    Passage SelectPassage(string name)
    {
        bool temp=name=="Passwall";
        var w=passageTarget;
        if(!walls.Contains(w)||!PassageWall(w,temp)||!VisionPoint(out var cell))return null;
        var aim=passageCorner?new P(cell.x,cell.y):P.Center(cell,1);
        var edge=w.Edges.Where(e=>!e.Panel.Broken).OrderBy(e=>e.Distance(aim)).First();
        if(edge.Distance(aim)>.71||passageWidth<1||passageWidth>5||temp&&worldRounds>long.MaxValue-600)return null;
        var point=P.Lerp(edge.A,edge.B,Math.Max(0,Math.Min(1,edge.Along(aim)/edge.Length)));
        return new Passage{Wall=w,Temporary=temp,Cut=new StoneOpenings.Cut(edge,point,passageWidth,temp?worldRounds+600:(long?)null)};
    }
    string PassageError(Passage choice)
    {
        if(choice==null)return "请选择现存石墙和墙上的一点。穿墙术也可指定虹光法墙绿层。";
        var wall=choice.Wall;
        if(!walls.Contains(wall)||!PassageWall(wall,choice.Temporary)||!wall.Edges.Contains(choice.Cut.Axis)||
            choice.Cut.Axis.Panel.Broken||map.IsContained(true)||map.SceneOf(0)!=wall.Scene)return "无法接触该墙面。";
        var point=choice.Cut.Middle;
        int n=map.PlayerSpaces;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            var start=new P(map.Player.x+x+.5,map.Player.y+y+.5);
            // Stop just outside the near face so the selected wall cannot obscure itself.
            double low=0,high=1;
            for(int step=0;step<28;step++)
            {
                double t=(low+high)*.5;
                if(choice.Cut.Axis.Crosses(start,P.Lerp(start,point,t),0,wall.Half))high=t;
                else low=t;
            }
            var front=P.Lerp(start,point,Math.Max(0,low-1e-5));
            if(start.Distance(front)>(choice.Temporary?6:1)+1e-6||WallBlocks(start,front))continue;
            if(!choice.Temporary||VisibilityBetween(true,map.Player.x,map.Player.y,n,front.X-.5,front.Y-.5,1)<2)return "";
        }
        return choice.Temporary?"须能看见30尺内的墙面，且施法路径畅通。":"须能触及5尺内的石墙。";
    }
    void DrawPassageOptions(string name)
    {
        bool temp=name=="Passwall";
        var list=walls.Where(w=>PassageWall(w,temp)).ToList();
        if(!list.Contains(passageTarget))passageTarget=list.FirstOrDefault();
        if(passageTarget==null)
        {
            GUILayout.Label(temp?"当前没有石墙或可破除的虹光法墙绿层。":"请先布置石墙，塑石术可在墙上开口。",small);
            return;
        }
        foreach(var w in list)
            if(GUILayout.Button((passageTarget==w?"✓ ":"")+(w.Prism?"虹光法墙 · 绿层":"石墙")+" #"+w.Revision,button))passageTarget=w;
        if(!passageTarget.Prism)
        {
            GUILayout.Label(temp?"开口宽度 · 持续1小时，闭合时安全移出通道内的单位和物件。":"开口宽度 · 永久重塑，随墙体消失。",small);
            passageWidth=1+GUILayout.SelectionGrid(passageWidth-1,new[]{"1尺","2尺","3尺","4尺","5尺"},5,button);
        }
        passageCorner=GUILayout.Toggle(passageCorner,"使用格子左上角（取消为格心）",label);
        DrawSurveyPoint("选择靠近墙面的格子，自动贴合到最近墙段");
        string error=PassageError(SelectPassage(name));
        if(error!="")GUILayout.Label(error,small);
        DrawMap(GUILayoutUtility.GetRect(320,320,GUILayout.ExpandWidth(false)),false);
    }
    void DrawPassagePreview(Rect board)
    {
        if(panel!="spells"||selectedSpellName!="Passwall"&&selectedSpellName!="Stone Shape")return;
        var choice=SelectPassage(selectedSpellName);
        if(choice==null)return;
        var color=PassageError(choice)==""?new Color(.2f,1f,.65f):new Color(1f,.27f,.16f);
        float unit=board.width/map.Size;
        var p=choice.Cut.Middle;
        var at=new Vector2(board.x+unit*(float)p.X,board.y+unit*(float)p.Y);
        var e=choice.Cut.Axis;
        float radius=choice.Wall.Prism?3:unit*(float)choice.Cut.HalfWidth;
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot((float)(Math.Atan2(e.B.Y-e.A.Y,e.B.X-e.A.X)*180/Math.PI),at);
        Fill(new Rect(at.x-radius,at.y-3,radius*2,6),color);
        GUI.matrix=matrix;
    }
    void OpenPassage(Passage choice)
    {
        string error=PassageError(choice);
        if(error!=""){history.Insert(0,error);return;}
        var w=choice.Wall;
        if(w.Prism){BreakLayer(w,3);return;}
        if(!stoneCuts.TryGetValue(w,out var openings))stoneCuts.Add(w,openings=new StoneOpenings(w));
        openings.Open(choice.Cut);
        history.Insert(0,(choice.Temporary?"穿墙术 · 1小时":"塑石术 · 永久")+" · 石墙 #"+w.Revision+
            " 开口宽度 "+Math.Round(choice.Cut.HalfWidth*10)+" 尺。");
    }
}
