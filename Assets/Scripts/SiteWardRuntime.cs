using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ScreenRule=SiteWard.Screen;

public sealed partial class TrainingGame
{
    void InitializeSiteWards()
    {
        map.Interred=Buried;
        vision.SiteLight=HolyBrightness;vision.SiteShadow=HolyLightBlocks;
        silence.PerimeterBlocked=(ax,ay,bx,by)=>SacredSilence(ax,ay)||SacredSilence(bx,by)||ScreenBetween(ScreenRule.Sound,ax,ay,bx,by);
        map.OrdinaryStepAllowed=CircleWalkAllowed;
        map.TeleportBoundaryAllowed=ScreenTeleportAllowed;
        map.PlaneLandingAllowed=(p,n)=>!ScreenAt(ScreenRule.Planes,map.Scene,p,n)&&!ForbidLanding(map.Scene,p,n);
    }
    bool ScreenAt(ScreenRule rule,int scene,Vector2Int p,int size)
    {
        foreach(var w in siteWards)if(w.Active(scene,worldRounds)&&w.Has(rule)&&w.Covers(p,size))return true;
        return false;
    }
    bool ScreenOnActor(ScreenRule rule,int actor)
    {
        if(siteWards.Count==0||!map.SceneBody(actor,out var p,out int n))return false;
        return ScreenAt(rule,map.SceneOf(actor),p,actor==0?map.PlayerSpaces:n);
    }
    bool ScreenBetween(ScreenRule rule,double ax,double ay,double bx,double by)
    {
        foreach(var w in siteWards)
            if(w.Active(map.Scene,worldRounds)&&w.Has(rule)&&w.Crosses(ax,ay,bx,by))return true;
        return false;
    }
    bool ScreenTeleportAllowed(int actor,Vector2Int to,int spaces)
    {
        if(Confined(actor)||AntiActor(actor)||AntiCell(map.SceneOf(actor),to,spaces))return false;
        if(HutLive&&map.SceneOf(actor)==hut.Scene&&!HutAdmits(actor)&&
            map.SceneBody(actor,out var origin,out int n)&&hut.Overlaps(origin,n,out _)!=hut.Overlaps(to,spaces,out _))return false;
        if(HolyBarrier(actor,to,spaces,true)||ForbidLanding(map.SceneOf(actor),to,spaces))return false;
        if(siteWards.Count==0)return true;
        if(!map.MovementBody(actor,out var from,out int size))return false;
        foreach(var w in siteWards)
            if(w.Active(map.SceneOf(actor),worldRounds)&&w.Has(ScreenRule.Teleport)&&w.Covers(from,size)!=w.Covers(to,spaces))return false;
        return true;
    }
    bool PlanarWard(int actor)
    {
        if(Confined(actor)||AntiActor(actor)||HolyRite(actor,Consecration.Interference))return true;
        if(siteWards.Count==0)return false;
        if(ScreenOnActor(ScreenRule.Planes,actor))return true;
        if(actor==0||actor==-1){
            bool player=actor==0;
            if(map.IsContained(!player)&&ScreenOnActor(ScreenRule.Planes,player?-1:0))return true;
        }
        return false;
    }
    bool SensorShield(Vector2Int p)=>ScreenAt(ScreenRule.Sensors,map.Scene,p,1);
    bool SensorCrossing(Vector2Int from,Vector2Int to)=>ScreenBetween(ScreenRule.Sensors,from.x,from.y,to.x,to.y);
    bool CircleProtects(int target,int source)
    {
        if(siteWards.Count==0||!map.SameScene(target,source)||!map.SceneBody(target,out var p,out int n))return false;
        foreach(var w in siteWards)
            if(w.Circle&&w.Active(map.SceneOf(target),worldRounds)&&w.Protected(p,target==0?map.PlayerSpaces:n)&&
                w.Affects(MagicalType(source)))return true;
        return false;
    }
    bool CircleWalkAllowed(int actor,Vector2Int destination)
    {
        if(FortDoor(actor,destination)||HolyBarrier(actor,destination,0,false))return false;
        if(siteWards.Count==0)return true;
        if(!map.MovementBody(actor,out var from,out int size))return false;
        if(!map.Inside(destination,size))return false;
        foreach(var w in siteWards){
            if(!w.Circle||!w.Active(map.SceneOf(actor),worldRounds)||!w.Affects(MagicalType(actor)))continue;
            bool entered=w.Protected(from,size);
            foreach(var p in BattleMap.MovementAnchors(from,destination)){
                bool now=w.Protected(p,size);
                if(!entered&&now)return false;
                entered=now;
            }
        }
        return true;
    }
    IEnumerator WardTeleportSave(int actor,Vector2Int from,int size,Vector2Int to,int n,HashSet<int> failed)
    {
        if(!ScreenTeleportAllowed(actor,to,n)){
            failed.Add(actor);history.Insert(0,"区域防护阻止了传送。");yield break;
        }
        SiteWard best=null;
        foreach(var w in siteWards){
            if(!w.Circle||!w.Active(map.SceneOf(actor),worldRounds)||!w.CrossesInto(from,size,to,n)||
               !w.Affects(MagicalType(actor)))continue;
            if(best==null||w.Dc>=best.Dc)best=w;
        }
        if(best==null)yield break;
        yield return RollMappedAbilitySave(actor,0,best.Dc,failed,"防护法阵 · 传送",5);
        if(failed.Contains(actor))history.Insert(0,TransitActorName(actor)+"未能穿过防护法阵，传送资源已消耗。");
    }
}
