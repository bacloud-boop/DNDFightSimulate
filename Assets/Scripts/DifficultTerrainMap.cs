using System;
using UnityEngine;
public sealed partial class BattleMap
{
    public Func<int,int,int,bool> DifficultTerrain,EnemyTerrain;
    public Func<int,bool> MovementFreedom;
    bool HasMovementFreedom(int actor)=>MovementFreedom!=null&&MovementFreedom(actor);
    public Func<bool,bool> RestrainedActor;
    bool ActorRestrained(bool player)=>RestrainedActor!=null&&RestrainedActor(player);
    public int DifficultTerrainCost(Vector2Int from,Vector2Int to,int spaces,int actor=int.MaxValue)
    {
        bool ignoreRough=HasMovementFreedom(actor);
        if(QuadrupleStep==null && (ignoreRough || DifficultTerrain==null && EnemyTerrain==null && SurfaceTerrain==null && CreatureSizeIndex==null && !PassesObjects(actor)))return 0;
        bool diving=SurfaceTerrain!=null && ActorAquatic(actor)?.Submerged==true;
        int distance=FeetBetween(from,to),steps=Math.Max(Math.Abs(to.x-from.x),Math.Abs(to.y-from.y)),total=0,rough=0,quad=0;var previous=from;
        for(int i=1;i<=steps;i++){
            var cell=new Vector2Int(Mathf.RoundToInt(from.x+(to.x-from.x)*(float)i/steps),Mathf.RoundToInt(from.y+(to.y-from.y)*(float)i/steps));
            if(diving && !AquaticState.FullyInWater(WaterCells(cell,spaces),spaces*spaces))diving=false;
            int part=FeetBetween(previous,cell);total+=part;if(QuadrupleStep?.Invoke(actor,previous,cell,spaces)==true)quad+=part;
            if(!ignoreRough && (RoughTerrainAt(actor,cell,spaces,!diving)||SpiritRoughStep(actor,previous,cell,spaces)))rough+=part;previous=cell;
        }
        return total==0?0:Mathf.RoundToInt((float)distance*rough/total)+3*Mathf.RoundToInt((float)distance*quad/total);
    }
}
