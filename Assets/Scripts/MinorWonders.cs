using System;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    enum WonderKind { Scene,Sound,Self,Voice,Mark,Forecast,Trinket,Environment }
    sealed class WonderOption
    {
        public readonly string Title,Hint;
        public readonly int Rounds;
        public readonly WonderKind Kind;
        public WonderOption(string title,string hint,int rounds=0,WonderKind kind=WonderKind.Scene)
        {Title=title;Hint=hint;Rounds=rounds;Kind=kind;}
        public bool OnCaster=>Kind==WonderKind.Self||Kind==WonderKind.Voice;
    }
    static readonly Dictionary<string,WonderOption[]> wonders=new Dictionary<string,WonderOption[]>{
        {"Thaumaturgy",new[]{
            new WonderOption("改变双眼","改变自己双眼的外观。",10,WonderKind.Self),
            new WonderOption("洪亮之声","声音可达平时三倍，魅力（威吓）检定具有优势。",10,WonderKind.Voice),
            new WonderOption("火焰变化","使火焰闪烁、变色、变亮或变暗。",10,WonderKind.Environment),
            new WonderOption("开关门窗","猛地打开或关上未锁的门窗。",0,WonderKind.Environment),
            new WonderOption("幻声","在指定位置发出一次声音。",0,WonderKind.Sound),
            new WonderOption("地面震动","地面产生无害的轻微震动。",10)}},
        {"Prestidigitation",new[]{
            new WonderOption("感官效果","瞬间产生无害的火花、气流、气味等。"),
            new WonderOption("短促声响","在指定位置发出无害的声音。",0,WonderKind.Sound),
            new WonderOption("点火或熄火","作用于蜡烛、火把或小篝火。",0,WonderKind.Environment),
            new WonderOption("清洁或弄脏","作用于至多1立方尺的物件。"),
            new WonderOption("改变感受","冷却、加热或调味至多1立方尺的非生命材料。",600),
            new WonderOption("魔法标记","在物件或表面留下颜色、小标记或符号。",600,WonderKind.Mark),
            new WonderOption("掌中小物","创造掌心大小的幻象或无价值、无伤害的非魔法小物，持续到下个自己回合结束。",2,WonderKind.Trinket)}},
        {"Druidcraft",new[]{
            new WonderOption("天气预兆","以微型征兆显示当地未来24小时的天气。",1,WonderKind.Forecast),
            new WonderOption("催生","使花朵、种荚或叶芽开放。",0,WonderKind.Environment),
            new WonderOption("自然景象","在5尺立方内出现落叶、微风或气味等无害效果。"),
            new WonderOption("自然声响","在5尺立方内产生无害声音。",0,WonderKind.Sound),
            new WonderOption("点火或熄火","作用于蜡烛、火把或篝火。",0,WonderKind.Environment)}},
        {"Elementalism",new[]{
            new WonderOption("引风","5尺立方内掀动轻物、扬尘或吹合未被撑住的门窗。"),
            new WonderOption("引土","在5尺方形内铺上薄尘，或在泥沙上写下一个词。"),
            new WonderOption("引火","在5尺立方内产生无害余烬与彩烟，可点亮灯烛或火把。香气停留1分钟。",10),
            new WonderOption("引水 · 雾","凉雾润湿5尺立方内的生物和物件。"),
            new WonderOption("引水 · 水杯","在表面或敞口容器内产生一杯清水，1分钟后蒸发。",10),
            new WonderOption("元素塑形","将1尺立方内的土、沙、火、烟、雾或水塑成粗略形状。",600)}}
    };

    sealed class MinorWonder
    {
        public string Spell,Detail;
        public bool Visual;
        public WonderOption Option;
        public Vector2Int Cell;
        public int Scene,Turns;
        public long Until;
        public EquipmentObjectRecord Item;
        public MinorWonder Replace;
        public string Label=>DirectSpell.Find(Spell).Chinese+" · "+Option.Title+
            (Item==null?"":" · "+Item.Name)+(Detail==""?"":" · "+Detail);
    }
    readonly List<MinorWonder> activeWonders=new List<MinorWonder>();
    bool LiveWonder(MinorWonder w)=>worldRounds<w.Until&&w.Item?.Destroyed!=true;
    bool BoomingVoice=>activeWonders.Exists(w=>w.Option.Kind==WonderKind.Voice&&LiveWonder(w));
    bool WonderLimit(string name)=>name=="Thaumaturgy"||name=="Prestidigitation";
    bool WonderFull(string name)=>WonderLimit(name)&&activeWonders.FindAll(w=>w.Spell==name&&LiveWonder(w)).Count>=3;
    void EndWonderTurn()
    {
        foreach(var w in activeWonders)
            if(w.Turns>0&&--w.Turns==0)w.Until=worldRounds;
        RefreshWonders();
    }
    void RefreshWonders()
    {
        activeWonders.RemoveAll(w=>!LiveWonder(w));
        if(wonderReplace!=null&&!activeWonders.Contains(wonderReplace))wonderReplace=null;
    }
    bool WonderLocation(MinorWonder w,out Vector2Int cell,out int scene)
    {
        cell=w.Cell;
        scene=w.Scene;
        if(w.Option.OnCaster){cell=map.Player;scene=map.SceneOf(0);return true;}
        if(w.Item==null)return true;
        if(!EquipmentObjectPose(w.Item,out var p)||p.Melded||p.Hidden||w.Item.Destroyed)return false;
        scene=p.Scene;
        cell=new Vector2Int((int)Math.Round(p.X/5),(int)Math.Round(p.Y/5));
        return true;
    }
    string WonderError(MinorWonder w)
    {
        if(worldRounds>long.MaxValue-w.Option.Rounds)return "世界时间超出范围。";
        if(w.Option.Kind==WonderKind.Environment)return "训练场暂未开放此类环境物件。";
        if(w.Option.Rounds>0&&WonderFull(w.Spell)&&(w.Replace==null||w.Replace.Spell!=w.Spell||
            !activeWonders.Contains(w.Replace)||!LiveWonder(w.Replace)))return "已维持三项，请指定要替换的效果。";
        if(w.Option.OnCaster)return "";
        int range=DirectSpell.Find(w.Spell).Range;
        if(w.Item!=null){
            if(!EquipmentObjectPose(w.Item,out var p)||p.Melded||p.Hidden||w.Item.Destroyed||HeatDistance(p)>range||
                WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(p.X/5+.5,p.Y/5+.5)))return "物件已不在施法范围内。";
            return "";
        }
        if(!map.Inside(w.Cell,1)||w.Scene!=map.SceneOf(0)||map.DistanceToCell(true,w.Cell)>range)return "请选择"+range+"尺内的合法格。";
        if(map.IsContained(true)&&w.Cell!=map.Player||WallBetween(map.Player,map.PlayerSpaces,w.Cell,1))
            return "目标处于阻隔之后。";
        return "";
    }
    void CastWonder(MinorWonder w)
    {
        string error=WonderError(w);
        if(error!=""){history.Insert(0,error);return;}
        if(!WonderLocation(w,out var cell,out int scene))return;
        if(w.Option.Kind==WonderKind.Forecast&&w.Detail=="")
            w.Detail=outdoorStorm?"风暴预兆":"未设置室外风暴";
        if(w.Option.Rounds>0){
            if(WonderFull(w.Spell))activeWonders.Remove(w.Replace);
            w.Replace=null;
            w.Until=worldRounds+w.Option.Rounds;
            if(w.Option.Kind==WonderKind.Trinket)w.Turns=2;
            activeWonders.Add(w);
        }
        history.Insert(0,w.Label+" · 第"+(cell.x+1)+"列第"+(cell.y+1)+"行");
        bool sound=w.Option.Kind==WonderKind.Sound;
        if(sound){
            var noise=new Projection{Name=w.Spell,Cell=cell,Scene=scene,Size=1,Sound=w.Detail==""?w.Option.Title:w.Detail};
            var listeners=new List<string>();
            foreach(int id in BreathActors())if(HearsImage(id,noise))listeners.Add(TransitActorName(id));
            history.Insert(0,noise.Sound+" · "+(listeners.Count==0?"无人听见":string.Join("、",listeners)));
        }
        if(w.Detail!=""&&(sound||w.Visual))
            foreach(var effect in performances)if(effect.Condition==w.Detail)
                StartPerformance(effect,sound?Cue.Sound:Cue.Visual,scene,cell,1);
    }
}
