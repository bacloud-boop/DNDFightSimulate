using UnityEngine;

public sealed partial class BattleMap
{
    readonly bool[,,] water=new bool[3,20,20];
    public readonly AquaticState PlayerAquatic=new AquaticState(),MonsterAquatic=new AquaticState(),RescueAquatic=new AquaticState();
    public System.Action<int> WaterLayerChanged;
    public System.Func<Vector2Int,bool> FrozenCell;
    public bool TouchesIce(Vector2Int cell,int spaces)
    {
        if(Scene!=0||FrozenCell==null)return false;
        for(int y=0;y<spaces;y++)for(int x=0;x<spaces;x++)
            if(FrozenCell(new Vector2Int(cell.x+x,cell.y+y)))return true;
        return false;
    }
    public int SurfaceWaterCells(Vector2Int cell,int spaces)=>Scene==0?BaseSurfaceWaterCells(cell,spaces):0;
    int BaseSurfaceWaterCells(Vector2Int cell,int spaces)
    {
        int count=BaseWaterCells(cell,spaces);
        if(count<=0||FrozenCell==null)return count;
        for(int y=0;y<spaces;y++)for(int x=0;x<spaces;x++)
            if(FrozenCell(new Vector2Int(cell.x+x,cell.y+y)))count--;
        return count;
    }
    public System.Func<int,bool> WaterWalking,WaterWalkBonus;
    bool HasWaterWalking(int actor)=>WaterWalking!=null&&WaterWalking(actor);
    AquaticState ActorAquatic(int actor)
    {
        if(actor==0)return PlayerAquatic;if(actor==-1)return MonsterAquatic;if(actor==RescueId)return RescueAquatic;
        foreach(var unit in summons)if(unit.Id==actor&&unit.Alive)return unit.Aquatic;return null;
    }
    public bool IsWalkingOnWaterSurface(int actor){var state=ActorAquatic(actor);return HasWaterWalking(actor)&&state!=null&&!state.Submerged;}
    bool ChangeWaterState(int actor,AquaticState state,bool submerged,Vector2Int cell,int spaces,System.Func<int,bool> spendMovement)
    {
        int count=WaterCells(cell,spaces),area=spaces*spaces;
        if(InWaveWater(actor,cell,spaces)||OnFloatingPlatform?.Invoke(actor)==true||state==null||TouchesIce(cell,spaces)||state.Submerged==submerged||submerged&&!AquaticState.FullyInWater(count,area))return false;
        bool changed;
        if(HasWaterWalking(actor)){
            if(WaterWalkBonus==null||!WaterWalkBonus(actor))return false;
            changed=state.TrySetSubmerged(submerged,count,area);
        }else changed=state.TrySwitch(submerged,count,area,spendMovement);
        if(changed){SyncWaterPositions();WaterLayerChanged?.Invoke(actor);}return changed;
    }
    public bool SwitchSummonWaterState(int id,bool submerged)
    {
        if(!Locked)return false;foreach(var unit in summons)if(unit.Id==id&&unit.Alive)
            return ChangeWaterState(id,unit.Aquatic,submerged,new Vector2Int(unit.X,unit.Y),unit.Spaces,unit.SpendMovement);
        return false;
    }
    public bool SwitchRescueWaterState(bool submerged,System.Func<int,bool> spendMovement)
        =>Locked&&RescuePosition.HasValue&&ChangeWaterState(RescueId,RescueAquatic,submerged,RescuePosition.Value,RescueSpaces,spendMovement);
    // A long ordinary move may leave the water and re-enter it before the final
    // position notification. Water walkers who crossed dry ground emerge there.
    void SyncWaterWalkRoute(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        var state=ActorAquatic(actor);if(!HasWaterWalking(actor)||state==null||!state.Submerged)return;
        if(!AquaticState.FullyInWater(WaterCells(from,spaces),spaces*spaces)){state.TrySetSubmerged(false,0,1);return;}
        foreach(var cell in MovementAnchors(from,to))if(!AquaticState.FullyInWater(WaterCells(cell,spaces),spaces*spaces)){state.TrySetSubmerged(false,0,1);return;}
    }
    // Jump and push/pull call this explicitly. Teleports and form changes also use
    // landing notifications, so the generic observer's bool cannot identify falls.
    void ApplyWaterWalkFall(int actor,Vector2Int from,Vector2Int to,int spaces,bool jumping)
    {
        if(!HasWaterWalking(actor)||TouchesIce(to,spaces)||!AquaticState.FullyInWater(WaterCells(to,spaces),spaces*spaces))return;
        if(!jumping&&AquaticState.FullyInWater(WaterCells(from,spaces),spaces*spaces))return;
        var state=ActorAquatic(actor);if(state==null)return;
        state.TrySetSubmerged(true,WaterCells(to,spaces),spaces*spaces);SyncWaterPositions();
    }
    public bool SwitchWaterState(bool player,bool submerged)
    {
        if(!Locked||IsContained(player)||player&&Riding)return false;
        var cell=player?Player:Monster;int spaces=player?PlayerSpaces:MonsterSpaces;
        return ChangeWaterState(player?0:-1,player?PlayerAquatic:MonsterAquatic,submerged,cell,spaces,cost=>{
            if(player)return SpendPlayerMovement(cost);
            if(MonsterMovementRemaining<cost)return false;
            SpendMonsterMovement(cost);return true;
        });
    }
    public System.Func<int,Vector2Int,int,bool> WaveWater;
    public bool InWaveWater(int actor,Vector2Int cell,int spaces)=>WaveWater?.Invoke(actor,cell,spaces)==true;
    public System.Func<int,bool> OnFloatingPlatform;
    public void SyncWaterPositions()
    {
        PlayerAquatic.SetWave(InWaveWater(0,Player,PlayerSpaces));
        MonsterAquatic.SetWave(InWaveWater(-1,Monster,MonsterSpaces));
        RescueAquatic.SetWave(RescuePosition.HasValue&&InWaveWater(RescueId,RescuePosition.Value,RescueSpaces));
        foreach(var unit in summons)unit.Aquatic.SetWave(InWaveWater(unit.Id,new Vector2Int(unit.X,unit.Y),unit.Spaces));
        if(RescuePosition.HasValue)RescueAquatic.ObservePosition(ActorWaterCells(RescueId,RescuePosition.Value,RescueSpaces),RescueSpaces*RescueSpaces);
        if(IsCarried(true))PlayerAquatic.TrySetSubmerged(RescueAquatic.Submerged,ActorWaterCells(RescueId,RescuePosition.Value,RescueSpaces),RescueSpaces*RescueSpaces);else PlayerAquatic.ObservePosition(ActorWaterCells(0,Player,PlayerSpaces),PlayerSpaces*PlayerSpaces);
        if(IsCarried(false))MonsterAquatic.TrySetSubmerged(RescueAquatic.Submerged,ActorWaterCells(RescueId,RescuePosition.Value,RescueSpaces),RescueSpaces*RescueSpaces);else MonsterAquatic.ObservePosition(ActorWaterCells(-1,Monster,MonsterSpaces),MonsterSpaces*MonsterSpaces);
        foreach(var unit in summons)unit.Aquatic.ObservePosition(ActorWaterCells(unit.Id,new Vector2Int(unit.X,unit.Y),unit.Spaces),unit.Spaces*unit.Spaces);SyncRiderWater();
    }
    public void RestoreSceneWater(int actor,bool submerged){Vector2Int p;int n;if(SceneBody(actor,out p,out n)){var state=ActorAquatic(actor);if(state!=null)state.TrySetSubmerged(submerged,SceneOf(actor)==0?BaseWaterCells(p,n):0,n*n);}}
    public bool TrainingWater(Vector2Int cell)=>Inside(cell,1)&&water[Selected,cell.x,cell.y];
    public bool IsWater(Vector2Int cell)=>Scene==0&&TrainingWater(cell);
    public bool SetWater(Vector2Int cell,bool value){if(Locked||!Inside(cell,1))return false;water[Selected,cell.x,cell.y]=value;return true;}
    public bool ClearWater(){if(Locked)return false;for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)water[Selected,x,y]=false;return true;}
    public int ActorWaterCells(int actor,Vector2Int anchor,int spaces)
    {
        if(InWaveWater(actor,anchor,spaces))return spaces*spaces;
        if(SceneOf(actor)!=0||OnFloatingPlatform?.Invoke(actor)==true)return 0;
        return ActorAquatic(actor)?.Submerged==true?BaseWaterCells(anchor,spaces):BaseSurfaceWaterCells(anchor,spaces);
    }
    public int WaterCells(Vector2Int anchor,int spaces)=>Scene==0?BaseWaterCells(anchor,spaces):0;
    int BaseWaterCells(Vector2Int anchor,int spaces)
    {
        if(spaces<1||spaces>4||!Inside(anchor,spaces))return -1;
        int count=0;for(int y=anchor.y;y<anchor.y+spaces;y++)for(int x=anchor.x;x<anchor.x+spaces;x++)if(water[Selected,x,y])count++;
        return count;
    }
}
