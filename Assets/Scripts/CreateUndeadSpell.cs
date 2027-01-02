using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Creation=AnimateDeadControl.Creation;

public sealed partial class TrainingGame
{
    const string RaiseName="Create Undead";
    int initialHour=12,initialMinute;
    int TimeOfDay(long now)=>(int)(((now%14400)+(initialHour*60+initialMinute)*10)%14400);
    bool NightAt(long now)=>TimeOfDay(now)<3600||TimeOfDay(now)>=10800;
    bool FullNightMinute(long now)=>NightAt(now)&&NightAt(now+10);
    string WorldClockLabel=>"训练场 · "+(TimeOfDay(worldRounds)/600).ToString("00")+":"+
        (TimeOfDay(worldRounds)/10%60).ToString("00")+(NightAt(worldRounds)?" · 夜间":" · 白昼");
    void DrawStartingClock()
    {
        GUILayout.Label("起始时刻 · "+WorldClockLabel,small);
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("−1时",button))initialHour=(initialHour+23)%24;
        if(GUILayout.Button("+1时",button))initialHour=(initialHour+1)%24;
        if(GUILayout.Button("−1分",button))initialMinute=(initialMinute+59)%60;
        if(GUILayout.Button("+1分",button))initialMinute=(initialMinute+1)%60;
        GUILayout.EndHorizontal();
    }
    bool SunOn(int id)
    {
        if(!map.SceneBody(id,out var cell,out int n)||map.SceneOf(id)!=0)return false;
        double x=(cell.x+(n-1)*.5)*5,y=(cell.y+(n-1)*.5)*5;
        return NimbusSunlight(x,y)||outdoors&&!NightAt(worldRounds)||vision.Zones.Exists(z=>z.Sunlight&&(z.End==-1||z.End>worldRounds)&&
            VisionState.Distance(x,y,z.X,z.Y)<=z.BrightRadius);
    }
    sealed class RaisePlan
    {
        public int Slot;
        public bool Renew;
        public Creation Kind;
        public readonly Dictionary<int,Creation> Choices=new Dictionary<int,Creation>();
    }
    int raiseMode;
    bool renewCreated;
    readonly Dictionary<int,Creation> raiseChoices=new Dictionary<int,Creation>();
    Creation ChosenUndead=>raiseMode==0?Creation.Ghoul:raiseMode==1?Creation.Ghast:Creation.Mummy;
    int CorpseSize(int id)=>id==0?EffectiveCreatureSize(true):id==-1?EffectiveCreatureSize(false):
        id==BattleMap.RescueId?rescueCarrier.Size:map.Remains.Find(id)?.BodySize??-1;
    void ResetRaised()
    {
        renewCreated=false;raiseMode=0;raiseChoices.Clear();
        ClearRaisedEffects();
    }
    RaisePlan CaptureRaise(int slot)
    {
        var p=new RaisePlan{Slot=slot,Renew=renewCreated,Kind=ChosenUndead};
        foreach(var pair in raiseChoices)p.Choices.Add(pair.Key,pair.Value);
        return p;
    }
    bool RenewInRange(int id)
    {
        var u=FindSummon(id);
        if(u==null||!map.SameScene(0,id))return false;
        var at=new Vector2Int(u.X,u.Y);
        return BattleMap.BodyDistance(map.Player,map.PlayerSpaces,at,u.Spaces)<=10&&!WallBetween(map.Player,map.PlayerSpaces,at,u.Spaces);
    }
    string RaiseError(RaisePlan p,bool during=false)
    {
        if(worldRounds>long.MaxValue-14410)return "世界时间超出范围。";
        if(!NightAt(worldRounds)||!during&&!FullNightMinute(worldRounds))return "施法全程须在夜间（18时至次日6时），天亮前须完成。";
        int limit=AnimateDeadControl.CreateUndeadLimit(p.Kind,p.Slot);
        if(limit==0)return "当前环阶不足。";
        if(p.Choices.Count==0||p.Choices.Count>limit)return "请选择1～"+limit+"个目标。";
        foreach(var pair in p.Choices){
            if(!AnimateDeadControl.Compatible(p.Kind,pair.Value))return "亡灵种类不匹配。";
            int id=pair.Key;
            if(p.Renew){
                var entry=undeadControl.Find(id);
                if(entry==null||!undeadControl.Controlled(id,worldRounds)||entry.Kind!=pair.Value||!RenewInRange(id)||
                    !during&&entry.ControlExpires<=worldRounds+10)return "须在控制到期前对10尺内同组的受控亡灵完成续控。";
            }else if(!AnimateBodyInfo(id,out var cell,out int n,out _)||!InSpellPath(cell,n,10,false))
                return "需要有畅通路径且在10尺内的遗体。";
        }
        return p.Renew?"":AnimatePlanError(false,p.Choices.Keys,p.Slot);
    }
    void DrawRaiseChoices()
    {
        GUILayout.Label(WorldClockLabel+" · 夜间为18时至次日6时",small);
        int next=GUILayout.SelectionGrid(raiseMode,new[]{"食尸鬼","妖鬼／尸妖","木乃伊"},3,button);
        bool renew=GUILayout.Toggle(renewCreated,"续控仍在控制时间内的亡灵",label);
        if(next!=raiseMode||renew!=renewCreated){raiseChoices.Clear();raiseMode=next;renewCreated=renew;}
        int limit=AnimateDeadControl.CreateUndeadLimit(ChosenUndead,directSlotLevel);
        GUILayout.Label("可选 "+limit+" 名 · 已选 "+raiseChoices.Count,small);
        if(renewCreated){
            foreach(var u in map.Summons){
                var e=undeadControl.Find(u.Id);
                if(e==null||!AnimateDeadControl.Compatible(ChosenUndead,e.Kind)||!undeadControl.Controlled(u.Id,worldRounds))continue;
                if(GUILayout.Toggle(raiseChoices.ContainsKey(u.Id),u.Name+" #"+u.Id+" · 剩余"+(e.ControlExpires-worldRounds)+"轮",label))
                    raiseChoices[u.Id]=e.Kind;
                else raiseChoices.Remove(u.Id);
            }
        }else foreach(int id in AnimateBodies()){
            if(!AnimateBodyInfo(id,out _,out _,out var title))continue;
            if(!GUILayout.Toggle(raiseChoices.ContainsKey(id),title,label)){raiseChoices.Remove(id);continue;}
            if(!raiseChoices.ContainsKey(id))raiseChoices[id]=ChosenUndead;
            if(raiseMode==1)raiseChoices[id]=GUILayout.SelectionGrid(raiseChoices[id]==Creation.Wight?1:0,new[]{"妖鬼","尸妖"},2,button)==0?Creation.Ghast:Creation.Wight;
        }
        if(GUILayout.Button("清空选择",button))raiseChoices.Clear();
    }
    void BeginRaise(RaisePlan p)=>StartMinuteCasting(RaiseName,()=>FinishRaise(p),p.Renew?" · 续控":" · 唤起",1,()=>RaiseError(p,true));
    IEnumerator FinishRaise(RaisePlan p)
    {
        string error=RaiseError(p,true);
        if(error!=""){history.Insert(0,error);yield break;}
        if(p.Renew){
            if(undeadControl.RenewCreated(p.Choices.Keys,p.Kind,p.Slot,worldRounds,NightAt(worldRounds),RenewInRange))
                history.Insert(0,"唤起亡灵 · 已续控"+p.Choices.Count+"名亡灵24小时。");
        }else foreach(var pair in p.Choices)
            if(!CreateAnimatedFollower(pair.Key,false,p.Slot,false,kind:pair.Value))break;
        raiseChoices.Clear();
    }
}
