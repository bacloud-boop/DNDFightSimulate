using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool monsterMoving;
    Vector2 monsterVisualCell;
    IEnumerator ChasePlayer(int? reachOverride=null,bool needsWeapon=true)
    {
        monsterWallTarget=null;
        if(CalmMonsterIdle)yield break;
        int reach=reachOverride??MonsterTurnReach;
        if(PlatformOf(-1)!=null)yield break;
        var mounted=SeatOf(-1);
        if(mounted!=null){
            if(combat.MonsterCanAct)yield return RidePhantom(mounted,map.Monster,reach);
            yield break;
        }
        if(!combat.MonsterCanMove)yield break;
        if(needsWeapon&&monsterGroundWeapon.Dropped&&!MonsterInBeastForm&&combat.MonsterCanAct){yield return RecoverMonsterWeapon();if(monsterGroundWeapon.Dropped)yield break;}
        if(combat.MonsterProne&&!combat.ConditionProne(false)){int stand=combat.MonsterSpeed/2;if(combat.MonsterSpeed<=0||map.MonsterMovementRemaining<stand)yield break;map.SpendMonsterMovement(stand);combat.MonsterProne=false;SyncTimedBuffs();}
        if(!map.HasSharedPosition(-1)&&(needsWeapon||HasSolidWalls?NearestMonsterShellVictim(map.Monster,reach)!=-2:map.NearestEnemyInReach(!combat.PlayerDead,reach)>=0))yield break;
        if(GateActive){yield return ChaseThroughGates(reach,needsWeapon);yield break;}
        if(HasPursuitObstacles||HutHere)
        {
            int id=map.NearestEnemyFrom(map.Monster,map.MonsterSpaces,!combat.PlayerDead,int.MaxValue,out _);
            if(id>=0&&map.SceneBody(id,out var cell,out int spaces)&&(PhysicalWall(map.Monster,cell,map.MonsterSpaces)||!HutTravel(-1,map.Monster,cell,map.MonsterSpaces)))
            {yield return ChaseAroundWalls(reach,needsWeapon);yield break;}
        }
        Vector2Int from=map.Monster,best=from;int initialSpaces=map.MonsterSpaces;
        int bestDistance,bestCost=0;map.NearestEnemyFrom(from,map.MonsterSpaces,!combat.PlayerDead,int.MaxValue,out bestDistance);
        bool foundInRange=false,bestJump=false,bestNativeLeap=false;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++) {
            var cell=new Vector2Int(x,y);
            bool walking=map.CanMoveMonsterTo(cell),leaping=CanUseJump(false,cell),native=CanUseNativeLeap(-1,cell);
            if(!walking&&!leaping&&!native)continue;
            int magicCost=leaping?map.JumpMovementCost(false,cell):int.MaxValue,nativeCost=native?map.NativeLeapCost(-1,cell):int.MaxValue;
            bool useNative=native&&nativeCost<=magicCost;int jumpCost=System.Math.Min(magicCost,nativeCost);
            bool useJump=(leaping||native)&&(!walking||map.MonsterMovementCost(cell)>jumpCost);
            int cost=useJump?jumpCost:map.MonsterMovementCost(cell);
            if(cost>map.MonsterMovementRemaining)continue;
            int distance;map.NearestEnemyFrom(cell,map.MonsterSpaces,!combat.PlayerDead,int.MaxValue,out distance);
            bool inRange=distance<=reach&&(!needsWeapon||NearestMonsterShellVictim(cell,reach)!=-2);
            if(inRange && (!foundInRange || cost<bestCost || (cost==bestCost && distance<bestDistance)) ||
                !inRange && !foundInRange && (distance<bestDistance || (distance==bestDistance && cost<bestCost))) {
                best=cell;bestDistance=distance;bestCost=cost;foundInRange=inRange;bestJump=useJump&&!useNative;bestNativeLeap=useJump&&useNative;
            }
        }
        if(best!=from) {
            dice="木桩向最近敌人移动 "+bestCost+" 尺";
            yield return ResolveMovement(false,best,false,true,bestJump,nativeLeap:bestNativeLeap);
            if((bestJump||bestNativeLeap||map.Monster!=best||map.MonsterSpaces!=initialSpaces)&&(map.Monster!=from||map.MonsterSpaces!=initialSpaces)&&(!combat.MonsterProne||combat.MonsterSpeed>0&&map.MonsterMovementRemaining>=combat.MonsterSpeed/2)&&!combat.BattleFinished&&combat.MonsterCanMove)yield return ChasePlayer(reach,needsWeapon);
        }
    }
    IEnumerator AnimateMonsterMovement(Vector2Int from,Vector2Int to)
    {
        monsterMoving=true;float elapsed=0,duration=fastAnimation?.35f:.8f;
        while(elapsed<duration) {
            elapsed+=Time.unscaledDeltaTime;
            monsterVisualCell=Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration)));
            yield return null;
        }
        monsterMoving=false;
    }
}
