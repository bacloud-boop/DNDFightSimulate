using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int CloudDriftKind=20;
    bool cloudDirectionPending;
    int cloudDirection;
    bool CloudActive => SurfaceActive && surfaceHazard.Fog;

    string CloudError(bool fire)
    {
        if (!VisionPoint(out var p) || map.DistanceToCell(true,p)>(fire?150:120)) return fire?"请选择150尺内的云心。":"请选择120尺内的云心。";
        if (map.IsContained(true)) return "吞咽内部无法向外制造云雾。";
        if (worldRounds>long.MaxValue-(fire?10:100)) return "世界时间超出范围。";
        return CharmSafeTargets(0,SurfaceTargets(p)) ? "" : CharmTargetError;
    }

    void DrawCloudChoices(bool fire)
    {
        GUILayout.Label("云心列／行 · 20尺半径重度遮蔽。只影响陆地和水面，浮出水面算进入。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        if (VisionPoint(out var point))
            GUILayout.Label("覆盖 · "+string.Join("、",SurfaceTargets(point).Select(TransitActorName)),small);
        GUILayout.Label(fire?"10d8火焰 · 回合开始时选择远离自己的移动方向，云团移动10尺。强风可驱散。":directSlotLevel+"d8毒素 · 玩家回合开始时云心向远离玩家的方向移动10尺。完全飘出地图或遇到强风时消散。",small);
    }

    void DrawCloudkillArea(Rect board)
    {
        Vector2Int p=Vector2Int.zero;
        bool preview=panel=="spells" && (selectedSpellName=="Cloudkill" || selectedSpellName=="Incendiary Cloud") && VisionPoint(out p);
        bool live=CloudActive && surfaceHazard.Scene==map.Scene;
        if (!live && !preview) return;
        for (int y=0;y<map.Size;y++) for (int x=0;x<map.Size;x++)
        {
            var cell=new Vector2Int(x,y);
            if (live && surfaceHazard.Covers(cell,1)) Fill(CellRect(board,cell),surfaceHazard.Fire?new Color(1,.34f,.09f,.44f):new Color(.61f,.72f,.08f,.43f));
            if (preview && IceStormFields.Covers(p.x,p.y,x,y)) Fill(CellRect(board,cell),selectedSpellName=="Incendiary Cloud"?new Color(1,.48f,.1f,.38f):new Color(.85f,.9f,.24f,.33f));
        }
    }

    void DrawCloudDirection()
    {
        Surface(new Rect(440,240,720,270),paperTexture);
        GUILayout.BeginArea(new Rect(470,265,660,220));
        GUILayout.Label(surfaceHazard.Name+" · 选择本回合移动10尺的方向",heading);
        GUILayout.Label("云团必须远离施法者。中心重合时可任选方向。",small);
        string[] labels={"东","东南","南","西南","西","西北","北","东北"};
        bool enabled=GUI.enabled;
        for (int i=0;i<8;i++)
        {
            if (i%4==0) GUILayout.BeginHorizontal();
            GUI.enabled=enabled && CloudDirectionAllowed(i);
            if (GUILayout.Button(labels[i],button)) cloudDirection=i;
            if (i%4==3) GUILayout.EndHorizontal();
        }
        GUI.enabled=enabled;
        GUILayout.EndArea();
    }

    bool CloudDirectionAllowed(int index)
    {
        double dx=surfaceHazard.X-map.Player.x-(map.PlayerSpaces-1)*.5;
        double dy=surfaceHazard.Y-map.Player.y-(map.PlayerSpaces-1)*.5;
        return dx*Math.Cos(index*Math.PI/4)+dy*Math.Sin(index*Math.PI/4)>=-.000001;
    }

    // Test the swept disk against cell centres, including cells crossed between endpoints.
    static bool CloudTouches(double ax,double ay,double bx,double by,double x,double y)
    {
        double dx=bx-ax,dy=by-ay,len=dx*dx+dy*dy;
        double t=len==0?0:Math.Max(0,Math.Min(1,((x-ax)*dx+(y-ay)*dy)/len));
        double ex=x-ax-t*dx,ey=y-ay-t*dy;
        return ex*ex+ey*ey<=16.000001;
    }

    bool CloudBlocks(int actor,double ax,double ay,double bx,double by) =>
        CloudActive && SurfaceExposed(actor) && CloudTouches(ax/5,ay/5,bx/5,by/5,surfaceHazard.X,surfaceHazard.Y);

    void QueueCloudDrift(int actor)
    {
        if (actor==0 && CloudActive && surfaceHazard.Scene==map.SceneOf(0))
            startStatuses.Add(new StartStatus{Actor=0,Kind=CloudDriftKind,Revision=surfaceHazard.Revision});
    }

    bool CloudSweepsBody(double x,double y,Vector2Int cell,int size)
    {
        if (surfaceHazard.Covers(cell,size)) return false;
        for (int j=0;j<size;j++) for (int i=0;i<size;i++)
            if (CloudTouches(surfaceHazard.X,surfaceHazard.Y,x,y,cell.x+i,cell.y+j)) return true;
        return false;
    }

    bool CloudCompletelyOutside()
    {
        double dx=Math.Max(0,Math.Max(-.5-surfaceHazard.X,surfaceHazard.X-(map.Size-.5)));
        double dy=Math.Max(0,Math.Max(-.5-surfaceHazard.Y,surfaceHazard.Y-(map.Size-.5)));
        return dx*dx+dy*dy>16.000001;
    }

    IEnumerator DriftCloud(long revision)
    {
        if (!CloudActive || surfaceHazard.Revision!=revision || surfaceHazard.Scene!=map.SceneOf(0)) yield break;
        var area=surfaceHazard;
        double dx=area.X-(map.Player.x+(map.PlayerSpaces-1)*.5);
        double dy=area.Y-(map.Player.y+(map.PlayerSpaces-1)*.5);
        double distance=Math.Sqrt(dx*dx+dy*dy);
        if (distance<.000001 || area.Fire)
        {
            cloudDirection=-1;
            cloudDirectionPending=true;
            try { while (cloudDirection<0 && cloudDirectionPending) yield return null; }
            finally { cloudDirectionPending=false; }
            if (!CloudActive || area!=surfaceHazard || cloudDirection<0) yield break;
            dx=Math.Cos(cloudDirection*Math.PI/4);
            dy=Math.Sin(cloudDirection*Math.PI/4);
        }
        else { dx/=distance; dy/=distance; }
        double x=area.X+2*dx,y=area.Y+2*dy;
        var entered=new List<int>();
        foreach (int actor in BreathActors())
        {
            if (!SurfaceExposed(actor) || !SurfaceUnused(actor) ||
                !HealingHandsTarget(actor,out var p,out int size,out _) || !CloudSweepsBody(x,y,p,size)) continue;
            area.Triggered[actor]=terrainTurn;
            entered.Add(actor);
        }
        if (area.Fire) IgniteWebArea((a,b)=>CloudTouches(area.X,area.Y,x,y,a,b));
        area.X=x;
        area.Y=y;
        history.Insert(0,area.Name+" · 云团移动10尺，新覆盖"+entered.Count+"名生物。");
        RefreshGustClouds();
        if (!CloudActive) yield break;
        if (entered.Count!=0) yield return ResolveSurfaceDamage(area,entered);
        if (CloudActive && area==surfaceHazard && CloudCompletelyOutside()) EndConcentration("云团已完全飘出地图");
    }
}
