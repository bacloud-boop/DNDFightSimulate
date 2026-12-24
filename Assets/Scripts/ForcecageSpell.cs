using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    int cageSpan=2;
    bool cageBars=true;

    WallPlan PlanCage()
    {
        var plan=new WallPlan();
        WallPlan Fail(string message){plan.Error=message;return plan;}
        if(worldRounds>long.MaxValue-600||map.IsContained(true))return Fail("当前无法布置力场监牢。");
        if(cageSpan<1||cageSpan>(cageBars?4:2)||!VisionPoint(out var cell)||!map.Inside(cell,cageSpan))
            return Fail("左上角和完整占地须在地图内。");
        var center=P.Center(cell,cageSpan);
        var origin=P.Center(map.Player,map.PlayerSpaces);
        if(origin.Distance(center)*5>100||WallBlocks(origin,center))return Fail("中心须在100尺内且施法路径畅通。");
        var w=plan.Wall=new WallGeometry("Forcecage"){Scene=map.Scene};
        w.Prison(cell,cageSpan,cageBars);
        var pushed=new List<(int id,Vector2Int from,int n)>();
        foreach(int id in BreathActors())
        {
            if(!WallBody(id,out var p,out int n)||map.Riding&&id==map.RiderMountId)continue;
            if(w.Encloses(p,n))plan.Hits.Add(id);
            else if(w.Cuts(p,n))pushed.Add((id,p,n));
        }
        pushed.Sort((a,b)=>b.n.CompareTo(a.n));
        bool Place(int index)
        {
            if(index==pushed.Count)return true;
            var unit=pushed[index];
            var start=P.Center(unit.from,unit.n);
            double dx=start.X-center.X,dy=start.Y-center.Y;
            var options=new List<(Vector2Int cell,bool outward,double distance)>();
            for(int y=0;y<=map.Size-unit.n;y++)for(int x=0;x<=map.Size-unit.n;x++)
            {
                var p=new Vector2Int(x,y);
                if(BattleMap.Overlap(p,unit.n,cell,cageSpan)||!map.CanWallShift(unit.id,p,unit.n)||
                    !map.WallEscapeClear(unit.id,unit.from,p,unit.n))continue;
                if(plan.Moves.Any(pair=>map.MovementBody(pair.Key,out _,out int size)&&BattleMap.Overlap(p,unit.n,pair.Value,size)))continue;
                var v=p-unit.from;
                bool outward=dx*v.x+dy*v.y>0&&Math.Abs(dx*v.y-dy*v.x)<=.5*Math.Max(Math.Abs(dx),Math.Abs(dy));
                options.Add((p,outward,start.Distance(P.Center(p,unit.n))));
            }
            foreach(var choice in options.OrderByDescending(o=>o.outward).ThenBy(o=>o.distance))
            {
                plan.Moves[unit.id]=choice.cell;
                if(Place(index+1))return true;
                plan.Moves.Remove(unit.id);
            }
            return false;
        }
        if(!Place(0))return Fail("监牢外围没有足够的合法落位，无法施法。");
        return plan;
    }

    void DrawCageChoices()
    {
        cageBars=GUILayout.Toggle(cageBars,"栅栏监牢（取消为实心箱）",label);
        string[] sizes=cageBars?new[]{"5尺","10尺","15尺","20尺"}:new[]{"5尺","10尺"};
        cageSpan=1+GUILayout.SelectionGrid(Math.Min(cageSpan,sizes.Length)-1,sizes,2,button);
        GUILayout.Label("输入左上格列、行。整格位于监牢内才会被困。",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        var plan=PlanCage();
        if(plan.Error!=""){GUILayout.Label(plan.Error,small);return;}
        GUILayout.Label("被困 · "+string.Join("、",plan.Hits.Select(TransitActorName)),small);
        foreach(var pair in plan.Moves)GUILayout.Label(TransitActorName(pair.Key)+"移至列"+(pair.Value.x+1)+" 行"+(pair.Value.y+1),small);
        DrawMap(GUILayoutUtility.GetRect(320,320,GUILayout.ExpandWidth(false)),false);
    }

    void CastCage(WallPlan plan,int caster)
    {
        if(plan.Error!="")return;
        if(plan.Moves.Count>0)map.ShiftForWall(plan.Moves);
        var w=plan.Wall;
        w.Dc=RouteSaveDc(caster);w.Expires=worldRounds+600;w.Revision=++wallRevision;
        focusWall=w;walls.Add(w);
        concentrationSpell="力场监牢";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=w.Expires;
        history.Insert(0,"力场监牢 · "+(w.Bars?"栅栏":"实心箱")+"，边长"+w.Span*5+"尺。");
        SyncTimedBuffs();
    }

    IEnumerator CageEscape(int actor,Vector2Int to,int n,HashSet<int> failed)
    {
        if(!map.MovementBody(actor,out var from,out int size))yield break;
        if(siteWards.Count>0||prohibitions.Count>0){
            yield return WardTeleportSave(actor,from,size,to,n,failed);
            if(failed.Contains(actor))yield break;
        }
        foreach(var w in walls.ToArray())
        {
            if(!LiveWall(w)||!w.Cage||!w.Encloses(from,size)||w.Encloses(to,n))continue;
            yield return RollMappedAbilitySave(actor,0,w.Dc,failed,"力场监牢 · 传送脱离",5);
            if(failed.Contains(actor)){history.Insert(0,TransitActorName(actor)+"未能传送出监牢，本次资源已消耗。");yield break;}
        }
    }
}
