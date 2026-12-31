using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string SequesterName="Sequester";
    sealed class Seclusion
    {
        public int Actor;
        public object Body;
        public EquipmentObjectRecord Item;
        public long DamageRevision;
        public string Event;
        public bool Willing;
    }
    readonly List<Seclusion> seclusions=new List<Seclusion>();
    int seclusionMode,seclusionActor;
    EquipmentObjectRecord seclusionItem;
    string seclusionEvent="";
    bool seclusionWilling;
    Vector2 seclusionScroll;
    Seclusion CaptureSeclusion()=>new Seclusion{
        Actor=seclusionActor,Body=seclusionMode==0?FriendsIdentity(seclusionActor):null,
        Item=seclusionMode==0?null:seclusionItem,Willing=seclusionWilling,Event=seclusionEvent.Trim()
    };
    string SeclusionError(Seclusion s)
    {
        if(s.Item!=null)return TouchEquipmentError(s.Item);
        if(!s.Willing||s.Body==null||!ReferenceEquals(s.Body,FriendsIdentity(s.Actor))||!LaughterAlive(s.Actor)||
            !HealingHandsCanTouch(0,s.Actor)||WallAttackBlocked(0,s.Actor,spell:true))return "请选择可触碰的自愿生物或可触碰的装备。";
        return "";
    }
    bool Sequestered(int actor)=>actor==0?combat.PlayerSuspended:actor==-1?combat.MonsterSuspended:
        actor==BattleMap.RescueId?rescueCarrier.Suspended:FindSummon(actor)?.Suspended==true;
    bool SuspendedAt(double x,double y,int n,bool viewerPlayer)
    {
        if(seclusions.Count==0)return false;
        foreach(var s in seclusions){
            if(s.Item!=null||!Sequestered(s.Actor)||s.Actor==(viewerPlayer?0:-1))continue;
            if(map.SceneBody(s.Actor,out var at,out int size)&&x==at.x&&y==at.y&&size==n)return true;
        }
        return false;
    }
    bool Sequestered(EquipmentObjectRecord item)=>item!=null&&seclusions.Exists(s=>s.Item==item&&SeclusionIntact(s));
    bool SeclusionIntact(Seclusion s)=>s.Item!=null?
        equipmentObjects.Find(s.Item.Id)==s.Item&&s.Item.Integrity.DamageRevision==s.DamageRevision&&!s.Item.Destroyed:
        ReferenceEquals(FriendsIdentity(s.Actor),s.Body)&&LaughterAlive(s.Actor);
    void SetSuspension(int id,bool value)
    {
        if(id==0)combat.PlayerSuspended=value;
        else if(id==-1)combat.MonsterSuspended=value;
        else if(id==BattleMap.RescueId)rescueCarrier.Suspended=value;
        else if(FindSummon(id) is SummonedUnit unit)unit.Suspended=value;
    }
    void CastSeclusion(Seclusion s)
    {
        if(SeclusionError(s)!="")return;
        if(s.Item!=null)s.DamageRevision=s.Item.Integrity.DamageRevision;
        seclusions.Add(s);
        history.Insert(0,"隔离术 · "+SeclusionTarget(s)+"隐形并免受魔法侦测。"+(s.Event==""?"":"结束条件为「"+s.Event+"」。"));
        seclusionEvent="";seclusionWilling=false;
        if(s.Item!=null||Sequestered(s.Actor))return;
        int actor=s.Actor;
        SetSuspension(actor,true);
        CommandDrop(actor);
        if(actor==0){
            combat.PlayerProne=true;
            if(FlameBladeHeld)ReleaseFlameBlade("隔离术导致昏迷");
            EndWildShape("隔离术导致昏迷");
            if(IsConcentrating)EndConcentration("隔离术导致昏迷");
        }else if(actor==-1)combat.MonsterProne=true;
        else if(actor==BattleMap.RescueId)rescueCarrier.Prone=true;
        else if(FindSummon(actor) is SummonedUnit unit){
            unit.Prone=true;
            var follower=Undead(unit);
            if(follower?.Equipped!=null)DropUndeadItem(follower,follower.Equipped);
        }
        ObserveWaterBreathing();
    }
    string SeclusionTarget(Seclusion s)=>s.Item==null?TransitActorName(s.Actor):s.Item.Name+" #"+s.Item.Id;
    void EndSeclusion(Seclusion s,string reason)
    {
        if(!seclusions.Remove(s))return;
        if(s.Item==null&&!ReferenceEquals(FriendsIdentity(s.Actor),s.Body))return;
        history.Insert(0,SeclusionTarget(s)+"的隔离术结束 · "+reason);
        // Only the last instance releases the body. Ordinary sleep, paralysis and prone remain independent.
        if(s.Item!=null||seclusions.Exists(x=>x.Item==null&&x.Actor==s.Actor&&ReferenceEquals(x.Body,s.Body)))return;
        SetSuspension(s.Actor,false);
        ObserveWaterBreathing();
    }
    void BreakSeclusion(int actor)
    {
        if(!Sequestered(actor))return;
        for(int i=seclusions.Count-1;i>=0;i--){
            var s=seclusions[i];
            if(s.Item==null&&s.Actor==actor)EndSeclusion(s,"受到伤害");
        }
    }
    void RefreshSeclusions()
    {
        for(int i=seclusions.Count-1;i>=0;i--){
            var s=seclusions[i];
            if(!SeclusionIntact(s))EndSeclusion(s,s.Item==null?"目标已离场或死亡":"物件损坏或消失");
        }
    }
    void ResetSeclusions()
    {
        foreach(var s in seclusions)if(s.Item==null)SetSuspension(s.Actor,false);
        seclusions.Clear();seclusionMode=seclusionActor=0;seclusionItem=null;seclusionEvent="";seclusionWilling=false;
    }
    void DrawSeclusion()
    {
        int mode=GUILayout.SelectionGrid(seclusionMode,new[]{"自愿生物","装备"},2,button);
        if(mode!=seclusionMode){seclusionMode=mode;seclusionWilling=false;}
        if(mode==0){
            foreach(int id in BreathActors())if(LaughterAlive(id)&&HealingHandsCanTouch(0,id)&&
                GUILayout.Button((seclusionActor==id?"✓ ":"")+TransitActorName(id),button)&&id!=seclusionActor){
                    seclusionActor=id;seclusionWilling=false;
                }
            seclusionWilling=GUILayout.Toggle(seclusionWilling,"确认目标自愿陷入昏迷",label);
        }else{
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)
                if(TouchEquipmentError(item)==""&&GUILayout.Button((item==seclusionItem?"✓ ":"")+item.Name+" #"+item.Id,button))seclusionItem=item;
        }
        GUILayout.Label("可选结束条件（在目标1里内发生或可见）",small);
        seclusionEvent=GUILayout.TextField(seclusionEvent,120,fieldStyle);
        GUILayout.Label("条件达成后在训练场顶部确认。受到伤害会自动解除。",small);
    }
    void DrawSeclusionPanel()
    {
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));
        seclusionScroll=GUILayout.BeginScrollView(seclusionScroll);
        DrawPrisonStatus(0);
        if(seclusions.Count>0)GUILayout.Label("隔离术 · 持续到解除",heading);
        foreach(var s in seclusions.ToArray()){
            if(!SeclusionIntact(s))continue;
            GUILayout.Label(SeclusionTarget(s)+(s.Item==null?" · 昏迷，无需呼吸":" · 隐形"),label);
            GUILayout.Label(s.Event==""?"未设置提前结束条件":s.Event,small);
            if(s.Event!=""&&GUILayout.Button("确认条件在目标1里内发生或可见",button))EndSeclusion(s,"结束条件达成");
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
