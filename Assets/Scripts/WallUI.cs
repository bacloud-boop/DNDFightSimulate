using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    string wallX="1",wallY="1";
    void DrawWallChoices(string name)
    {
        if(wallDraftName!=name)
        {
            wallDraftName=name;wallVertices.Clear();wallSides.Clear();
            wallRing=wallThin=false;wallRadius=2;
        }
        if(name=="Prismatic Wall")
        {
            GUILayout.Label("玩家自动免受伤害，勾选额外安全通行者。",small);
            foreach(int id in BreathActors())if(id!=0)
            {
                if(GUILayout.Toggle(prismFriends.Contains(id),TransitActorName(id),label))prismFriends.Add(id);
                else prismFriends.Remove(id);
            }
        }
        if(SupportsRing(name))
        {
            bool circle=GUILayout.Toggle(wallRing,"封闭圆环",label);
            if(circle!=wallRing){wallVertices.Clear();wallRing=circle;}
        }
        if(wallRing && name!="Wall of Thorns")
        {
            var radii=Enumerable.Range(1,WallRadiusLimit(name)).Select(i=>"半径"+(5*i)+"尺").ToArray();
            wallRadius=1+GUILayout.SelectionGrid(wallRadius-1,radii,2,button);
        }
        if(name=="Wall of Stone")wallThin=GUILayout.Toggle(wallThin,"薄石板 · 3英寸厚、90HP，单块长20尺",label);
        if(name=="Wall of Fire")wallHotPositive=GUILayout.Toggle(wallHotPositive,wallRing?"内侧灼热（取消为外侧）":"正侧灼热（取消为负侧）",label);
        GUILayout.Label(wallRing?"添加圆心":"依次添加端点 · 最长"+WallLength(name,wallThin)+"尺",small);
        wallCorner=GUILayout.Toggle(wallCorner,"格线交点（1、1为左上角，取消为格心）",label);
        GUILayout.BeginHorizontal();
        wallX=IntegerField(wallX,false);wallY=IntegerField(wallY,false);
        GUILayout.EndHorizontal();
        if(GUILayout.Button(wallRing?"设置圆心":"添加端点",button) && int.TryParse(wallX,out int x) && int.TryParse(wallY,out int y))
        {
            int limit=map.Size+(wallCorner?1:0);
            if(x>=1&&x<=limit&&y>=1&&y<=limit)
            {
                double d=wallCorner?1:.5;
                var point=new P(x-d,y-d);
                if(wallRing)wallVertices.Clear();
                if(wallVertices.Count==0||wallVertices.Last().Distance(point)>0)wallVertices.Add(point);
            }
        }
        if(wallVertices.Count>0)
        {
            GUILayout.Label(string.Join(" → ",wallVertices.Select(p=>(p.X+.5)+" / "+(p.Y+.5))),small);
            if(GUILayout.Button("撤销最后一点",button))wallVertices.RemoveAt(wallVertices.Count-1);
        }
        var plan=PlanWall(name,true);
        if(plan.Error!=""){GUILayout.Label(plan.Error,small);return;}
        if(plan.Wall.Prism&&plan.Hits.Count>0)GUILayout.Label("墙面与生物重叠，施法后将立即失效。",small);
        GUILayout.Label("覆盖 · "+string.Join("、",plan.Hits.Select(TransitActorName)),small);
        foreach(var pair in plan.Moves)GUILayout.Label(TransitActorName(pair.Key)+" → 列"+(pair.Value.x+1)+" 行"+(pair.Value.y+1),small);
        var board=GUILayoutUtility.GetRect(320,320,GUILayout.ExpandWidth(false));
        DrawMap(board,false);
    }

    void DrawWalls(Rect board)
    {
        foreach(var w in walls)if(LiveWall(w))DrawWallShape(board,w,false);
        if(panel=="spells"&&selectedSpellName=="Forcecage")
        {
            var preview=PlanCage();
            if(preview.Wall!=null)DrawWallShape(board,preview.Wall,true);
        }
        if(panel=="spells" && wallDraftName!="" && selectedSpellName==wallDraftName && wallVertices.Count>0)
        {
            var plan=PlanWall(wallDraftName);
            DrawWallShape(board,plan.Wall,true);
            foreach(var pair in plan.Moves)Fill(CellRect(board,pair.Value),new Color(.1f,1,.65f,.55f));
        }
        DrawPassagePreview(board);
        DrawPlants(board);
        DrawPlantAudiences(board);
    }

    void DrawWallShape(Rect board,WallGeometry wall,bool preview)
    {
        if(wall.Edges.Count==0)return;
        Color color=wall.Prism?PrismColors[wall.Layer]:wall.Name=="Wall of Stone"?new Color(.66f,.59f,.52f):
            wall.Name=="Wall of Fire"?new Color(1,.28f,.03f):
            wall.Name=="Wall of Thorns"?new Color(.18f,.57f,.16f):
            wall.Name=="Blade Barrier"?new Color(.97f,.79f,.31f):new Color(.45f,.87f,1f);
        float unit=board.width/map.Size;
        if(wall.Name=="Wall of Fire")for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)
        {
            var cell=new Vector2Int(x,y);
            if(wall.Hot(cell,1))Fill(CellRect(board,cell),new Color(1,.25f,.05f,.22f));
        }
        foreach(var e in wall.Edges)
        {
            if(e.Panel.Broken && wall.Name!="Wall of Ice")continue;
            var start=new Vector2(board.x+(float)e.A.X*unit,board.y+(float)e.A.Y*unit);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot((float)(Math.Atan2(e.B.Y-e.A.Y,e.B.X-e.A.X)*180/Math.PI),start);
            float width=(float)(wall.Half*2)*unit;
            var paint=color;
            paint.a=e.Panel.Broken?.28f:preview?.68f:1;
            // A faint guide keeps subpixel force walls visible without widening collisions.
            if(width<1)Fill(new Rect(start.x,start.y-.75f,(float)e.Length*unit,1.5f),new Color(.42f,.83f,1,.55f));
            Fill(new Rect(start.x,start.y-width*.5f,(float)e.Length*unit,width),paint);
            GUI.matrix=matrix;
        }
        if(wall.Breakable)for(int i=0;i<wall.Panels.Count;i++)
        {
            var part=wall.Panels[i];if(part.Broken||!wall.Edges.Exists(e=>e.Panel==part))continue;
            GUI.Label(new Rect(board.x+(float)part.Mid.X*unit-10,board.y+(float)part.Mid.Y*unit-10,32,22),(i+1).ToString(),small);
        }
    }
}
