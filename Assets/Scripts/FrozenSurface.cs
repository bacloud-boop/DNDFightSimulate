using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class IceSheet
    {
        public long Until,Dc;
        public readonly HashSet<Vector2Int> Cells=new HashSet<Vector2Int>();
        public readonly HashSet<int> Bound=new HashSet<int>();
        public bool Covers(Vector2Int cell,int n)
        {
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                if(Cells.Contains(new Vector2Int(cell.x+x,cell.y+y)))return true;
            return false;
        }
    }
    readonly List<IceSheet> iceSheets=new List<IceSheet>();
    bool FrozenCell(Vector2Int cell)
    {
        foreach(var sheet in iceSheets)if(sheet.Until>worldRounds&&sheet.Cells.Contains(cell))return true;
        return false;
    }
    IceSheet BindingIce(int actor)
    {
        if(iceSheets.Count==0||map.SceneOf(actor)!=0||!GlobeBody(actor,out var cell,out int n))return null;
        IceSheet best=null;
        foreach(var sheet in iceSheets)
            if(sheet.Until>worldRounds&&sheet.Bound.Contains(actor)&&sheet.Covers(cell,n)&&(best==null||best.Dc<=sheet.Dc))best=sheet;
        return best;
    }
    static Vector2Int IceAnchor(Vector2Int cell,int corner)=>new Vector2Int(cell.x-3+(corner&1),cell.y-3+((corner>>1)&1));
    IEnumerable<Vector2Int> IceCells(Vector2Int center,int corner)
    {
        if(!map.IsWater(center))yield break;
        var anchor=IceAnchor(center,corner);
        for(int y=0;y<6;y++)for(int x=0;x<6;x++){
            var p=new Vector2Int(anchor.x+x,anchor.y+y);
            if(map.IsWater(p)&&!WallBetween(center,1,p,1))yield return p;
        }
    }
    void FreezeSurface(SpellGlobe g)
    {
        var sheet=new IceSheet{Until=worldRounds>long.MaxValue-10?long.MaxValue:worldRounds+10,Dc=g.Dc};
        foreach(var p in IceCells(g.Cell,g.Corner))
            if(g.Exclusion==null||g.Exclusion!=fixedGlobe||!GlobeHere||!g.Exclusion.Covers(p,1))sheet.Cells.Add(p);
        if(sheet.Cells.Count==0)return;
        foreach(int id in BreathActors()){
            if(InsideActor(map,id).HasValue||id==0&&map.Riding||ActorDiving(id)||map.IsWalkingOnWaterSurface(id)||
               MovementFreedom(id)||!GlobeBody(id,out var p,out int n)||map.SurfaceWaterCells(p,n)!=n*n||
               !sheet.Covers(p,n))continue;
            sheet.Bound.Add(id);
            history.Insert(0,TransitActorName(id)+"被冰层束缚，可消耗动作进行力量（运动）检定。");
        }
        iceSheets.Add(sheet);
        history.Insert(0,"冰封法球 · "+sheet.Cells.Count+"格水面结冰，持续10轮。");
        SyncEntangleActors();SyncTimedBuffs();
    }
    void RefreshIce()
    {
        if(iceSheets.Count==0)return;
        foreach(var sheet in iceSheets)
            sheet.Bound.RemoveWhere(id=>!LaughterAlive(id)||map.SceneOf(id)!=0||
                !GlobeBody(id,out var cell,out int n)||!sheet.Covers(cell,n));
        var thawed=new HashSet<Vector2Int>();
        foreach(var sheet in iceSheets)if(sheet.Until<=worldRounds)thawed.UnionWith(sheet.Cells);
        if(thawed.Count==0)return;
        iceSheets.RemoveAll(sheet=>sheet.Until<=worldRounds);
        foreach(var ground in DroppedWeapons()){
            if(ground.Scene==0&&!ground.Unavailable&&!ground.ContainedBy.HasValue&&!ground.Submerged){
                var p=new Vector2Int(ground.CenterX2/2,ground.CenterY2/2);
                if(thawed.Contains(p)&&map.TrainingWater(p)&&!FrozenCell(p))ground.Sink();
            }
        }
        SyncEntangleActors();SyncTimedBuffs();
    }
    IEnumerator BreakIce(int actor)
    {
        var sheet=BindingIce(actor);
        if(sheet==null||MovementFreedom(actor))yield break;
        yield return EscapeWithAthletics(actor,sheet.Dc,"挣脱冰层",()=>{
            sheet.Bound.Remove(actor);
            SyncEntangleActors();SyncTimedBuffs();
            if(actor==-1)map.StartMonsterMovementTurn(combat.MonsterSpeed);
            history.Insert(0,TransitActorName(actor)+"挣脱冰层，冰面仍然存在。");
        });
    }
    void DrawBreakIce(int actor)
    {
        var sheet=BindingIce(actor);
        if(sheet==null||MovementFreedom(actor))return;
        bool old=GUI.enabled;
        GUI.enabled=old&&!rolling&&!reactionPending&&GlobeReady(actor);
        if(GUILayout.Button("挣脱冰层 · 力量（运动）DC "+sheet.Dc+"（动作）",button))StartCoroutine(BreakIce(actor));
        GUI.enabled=old;
    }
}
