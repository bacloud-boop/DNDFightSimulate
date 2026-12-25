using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string BindingName="Planar Binding";
    enum ServiceOrder { None,Defend,Move,Attack,Custom,Report,Wait }
    sealed class PlanarService
    {
        public int Actor,Scene,Victim,Language=2;
        public object Identity,VictimIdentity;
        public long Until;
        public ServiceOrder Order;
        public Vector2Int Home,Destination;
        public string Text="",Column="1",Row="1",Draft="";
    }
    readonly Dictionary<int,PlanarService> services=new Dictionary<int,PlanarService>();
    int bindingChoice=-1;
    static long ServiceDuration(int slot)
    {
        switch(slot){
            case 5:return DayRounds;
            case 6:return 10L*DayRounds;
            case 7:return 30L*DayRounds;
            case 8:return 180L*DayRounds;
            case 9:return 366L*DayRounds;
            default:return 0;
        }
    }
    PlanarService ActiveService(int id)
    {
        if(!services.TryGetValue(id,out var order))return null;
        if(order.Until<=worldRounds||!ReferenceEquals(order.Identity,FriendsIdentity(id))||!LaughterAlive(id))return null;
        return order;
    }
    bool FollowingService(int id)
    {
        var service=ActiveService(id);
        return service!=null&&service.Order!=ServiceOrder.None;
    }
    void ClearServices(){services.Clear();bindingChoice=-1;}
    void RefreshServices()
    {
        if(services.Count==0)return;
        foreach(var pair in new List<KeyValuePair<int,PlanarService>>(services)){
            if(ActiveService(pair.Key)!=null)continue;
            services.Remove(pair.Key);
            history.Insert(0,"异界誓缚 · 目标已离场、死亡或持续时间结束。");
        }
    }
    bool BindableKind(int actor)
    {
        int t=MagicalType(actor);
        return t==2||t==5||t==6||t==7;
    }
    string BindingContact(int id,object identity)
    {
        if(identity==null||!ReferenceEquals(identity,FriendsIdentity(id))||!LaughterAlive(id)||
            !map.SameScene(0,id)||!map.SceneBody(id,out var p,out int n))return "目标已离开当前位面或不再存在。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,id==0?map.PlayerSpaces:n)>60)
            return "目标必须连续1小时位于60尺内。";
        return "";
    }
    string BindingError(int id,int slot)
    {
        long duration=ServiceDuration(slot);
        if(duration==0||worldRounds>long.MaxValue-600-duration)return "请选择5～9环，且须有足够的世界时间。";
        if(minuteCast?.Name==BindingName)return "正在施放异界誓缚。";
        string error=BindingContact(id,FriendsIdentity(id));
        if(error!="")return error;
        if(!BindableKind(id))return "只能誓缚天界、元素、妖精或邪魔。";
        if(id!=0&&(WallAttackBlocked(0,id,spell:true)||AcidArrowIsolated(0,id)))return "施法路径被阻挡。";
        if(id>0&&(bestialSpirit.Active&&bestialSpirit.Unit.Id==id||animatedObjects.ContainsKey(id)))
            return "开始持续施法会结束维持该目标的专注。";
        return "";
    }
    void DrawBinding()
    {
        GUILayout.Label("施法1小时 · 全程保持60尺内。完成时魅力豁免，失败后服役"+
            (ServiceDuration(directSlotLevel)/DayRounds)+"天，无需继续专注。",small);
        foreach(int id in BreathActors()){
            if(!BindableKind(id))continue;
            if(GUILayout.Button((bindingChoice==id?"✓ ":"")+TransitActorName(id)+" · "+
                CreatureProfile.TypeNames[MagicalType(id)],button))bindingChoice=id;
        }
    }
    void BeginBinding(int id,object identity,int slot,int caster)
    {
        if(BindingError(id,slot)!=""||!ReferenceEquals(identity,FriendsIdentity(id)))return;
        StartMinuteCasting(BindingName,()=>FinishBinding(id,identity,slot,caster)," · "+TransitActorName(id),60,
            ()=>BindingContact(id,identity));
    }
    IEnumerator FinishBinding(int id,object identity,int slot,int caster)
    {
        if(BindingContact(id,identity)!=""||!BindableKind(id)||id!=0&&(WallAttackBlocked(0,id,spell:true)||AcidArrowIsolated(0,id))){
            history.Insert(0,"异界誓缚未生效 · 目标类型或路径已改变。");yield break;
        }
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,0,RouteSaveDc(caster),failed,"异界誓缚",5);
        if(!failed.Contains(id)||BindingContact(id,identity)!=""||!map.SceneBody(id,out var p,out _))yield break;
        long until=worldRounds+ServiceDuration(slot);
        var active=ActiveService(id);
        if(active==null)services[id]=active=new PlanarService{Actor=id,Identity=identity};
        if(until>=active.Until){active.Until=until;active.Scene=map.SceneOf(id);active.Home=p;}
        history.Insert(0,"异界誓缚 · "+TransitActorName(id)+"服役至第"+active.Until+"轮，可在法术面板发令。");
    }
}
