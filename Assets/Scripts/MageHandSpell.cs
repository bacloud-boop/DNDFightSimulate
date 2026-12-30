using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string HandSpell="Mage Hand";
    sealed class HandState
    {
        public Vector2Int Cell;
        public int Scene;
        public bool Underwater;
        public long Until,StartTurn;
        public EquipmentObjectRecord Item;
        public GroundWeaponState Load;
    }
    sealed class HandPlan
    {
        public Vector2Int Cell;
        public bool Dive;
        public EquipmentObjectRecord Item;
        public int Mode;
    }
    HandState spectralHand;
    readonly HandPlan handCast=new HandPlan(),handMove=new HandPlan();
    static readonly string[] handOperations={"只移动","拿起","放下","遮盖／揭开"};
    bool HandInRange(Vector2Int cell)=>BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,1)<=30;
    int HandWeight(EquipmentObjectRecord item)=>item.Kind!=EquipmentObjectKind.Weapon?RecallOunces(item):item.Owner==0?carriedWeapons.Find(item.InventoryKey)?.WeightOunces??int.MaxValue:
        item.Owner==-1?combat.MonsterWeaponOunces:int.MaxValue;

    void HandCargo(bool drop)=>MoveForceCargo(spectralHand,drop,"法师之手");
    void MoveForceCargo(HandState h,bool drop,string carrier)
    {
        if(h?.Load==null)return;
        var ground=h.Load;
        if(ground.Dropped&&ground.Unavailable&&!ground.ContainedBy.HasValue&&LooseGround(h.Item)==ground){
            if(h.Item.Integrity.Destroyed&&h.Item.Integrity.Breaks.Count==0){h.Load=null;h.Item=null;return;}
            ground.MoveReserved(h.Cell.x,h.Cell.y,h.Scene,drop?h.Scene==0&&map.TrainingWater(h.Cell)&&(h.Underwater||!FrozenCell(h.Cell)):h.Underwater);
            if(h.Item.Kind==EquipmentObjectKind.Weapon&&h.Item.Owner==0){
                var weapon=carriedWeapons.Find(h.Item.InventoryKey);
                weapon.X=h.Cell.x;weapon.Y=h.Cell.y;
            }
            if(!drop)return;
            ground.Unavailable=false;
            history.Insert(0,carrier+"放下"+h.Item.Name+(ground.Submerged?"，武器沉入水下。":"。"));
        }
        h.Load=null;h.Item=null;
    }
    void EndMageHand()
    {
        if(spectralHand==null)return;
        HandCargo(true);
        spectralHand=null;
        RefreshLightSpell();
    }
    void RefreshMageHand()
    {
        var h=spectralHand;
        if(h==null)return;
        if(worldRounds>=h.Until||map.SceneOf(0)!=h.Scene||!HandInRange(h.Cell)||map.IsContained(true)){EndMageHand();return;}
        if(h.Item!=null&&(!h.Load.Dropped||h.Item.Integrity.Destroyed&&h.Item.Integrity.Breaks.Count==0))
            HandCargo(true);
    }
    void ObserveHandRange(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        var h=spectralHand;
        if(actor!=0||h==null||n<1)return;
        if(!landing&&oldN>0)foreach(var p in BattleMap.MovementAnchors(from,to))
            if(BattleMap.BodyDistance(p,n,h.Cell,1)>30){EndMageHand();return;}
        if(BattleMap.BodyDistance(to,n,h.Cell,1)>30||map.SceneOf(0)!=h.Scene)EndMageHand();
    }
    bool HandTarget(HandPlan choice,EquipmentObjectRecord item,long limit=160)
    {
        if(item==null||item.AnimatedActor.HasValue||!EquipmentObjectPose(item,out var pose)||
            HutHere&&hut.Boundary.Crosses(choice.Cell.x,choice.Cell.y,pose.X/5,pose.Y/5)||
            pose.Scene!=map.SceneOf(0)||pose.Melded||pose.Hidden||pose.InternalContainer.HasValue||
            pose.Submerged!=choice.Dive||pose.Carrier.HasValue&&pose.Carrier!=0||
            System.Math.Round(VisionState.Distance(choice.Cell.x*5,choice.Cell.y*5,pose.X,pose.Y))>5||
            WallBlocks(P.Center(choice.Cell,1),new P(pose.X/5+.5,pose.Y/5+.5)))return false;
        if(choice.Mode==3)return !item.Destroyed;
        var ground=LooseGround(item);
        return ground!=null&&ground.AccessibleFrom(null)&&HandWeight(item)<=limit;
    }
    int HandCost(HandPlan c)=>BattleMap.FeetBetween(spectralHand.Cell,c.Cell)+(spectralHand.Underwater==c.Dive?0:5);
    string HandError(HandPlan c,bool casting)
    {
        if(!map.Inside(c.Cell,1)||!HandInRange(c.Cell)||map.IsContained(true))return "请指定30尺内未被隔离的格子。";
        var h=casting?null:spectralHand;
        if(h!=null&&HutHere&&hut.Boundary.Crosses(h.Cell.x,h.Cell.y,c.Cell.x,c.Cell.y))return HutPathError;
        if(casting&&worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(!casting&&(h==null||h.Scene!=map.SceneOf(0)||worldRounds>=h.Until))return "法师之手已消失。";
        if(WallBetween(h?.Cell??map.Player,casting?map.PlayerSpaces:1,c.Cell,1))return "路径被墙体阻挡。";
        if(c.Dive&&!map.IsWater(c.Cell))return "仅水域可潜水。";
        if(!casting){
            if(h.Underwater!=c.Dive&&FrozenCell(c.Dive?c.Cell:h.Cell))return "冰层阻止法师之手升降。";
            if(HandCost(c)>30)return "移动及升降合计不能超过30尺。";
            if(h.Underwater&&c.Dive)foreach(var p in BattleMap.MovementAnchors(h.Cell,c.Cell))
                if(!map.IsWater(p))return "水下路线中有陆地，请先上浮。";
        }
        if(c.Mode==2&&h?.Item==null)return "手中没有武器。";
        if(c.Mode==1||c.Mode==3){
            if(h?.Item!=null)return "请先放下手中的武器。";
            if(!HandTarget(c,c.Item))return "请选择手边5尺内同水层的物件，只能拿起不超过10磅的掉落武器。";
        }
        return "";
    }
    bool UseMageHand(HandPlan c,bool casting)
    {
        RefreshMageHand();
        if(HandError(c,casting)!="")return false;
        if(casting){
            EndMageHand();
            spectralHand=new HandState{Scene=map.SceneOf(0),Until=worldRounds+10,StartTurn=terrainTurn};
            handMove.Mode=0;handMove.Item=null;handMove.Dive=c.Dive;
            handColumn=(c.Cell.x+1).ToString();handRow=(c.Cell.y+1).ToString();
        }else if(rolling||reactionPending||summonTurns.Active||!PlayerTurnAllowed||terrainActor!=0||
            spectralHand.StartTurn==terrainTurn||!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))return false;
        var h=spectralHand;
        h.Cell=c.Cell;h.Underwater=c.Dive;
        if(c.Mode==1){
            h.Item=c.Item;h.Load=LooseGround(c.Item);h.Load.Unavailable=true;
        }else if(c.Mode==3)equipmentObjects.Cover(c.Item.Id,!c.Item.Covered,()=>true);
        HandCargo(c.Mode==2);
        RefreshLightSpell();
        history.Insert(0,"法师之手 · "+(h.Underwater?"潜水":"陆地／水面")+" · "+(h.Cell.x+1)+"列"+(h.Cell.y+1)+"行"+
            (h.Item!=null?" · 携带"+h.Item.Name:c.Mode==3?(c.Item.Covered?" · 遮盖":" · 揭开")+c.Item.Name:""));
        return true;
    }
}
