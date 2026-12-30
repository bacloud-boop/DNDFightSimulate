using System.Collections.Generic;
using UnityEngine;

public sealed partial class BattleMap
{
    public System.Func<int,bool> EnemyEligible;
    public System.Action<int> ActorTurnStarted;public System.Action<SummonedUnit> SummonAdded;
    bool EnemyAllowed(int id)=>EnemyEligible==null||EnemyEligible(id);
    readonly List<SummonedUnit> summons=new List<SummonedUnit>();
    public IReadOnlyList<SummonedUnit> Summons=>summons.ToArray();
    public bool SummonFootprintClear(Vector2Int anchor,int spaces,int exceptId=0,int exceptRemains=0)
    {
        if(WallSpaceBlocked?.Invoke(anchor,spaces)==true)return false;
        if(OrbPassenger!=RescueId&&exceptId!=RescueId&&OnScene(RescueId)&&RescuePosition.HasValue&&Overlap(anchor,spaces,RescuePosition.Value,RescueSpaces))return false;
        foreach(var unit in summons)if(OrbPassenger!=unit.Id&&unit.OccupiesSpace&&OnScene(unit.Id)&&unit.Id!=exceptId&&Overlap(anchor,spaces,new Vector2Int(unit.X,unit.Y),unit.Spaces))return false;
        return RemainsFootprintClear(anchor,spaces,exceptRemains!=0?exceptRemains:exceptId);
    }
    public bool CanPlaceSummon(Vector2Int anchor,int spaces,int exceptId=0)=>spaces>=1&&spaces<=4&&Inside(anchor,spaces)&&SummonFootprintClear(anchor,spaces,exceptId)
        &&(riderMountId!=0&&exceptId==riderMountId||!Overlap(anchor,spaces,Player,OccupiedSpaces(true)))&&!Overlap(anchor,spaces,Monster,OccupiedSpaces(false));
    public bool AddSummon(SummonedUnit unit,Vector2Int anchor)
    {
        if(!Locked||unit==null||!unit.Alive||!CanPlaceSummon(anchor,unit.Spaces))return false;
        foreach(var existing in summons)if(existing.Id==unit.Id)return false;
        int oldX=unit.X,oldY=unit.Y;
        unit.X=anchor.x;unit.Y=anchor.y;SetActorScene(unit.Id,Scene);summons.Add(unit);
        if(!RecoverySafe(Player,Monster)){summons.Remove(unit);unit.X=oldX;unit.Y=oldY;return false;}
        unit.TurnEnded=()=>ActorTurnEnded?.Invoke(unit.Id);unit.TurnStarted=()=>ActorTurnStarted?.Invoke(unit.Id);SummonAdded?.Invoke(unit);SyncWaterPositions();return true;
    }
    public bool CanAddSummon(SummonedUnit unit,Vector2Int anchor)
    {
        if(!Locked||unit==null||!unit.Alive||!CanPlaceSummon(anchor,unit.Spaces))return false;
        foreach(var existing in summons)if(existing.Id==unit.Id)return false;
        int oldX=unit.X,oldY=unit.Y,oldScene=SceneOf(unit.Id);
        try{unit.X=anchor.x;unit.Y=anchor.y;SetActorScene(unit.Id,Scene);summons.Add(unit);return RecoverySafe(Player,Monster);}
        finally{summons.Remove(unit);unit.X=oldX;unit.Y=oldY;SetActorScene(unit.Id,oldScene);}
    }
    public bool CanAddSummonGroup(List<SummonedUnit> units,List<Vector2Int> cells){if(units==null||cells==null||units.Count!=cells.Count)return false;var added=new List<SummonedUnit>();var positions=new List<Vector2Int>();var scenes=new List<int>();try{for(int i=0;i<units.Count;i++){var u=units[i];if(!CanAddSummon(u,cells[i]))return false;positions.Add(new Vector2Int(u.X,u.Y));scenes.Add(SceneOf(u.Id));u.X=cells[i].x;u.Y=cells[i].y;SetActorScene(u.Id,Scene);summons.Add(u);added.Add(u);}return true;}finally{for(int i=added.Count-1;i>=0;i--){summons.Remove(added[i]);added[i].X=positions[i].x;added[i].Y=positions[i].y;SetActorScene(added[i].Id,scenes[i]);}}}
    // Pure replacement preview: do not dismiss the previous creature, spend
    // resources, or emit callbacks while the player is choosing a cell.
    public bool CanAddReplacingSummon(SummonedUnit unit,Vector2Int anchor,int previousId=0)
    {
        int index=summons.FindIndex(u=>u.Id==previousId);if(index<0)return CanAddSummon(unit,anchor);
        var previous=summons[index];summons.RemoveAt(index);try{return CanAddSummon(unit,anchor);}finally{summons.Insert(index,previous);}
    }
    // The dummy cannot walk through the player's allied summons.
    bool CrossesEnemySummon(Vector2Int from,Vector2Int to,int spaces)
    {
        foreach(var unit in summons)if(OrbPassenger!=unit.Id&&unit.OccupiesSpace&&OnScene(unit.Id)&&SegmentCrossesBody(from,to,spaces,new Vector2Int(unit.X,unit.Y),unit.Spaces))return true;
        return false;
    }
    public bool CanMoveSummon(int id,Vector2Int cell)
    {
        if(PermitGateStep!=null&&MovementBody(id,out var begin,out int width)&&!PermitGateStep(id,begin,cell,width))return false;
        if(!Locked||!VoluntaryMovementAllowed(id,cell)||OrdinaryStepAllowed?.Invoke(id,cell)==false)return false;
        foreach(var unit in summons)if(unit.Id==id&&unit.Alive){
            var from=new Vector2Int(unit.X,unit.Y);
            if(!CanOccupyForMove(id,from,cell,unit.Spaces)||!CreaturePathClear(id,from,cell,unit.Spaces)||!unit.CanSpendMovement(WaterMovementCost(from,cell,unit.Spaces,unit.SwimSpeed,unit.Prone,unit.Id)))return false;
            // Preserve both original-form recovery spaces along the entire route.
            int steps=System.Math.Max(System.Math.Abs(cell.x-from.x),System.Math.Abs(cell.y-from.y))*2;
            try{
                for(int i=0;i<=steps;i++){
                    float t=steps==0?0:(float)i/steps;
                    unit.X=Mathf.RoundToInt(from.x+(cell.x-from.x)*t);unit.Y=Mathf.RoundToInt(from.y+(cell.y-from.y)*t);SyncRiderToMount(unit);
                    if(!RecoverySafe(Player,Monster))return false;
                }
                return true;
            }finally{unit.X=from.x;unit.Y=from.y;SyncRiderToMount(unit);}
        }
        return false;
    }
    public bool ChooseSummonRetreat(int id,out Vector2Int destination)
    {
        destination=Vector2Int.zero;
        foreach(var unit in summons)if(unit.Id==id&&unit.Alive&&OnScene(unit.Id)&&unit.TurnActive){
            var from=new Vector2Int(unit.X,unit.Y);destination=from;
            int bestDistance=BodyDistance(from,unit.Spaces,Monster,MonsterSpaces),bestCost=0;
            bool bestBreath=unit.Aquatic.CanBreathe(unit.BreathesAir,unit.BreathesWater,WaterCells(from,unit.Spaces));
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++){
                var cell=new Vector2Int(x,y);if(!CanMoveSummon(id,cell))continue;
                int waterCells=WaterCells(cell,unit.Spaces),distance=BodyDistance(cell,unit.Spaces,Monster,MonsterSpaces),cost=WaterMovementCost(from,cell,unit.Spaces,unit.SwimSpeed,unit.Prone,unit.Id);
                bool submerged=unit.Aquatic.Submerged&&AquaticState.FullyInWater(waterCells,unit.Spaces*unit.Spaces);
                bool breath=submerged?unit.BreathesWater:waterCells>0?unit.BreathesAir||unit.BreathesWater:unit.BreathesAir;
                if(breath&&!bestBreath||breath==bestBreath&&(distance>bestDistance||distance==bestDistance&&cost<bestCost)){destination=cell;bestBreath=breath;bestDistance=distance;bestCost=cost;}
            }
            return destination!=from;
        }
        return false;
    }
    public void RemoveSummon(int id){auxiliaryRecoverySpaces.Remove(id);recoverySizeIndices.Remove(id);recoverySizeMasks.Remove(id);shapeRecoveryProfiles.Remove(id);if(id==riderMountId)DismountRider();foreach(var unit in summons)if(unit.Id==id)unit.Dismiss();summons.RemoveAll(unit=>unit.Id==id);}
    public void ClearSummons(){if(Riding)DismountRider();riderMountId=0;foreach(var unit in summons){auxiliaryRecoverySpaces.Remove(unit.Id);recoverySizeIndices.Remove(unit.Id);recoverySizeMasks.Remove(unit.Id);shapeRecoveryProfiles.Remove(unit.Id);unit.Dismiss();}summons.Clear();}
    // A pure target selector: null means no living candidate is currently in reach.
    // Callers may evaluate it again after movement; ties remain stable (player first).
    public int NearestEnemyInReach(bool playerAlive,int reachFeet)
    {
        int distance;return NearestEnemyFrom(Monster,MonsterSpaces,playerAlive,reachFeet,out distance);
    }
    public int NearestEnemyFrom(Vector2Int from,int spaces,bool playerAlive,int reachFeet,out int best)
    {
        int chosen=-1;best=int.MaxValue;
        if(playerAlive&&OnScene(0)&&EnemyAllowed(0)&&!IsContained(true)&&!IsCarried(true)){int distance=BodyDistance(from,spaces,Player,PlayerSpaces);if(distance<=reachFeet){chosen=0;best=distance;}}
        foreach(var unit in summons){if(!unit.Alive||!OnScene(unit.Id)||!EnemyAllowed(unit.Id))continue;int distance=BodyDistance(from,spaces,new Vector2Int(unit.X,unit.Y),unit.Spaces);
            if(distance<=reachFeet&&distance<best){chosen=unit.Id;best=distance;}
        }
        return chosen;
    }
}
