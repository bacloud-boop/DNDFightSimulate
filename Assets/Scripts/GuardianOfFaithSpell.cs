using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int FaithTrigger=27;
    const long FaithDuration=4800;
    sealed class FaithGuard
    {
        public int Slot=4;
        public Vector2Int Cell;
        public int Scene,Dealt;
        public long Revision,Expires,Dc,LastMove=-1;
    }
    readonly List<FaithGuard> faithGuards=new List<FaithGuard>();

    bool PresentGuard(FaithGuard guard) =>
        guard.Scene==map.Scene && guard.Dealt<60 && worldRounds<guard.Expires;
    bool HasPursuitObstacles=>PotOnMap||HasSolidWalls||vessels.Count>0||faithGuards.Exists(PresentGuard);
    bool GuardAt(Vector2Int cell,int size) => PotOnMap&&BattleMap.Overlap(cell,size,cauldron.Position.Cell,1)||VesselObstructs(cell,size)||faithGuards.Exists(g=>
        PresentGuard(g) && BattleMap.Overlap(cell,size,g.Cell,2));
    bool CrossGuard(Vector2Int from,Vector2Int to,int size) => PotOnMap&&BattleMap.SegmentCrossesBody(from,to,size,cauldron.Position.Cell,1)||CrossVessel(from,to,size)||faithGuards.Exists(g=>
        PresentGuard(g) && BattleMap.SegmentCrossesBody(from,to,size,g.Cell,2));

    string GuardError(Vector2Int p)
    {
        if(worldRounds>long.MaxValue-FaithDuration)return "世界时间超出范围。";
        if(map.IsContained(true)||!map.CanPlaceSummon(p,2))return "需要空闲的2×2占地。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,2)>30)return "超出30尺施法距离。";
        if(VisibilityAt(true,p,2)>=2||WallBetween(map.Player,map.PlayerSpaces,p,2))
            return "落点必须可见且施法路径畅通。";
        // Include the proposed footprint in the same recovery search used by movement.
        var preview=new FaithGuard{Cell=p,Scene=map.Scene,Expires=worldRounds+FaithDuration};
        faithGuards.Add(preview);
        try {return map.RecoveryStillPossible()?"":"守卫会占用变形复原所需空间。";}
        finally {faithGuards.Remove(preview);}
    }
    void DrawGuardChoices()
    {
        GUILayout.Label("输入守卫2×2占地的起始列、行。金色区域标示10尺警戒范围。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        foreach(var g in faithGuards)
            if(PresentGuard(g))GUILayout.Label("守卫 · 列"+(g.Cell.x+1)+" 行"+(g.Cell.y+1)
                +" · 已造成 "+g.Dealt+" / 60 · 剩余 "+(g.Expires-worldRounds)+" 回合",small);
    }
    void CastFaithGuard(Vector2Int p,int caster,int slot=4)
    {
        if(GuardError(p)!="")return;
        faithGuards.RemoveAll(g=>g.Dealt>=60||worldRounds>=g.Expires);
        faithGuards.Add(new FaithGuard{Slot=slot,Cell=p,Scene=map.Scene,Expires=worldRounds+FaithDuration,
            Dc=RouteSaveDc(caster),Revision=++wallRevision});
        history.Insert(0,"信仰守卫显现，持续8小时。出现时不造成伤害。");
    }
    void DrawFaithGuards(Rect board)
    {
        foreach(var g in faithGuards)if(PresentGuard(g))DrawGuardArea(board,g.Cell,g.Dealt);
        if(panel=="spells"&&selectedSpellName=="Guardian of Faith"&&VisionPoint(out var cell)
            &&cell.x+1<map.Size&&cell.y+1<map.Size)DrawGuardArea(board,cell,-1);
    }
    void DrawGuardArea(Rect board,Vector2Int p,int dealt)
    {
        for(int x=Mathf.Max(0,p.x-2);x<Mathf.Min(map.Size,p.x+4);x++)
        for(int y=Mathf.Max(0,p.y-2);y<Mathf.Min(map.Size,p.y+4);y++)
        {
            var cell=new Vector2Int(x,y);
            if(BattleMap.BodyDistance(p,2,cell,1)<=10&&!WallBetween(p,2,cell,1))
                Fill(CellRect(board,cell),new Color(1,.8f,.1f,.15f));
        }
        var rect=BodyRect(board,p,2);
        Fill(rect,new Color(.98f,.65f,.1f,.66f));
        GUI.Label(rect,dealt<0?"守卫预览":"守卫\n"+dealt+"/60",small);
    }
    void ObserveGuardMove(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(id==-1 && (from!=to||oldN==0)) QueueFaithGuard(id,to,n,false);
    }
    void GuardTurnStart(int actor)
    {
        if(actor==-1 && WallBody(actor,out var cell,out int spaces))QueueFaithGuard(actor,cell,spaces,true);
    }
    void QueueFaithGuard(int id,Vector2Int p,int n,bool start)
    {
        // In the training arena only the dummy belongs to the opposing side.
        if(id!=-1||combat.Hp<=0||map.IsContained(false)||!map.OnScene(id))return;
        foreach(var g in faithGuards)
        {
            if(!PresentGuard(g)||!start&&g.LastMove==terrainTurn ||
                BattleMap.BodyDistance(g.Cell,2,p,n)>10 || WallBetween(g.Cell,2,p,n))continue;
            if(!start)g.LastMove=terrainTurn;
            startStatuses.Add(new StartStatus{Kind=FaithTrigger,Actor=id,Revision=g.Revision});
        }
    }
    IEnumerator ResolveGuard(StartStatus entry)
    {
        var guard=faithGuards.Find(g=>g.Revision==entry.Revision);
        if(guard==null||!PresentGuard(guard)||!LaughterAlive(entry.Actor))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(entry.Actor,0,guard.Dc,failed,"信仰守卫",1,guard.Cell,2);
        bool full=failed.Contains(entry.Actor);
        int dealt=ApplyMappedAreaDamage(entry.Actor,0,full?20:10,11,"信仰守卫",full);
        guard.Dealt+=Mathf.Min(dealt,60);
        if(guard.Dealt>=60)
        {
            faithGuards.Remove(guard);
            history.Insert(0,"信仰守卫累计造成至少60点伤害，消失并释放占地。");
        }
        CheckBattleOutcome();
    }
}
