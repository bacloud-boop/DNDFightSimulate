using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;
using P=WallGeometry.Point;

public sealed partial class BattleMap
{
    public void DisintegrateBody(int actor){consumedBodies.Add(actor);}
}

public sealed partial class TrainingGame
{
    sealed class DustChoice
    {
        public int Actor,Section;
        public EquipmentObjectRecord Item;
        public WallGeometry Wall;
        public ForceCarrier Force;
        public string Label;
    }
    DustChoice dustChoice;
    readonly HashSet<int> dustBodies=new HashSet<int>();

    bool DustProtected(EquipmentObjectRecord item)=>item.PermanentMagic||WeaponObjectMagical(item.Id)||
        item.Owner==0&&item.Kind==EquipmentObjectKind.Weapon&&shillelagh.Applies(item.InventoryKey,worldRounds);

    bool DustWallVisible(WallGeometry wall,int index)
    {
        if(!LiveWall(wall)||index<0||index>=wall.Panels.Count||wall.Panels[index].Broken||!wall.Edges.Exists(e=>e.Panel==wall.Panels[index])||map.IsContained(true))return false;
        var point=wall.Panels[index].Mid;var start=P.Center(map.Player,map.PlayerSpaces);
        if(point.Distance(start)>12+(map.PlayerSpaces-1)*.5)return false;
        if(walls.Exists(w=>LiveWall(w)&&w.Solid&&!w.Bars&&w.Edges.Any(e=>!e.Panel.Broken&&e.Panel!=wall.Panels[index]&&e.Crosses(start,point,0,w.Half))))return false;
        if(wall.Name=="Wall of Force"||wall.Cage)return true;
        var front=P.Lerp(point,start,Math.Min(1,(wall.Half+.02)/Math.Max(.01,start.Distance(point))));
        return VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,front.X-.5,front.Y-.5,1)<2;
    }
    string DisintegrationError(DustChoice choice)
    {
        if(choice==null)return "请选择解离目标。";
        if(orb!=null&&choice.Force!=orb&&(InOrb(0)||choice.Item!=null&&choice.Item==orb.Item||
            choice.Item==null&&choice.Force==null&&choice.Wall==null&&InOrb(choice.Actor)))return "请直接选中弹力法球。";
        if(choice.Force!=null)return CanDisintegrateForce(choice.Force)?"":"力场不可见或超出范围。";
        if(choice.Wall!=null)return walls.Contains(choice.Wall)&&DustWallVisible(choice.Wall,choice.Section)?"":"墙段不在60尺内或射线被挡住。";
        if(choice.Item!=null)
        {
            var item=choice.Item;
            if(DustProtected(item)||item.AnimatedActor.HasValue||item.Destroyed||!EquipmentObjectPose(item,out var pose)||
                pose.Melded||pose.Hidden||item.Covered||Sequestered(item)&&!ItemVisible(item,pose)||HeatDistance(pose)>60||choice.Section>=item.Integrity.Sections.Count||
                item.Integrity.Sections[choice.Section].Hp<=0)return "需要60尺内可见的非魔法物件。";
            if(pose.Carrier.HasValue&&CharmBlocksHarm(0,pose.Carrier.Value))return CharmTargetError;
            if(WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(pose.X/5+.5,pose.Y/5+.5))||
                VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,pose.X/5,pose.Y/5,1,pose.ScaleActor.HasValue&&InvisibleWithFaerie(pose.ScaleActor==0))>=2)
                return "物件被遮挡。";
            return "";
        }
        int id=choice.Actor;
        if(CharmBlocksHarm(0,id))return CharmTargetError;
        if(!LaughterAlive(id)||!map.SameScene(0,id)||!HealingHandsTarget(id,out var p,out int n,out _)||
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>60||WallBetween(map.Player,map.PlayerSpaces,p,n)||
            !ConjuredTargetVisible(true,id))return "需要60尺内可见且路径畅通的生物。";
        return "";
    }
    void DrawDisintegration()
    {
        void Option(DustChoice c)
        {
            if(DisintegrationError(c)==""
                &&GUILayout.Button((dustChoice?.Label==c.Label?"✓ ":"")+c.Label,button))dustChoice=c;
        }
        foreach(var f in forceCarriers)Option(new DustChoice{Force=f,Label=f.Label+" #"+f.Serial});
        foreach(int actor in BreathActors())Option(new DustChoice{Actor=actor,Label=TransitActorName(actor)});
        foreach(var w in walls)if(w.Name=="Wall of Force"||w.Cage||w.Name=="Wall of Stone")
            for(int i=0;i<w.Panels.Count;i++)
                Option(new DustChoice{Wall=w,Section=i,Label=DirectSpell.Find(w.Name).Chinese+" #"+w.Revision+" · 第"+(i+1)+"段"});
        SyncEquipmentObjects();
        foreach(var item in equipmentObjects.Objects)
            for(int i=0;i<item.Integrity.Sections.Count;i++)Option(new DustChoice{Item=item,Section=i,Label=item.Name+" #"+item.Id+" · 分区"+(i+1)});
    }
    void DustItem(EquipmentObjectRecord item,int section)
    {
        if(DustProtected(item))return;
        if(section<0)for(int i=0;i<item.Integrity.Sections.Count;i++)item.Integrity.Disintegrate(i);
        else item.Integrity.Disintegrate(section);
        if(!item.Destroyed)return;
        if(item.Owner!=0&&item.Owner!=-1)return;
        if(craftedStock.ContainsKey(item.Id)){RemoveProduct(item);history.Insert(0,item.Name+"已化为灰尘。");return;}
        SaveUndeadEquipmentReset(item.Owner);
        if(item.Kind==EquipmentObjectKind.Weapon)
        {
            if(item.Owner==0)
            {
                var entry=carriedWeapons.Find(item.InventoryKey);
                if(entry!=null){entry.Location=WeaponLocation.Stored;entry.Ground.Reset();}
                if(selectedWeapon.InventoryKey==item.InventoryKey){weaponGrip.DropHeld();RefreshShillelagh();}
                playerWeight.Weight.SetWeaponWeight((int)carriedWeapons.CarriedOunces);
            }
            else
            {
                monsterGroundWeapon.Unavailable=true;
                monsterWeight.Weight.SetWeaponWeight(0);
            }
        }
        else if(item.Place==EquipmentObjectPlace.Equipped)
        {
            var armor=item.Owner==0?playerArmor:monsterArmor;
            armor.Apply(item.Kind==EquipmentObjectKind.Armor?0:armor.ArmorIndex,item.Kind!=EquipmentObjectKind.Shield&&armor.HasPhysicalShield,armor.Custom,armor.CustomAc);
            CurrentBodyWeight(item.Owner).SetArmorWeight(armor.Weight);
            item.Place=EquipmentObjectPlace.Unavailable;
        }
        history.Insert(0,item.Name+"已化为灰尘。");
    }
    void DustBody(int id,List<EquipmentObjectRecord> items)
    {
        if(id!=0&&id!=-1&&id!=BattleMap.RescueId)return;
        if(id==0)combat.KillPlayer();
        if(id==BattleMap.RescueId)rescueCarrier.Kill();
        ReconcileFallenRescue();
        if(map.RescueCargoId==id&&map.ForceReleaseRescueCargo()){rescueCarrier.Load.Clear();rescueDropMode=false;}
        if((id==0||id==-1)&&map.HasContainedCreature)
        {
            var plans=map.MandatoryReleasePlans();
            if(plans.Count>0)map.ApplyMandatoryReleasePlan(plans[0]);else map.SeparatePlanarContainment();
        }
        if(id==0&&map.Riding)map.SeparatePlanarRider();
        SaveUndeadEquipmentReset(id);
        foreach(var item in items)DustItem(item,-1);
        var weight=CurrentBodyWeight(id);
        weight.SetStoredGear(0);weight.TryApply((weight.BodyPounds??150).ToString(),"0");
        ObserveDeaths();dustBodies.Add(id);map.DisintegrateBody(id);
        history.Insert(0,TransitActorName(id)+"已化为灰尘，普通复活法术无效。");
    }
    void DustSection(WallGeometry w,int index)
    {
        if(w.Name=="Wall of Force"||w.Cage&&w.Span<=2)
        {
            if(focusWall==w)EndConcentration("力场造物被解离");else walls.Remove(w);
            return;
        }
        var part=w.Panels[index];
        if(w.Cage)
        {
            var center=part.Mid;
            foreach(var section in w.Panels)if(Math.Abs(center.X-section.Mid.X)<=1&&Math.Abs(center.Y-section.Mid.Y)<=1)
            {section.MaxHp=1;section.Hp=0;}
        }
        else part.Hp=0;
        history.Insert(0,"解离术摧毁选定墙段。");
    }
    IEnumerator CastDisintegration(DustChoice choice,int caster,int slot)
    {
        if(DisintegrationError(choice)!="")yield break;
        if(choice.Force!=null){
            if(ExcludedCell(choice.Force.Cell))yield break;
            if(choice.Force is InvisibleServant servant)DamageServant(servant,1);
            else EndForce(choice.Force,"被解离术摧毁");
            yield break;
        }
        if(choice.Wall!=null){var p=choice.Wall.Panels[choice.Section].Mid;if(ExcludedCell(new Vector2Int((int)p.X,(int)p.Y)))yield break;DustSection(choice.Wall,choice.Section);yield break;}
        if(choice.Item!=null){if(ExcludedObject(choice.Item.Id))yield break;DustItem(choice.Item,choice.Section);SyncObjectBreakage();SyncTimedBuffs();yield break;}
        var ward=new SanctuaryPlan(choice.Actor,"解离术");
        yield return CheckSanctuary(0,ward,(actor,i)=>DisintegrationError(new DustChoice{Actor=actor})=="");
        if(!ward.Accepted)yield break;
        int target=ward.Targets[0];if(ExcludedTarget(target))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(target,0,RouteSaveDc(caster),failed,"解离术",1);
        if(!failed.Contains(target))yield break;
        int[] rolls=new int[10+3*(slot-6)];int sum=40;
        for(int i=0;i<rolls.Length;i++)sum+=rolls[i]=Random.Range(1,7);
        yield return PresentRoll(6,rolls,"解离术 · "+rolls.Length+"d6＋40 力场伤害 "+sum);
        var reduced=new RayDamage();yield return ReduceRayDamage(true,sum,"力场","解离术",reduced);
        SyncEquipmentObjects();
        var items=equipmentObjects.Objects.Where(item=>EquipmentObjectPose(item,out var pose)&&pose.Carrier==target&&!DustProtected(item)).ToList();
        bool Positive()=>target==0?combat.PlayerHp>0:target==-1?combat.Hp>0:target==BattleMap.RescueId?rescueCarrier.Hp>0:FindSummon(target)!=null;
        bool alive=Positive();
        outcomeDeferDepth++;
        try
        {
            int damage=ApplyMappedAreaDamage(target,0,reduced.Amount,6,"解离术",true);
            if(damage>0&&alive&&!Positive())DustBody(target,items);
            if(target==0&&combat.PlayerHp>0&&damage>0)yield return MaintainConcentration(damage);
            SyncObjectBreakage();RefreshBestialSpirit();ReconcileFallenRescue();
        }
        finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
