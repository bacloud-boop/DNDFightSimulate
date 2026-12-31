using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string KinesisName="Telekinesis";
    sealed class KinesisOrder
    {
        public EquipmentObjectRecord Item;
        public int Actor;
        public Vector2Int To;
        public bool Manipulate;
    }
    sealed class Kinesis
    {
        public int Actor,Round;
        public long Dc,Turn;
        public object Held;
    }
    Kinesis kinesis;
    int kineticTarget=-1,kineticObject,kineticMode;
    readonly GridInput kineticDest=new GridInput();
    bool KineticBound(int actor)=>kinesis!=null&&kinesis.Held!=null&&kinesis.Actor==actor&&
        worldRounds<concentrationExpiresWorld&&LaughterAlive(actor)&&ReferenceEquals(kinesis.Held,FriendsIdentity(actor));
    void EndKineticTurn()
    {
        if(kinesis!=null&&kinesis.Held!=null&&combat.PlayerRound>kinesis.Round){
            kinesis.Held=null;SyncEntangleActors();
        }
    }
    bool MovableBySpell(EquipmentObjectRecord item,int range,int maxSize,out EquipmentPose pose,out Vector2Int at)
    {
        at=default;pose=null;
        if(item==null||item.Destroyed||item.AnimatedActor.HasValue||item.Place==EquipmentObjectPlace.Remains||
            !EquipmentObjectPose(item,out pose)||!ItemVisible(item,pose)||EffectiveObjectSize(item,pose)>maxSize||
            pose.InternalContainer.HasValue||LooseGround(item)?.Unavailable==true)return false;
        at=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));
        return InSpellPath(at,1,range)&&ItemDistance(pose)<=range;
    }
    bool ReleaseKineticItem(EquipmentObjectRecord item,Vector2Int cell)
    {
        var ground=LooseGround(item);
        if(ground!=null&&ground.AccessibleFrom(null))return true;
        if(item.Kind!=EquipmentObjectKind.Weapon)return DropArmorItem(item,cell);
        if(item.Follower.HasValue&&undeadFollowers.TryGetValue(item.Follower.Value,out var follower)){
            foreach(var piece in follower.Items)if(piece.Object==item){DropUndeadItem(follower,piece);break;}
        }else if(item.Owner==0){
            carriedWeapons.BeginBattle();
            if(!carriedWeapons.Drop(item.InventoryKey,cell.x,cell.y,1,WeaponFallsInWater(cell,1)))return false;
            if(selectedWeapon.InventoryKey==item.InventoryKey){weaponGrip.DropHeld();RefreshShillelagh();}
        }else if(item.Owner==-1&&combat.MonsterWeaponIsHeld)
            monsterGroundWeapon.Drop(cell.x,cell.y,1,WeaponFallsInWater(cell,1));
        SyncWeaponInventory();
        return LooseGround(item)?.AccessibleFrom(null)==true;
    }
    bool MoveLooseItem(EquipmentObjectRecord item,Vector2Int to)
    {
        var ground=LooseGround(item);
        if(ground==null||!ground.AccessibleFrom(null))return false;
        ground.RecallToGround(to.x,to.y,1,map.Scene,WeaponFallsInWater(to,1),null);
        if(item.Kind==EquipmentObjectKind.Weapon&&item.Owner==0){
            var w=carriedWeapons.Find(item.InventoryKey);if(w!=null){w.X=to.x;w.Y=to.y;}
        }
        RefreshLightSpell();return true;
    }
    bool KineticTarget(int id)=>MotionTarget(id,out var at,out int n)&&EnsnareSize(id)<=4&&!CharmBlocksHarm(0,id)&&
        InSpellPath(at,n,60)&&ConjuredTargetVisible(true,id);
    string KineticError(KinesisOrder q,bool first)
    {
        if(worldRounds>long.MaxValue-100)return "世界时间超出范围。";
        if(!first&&(kinesis==null||kinesis.Turn==terrainTurn))return "本回合不能再次操控。";
        Vector2Int from;int n=1;
        if(q.Item==null){
            if(q.Actor==int.MaxValue||!KineticTarget(q.Actor)||!map.MovementBody(q.Actor,out from,out n))return "请选择60尺内可见、不超过巨型的生物。";
        }else{
            if(!MovableBySpell(q.Item,60,4,out var pose,out from))return "请选择60尺内可见、不超过巨型的物件。";
            if(q.Manipulate)return "";
        }
        if(q.Item==null?!HutTravel(q.Actor,from,q.To,n):HutHere&&!hut.Equipment.Contains(q.Item.Id)&&
            hut.Boundary.Crosses(from.x,from.y,q.To.x,q.To.y))return "李欧蒙小屋阻止目标穿过边界。";
        if(!map.Inside(q.To,n)||BattleMap.FeetBetween(from,q.To)>30||!InSpellPath(q.To,n,60,false))return "目的地须在施法者60尺内且位移不超过30尺。";
        return "";
    }
    IEnumerator UseKinesis(KinesisOrder q,bool first,int caster=0)
    {
        if(KineticError(q,first)!="")yield break;
        if(first){kinesis=new Kinesis{Dc=RouteSaveDc(caster)};StartMotionFocus("心灵遥控",100);}
        else if(!MotionReady||!combat.TryUseAftermathMagicAction())yield break;
        var spell=kinesis;bool busy=rolling;rolling=true;panel="";spell.Turn=terrainTurn;
        try{
            int? save=q.Actor;Vector2Int from;
            if(q.Item!=null){
                if(!MovableBySpell(q.Item,60,4,out var pose,out from))yield break;
                save=pose.Carrier;
            }else{
                var plan=new SanctuaryPlan(q.Actor,"心灵遥控");
                yield return CheckSanctuary(0,plan,(id,i)=>KineticTarget(id)&&map.MovementBody(id,out var p,out int size)&&
                    BattleMap.FeetBetween(p,q.To)<=30&&InSpellPath(q.To,size,60,false));
                if(spell!=kinesis||!plan.Accepted)yield break;
                save=q.Actor=plan.Targets[0];
                if(!map.MovementBody(q.Actor,out from,out _))yield break;
            }
            if(q.Item!=null||spell.Actor!=q.Actor){spell.Held=null;SyncEntangleActors();}
            if(save.HasValue){
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(save.Value,0,spell.Dc,failed,"心灵遥控",0);
                if(spell!=kinesis||!failed.Contains(save.Value))yield break;
            }
            if(q.Item!=null){
                if(q.Manipulate){
                    equipmentObjects.Cover(q.Item.Id,!q.Item.Covered,()=>true);RefreshLightSpell();
                    history.Insert(0,"心灵遥控 · 操作"+q.Item.Name+"的遮盖物。");yield break;
                }
                if(!ReleaseKineticItem(q.Item,from))yield break;
                var last=from;
                foreach(var cell in BattleMap.MovementAnchors(from,q.To)){
                    if(PhysicalWall(last,cell,1)||WallAt(cell,1)||!InSpellPath(cell,1,60,false))break;
                    last=cell;
                }
                if(MoveLooseItem(q.Item,last))history.Insert(0,"心灵遥控 · "+q.Item.Name+"移至"+(last.x+1)+"列"+(last.y+1)+"行。");
            }else{
                spell.Actor=q.Actor;spell.Round=combat.PlayerRound;
                spell.Held=MovementFreedom(q.Actor)?null:FriendsIdentity(q.Actor);SyncEntangleActors();
                foreach(var cell in BattleMap.MovementAnchors(from,q.To)){
                    if(spell!=kinesis||!map.MovementBody(q.Actor,out _,out int n)||!InSpellPath(cell,n,60,false)||!MotionStep(q.Actor,cell))break;
                    if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                }
                if(KineticBound(q.Actor))history.Insert(0,"心灵遥控 · "+TransportName(q.Actor)+"被束缚到施法者下回合结束。");
            }
        }finally{rolling=busy;}
    }
    KinesisOrder CopyKinesis()=>new KinesisOrder{Actor=kineticMode==0?kineticTarget:int.MaxValue,Item=kineticMode==0?null:equipmentObjects.Find(kineticObject),
        Manipulate=kineticMode==2,To=kineticDest.Cell};
    void DrawKinesis()
    {
        kineticMode=GUILayout.SelectionGrid(kineticMode,new[]{"生物","移走装备","操作遮盖物"},3,button);
        if(kineticMode==0)DrawMotionTargets(ref kineticTarget,KineticTarget);
        else{
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)
                if(MovableBySpell(item,60,4,out var pose,out _)&&GUILayout.Button((kineticObject==item.Id?"✓ ":"")+item.Name+" · "+pose.Location,button))kineticObject=item.Id;
        }
        if(kineticMode!=2)DrawGridInput(kineticDest,"平面移动至多30尺 · 终点左上格");
    }
    void DrawKineticControl()
    {
        if(kinesis==null||worldRounds>=concentrationExpiresWorld)return;
        GUILayout.Label("心灵遥控"+(KineticBound(kinesis.Actor)?" · 束缚 "+TransportName(kinesis.Actor):""),heading);
        if(kinesis.Turn==terrainTurn)return;
        DrawKinesis();var q=CopyKinesis();string error=KineticError(q,false);
        if(error!="")GUILayout.Label(error,small);
        else if(MotionReady&&GUILayout.Button("再次操控 · 魔法动作",button))StartCoroutine(UseKinesis(q,false));
    }
}
