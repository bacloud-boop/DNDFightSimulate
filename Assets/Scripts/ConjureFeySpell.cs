using UnityEngine;
using Spirit=SpiritualWeaponEffect;

public sealed partial class TrainingGame
{
    string SpiritPositionError(string name,Vector2Int cell,bool moving)
    {
        if(WallAt(cell,1))return "不能在实体墙内显现。";
        if(!moving&&WallBetween(map.Player,map.PlayerSpaces,cell,1))return "实体墙挡住了施法路径。";
        if(moving&&name!=Spirit.Fey&&WallBetween(spiritualWeapon.Cell,1,cell,1))return "移动路径穿过实体墙。";
        if((name==Spirit.Fey||moving&&name==Spirit.Sword)&&VisibilityAt(true,cell,1)>=2)return "需要看见落点。";
        if(name==Spirit.Fey&&(map.IsContained(true)||!map.CanPlaceSummon(cell,1)))return "需要一个未被占据的可见空格。";
        return "";
    }

    int feyFearTarget=int.MaxValue,feyFearRound;
    void InflictFeyFear(int target)
    {
        if(!LaughterAlive(target)||NewFearImmune(target,0))return;
        feyFearTarget=target;feyFearRound=combat.Round;
        history.Insert(0,TransitActorName(target)+"对玩家与妖精灵体陷入恐慌，持续至玩家下回合开始。");
    }
    bool FeyFear(int id)=>id==feyFearTarget&&combat.Round==feyFearRound&&
        spiritualWeapon.Name==Spirit.Fey&&spiritualWeapon.Active(worldRounds)&&!FearConditionImmune(id);
    bool FeyFearVisible(int id)
    {
        if(!FeyFear(id))return false;
        if(FearSourceSeen(id))return true;
        if(map.SceneOf(id)!=spiritualWeapon.Scene)return false;
        if(id==0||id==-1)return VisibilityAt(id==0,spiritualWeapon.Cell,1)<2;
        var unit=FindSummon(id);
        return unit!=null&&SpiritSeesAt(unit,id,unit.X,unit.Y,spiritualWeapon.Cell.x,spiritualWeapon.Cell.y,1,pointTarget:true);
    }
    bool FeyMovementAllowed(int id,Vector2Int destination)
    {
        if(!FeyFear(id))return true;
        if(!FearSpellMovementAllowed(id,destination,true))return false;
        if(map.SceneOf(id)!=spiritualWeapon.Scene||!map.SceneBody(id,out var start,out int size))return true;
        int distance=BattleMap.BodyDistance(start,size,spiritualWeapon.Cell,1);
        foreach(var step in BattleMap.MovementAnchors(start,destination))
            if(BattleMap.BodyDistance(step,size,spiritualWeapon.Cell,1)<distance)return false;
        return true;
    }
}
