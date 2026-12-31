using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string ServantName="Unseen Servant";
    sealed class InvisibleServant:ForceCarrier
    {
        public override string Label=>"隐形仆役";
        public readonly HandState Hand=new HandState();
        public const int Armor=10,Strength=2;
        public int Hp=1;
        public long LastStep=long.MinValue;
        public HandPlan Task;
        public readonly HandPlan Draft=new HandPlan();
        public string X,Y;
        public override void Release(TrainingGame game)=>game.MoveForceCargo(Hand,true,Label);
    }
    static long ServantCapacity=>CarryingRules.CapacityOunces(InvisibleServant.Strength,2);
    void CastServant(Vector2Int cell,int slot=1)
    {
        if(ForcePlacement(cell,true)!="")return;
        var s=new InvisibleServant{Slot=slot,Serial=++nextForce,Scene=map.Scene,Cell=cell,Until=worldRounds+600,
            X=(cell.x+1).ToString(),Y=(cell.y+1).ToString()};
        s.Hand.Cell=cell;s.Hand.Scene=s.Scene;
        forceCarriers.Add(s);
        history.Insert(0,"隐形仆役 #"+s.Serial+"出现。可用附赠动作下达心灵指令。");
    }
    List<Vector2Int> ServantPath(InvisibleServant s,HandPlan plan)
    {
        bool diving=s.Hand.Underwater&&plan.Dive;
        return ForcePath(s.Cell,1,p=>BattleMap.FeetBetween(p,plan.Cell),0,
            (a,b)=>(!diving||map.IsWater(b))&&(!HutHere||!hut.Boundary.Crosses(a.x,a.y,b.x,b.y)));
    }
    string ServantError(InvisibleServant s,HandPlan plan)
    {
        if(!forceCarriers.Contains(s)||worldRounds>=s.Until||s.Scene!=map.SceneOf(0)||map.IsContained(true))return "无法联系仆役。";
        if(!map.Inside(plan.Cell,1)||plan.Mode<0||plan.Mode>=handOperations.Length)return "请指定地图内的格子。";
        if(plan.Dive&&!map.IsWater(plan.Cell))return "潜水终点须在水域。";
        if(s.Hand.Underwater!=plan.Dive&&FrozenCell(plan.Dive?plan.Cell:s.Cell))return "冰面阻止升降。";
        if(plan.Mode==2&&s.Hand.Item==null)return "没有携带物。";
        if(plan.Mode==1||plan.Mode==3){
            if(s.Hand.Item!=null)return "请先放下武器。";
            if(!HandTarget(plan,plan.Item,ServantCapacity))return "需选择终点5尺内同水层的物件，拿取上限30磅。";
        }
        if(ServantPath(s,plan)==null)return "没有通路。";
        return "";
    }
    bool GiveServantOrder(InvisibleServant s,HandPlan plan)
    {
        if(!ForceControlReady||s.LastStep==terrainTurn||ServantError(s,plan)!=""||!combat.TryUseAftermathBonusAction())return false;
        s.Task=new HandPlan{Cell=plan.Cell,Mode=plan.Mode,Item=plan.Item,Dive=plan.Dive};
        AdvanceServant(s);
        return true;
    }
    void AdvanceServant(InvisibleServant s)
    {
        var c=s.Task;
        if(c==null||s.LastStep==terrainTurn||s.Scene!=map.SceneOf(0))return;
        string error=ServantError(s,c);
        if(error!=""){s.Task=null;history.Insert(0,s.Label+"停止任务 · "+error);return;}
        s.LastStep=terrainTurn;
        var path=ServantPath(s,c);
        if(path.Exists(p=>map.DistanceToCell(true,p)>60)){
            EndForce(s,"指令需要离开施法者60尺范围");return;
        }
        var hand=s.Hand;int left=15;
        if(hand.Underwater&&!c.Dive){hand.Underwater=false;left-=5;}
        foreach(var next in path){
            int cost=BattleMap.FeetBetween(s.Cell,next);
            if(cost>left)break;
            left-=cost;s.Cell=hand.Cell=next;
        }
        if(s.Cell==c.Cell&&c.Dive&&!hand.Underwater&&left>=5)hand.Underwater=true;
        bool done=s.Cell==c.Cell&&hand.Underwater==c.Dive;
        if(done){
            if(c.Mode==1){hand.Item=c.Item;hand.Load=LooseGround(c.Item);hand.Load.Unavailable=true;}
            if(c.Mode==3)equipmentObjects.Cover(c.Item.Id,!c.Item.Covered,()=>true);
            s.Task=null;
            history.Insert(0,s.Label+" #"+s.Serial+"已完成指令 · "+handOperations[c.Mode]+(c.Item?.Name??""));
        }
        MoveForceCargo(hand,done&&c.Mode==2,s.Label);
        RefreshLightSpell();
    }
    void ContinueServants()
    {
        RefreshForces();
        foreach(var f in forceCarriers.ToArray())if(f is InvisibleServant s)AdvanceServant(s);
    }
    void DamageServant(InvisibleServant s,int damage)
    {
        if(damage<=0||!forceCarriers.Contains(s))return;
        s.Hp=0;EndForce(s,"受到伤害，生命归零");
    }
    void DrawServantOrders()
    {
        foreach(var f in forceCarriers.ToArray()){
            if(!(f is InvisibleServant s)||s.Scene!=map.Scene||s.Until<=worldRounds)continue;
            GUILayout.Label("隐形仆役 #"+s.Serial+" · "+(s.Cell.x+1)+"列"+(s.Cell.y+1)+"行 · "+(s.Hand.Underwater?"潜水":"陆地／水面"),heading);
            GUILayout.Label("HP "+s.Hp+" · AC "+InvisibleServant.Armor+" · 力量2 · "+(s.Hand.Item?.Name??"空手")+" · 剩余"+(s.Until-worldRounds)+"回合",small);
            if(s.Task!=null)GUILayout.Label("执行中 · "+handOperations[s.Task.Mode]+" · 下个回合自动继续",small);
            GUILayout.Label("指令终点（列、行） · 每回合15尺，升降各耗5尺",small);
            GUILayout.BeginHorizontal();s.X=IntegerField(s.X,false);s.Y=IntegerField(s.Y,false);GUILayout.EndHorizontal();
            int.TryParse(s.X,out int x);int.TryParse(s.Y,out int y);
            var c=s.Draft;c.Cell=new Vector2Int(x-1,y-1);
            c.Dive=GUILayout.Toggle(c.Dive,"潜水",label);
            int mode=GUILayout.SelectionGrid(c.Mode,handOperations,2,button);
            if(mode!=c.Mode){c.Mode=mode;c.Item=null;}
            if(mode==1||mode==3){
                SyncEquipmentObjects();
                foreach(var item in equipmentObjects.Objects)if(HandTarget(c,item,ServantCapacity)&&
                    GUILayout.Button((item==c.Item?"✓ ":"")+item.Name+" #"+item.Id,button))c.Item=item;
            }
            string error=ServantError(s,c);
            if(error!=""){GUILayout.Label(error,small);continue;}
            bool old=GUI.enabled;
            GUI.enabled=old&&ForceControlReady&&s.LastStep!=terrainTurn&&combat.BonusActionAvailable;
            bool lost=ServantPath(s,c).Exists(p=>map.DistanceToCell(true,p)>60);
            if(GUILayout.Button(lost?"确认越界 · 仆役消散":"下达指令 · 附赠动作",button)&&GiveServantOrder(s,c)){c.Item=null;c.Mode=0;}
            GUI.enabled=old;
        }
    }
}
