using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class BattleMap
{
    public bool DoorOccupied(Vector2Int p,int n,HashSet<int> leaving,Func<int,bool> known)
    {
        if(!Inside(p,n)||WallSpaceBlocked?.Invoke(p,n)==true||!RemainsFootprintClear(p,n,0))return true;
        foreach(var b in TransitBodies(int.MaxValue))
            if(!leaving.Contains(b.Id)&&known(b.Id)&&Overlap(p,n,b.Cell,b.Spaces))return true;
        return false;
    }
    public bool DoorAllowed(int actor,Vector2Int cell)=>VoluntaryMovementAllowed(actor,cell);
    public bool DoorRecoverySafe(Dictionary<int,Vector2Int> moves,bool keepMount)
    {
        int old=riderMountId;
        if(!keepMount)riderMountId=0;
        try{return RecoverySafe(moves.TryGetValue(0,out var p)?p:Player,moves.TryGetValue(-1,out var m)?m:Monster);}
        finally{riderMountId=old;}
    }
}

public sealed partial class TrainingGame
{
    int doorFriend;
    string doorX="1",doorY="1";
    sealed class DoorPlan
    {
        public readonly Dictionary<int,Vector2Int> Moves=new Dictionary<int,Vector2Int>();
        public int Companion;
        public bool Mounted;
        public string Error="";
    }
    bool DoorWillingCandidate(int id)=>id!=0&&LocationKnown(0,id)&&LaughterAlive(id)&&map.SameScene(0,id)&&
        map.MovementBody(id,out var p,out int n)&&BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)<=5&&
        !WallBetween(map.Player,map.PlayerSpaces,p,n);
    DoorPlan PlanDoor()
    {
        var plan=new DoorPlan{Companion=doorFriend,Mounted=map.Riding&&doorFriend==map.RiderMountId};
        DoorPlan Fail(string error){plan.Error=error;return plan;}
        if(map.IsContained(true))return Fail("无法从吞咽者体内选择外部落点。");
        int n=plan.Mounted?map.PlayerSpaces:map.RiderBodySpaces;
        if(!int.TryParse(teleportColumn,out int x)||!int.TryParse(teleportRow,out int y))return Fail("请输入整数落点。");
        var cell=new Vector2Int(x-1,y-1);
        if(!map.Inside(cell,n)||BattleMap.FeetBetween(map.Player,cell)>500||!map.DoorAllowed(0,cell))
            return Fail("请选择500尺内的地图落点并满足移动限制。");
        if(!ScreenTeleportAllowed(0,cell,n))return Fail("魔邓肯私人密室阻止玩家穿过边界传送。");
        plan.Moves[0]=cell;
        if(doorFriend==0)return plan;
        if(!DoorWillingCandidate(doorFriend)||!map.MovementBody(doorFriend,out _,out int m))return Fail("同行者须在5尺内。");
        if(plan.Mounted)plan.Moves[doorFriend]=cell;
        else
        {
            if(!int.TryParse(doorX,out x)||!int.TryParse(doorY,out y))return Fail("请输入同行者落点。");
            var dest=new Vector2Int(x-1,y-1);
            if(!map.Inside(dest,m)||BattleMap.BodyDistance(cell,n,dest,m)>5||BattleMap.Overlap(cell,n,dest,m)||
                !map.DoorAllowed(doorFriend,dest))return Fail("同行者落点须在玩家落点5尺内且两者不重叠。");
            if(!ScreenTeleportAllowed(doorFriend,dest,m))return Fail("魔邓肯私人密室阻止同行者传送。");
            plan.Moves[doorFriend]=dest;
        }
        return plan;
    }

    bool DoorCollision(DoorPlan plan,bool preview)
    {
        var ids=new HashSet<int>(plan.Moves.Keys);
        foreach(var pair in plan.Moves)
        {
            if(!map.MovementBody(pair.Key,out _,out int n))return true;
            if(pair.Key==0&&!plan.Mounted)n=map.RiderBodySpaces;
            if(map.DoorOccupied(pair.Value,n,ids,id=>!preview||LocationKnown(0,id)))return true;
        }
        return false;
    }
    void DrawDoorChoices()
    {
        GUILayout.Label("玩家落点 · 左上格列、行。允许盲传，未知障碍不会提前提示。",small);
        teleportColumn=IntegerField(teleportColumn,false);teleportRow=IntegerField(teleportRow,false);
        if(GUILayout.Button((doorFriend==0?"✓ ":"")+"独自传送",button))doorFriend=0;
        foreach(int id in BreathActors())if(DoorWillingCandidate(id)&&GUILayout.Button((doorFriend==id?"✓ ":"")+"同行（自愿） · "+TransitActorName(id),button))doorFriend=id;
        if(doorFriend!=0&&(!map.Riding||doorFriend!=map.RiderMountId))
        {
            GUILayout.Label("同行者落点 · 左上格列、行",small);
            doorX=IntegerField(doorX,false);doorY=IntegerField(doorY,false);
        }
        var plan=PlanDoor();
        if(plan.Error!=""){GUILayout.Label(plan.Error,small);return;}
        if(DoorCollision(plan,true))GUILayout.Label("已知障碍占据落点。继续施法可能使所有传送者受到4d6力场伤害。",small);
        var r=GUILayoutUtility.GetRect(320,320,GUILayout.ExpandWidth(false));
        DrawMap(r,false);
        foreach(var pair in plan.Moves)if(map.MovementBody(pair.Key,out _,out int n))
            Fill(BodyRect(r,pair.Value,pair.Key==0&&!plan.Mounted?map.RiderBodySpaces:n),new Color(.5f,.3f,.95f,.55f));
    }
    IEnumerator CastDoor(DoorPlan plan)
    {
        if(plan.Error!="")yield break;
        var failed=new HashSet<int>();
        foreach(var pair in plan.Moves)
            if(map.MovementBody(pair.Key,out _,out int n))yield return CageEscape(pair.Key,pair.Value,pair.Key==0&&!plan.Mounted?map.RiderBodySpaces:n,failed);
        foreach(int id in failed)plan.Moves.Remove(id);
        if(plan.Moves.Count==0)yield break;
        plan.Mounted&=failed.Count==0;
        if(DoorCollision(plan,false))
        {
            var diceSet=new int[4];int sum=0;
            for(int i=0;i<4;i++)sum+=diceSet[i]=Random.Range(1,7);
            yield return PresentRoll(6,diceSet,"任意门 · 落点被占据，传送失败，4d6力场伤害 "+sum);
            int self=0;outcomeDeferDepth++;
            try
            {
                foreach(int id in plan.Moves.Keys)
                {
                    int amount=ApplyMappedAreaDamage(id,0,sum,6,"任意门",null);
                    if(id==0)self=amount;
                }
                if(self>0)yield return MaintainConcentration(self);
                RefreshBestialSpirit();ReconcileFallenRescue();
            }
            finally{outcomeDeferDepth--;CheckBattleOutcome();}
            yield break;
        }
        if(!map.DoorRecoverySafe(plan.Moves,plan.Mounted)){history.Insert(0,"任意门落点无法容纳复原形态，传送失败。");yield break;}
        if(!plan.Mounted&&map.Riding&&(plan.Moves.ContainsKey(0)||plan.Moves.ContainsKey(map.RiderMountId)))map.SeparatePlanarRider();
        map.ShiftForWall(plan.Moves);
        foreach(var pair in plan.Moves)history.Insert(0,TransitActorName(pair.Key)+"经任意门传送至列"+(pair.Value.x+1)+" 行"+(pair.Value.y+1)+"。");
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
    }
}
