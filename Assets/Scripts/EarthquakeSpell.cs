using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class EarthquakeArea
    {
        public Vector2Int Center;
        public int Scene;
        public long Until,Dc,LastEnd=-1;
    }
    EarthquakeArea earthquake;
    bool QuakeHere=>earthquake!=null&&map.Scene==earthquake.Scene&&worldRounds<earthquake.Until;
    bool QuakeCell(int x,int y)
    {
        if(!QuakeHere)return false;
        var cell=new Vector2Int(x,y);
        return !map.IsWater(cell)&&BattleMap.FeetBetween(earthquake.Center,cell)<=100;
    }
    bool OnQuakingGround(int id)
    {
        if(!QuakeHere||WishImmune(id,"Earthquake")||!map.OnScene(id)||!map.SceneBody(id,out var p,out int n)||ActorDiving(id)||
            InsideActor(map,id).HasValue||InOrb(id)||PlatformOf(id)!=null||PhantomRiding(id)||
            id==0&&map.Riding||id<=0&&map.RescueCargoId==id&&!map.RescueCargoDragging)return false;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)if(QuakeCell(p.x+x,p.y+y))return true;
        return false;
    }
    string QuakeError()
    {
        if(worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(!VisionPoint(out var p)||!InSpellPath(p,1,500)||map.IsWater(p))return "请选择500尺内可见的陆地震源，水域和冰面不能作为震源。";
        return "";
    }
    IEnumerator BeginEarthquake(Vector2Int center,int caster)
    {
        earthquake=new EarthquakeArea{Center=center,Scene=map.Scene,Dc=RouteSaveDc(caster),Until=worldRounds+10};
        StartMotionFocus("地震术",10);
        history.Insert(0,"地震术 · "+GridName(center)+"周围100尺陆地成为困难地形。");
        yield return Tremor(false);
    }
    IEnumerator Tremor(bool turnEnd)
    {
        var field=earthquake;
        if(!QuakeHere||turnEnd&&field.LastEnd==terrainTurn)yield break;
        if(turnEnd)field.LastEnd=terrainTurn;
        var actors=BreathActors().FindAll(OnQuakingGround);
        var failed=new HashSet<int>();
        foreach(int id in actors)
            yield return RollMappedAbilitySave(id,0,field.Dc,failed,"地震术",1,field.Center);
        // Finish the simultaneous pulse even if its caster loses concentration.
        foreach(int id in actors)if(failed.Contains(id)){
            SetActorProne(id);
            history.Insert(0,TransitActorName(id)+"未通过地震术敏捷豁免，倒地。");
        }
        if(failed.Contains(0)&&earthquake==field)EndConcentration("地震术震颤打断专注");
        SyncTimedBuffs();
    }
    void DrawQuake(Rect board)
    {
        bool preview=panel=="spells"&&selectedSpellName=="Earthquake";
        var p=Vector2Int.zero;
        if(preview)preview=VisionPoint(out p);
        if(!preview&&!QuakeHere)return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);
            if(preview?!map.IsWater(cell)&&BattleMap.FeetBetween(p,cell)<=100:QuakeCell(x,y))
                Fill(CellRect(board,cell),new Color(.79f,.36f,.09f,preview?.28f:.18f));
        }
    }
}
