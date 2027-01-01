using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    // Raw materials and products are measured in ounces, independent of visual footprint.
    enum CraftStock {Fiber,Crystal,Wood,Stone,Iron,Mithral,Adamantine,Precious,Gem,Leather}
    static readonly string[] stockNames={"植物纤维","水晶","木材","石材","铁","秘银","精金","贵金属","宝石","皮革"};
    static ObjectMaterial StockIntegrity(CraftStock type)=>type==CraftStock.Precious?ObjectMaterial.Iron:
        type==CraftStock.Gem?ObjectMaterial.Crystal:type==CraftStock.Leather?ObjectMaterial.Cloth:(ObjectMaterial)type;
    static int ShadowTime(CraftStock type)
    {
        switch(type){
            case CraftStock.Fiber:case CraftStock.Wood:return 14400;
            case CraftStock.Crystal:case CraftStock.Stone:return 7200;
            case CraftStock.Precious:return 600;
            case CraftStock.Gem:return 100;
            case CraftStock.Mithral:case CraftStock.Adamantine:return 10;
            default:return 0;
        }
    }
    sealed class RawPile
    {
        public CraftStock Stock;
        public Vector2Int Cell;
        public int Ounces,Scene;
    }
    sealed class CraftPlan
    {
        public EquipmentObjectKind Kind;
        public string Form;
        public CraftStock Stock;
        public int Index,Size,Ounces,Threshold,Slot,Tool,Scene;
        public bool Fragile,Temporary,Wish;
        public int Copper;
        public RawPile Source;
        public Vector2Int Cell;
        public int Spaces=>Math.Max(1,Size-1);
        public string Signature=>CraftSignature(Kind,Form,Stock);
    }
    sealed class ShadowProduct
    {
        public EquipmentObjectRecord Item;
        public long End;
        public int Slot;
    }
    readonly List<RawPile> rawPiles=new List<RawPile>();
    readonly List<ShadowProduct> shadowProducts=new List<ShadowProduct>();
    readonly HashSet<string> familiarCrafts=new HashSet<string>();
    readonly Dictionary<int,CraftStock> craftedStock=new Dictionary<int,CraftStock>();
    readonly GridInput craftPoint=new GridInput(),pilePoint=new GridInput();
    bool craftSetup,craftFragile,craftSkilled;
    EquipmentObjectKind craftKind=EquipmentObjectKind.Generic;
    CraftStock craftStock=CraftStock.Wood;
    int craftWeapon,craftArmor=1,craftSize=1;
    string craftForm="木箱",craftMass="160",craftThreshold="0",pileMass="800";
    RawPile craftPile;

    void ResetCrafts()
    {
        rawPiles.Clear();shadowProducts.Clear();familiarCrafts.Clear();craftedStock.Clear();craftPile=null;
    }
    static string CraftSignature(EquipmentObjectKind kind,string form,CraftStock stock)=>
        (int)kind+"/"+form+"/"+(int)stock;
    void ObserveCrafts()
    {
        if(!map.OnScene(0)||map.IsContained(true)||combat.PlayerHp==0||combat.ConditionIncapacitated(true))return;
        foreach(var item in equipmentObjects.Objects){
            if(item.Place==EquipmentObjectPlace.Unavailable||item.Covered||item.Destroyed||
                !EquipmentObjectPose(item,out var pose)||pose.Scene!=map.SceneOf(0)||pose.Hidden||pose.Melded)continue;
            if(pose.Carrier!=0&&item.Place==EquipmentObjectPlace.Carried)continue;
            if(!ItemVisible(item,pose))continue;
            if(!craftedStock.TryGetValue(item.Id,out var stock)){
                stock=(CraftStock)item.Integrity.Material;
                if(stock==CraftStock.Fiber&&(item.Kind==EquipmentObjectKind.Armor&&item.Definition>1||
                    item.Name=="鞭"||item.Name=="投石索"))stock=CraftStock.Leather;
            }
            familiarCrafts.Add(CraftSignature(item.Kind,item.Name,stock));
        }
    }
    static int CraftTool(CraftStock stock)
    {
        switch(stock){
            case CraftStock.Fiber:return 33;
            case CraftStock.Wood:return 21;
            case CraftStock.Leather:return 27;
            case CraftStock.Stone:return 28;
            case CraftStock.Gem:case CraftStock.Crystal:case CraftStock.Precious:return 26;
            default:return 31;
        }
    }
    CraftPlan PlanProduct(string spell,int slot)
    {
        var plan=new CraftPlan{Kind=craftKind,Stock=craftStock,Slot=slot,Scene=map.SceneOf(0),
            Source=craftPile,Cell=craftPoint.Cell,Temporary=spell=="Creation",Tool=CraftTool(craftStock),Size=2};
        switch(craftKind){
            case EquipmentObjectKind.Weapon:
                var w=Weapon.Available[craftWeapon];plan.Form=w.InventoryKey;plan.Ounces=WeaponWeights.Ounces(w.Name);break;
            case EquipmentObjectKind.Armor:
                var armor=ArmorDefinition.All[craftArmor];plan.Form=armor.Name;plan.Index=craftArmor;
                plan.Ounces=armor.Weight*16;break;
            case EquipmentObjectKind.Shield:plan.Form="盾牌";plan.Ounces=96;break;
            default:
                plan.Form=craftForm.Trim();plan.Size=craftSize;plan.Fragile=craftFragile;
                int.TryParse(craftMass,out plan.Ounces);
                if(!int.TryParse(craftThreshold,out plan.Threshold))plan.Threshold=-1;
                if(!craftSkilled)plan.Tool=-1;
                break;
        }
        if(plan.Kind==EquipmentObjectKind.Armor)
            plan.Tool=plan.Index==1?33:plan.Index<=4?27:31;
        if(plan.Kind==EquipmentObjectKind.Weapon)
            plan.Tool=plan.Form=="鞭"||plan.Form=="投石索"?27:
                EquipmentObjectCatalog.DefaultMetal(plan.Kind,plan.Form,0)?31:34;
        return plan;
    }
    string ProductError(CraftPlan p)
    {
        if(p.Form.Length==0||p.Ounces<1&&p.Kind!=EquipmentObjectKind.Weapon||p.Threshold<0)return "请填写物件名称、正整数盎司和非负伤害阈值。";
        if(p.Wish){
            if(p.Copper<0||p.Copper>2500000)return "估价应为0～25000整数金币。";
            if(!map.Inside(p.Cell,p.Spaces)||!InSpellPath(p.Cell,p.Spaces,300))return "需要可见的空位。";
            for(int x=0;x<p.Spaces;x++)for(int y=0;y<p.Spaces;y++){
                var cell=p.Cell+new Vector2Int(x,y);
                if(map.IsWater(cell)&&!FrozenCell(cell))return "物件需要地面支撑。";
            }
        }else if(p.Temporary){
            int rounds=ShadowTime(p.Stock);
            if(rounds==0)return "限植物或矿物。普通铁没有明确的造物持续时间，暂不能选择。";
            if(worldRounds>long.MaxValue-rounds)return "持续时间超出训练场时钟。";
            if(p.Spaces>p.Slot-4)return "物件超过本环允许的立方体。";
            if(!familiarCrafts.Contains(p.Signature))return "须见过这一形制与材质，或在准备时补录。";
        }else{
            bool mineral=p.Stock!=CraftStock.Wood&&p.Stock!=CraftStock.Fiber&&p.Stock!=CraftStock.Leather;
            if(p.Size>(mineral?2:3))return mineral?"矿物成品最大中型。":"成品最大大型。";
            var pile=p.Source;
            if(pile==null||!rawPiles.Contains(pile)||pile.Stock!=p.Stock||pile.Scene!=p.Scene||
                !InSpellPath(pile.Cell,1,120))return "选择120尺内可见的同材质原料堆。";
            if(pile.Ounces<p.Ounces)return "原料重量不足。";
            if(p.Tool>=0&&(!SkillProfileReady||EffectivePlayerSkillTier(p.Tool)<1))
                return "精制品需要已确认的"+SkillCreationRules.Name(p.Tool)+"熟练。";
        }
        if(p.Kind==EquipmentObjectKind.Weapon&&carriedWeapons.Find(p.Form)?.Location!=WeaponLocation.Stored)
            return "本场已有这件武器，单双手长剑共用一把。";
        if(map.SceneOf(0)!=p.Scene||!InSpellPath(p.Cell,p.Spaces,p.Wish?300:p.Temporary?30:120,false)||
            !map.CanPlaceSummon(p.Cell,p.Spaces)||WallAt(p.Cell,p.Spaces))return "请选择射程内放得下成品的空位。";
        return "";
    }
    IEnumerator FinishProduct(CraftPlan p)
    {
        string error=ProductError(p);
        if(error!=""){history.Insert(0,error);yield break;}
        var w=p.Kind==EquipmentObjectKind.Weapon?carriedWeapons.Find(p.Form):null;
        var ground=w?.Ground??new GroundWeaponState(0);
        ground.SceneProvider=()=>p.Scene;
        if(!ground.Drop(p.Cell.x,p.Cell.y,1,WeaponFallsInWater(p.Cell,1)))yield break;
        var item=equipmentObjects.CreateProduct(p.Kind,p.Form,p.Index,p.Size,p.Ounces,
            new ObjectIntegrity(p.Size,StockIntegrity(p.Stock),p.Fragile,p.Threshold));
        craftedStock[item.Id]=p.Stock;
        if(w!=null){
            w.Location=WeaponLocation.Ground;w.X=p.Cell.x;w.Y=p.Cell.y;
        }else looseArmor.Add(item,ground);
        if(p.Temporary)shadowProducts.Add(new ShadowProduct{Item=item,End=worldRounds+ShadowTime(p.Stock),Slot=p.Slot});
        else if(!p.Wish)p.Source.Ounces-=p.Ounces;
        SyncWeaponInventory();ObserveCrafts();
        history.Insert(0,(p.Wish?"祈愿术":p.Temporary?"造物术":"鬼斧神工")+"制成"+p.Form+" · "+WeightUnits.Format(p.Ounces)+" · HP "+item.Integrity.Hp);
    }
    void DismissProduct(ShadowProduct product)
    {
        if(!shadowProducts.Remove(product))return;
        RemoveProduct(product.Item);
        history.Insert(0,"造物术结束，"+product.Item.Name+"消失。");
    }
    void RemoveProduct(EquipmentObjectRecord item)
    {
        shadowProducts.RemoveAll(s=>s.Item==item);
        if(item.AnimatedActor.HasValue&&animatedObjects.TryGetValue(item.AnimatedActor.Value,out var animated))ReturnAnimatedObject(animated);
        if(item.Kind==EquipmentObjectKind.Weapon){
            var w=carriedWeapons.Find(item.InventoryKey);
            if(w.Location==WeaponLocation.Carried&&selectedWeapon.InventoryKey==w.Key&&!weaponGrip.Stowed)weaponGrip.DropHeld();
            int remains=w.RemainsId;
            w.Ground.Reset();w.Location=WeaponLocation.Stored;w.FollowerId=w.RemainsId=0;
            if(remains!=0)map.Remains.Find(remains)?.Weight.SetWeaponWeight((int)carriedWeapons.RemainsOunces(remains));
            RefreshShillelagh();
        }else{
            var weight=item.Place==EquipmentObjectPlace.Carried?CurrentBodyWeight(item.Carrier):
                item.Place==EquipmentObjectPlace.Remains?map.Remains.Find(item.RemainsId)?.Weight:null;
            if(weight!=null)weight.SetStoredGear(Math.Max(0,weight.StoredGearOunces-RecallOunces(item)));
            looseArmor.Remove(item);
        }
        item.Place=EquipmentObjectPlace.Unavailable;item.Follower=null;craftedStock.Remove(item.Id);
        SyncWeaponInventory();
    }
    void TickProducts()
    {
        for(int i=shadowProducts.Count-1;i>=0;i--)
            if(shadowProducts[i].End<=worldRounds)DismissProduct(shadowProducts[i]);
    }

    void DrawProductDesign()
    {
        craftKind=(EquipmentObjectKind)GUILayout.SelectionGrid((int)craftKind,new[]{"武器","护甲","盾牌","通用物件"},2,button);
        switch(craftKind){
            case EquipmentObjectKind.Weapon:
                craftWeapon=GUILayout.SelectionGrid(craftWeapon,Array.ConvertAll(Weapon.Available,w=>w.Name),3,button);break;
            case EquipmentObjectKind.Armor:
                var names=new List<string>();
                for(int i=1;i<ArmorDefinition.All.Length;i++)names.Add(ArmorDefinition.All[i].Name);
                craftArmor=1+GUILayout.SelectionGrid(craftArmor-1,names.ToArray(),3,button);break;
            case EquipmentObjectKind.Generic:
                GUILayout.Label("名称 / 重量（盎司） / 伤害阈值",small);
                craftForm=GUILayout.TextField(craftForm,fieldStyle);
                GUILayout.BeginHorizontal();craftMass=IntegerField(craftMass,false);craftThreshold=IntegerField(craftThreshold,false);GUILayout.EndHorizontal();
                craftSize=GUILayout.SelectionGrid(craftSize,CreatureProfile.SizeNames,3,button);
                craftFragile=GUILayout.Toggle(craftFragile,"易碎",label);
                craftSkilled=GUILayout.Toggle(craftSkilled,"精制品 · 鬼斧神工要求对应工具熟练",label);break;
        }
        craftStock=(CraftStock)GUILayout.SelectionGrid((int)craftStock,stockNames,3,button);
    }
    void DrawCraftSetup()
    {
        craftSetup=GUILayout.Toggle(craftSetup,"补录见过的物件与预放原料",label);
        if(!craftSetup||combat.BattleStarted)return;
        DrawProductDesign();
        var p=PlanProduct("Creation",5);
        if(p.Form.Length>0){
            bool known=familiarCrafts.Contains(p.Signature);
            if(GUILayout.Button((known?"移除记录":"补录形制")+" · "+stockNames[(int)p.Stock]+" · "+p.Form,button)){
                if(known)familiarCrafts.Remove(p.Signature);else familiarCrafts.Add(p.Signature);
            }
        }
        DrawGridInput(pilePoint,"同材质原料堆");
        GUILayout.Label("原料重量（盎司）",small);pileMass=IntegerField(pileMass,false);
        if(map.Inside(pilePoint.Cell,1)&&int.TryParse(pileMass,out int mass)&&mass>0&&GUILayout.Button("放置原料",button))
            rawPiles.Add(new RawPile{Stock=craftStock,Ounces=mass,Cell=pilePoint.Cell,Scene=map.Scene});
        for(int i=rawPiles.Count-1;i>=0;i--)if(GUILayout.Button("撤走 · "+PileName(rawPiles[i]),button))rawPiles.RemoveAt(i);
    }
    static string PileName(RawPile pile)=>stockNames[(int)pile.Stock]+" · "+(pile.Cell.x+1)+"列"+(pile.Cell.y+1)+"行 · "+pile.Ounces+"盎司";
    void DrawProduct(string spell)
    {
        DrawProductDesign();
        if(spell=="Fabricate"){
            GUILayout.Label("选择同材质原料堆，完成时扣除成品重量。",small);
            foreach(var pile in rawPiles)if(pile.Stock==craftStock&&pile.Scene==map.Scene&&pile.Ounces>0&&
                GUILayout.Button((pile==craftPile?"✓ ":"")+PileName(pile),button))craftPile=pile;
        }else ObserveCrafts();
        var p=PlanProduct(spell,directSlotLevel);
        if(p.Ounces>0&&p.Threshold>=0){
            var integrity=new ObjectIntegrity(p.Size,StockIntegrity(p.Stock),p.Fragile,p.Threshold);
            GUILayout.Label(p.Form+" · "+WeightUnits.Format(p.Ounces)+" · AC "+integrity.Armor+" · HP "+integrity.MaxHp,small);
        }
        if(p.Temporary)GUILayout.Label((familiarCrafts.Contains(p.Signature)?"已见过":"尚未见过")+" · 最大边长 "+(p.Slot-4)*5+"尺 · 持续 "+ShadowTime(p.Stock)/10+" 分钟",small);
        else if(p.Tool>=0)GUILayout.Label("精制要求 · "+SkillCreationRules.Name(p.Tool),small);
        DrawGridInput(craftPoint,"成品落位");
    }
    void DrawCraftMap(Rect board)
    {
        foreach(var pile in rawPiles)if(pile.Scene==map.Scene&&pile.Ounces>0&&map.Inside(pile.Cell,1))
            GUI.Label(CellRect(board,pile.Cell),"料",centered);
        if(panel=="spells"&&(selectedSpellName=="Creation"||selectedSpellName=="Fabricate")&&map.Inside(craftPoint.Cell,1))
            GUI.Label(CellRect(board,craftPoint.Cell),"制",centered);
    }
}
