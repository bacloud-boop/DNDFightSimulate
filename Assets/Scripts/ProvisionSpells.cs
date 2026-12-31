using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string ProvisionsName="Create Food and Water",WaterName="Create or Destroy Water",PurifyName="Purify Food and Drink";
    sealed class Supplies
    {
        public Vector2Int At;
        public int Scene,Capacity,Water,Food,Space;
        public Supplies Parent;
        public bool PoisonFood,PoisonWater,Rot,Fire;
        public long Spoils=-1;
        public string Appearance="口粮";
        public bool Spoiled(long now)=>Food>0&&(Rot||Spoils>=0&&now>=Spoils);
        public string Describe(long now)
        {
            string label="("+ (At.x+1)+"，"+(At.y+1)+") ";
            if(Parent==null&&(Capacity>0||Space>0))label+="敞口容器 · ";
            if(Food>0||Space>0)label+=Appearance+" "+Food+(Space>0?"/"+Space:"")+"磅"+(PoisonFood?" 有毒":"")+(Spoiled(now)?" 变质":"")+" ";
            if(Water>0||Capacity>0)label+="水 "+Water+(Capacity>0?"/"+Capacity:"")+"加仑"+(PoisonWater?" 有毒":"");
            return label+(Fire?" · 明火":"");
        }
    }
    sealed class SupplyCast
    {
        public int Mode,Scene,Slot,Volume;
        public string Name,Look;
        public Vector2Int At;
        public Supplies Bin;
        public bool NeedsBin;
        public int Side=>5+Slot;
        public bool Area=>Name==WaterName&&Mode>=2;
        public bool Covers(Vector2Int p)=>Area?p.x>=At.x&&p.y>=At.y&&p.x-At.x<Side&&p.y-At.y<Side:
            Name==PurifyName?BattleMap.FeetBetween(p,At)<=5:At==p;
    }
    readonly List<Supplies> supplies=new List<Supplies>();
    readonly GridInput supplyPoint=new GridInput(),binPoint=new GridInput();
    string foodLook="面包",waterVolume="10",waterCapacity="30",foodCapacity="45",waterStock="0",foodStock="0";
    bool stockVenom,stockSpoiled,stockFlame,useBin,binSetup;
    int waterMode;
    Supplies chosenBin;
    void ResetSupplies()
    {
        supplies.Clear();chosenBin=null;waterMode=0;useBin=binSetup=false;
        supplyPoint.Set(Vector2Int.zero);binPoint.Set(Vector2Int.zero);
    }
    void DrawBinSetup()
    {
        binSetup=GUILayout.Toggle(binSetup,"准备场地物资与普通明火",label);
        if(!binSetup)return;
        DrawGridInput(binPoint,"场地格");
        GUILayout.Label("食物容量 / 已放入（磅）",small);
        GUILayout.BeginHorizontal();foodCapacity=IntegerField(foodCapacity,false);foodStock=IntegerField(foodStock,false);GUILayout.EndHorizontal();
        GUILayout.Label("水容量 / 已装水（加仑）",small);
        GUILayout.BeginHorizontal();waterCapacity=IntegerField(waterCapacity,false);waterStock=IntegerField(waterStock,false);GUILayout.EndHorizontal();
        stockVenom=GUILayout.Toggle(stockVenom,"已有饮食含毒",label);
        stockSpoiled=GUILayout.Toggle(stockSpoiled,"已有食物变质",label);
        stockFlame=GUILayout.Toggle(stockFlame,"格内有未遮盖的普通明火",label);
        var p=binPoint.Cell;
        if(!map.Inside(p,1)||!int.TryParse(foodCapacity,out int space)||space<0||!int.TryParse(foodStock,out int food)||food<0||food>space||
            !int.TryParse(waterCapacity,out int capacity)||capacity<0||!int.TryParse(waterStock,out int water)||water<0||water>capacity||
            space==0&&capacity==0&&!stockFlame)GUILayout.Label("请填写合法场地格，现有数量须在0和容量之间。",small);
        else if(GUILayout.Button("放置场地物资",button))
            supplies.Add(new Supplies{At=p,Space=space,Capacity=capacity,Water=water,Food=food,Fire=stockFlame,Rot=food>0&&stockSpoiled,
                PoisonFood=food>0&&stockVenom,PoisonWater=water>0&&stockVenom});
        foreach(var b in supplies.ToArray())if(GUILayout.Button("移除 "+b.Describe(worldRounds),button))supplies.Remove(b);
    }
    void DrawSupplies(string name)
    {
        if(name==WaterName)waterMode=GUILayout.SelectionGrid(waterMode,new[]{"造水","枯水","降雨灭火","消除雾气"},2,button);
        if(name==ProvisionsName){
            GUILayout.Label("食物外观 · 45磅食物、30加仑清水",small);
            foodLook=GUILayout.TextField(foodLook,36);
            useBin=GUILayout.Toggle(useBin,"放入敞口容器（取消则置于地面）",label);
        }
        bool container=name==ProvisionsName?useBin:name==WaterName&&waterMode<2;
        if(container){
            if(name==WaterName){
                GUILayout.Label("水量（加仑）· 上限 "+(10*directSlotLevel),small);
                waterVolume=IntegerField(waterVolume,false);
            }
            GUILayout.Label("选择敞口容器，可在准备阶段的玩家属性面板放置。",small);
            foreach(var b in supplies)if(b.Parent==null&&b.Scene==map.Scene&&(b.Capacity>0||b.Space>0)&&
                GUILayout.Toggle(chosenBin==b,b.Describe(worldRounds),label))chosenBin=b;
        }else DrawGridInput(supplyPoint,name==PurifyName?"5尺半径中心":name==WaterName?((5+directSlotLevel)*5)+"尺方区起始格":"食物和水落点");
    }
    SupplyCast PickSupply(string name,int slot)
    {
        var bin=(name==WaterName&&waterMode<2||name==ProvisionsName&&useBin)?chosenBin:null;
        return new SupplyCast{Name=name,At=bin?.At??supplyPoint.Cell,Bin=bin,NeedsBin=useBin,Mode=waterMode,Scene=map.SceneOf(0),Slot=slot,
            Volume=int.TryParse(waterVolume,out int volume)?volume:0,Look=string.IsNullOrWhiteSpace(foodLook)?"口粮":foodLook.Trim()};
    }
    string SupplyError(SupplyCast c)
    {
        if(c.Scene!=map.SceneOf(0)||!InSpellPath(c.At,1,c.Name==PurifyName?10:30,false))return "须在施法距离内指定有畅通路径的位置。";
        var b=c.Bin;
        if(b!=null&&(!supplies.Contains(b)||b.Scene!=c.Scene))return "容器不在当前场景。";
        if(c.Name==ProvisionsName){
            if(worldRounds>long.MaxValue-14400)return "时间超出范围。";
            if(c.NeedsBin&&b==null)return "请选择敞口容器。";
            if(b==null&&map.IsWater(c.At))return "请选择地面或敞口容器。";
            if(b!=null&&(b.Capacity-b.Water<30||b.Space-b.Food<45))return "容器剩余空间不足。";
        }
        if(c.Name==WaterName&&!c.Area){
            if(b==null||b.Capacity<=0)return "请选择可盛水的敞口容器。";
            if(c.Volume<1||c.Volume>10*c.Slot)return "水量须是本环上限内的正整数。";
            if(c.Mode==0&&c.Volume>b.Capacity-b.Water||c.Mode==1&&c.Volume>b.Water)return "超过剩余容量或现存水量。";
        }
        return "";
    }
    void ApplySupply(SupplyCast c)
    {
        var error=SupplyError(c);if(error!=""){history.Insert(0,error);return;}
        if(ExcludedCell(c.At))return;
        var b=c.Bin;
        if(c.Name==ProvisionsName){
            if(b==null){b=new Supplies{At=c.At,Scene=c.Scene};supplies.Add(b);}
            b.Water+=30;
            // Each batch ages independently, even when put in an existing container.
            if(b.Food>0){
                b.Space-=45;b=new Supplies{At=c.At,Scene=c.Scene,Space=45,Parent=c.Bin};supplies.Add(b);
            }
            b.Food=45;b.Appearance=c.Look;b.Spoils=worldRounds+14400;
            history.Insert(0,"造粮术 · 45磅"+c.Look+"及30加仑清水。新食物在24小时后变质。");return;
        }
        if(c.Name==WaterName&&!c.Area){
            b.Water+=c.Mode==0?c.Volume:-c.Volume;
            if(b.Water==0)b.PoisonWater=false;
            history.Insert(0,(c.Mode==0?"造水":"枯水")+" · "+c.Volume+"加仑，剩余 "+b.Water+"加仑。");return;
        }
        int changed=0;
        if(c.Area&&c.Mode==3){
            double left=5*c.At.x-2.5,top=5*c.At.y-2.5,side=c.Side*5;
            foreach(var z in vision.Zones)if(z.Fog&&z.End>worldRounds&&z.ClearFogSquare(left,top,side))changed++;
        }else foreach(var target in supplies){
            if(target.Scene!=c.Scene||!c.Covers(target.At)||ExcludedCell(target.At))continue;
            if(c.Name==PurifyName){
                if(!target.PoisonFood&&!target.PoisonWater&&!target.Spoiled(worldRounds))continue;
                if(target.Spoiled(worldRounds))target.Spoils=-1;
                target.PoisonFood=target.PoisonWater=target.Rot=false;changed++;
            }else if(target.Fire){target.Fire=false;changed++;}
        }
        history.Insert(0,(c.Name==PurifyName?"净化饮食":c.Mode==2?"降雨熄灭普通明火":"消除区域内的雾气")+" · 生效 "+changed+" 处。");
    }
    void DrawSupplyMarkers(Rect board)
    {
        foreach(var b in supplies)if(b.Scene==map.Scene&&map.Inside(b.At,1)){
            Rect r=CellRect(board,b.At);r.width*=.28f;r.height*=.28f;
            Fill(r,b.Fire?new Color(.98f,.35f,.05f):b.Spoiled(worldRounds)||b.PoisonFood||b.PoisonWater?
                new Color(.65f,.25f,.8f):new Color(.1f,.78f,.86f));
        }
        if(panel!="spells"||selectedSpellName!=WaterName&&selectedSpellName!=PurifyName&&selectedSpellName!=ProvisionsName)return;
        var c=PickSupply(selectedSpellName,directSlotLevel);
        if(!map.Inside(c.At,1))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);
            if(c.Covers(cell))Fill(CellRect(board,cell),new Color(.22f,.7f,.9f,.24f));
        }
    }
    void DrawSupplyInventory()
    {
        if(supplies.Count==0)return;
        foreach(var b in supplies.ToArray())if(b.Scene==map.Scene){
            GUILayout.Label(b.Describe(worldRounds),small);
            if(!combat.Aftermath||!PlayerTurnAllowed||rolling||combat.PlayerHp<=0||!InSpellPath(b.At,1,5,false))continue;
            if(b.Food>0&&!b.Spoiled(worldRounds)&&!b.PoisonFood&&GUILayout.Button("取用1磅食物",button)){
                b.Food--;
                if(b.Parent!=null){b.Parent.Space++;b.Space--;}
            }
            if(b.Water>0&&!b.PoisonWater&&GUILayout.Button("取用1加仑水",button))b.Water--;
            if(b.Food==0&&b.Water==0&&!b.Fire&&b.Capacity==0&&b.Space==0&&!supplies.Exists(batch=>batch.Parent==b))supplies.Remove(b);
        }
    }
}
