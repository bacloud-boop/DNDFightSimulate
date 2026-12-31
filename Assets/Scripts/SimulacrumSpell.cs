using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string SnowName="Simulacrum";
    sealed class SnowPlan
    {
        public int Actor,Scene,Spaces,Size,Slot;
        public Vector2Int Cell;
    }
    sealed class SnowCopy
    {
        public int[] Scores;
        public int Proficiency,Slot,ArmorChoice,IntrinsicArmor;
        public bool ShieldChoice;
        public ArmorTraining Training;
        public ArmorEquipment Armor=new ArmorEquipment();
        public BeastAttack Natural;
        public UndeadFollower Gear;
        public SummonedUnit Unit=>Gear.Unit;
    }
    SnowCopy snow;
    int snowTarget;
    bool moveSnow=true;
    string repairPoints="0";
    int approvedRepair;
    bool SnowUnit(SummonedUnit u)=>u!=null&&snow?.Unit==u;
    bool SnowTurn=>snow!=null&&snow.Unit.Alive&&snow.Unit.TurnActive&&snow.Unit.ControllerReady&&
        !combat.OthersFrozen&&!combat.Aftermath&&!summonTurns.Active&&map.OnScene(snow.Unit.Id);
    bool SnowOrdered=>SnowTurn&&snow.Unit.Orders.Kind==SummonCommandKind.AssistCombat;
    SnowPlan PickSnow()
    {
        int n=EnsnareSize(snowTarget);
        return new SnowPlan{Actor=snowTarget,Size=n,Spaces=CreatureProfile.SpacesForSize(n),Scene=map.SceneOf(0),
            Cell=VisionPoint(out var p)?p:new Vector2Int(-1,-1),Slot=directSlotLevel};
    }
    bool SnowSubject(int id)
    {
        if(!map.OnScene(id)||!map.SceneBody(id,out _,out _)||RealType(id)!=1&&RealType(id)!=9)return false;
        return id==0?combat.PlayerHp>0:id==-1?combat.Hp>0:id==BattleMap.RescueId?!rescueCarrier.Dead:FindSummon(id)?.Alive==true;
    }
    string SnowError(SnowPlan p,bool finish=false)
    {
        int id=p.Actor;
        if(worldRounds>long.MaxValue-7201||nextSummonId==int.MaxValue)return "时间或单位编号超出范围。";
        if(p.Scene!=map.SceneOf(0)||!SnowSubject(id)||EnsnareSize(id)!=p.Size||
           !map.SceneBody(id,out var a,out int n)||map.IsContained(true)||!InSpellPath(a,n,finish?5:10,false))
            return finish?"施法完成时须触及原型。":"原型须为10尺内的活体野兽或类人生物，且体型与雪堆相同。";
        if(!map.CanPlaceSummon(p.Cell,p.Spaces)||!InSpellPath(p.Cell,p.Spaces,5,false))return "请选择触及范围内能放下等大冰雪堆的空位。";
        var preview=new SummonedUnit(nextSummonId,"拟像",1,10,0,p.Size,1);
        return map.CanAddSummon(preview,p.Cell)?"":"冰雪堆阻碍变形复原。";
    }
    void DrawSnowPlan()
    {
        foreach(int id in new[]{0,-1,BattleMap.RescueId})
            if(SnowSubject(id)&&GUILayout.Toggle(snowTarget==id,ActorName(id),label))snowTarget=id;
        foreach(var u in map.SceneSummons)if(SnowSubject(u.Id)&&GUILayout.Toggle(snowTarget==u.Id,u.Name+" #"+u.Id,label))snowTarget=u.Id;
        GUILayout.Label("指定等大冰雪堆的起始列、行。原型须全程在10尺内，完成时须触及原型与雪堆。",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        if(snow!=null)GUILayout.Label("本次成功后，现有拟像消散，所持武器落地。",small);
    }
    SnowCopy MakeSnow(SnowPlan p)
    {
        int id=p.Actor;
        var form=CurrentBeastBody(id);
        var source=FindSummon(id);
        int hp=id==0?combat.PlayerMaxHp:id==-1?combat.MaxHp:id==BattleMap.RescueId?rescueCarrier.MaxHp:source.MaxHp;
        var scores=Enumerable.Range(0,6).Select(i=>TransformationAbility(id,i)).ToArray();
        int armor=form?.armor??(id==-1&&monsterArmor.Custom?combat.MonsterBaseArmorClass:
            id>0&&source!=null?source.Armor:10+AcidSplash.Modifier(scores[1]));
        int speed=form?.walk??(id==0?map.PlayerSpeed:id==-1?combat.MonsterBaseSpeed:id==BattleMap.RescueId?rescueCarrier.BaseSpeed:source.BaseSpeed);
        int attacks=form!=null?1:id==0?fighter.AttacksPerAction(classes[0]):source?.BaseAttacksPerAction??1;
        var u=new SummonedUnit(nextSummonId,"拟像 · "+(form?.name??source?.Name??ActorName(id)),Math.Max(1,hp/2),
            armor,speed,p.Size,attacks,form?.swim??source?.BaseSwimSpeed??0,source?.BreathesAir??true,source?.BreathesWater??false){CreatureType=3,IsSnowCopy=true};
        var result=new SnowCopy{Scores=scores,Slot=p.Slot,IntrinsicArmor=armor,
            Proficiency=id==0?classes.ProficiencyBonus:id==-1?combat.MonsterProficiencyBonus:2,
            Training=id==0?PlayerArmorTraining:id==-1?monsterArmorTraining:ArmorTraining.None,
            Natural=form==null?null:BeastAttack.Find(form.name),
            Gear=new UndeadFollower{Unit=u,Ammo=ammunition,Verbal=true,Weight=new BodyWeight()}};
        u.BaseArmorOverride=()=> (result.Armor.WearingArmor?result.Armor.BaseArmor(scores[1]):result.IntrinsicArmor)+result.Armor.ShieldBonus(result.Training);
        return result;
    }
    IEnumerator FinishSnow(SnowPlan p)
    {
        string error=SnowError(p,true);
        if(error!=""){history.Insert(0,error);yield break;}
        var copy=MakeSnow(p);
        var old=snow;
        snow=copy;
        if(!map.AddSummon(copy.Unit,p.Cell)){snow=old;history.Insert(0,"落位失效，保留原拟像。");yield break;}
        nextSummonId++;
        if(old!=null)RemoveSnow(old);
        approvedRepair=0;repairPoints="0";moveSnow=true;
        history.Insert(0,copy.Unit.Name+"成形 · HP "+copy.Unit.Hp+"，无装备。在召唤物面板下达指令并在玩家回合操作。");
        RefreshSnow();
        yield break;
    }
    void RemoveSnow(SnowCopy copy)
    {
        if(copy==null)return;
        ReleaseSnowWeapon(copy);
        map.RemoveSummon(copy.Unit.Id);
        if(copy==snow){snow=null;approvedRepair=0;repairPoints="0";}
    }
    void RefreshSnow()
    {
        if(snow==null)return;
        var u=snow.Unit;
        if(!u.Alive){RemoveSnow(snow);return;}
        if(u.MagicAbsent)return;
        if(u.Helpless||snow.Gear.Equipped?.Object.Destroyed==true)ReleaseSnowWeapon(snow);
        if(!rolling&&!combat.Aftermath&&!combat.BattleFinished&&!combat.OthersFrozen&&!summonTurns.Active&&!u.TurnActive)
            u.BeginTurn(combat.Round);
    }
    void ReleaseSnowWeapon(SnowCopy copy)
    {
        var f=copy.Gear;var item=f.Equipped;
        if(item==null)return;
        DropUndeadItem(f,item);
        item.Object.Follower=null;item.Inventory.FollowerId=0;
        f.Equipped=null;f.Items.Clear();
    }
    bool SnowFits(SnowCopy c,ArmorEquipment armor,int ounces)=>CarryingRules.CanCarryOunces(c.Scores[0],c.Unit.Size,armor.Weight*16L,ounces);
    bool ArmSnow(Weapon w)
    {
        var item=carriedWeapons.Find(w.Name);
        if(!SnowOrdered||item==null||item.Location!=WeaponLocation.Ground||item.FollowerId!=0||
            snow.Gear.Equipped!=null||w.RequiresTwoHands&&snow.Armor.Shield||!SnowFits(snow,snow.Armor,w.WeightOunces))return false;
        var u=snow.Unit;var ground=item.Ground;
        if(ground.Scene!=map.SceneOf(u.Id)||!ground.WithinReach(u.X,u.Y,u.Spaces)||!ground.AccessibleFrom(null)||
            ground.Submerged&&!u.Aquatic.Submerged)return false;
        var obj=equipmentObjects.Weapon(0,item.Key,item.Key,2,false);
        if(obj.Destroyed||obj.AnimatedActor.HasValue||!snow.Gear.Grip.TryInteract(combat.Round,worldRounds,()=>u.TryUseAction()))return false;
        ground.Reset();carriedWeapons.GiveToFollower(w.Name,u.Id);obj.Follower=u.Id;
        snow.Gear.Equipped=new UndeadItem{Object=obj,Definition=w,Inventory=item,Ground=ground,Ounces=w.WeightOunces,
            Held=true,Melee=w.IsMelee,Reach=w.MaxRangeFeet,Type=DamageTypes.Index(w.DamageType)};
        snow.Gear.Items.Add(snow.Gear.Equipped);return true;
    }
    void DrawSnowGear()
    {
        if(!SnowOrdered)return;
        var f=snow.Gear;
        if(ControlledSteed)moveSnow=GUILayout.Toggle(moveSnow,"点击地图移动拟像（取消则移动坐骑）",label);
        if(f.Equipped!=null){
            if(GUILayout.Button("放下 "+f.Equipped.Definition.Name,button))ReleaseSnowWeapon(snow);
        }else foreach(var w in Weapon.Available){
            var item=carriedWeapons.Find(w.Name);
            if(item?.Location!=WeaponLocation.Ground||item.FollowerId!=0||!item.Ground.WithinReach(f.Unit.X,f.Unit.Y,f.Unit.Spaces))continue;
            if(GUILayout.Button("拾取 "+w.Name+(item.Ground.Submerged?" · 需潜水":""),button)&&!ArmSnow(w))
                history.Insert(0,"拟像无法拾取，检查潜水状态、占手、负重和可用动作。");
        }
    }
    bool SnowAdjacent()=>snow!=null&&snow.Unit.Alive&&map.SameScene(0,snow.Unit.Id)&&
        InSpellPath(new Vector2Int(snow.Unit.X,snow.Unit.Y),snow.Unit.Spaces,5,false);
    void DrawSnowRest()
    {
        if(!SnowAdjacent())return;
        var c=snow;
        GUILayout.Label("拟像 · "+c.Unit.Hp+"/"+c.Unit.MaxHp+" HP · 装备单独配置",small);
        c.ArmorChoice=GUILayout.SelectionGrid(c.ArmorChoice,ArmorDefinition.All.Select(a=>a.Name).ToArray(),3,button);
        c.ShieldChoice=GUILayout.Toggle(c.ShieldChoice,"装备盾牌",label);
        if(GUILayout.Button("确认拟像护甲",button)){
            var armor=new ArmorEquipment();armor.Apply(c.ArmorChoice,c.ShieldChoice,false);
            if(!SnowFits(c,armor,c.Gear.Equipped?.Ounces??0)||armor.Shield&&c.Gear.Equipped?.Definition.RequiresTwoHands==true)
                restMessage="拟像超载或没有空手持盾。";
            else{
                c.Armor=armor;c.Gear.Shield=armor.Shield;c.Gear.ArmorIndex=armor.Untrained(c.Training)?armor.ArmorIndex:0;
                c.Unit.LoadSpeedLimit=Math.Max(0,c.Unit.BaseSpeed-armor.SpeedPenalty(c.Scores[0]));
            }
        }
        if(c.Unit.Hp==c.Unit.MaxHp)return;
        GUILayout.Label("长休修复点数 · 每点100金币",small);
        repairPoints=IntegerField(repairPoints,false);
        if(!int.TryParse(repairPoints,out int amount)||amount<1||amount>c.Unit.MaxHp-c.Unit.Hp){approvedRepair=0;return;}
        approvedRepair=GUILayout.Toggle(approvedRepair==amount,"确认花费 "+(100L*amount)+" 金币修复（不记录钱包）",label)?amount:0;
    }
    void RepairSnow(SnowCopy copy,int amount)
    {
        if(copy==null||copy!=snow||amount<1||!SnowAdjacent())return;
        int gain=copy.Unit.RepairCopy(amount);
        if(gain>0)history.Insert(0,"拟像修复 "+gain+" HP · 花费 "+(100L*gain)+" 金币。");
        approvedRepair=0;repairPoints="0";
    }
}
