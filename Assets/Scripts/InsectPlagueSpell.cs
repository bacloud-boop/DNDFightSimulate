using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool InsectTerrain(int actor, int x, int y)
    {
        if(HurricaneHere&&(actor==int.MaxValue||map.SceneOf(actor)==tempest.Scene))return true;
        if (!SurfaceActive || surfaceHazard.Fog || WishImmune(actor,"Insect Plague") || !surfaceHazard.Covers(new Vector2Int(x,y),1)) return false;
        return actor==int.MaxValue ? surfaceHazard.Scene==map.Scene : surfaceHazard.Scene==map.SceneOf(actor);
    }

    bool InsectObscured(int viewer, double x, double y)
    {
        if(HeavyRain(viewer))return true;
        if (!SurfaceExposed(viewer) || surfaceHazard.Fog) return false;
        double dx=x-surfaceHazard.X*5, dy=y-surfaceHazard.Y*5;
        return dx*dx+dy*dy<=400;
    }

    string InsectError()
    {
        if (!VisionPoint(out var p) || map.DistanceToCell(true,p)>300) return "请选择300尺内的地图中心格。";
        if (map.IsContained(true)) return "吞咽内部无法在体外召出虫群。";
        if (worldRounds>long.MaxValue-100) return "世界时间超出范围。";
        return CharmSafeTargets(0,SurfaceTargets(p)) ? "" : CharmTargetError;
    }

    void DrawInsectChoices()
    {
        GUILayout.Label("中心列／行 · 半径20尺，轻度遮蔽、困难地形。仅影响陆地和水面，浮出水面视为进入。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        if (VisionPoint(out var p))
            GUILayout.Label("覆盖 · "+string.Join("、",SurfaceTargets(p).Select(TransitActorName)),small);
        GUILayout.Label((directSlotLevel-1)+"d10穿刺 · 出现、进入或回合结束时体质豁免，成功减半。每名生物每回合最多一次。",small);
    }

    void DrawInsectArea(Rect board)
    {
        var point=Vector2Int.zero;
        bool preview=panel=="spells" && selectedSpellName=="Insect Plague" && VisionPoint(out point);
        bool active=SurfaceActive && !surfaceHazard.Fog && surfaceHazard.Scene==map.Scene;
        if (!preview && !active) return;
        for (int y=0;y<map.Size;y++) for (int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if (active && surfaceHazard.Covers(p,1)) Fill(CellRect(board,p),new Color(.64f,.62f,.07f,.36f));
            if (preview && IceStormFields.Covers(point.x,point.y,x,y)) Fill(CellRect(board,p),new Color(.98f,.81f,.2f,.34f));
        }
    }

}
