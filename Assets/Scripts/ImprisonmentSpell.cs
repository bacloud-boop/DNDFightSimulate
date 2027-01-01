using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string PrisonName="Imprisonment";
    enum PrisonKind {Burial,Chains,Hedge,Gem,Sleep}
    enum PrisonKey {Witness,MonsterDeath,PlayerDeath,Arrival}
    static readonly string[] cellNames={"埋葬","锁链","半位面监狱","微缩宝石","沉睡"};
    static readonly string[] keyNames={"手动确认事件","木桩死亡","玩家死亡","指定生物到达指定格"};
    sealed class MagicPrison
    {
        public int Target,Serial,HomeScene,Scene,Visitor;
        public long Dc;
        public string Trigger;
        public PrisonKind Mode;
        public PrisonKey Key;
        public Vector2Int Home,Destination;
        public readonly SpellGlobe Gem=new SpellGlobe();
        public bool Submerged;
        public bool Separate=>Mode==PrisonKind.Burial||Mode==PrisonKind.Gem||Mode==PrisonKind.Hedge;
    }
    readonly Dictionary<int,MagicPrison> prisons=new Dictionary<int,MagicPrison>();
    readonly Dictionary<int,long> prisonGrace=new Dictionary<int,long>();
    PrisonKind cellKind;
    PrisonKey releaseKey;
    string eventText="";
    int prisonTarget=-1,prisonVisitor,prisonSerial;
    bool eventLikely,releasingPrison;
    readonly GridInput freedomPoint=new GridInput();
    void ResetPrisons()
    {
        prisons.Clear();prisonGrace.Clear();prisonSerial=0;releasingPrison=false;
    }
    bool PrisonScene(int scene)
    {
        foreach(var p in prisons.Values)if(p.Separate&&p.Scene==scene)return true;
        return false;
    }
    bool Confined(int id)=>prisons.ContainsKey(id);
    bool PrisonSleep(int id)=>prisons.TryGetValue(id,out var p)&&p.Mode==PrisonKind.Sleep;
    bool PrisonRooted(int id)=>prisons.TryGetValue(id,out var p)&&p.Mode!=PrisonKind.Sleep&&p.Mode!=PrisonKind.Hedge;
    bool PrisonClosed(int actor,int scene)=>prisons.TryGetValue(actor,out var p)&&p.Separate&&p.Scene!=scene;
    int HeldPrisons(int actor)
    {
        int count=0;
        foreach(var p in prisons.Values)if(p.Mode==PrisonKind.Gem&&p.Gem.Holder==actor)count++;
        return count;
    }
    bool PrisonReach(int id)
    {
        if(!BanishLiving(id)||!MotionTarget(id,out var p,out int n)||!InSpellPath(p,n,30)||!map.SameScene(0,id))return false;
        return id==0?CanSeeOwnBody():id==-1?PlayerSeesMonster:ConjuredTargetVisible(true,id);
    }
    MagicPrison ChoosePrison()=>new MagicPrison{Target=prisonTarget,Mode=cellKind,Key=releaseKey,Visitor=prisonVisitor,
        Destination=freedomPoint.Cell,HomeScene=map.SceneOf(0),Trigger=eventLikely?eventText.Trim():""};
    string PrisonError(MagicPrison p)
    {
        if(worldRounds>long.MaxValue-14410||nextDemiplane==int.MaxValue)return "训练场时间或场景编号已达上限。";
        if(Confined(p.Target))return "已被禁锢的生物不能重复禁锢。";
        if(prisonGrace.TryGetValue(p.Target,out long until)&&worldRounds<until)return "目标豁免成功后24小时内免疫禁锢术。";
        if(!PrisonReach(p.Target)||p.HomeScene!=map.SceneOf(p.Target))return "需要30尺内可见且有畅通路径的生物。";
        if(p.Separate&&(PlanarWard(p.Target)||p.HomeScene!=0||!TransportFree(p.Target)||PlatformOf(p.Target)!=null))
            return "隔离前须在训练场内解除位面限制、骑乘、吞咽及搬运状态。";
        if(p.Key==PrisonKey.Witness&&p.Trigger=="")return "请指定可观察的事件，并确认十年内很可能发生。";
        if(p.Key==PrisonKey.Arrival&&(!map.Inside(p.Destination,1)||!BanishLiving(p.Visitor)||p.Visitor==p.Target))
            return "请选择另一名生物和地图内的触发格。";
        if(p.Key==PrisonKey.MonsterDeath&&combat.Hp==0||p.Key==PrisonKey.PlayerDeath&&combat.PlayerDead)
            return "请指定尚未发生的解除事件。";
        return "";
    }
    void DrawPrison()
    {
        GUILayout.Label("禁锢目标",small);
        DrawMotionTargets(ref prisonTarget,PrisonReach);
        cellKind=(PrisonKind)GUILayout.SelectionGrid((int)cellKind,cellNames,2,button);
        releaseKey=(PrisonKey)GUILayout.SelectionGrid((int)releaseKey,keyNames,2,button);
        if(releaseKey==PrisonKey.Witness){
            eventText=GUILayout.TextField(eventText,fieldStyle);
            eventLikely=GUILayout.Toggle(eventLikely,"事件可观察，十年内很可能发生",label);
        }
        if(releaseKey==PrisonKey.Arrival){
            DrawMotionTargets(ref prisonVisitor,id=>id!=prisonTarget&&BanishLiving(id));
            DrawGridInput(freedomPoint,"解除触发格");
        }
    }
    void PrisonSlumber(int id)
    {
        if(id==0){combat.PlayerProne=true;CommandDrop(0);EndWildShape("禁锢术沉睡");}
        else if(id==-1){combat.MonsterProne=true;DropSleepingMonsterWeapon();}
        else if(id==BattleMap.RescueId)rescueCarrier.Prone=true;
        else if(FindSummon(id) is SummonedUnit unit){
            unit.Prone=true;var follower=Undead(unit);
            if(follower?.Equipped!=null)DropUndeadItem(follower,follower.Equipped);
        }
    }
    IEnumerator FinishPrison(MagicPrison p)
    {
        string error=PrisonError(p);
        if(error!=""){history.Insert(0,error);yield break;}
        int id=p.Target;
        var failures=new HashSet<int>();
        yield return RollMappedAbilitySave(id,0,p.Dc,failures,"禁锢术",3);
        if(!failures.Contains(id)){
            prisonGrace[id]=worldRounds+14400;
            history.Insert(0,TransitActorName(id)+"通过感知豁免，24小时内免疫禁锢术。");
            yield break;
        }
        if(!map.SceneBody(id,out p.Home,out _)||!BanishLiving(id))yield break;
        p.Serial=++prisonSerial;p.Scene=p.HomeScene;
        if(p.Separate){
            p.Submerged=ActorDiving(id);p.Scene=nextDemiplane++;
            if(!map.SetActorScene(id,p.Scene))yield break;
            map.RestoreSceneWater(id,false);
            p.Gem.Cell=p.Home;p.Gem.Scene=p.HomeScene;
        }
        prisons[id]=p;
        if(p.Mode==PrisonKind.Sleep)PrisonSlumber(id);
        if(p.Mode==PrisonKind.Chains&&map.Riding&&(id==0||id==map.RiderMountId))map.SeparatePlanarRider();
        map.ViewActorScene(0);SyncWeb();ObserveWaterBreathing();SyncTimedBuffs();
        history.Insert(0,TransitActorName(id)+"受到禁锢术 · "+cellNames[(int)p.Mode]+"，解除条件为"+PrisonReason(p)+"。");
    }
    static string PrisonReason(MagicPrison p)=>p.Key==PrisonKey.Witness?p.Trigger:keyNames[(int)p.Key];
    bool ReleasePrison(MagicPrison p)
    {
        if(!prisons.TryGetValue(p.Target,out var current)||current!=p||releasingPrison)return false;
        releasingPrison=true;
        try{
            int id=p.Target;
            prisons.Remove(id);
            if(p.Separate&&map.BodyPresent(id)){
                var back=p.Mode==PrisonKind.Gem?p.Gem.Cell:p.Home;
                int scene=p.Mode==PrisonKind.Gem?p.Gem.Scene:p.HomeScene;
                if(!map.RestoreSceneBody(id,scene,back,out bool shared)){
                    prisons[id]=p;history.Insert(0,"禁锢术 · 暂时无法返回原场景。");return false;
                }
                map.RestoreSceneWater(id,p.Mode==PrisonKind.Gem?WeaponFallsInWater(back,1):p.Submerged);
                if(shared){ObserveForcedSharedStop(id);history.Insert(0,"原位附近空间不足，沿用强制共占。");}
                foreach(var item in carriedWeapons.Items)if(item.Ground.Dropped&&item.Ground.Scene==p.Scene)item.Ground.Scene=scene;
                if(monsterGroundWeapon.Dropped&&monsterGroundWeapon.Scene==p.Scene)monsterGroundWeapon.Scene=scene;
                foreach(var g in looseArmor.Values)if(g.Scene==p.Scene)g.Scene=scene;
            }
            map.ViewActorScene(0);SyncWeb();ObserveWaterBreathing();SyncTimedBuffs();
            history.Insert(0,"禁锢术 #"+p.Serial+"已解除。");
            return true;
        }finally{releasingPrison=false;}
    }
    void RefreshPrisons()
    {
        if(prisons.Count==0||releasingPrison)return;
        foreach(var p in new List<MagicPrison>(prisons.Values)){
            var g=p.Gem;
            if(p.Mode==PrisonKind.Gem&&g.Holder.HasValue){
                int id=g.Holder.Value;
                bool same=ReferenceEquals(g.Body,FriendsIdentity(id));
                if(same)CarryGlobe(g,id);
                if(!same||!HidingObserverAwake(id)||!LaughterAlive(id)||CurrentBeastBody(id)!=null)SetDownGlobe(g,g.Cell);
            }
            if(p.Key==PrisonKey.MonsterDeath&&combat.Hp==0||p.Key==PrisonKey.PlayerDeath&&combat.PlayerDead||
                p.Key==PrisonKey.Arrival&&map.SceneOf(p.Visitor)==p.HomeScene&&map.SceneBody(p.Visitor,out var pos,out int n)&&HitCell(pos,n,p.Destination))
                ReleasePrison(p);
        }
    }
    void HandleGem(MagicPrison p,int actor,int? recipient)
    {
        var g=p.Gem;
        if(rolling||!GlobeReady(actor)||!GlobeWithinReach(g,actor))return;
        if(g.Holder.HasValue){
            if(recipient.HasValue&&!CanPassGlobe(actor,recipient.Value))return;
        }else if(recipient!=actor||!CanTakeGlobe(actor)||WeaponFallsInWater(g.Cell,1)&&!ActorDiving(actor))return;
        if(!SpendGlobeInteraction(actor))return;
        if(recipient.HasValue)CarryGlobe(g,recipient.Value);
        else {CarryGlobe(g,actor);SetDownGlobe(g,g.Cell);}
    }
    void DrawPrisonStatus(int actor)
    {
        DrawExchanges(actor);
        if(prisons.Count==0)return;
        foreach(var p in new List<MagicPrison>(prisons.Values)){
            GUILayout.Label("禁锢术 #"+p.Serial+" · "+TransitActorName(p.Target)+" · "+cellNames[(int)p.Mode]+" · "+PrisonReason(p),small);
            if(p.Mode==PrisonKind.Gem){
                var c=p.Gem.Cell;
                GUILayout.Label("透明宝石 · "+(c.x+1)+"列"+(c.y+1)+"行"+(p.Gem.Holder.HasValue?" · "+TransitActorName(p.Gem.Holder.Value)+"持有":""),small);
                if(actor==p.Target){
                    foreach(int other in BreathActors())if(map.SceneOf(other)==p.Gem.Scene&&map.SceneBody(other,out var at,out int n)&&
                        VisibilityBetween(actor==0,c.x,c.y,1,at.x,at.y,n,remote:false,perceivedScene:p.Gem.Scene)<2)
                        GUILayout.Label("透过宝石看见"+TransitActorName(other)+"，距离"+BattleMap.BodyDistance(c,1,at,n)+"尺。",small);
                }
            }
            if(p.Key==PrisonKey.Witness&&!rolling&&GUILayout.Button("确认指定解除事件已发生",button)){
                ReleasePrison(p);return;
            }
            if(p.Mode!=PrisonKind.Gem||!GlobeReady(actor)||!GlobeWithinReach(p.Gem,actor))continue;
            if(!p.Gem.Holder.HasValue){
                if(GUILayout.Button("拾取微缩宝石 · 物件交互",button))HandleGem(p,actor,actor);
            }else{
                if(GUILayout.Button("放下微缩宝石 · 物件交互",button))HandleGem(p,actor,null);
                foreach(int other in BreathActors())if(CanPassGlobe(actor,other)&&GUILayout.Button("转交宝石给"+TransitActorName(other),button))
                    HandleGem(p,actor,other);
            }
        }
    }
    void DrawPrisonMap(Rect board)
    {
        foreach(var e in exchanges)if(e.Unit==null&&e.Position.Scene==map.Scene&&!e.Position.Holder.HasValue)GUI.Label(CellRect(board,e.Position.Cell),"物",centered);
        foreach(var p in prisons.Values){
            if(p.Mode==PrisonKind.Gem&&p.Gem.Scene==map.Scene&&!p.Gem.Holder.HasValue)
                GUI.Label(CellRect(board,p.Gem.Cell),"宝",centered);
            if(p.Separate&&p.Scene==map.Scene)
                GUI.Label(new Rect(board.x,board.y,board.width,28),"禁锢术 · "+cellNames[(int)p.Mode],centered);
        }
    }
}
