using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string ScrySpell="Scrying",ScryTitle="探知术";
    static readonly string[] scryKnowledgeChoices={"听说过 +5","见过 ±0","熟悉 −5"};
    static readonly string[] scryLinkChoices={"无 ±0","肖像 −2","随身物 −4","身体部分 −10"};
    static readonly int[] scryLinks={0,-2,-4,-10};
    static readonly string[] scryOffsetChoices={"左上","上","右上","左","同格","右","左下","下","右下"};
    sealed class ScryTarget
    {
        public bool Place;
        public int Actor,SaveModifier,Direction,Distance;
        public object Identity;
        public Vector2Int Cell;
        public long Dc;
    }
    bool scryLocation;
    int scryActor=-1,scryKnowledge,scryLink,scryOffset=4,scryDistance;
    readonly Dictionary<int,(object Identity,long Until)> scryLocks=new Dictionary<int,(object,long)>();
    readonly Dictionary<int,HashSet<Vector2Int>> seenPlaces=new Dictionary<int,HashSet<Vector2Int>>();
    static int ScryModifier(int knowledge,int link)=>5-knowledge*5+scryLinks[link];
    void ResetScrying()
    {
        scryLocation=false;scryActor=-1;scryKnowledge=scryLink=scryDistance=0;scryOffset=4;
        scryLocks.Clear();seenPlaces.Clear();
    }
    bool CanRecordPlace()=>map.OnScene(0)&&map.Locked&&!map.IsContained(true)&&!combat.PlayerDead&&
        combat.PlayerHp>0&&!combat.ConditionIncapacitated(true);
    bool SeenScryPlace(Vector2Int cell)=>seenPlaces.TryGetValue(map.Scene,out var cells)&&cells.Contains(cell);
    void ObservePlaces()
    {
        if(!CanRecordPlace())return;
        if(!seenPlaces.TryGetValue(map.Scene,out var cells))seenPlaces[map.Scene]=cells=new HashSet<Vector2Int>();
        if(cells.Count==map.Size*map.Size)return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            if(!cells.Contains(p)&&VisibilityAt(true,p,1)<2)cells.Add(p);
        }
    }
    bool ScryLocked(int actor)=>scryLocks.TryGetValue(actor,out var value)&&value.Until>worldRounds&&
        ReferenceEquals(value.Identity,FriendsIdentity(actor));
    bool ScrySubject(int actor)=>ContactAlive(actor)&&map.SameScene(0,actor)&&!ConcealedFromSensor(actor)&&
        !ScryLocked(actor)&&!(bestialSpirit.Active&&bestialSpirit.Unit.Id==actor)&&
        !(actor>0&&Animated(FindSummon(actor))!=null);
    ScryTarget CaptureScry()=>new ScryTarget{Place=scryLocation,Actor=scryActor,Cell=SelectedSpellPoint(),
        Identity=FriendsIdentity(scryActor),Direction=scryOffset,Distance=scryDistance+1,
        SaveModifier=ScryModifier(scryKnowledge,scryLink)};
    string ScryError()
    {
        if(worldRounds>long.MaxValue-14500)return "世界时间超出范围。";
        if(!map.OnScene(0))return "请切回施法者所在位面。";
        if(scryLocation){
            if(!VisionPoint(out var p)||!(SeenScryPlace(p)||CanRecordPlace()&&VisibilityAt(true,p,1)<2))
                return "只能指定在当前位面见过的地点。";
            return SensorShield(p)||WardAt(p)?"该地点受预言防护。":"";
        }
        if(ScryLocked(scryActor))return "目标上次成功豁免后尚未满24小时。";
        return ScrySubject(scryActor)?"":"请选择同位面且未受预言防护的生物。";
    }
    void DrawScry()
    {
        scryLocation=GUILayout.SelectionGrid(scryLocation?1:0,new[]{"追踪生物","固定地点"},2,button)==1;
        if(scryLocation){
            DrawSurveyPoint("本场见过的地点");
            return;
        }
        foreach(int id in Correspondents()){
            bool old=GUI.enabled;
            GUI.enabled=old&&ScrySubject(id);
            if(GUILayout.Button((scryActor==id?"✓ ":"")+TransitActorName(id)+(ScryLocked(id)?" · 豁免保护":""),button)&&scryActor!=id){
                scryActor=id;scryKnowledge=FamiliarContact(id)?1:0;scryLink=0;
            }
            GUI.enabled=old;
        }
        GUILayout.Label("选择了解程度及持有的一种关联物，修正目标的感知豁免。",small);
        scryKnowledge=GUILayout.SelectionGrid(scryKnowledge,scryKnowledgeChoices,3,button);
        scryLink=GUILayout.SelectionGrid(scryLink,scryLinkChoices,2,button);
        GUILayout.Label("感官相对目标的方位（跟随移动，始终在10尺内）",small);
        scryOffset=GUILayout.SelectionGrid(scryOffset,scryOffsetChoices,3,button);
        if(scryOffset%2==1)scryDistance=GUILayout.SelectionGrid(scryDistance,new[]{"5尺","10尺"},2,button);
    }
    void BeginScry(ScryTarget target,int caster)
    {
        target.Dc=RouteSaveDc(caster);
        int scene=map.SceneOf(0);
        if(target.Place){
            if(!seenPlaces.TryGetValue(scene,out var cells))seenPlaces[scene]=cells=new HashSet<Vector2Int>();
            cells.Add(target.Cell);
        }
        sensor=new RemoteSensor{Scene=scene,Fixed=true,Scry=target,Casting=new AnimateDeadCasting(combat.PlayerRound,worldRounds,100)};
        concentrationSpell="探知术（施法中）";
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+101;
        if(wishCasting){instantMinute=()=>FinishScry(true);return;}
        history.Insert(0,"开始探知术，须维持专注并连续施法100回合。");
    }
    // A mobile sensor is intangible. Its requested offset is relative to the edge of the target footprint.
    bool SyncScryPosition(RemoteSensor eye)
    {
        var target=eye.Scry;
        if(target.Place){
            eye.Cell=target.Cell;
            return !WardAt(eye.Cell)&&!SensorShield(eye.Cell);
        }
        int actor=target.Actor;
        if(!ReferenceEquals(target.Identity,FriendsIdentity(actor))||!ScrySubject(actor)||
            !map.SceneBody(actor,out var p,out int size))return false;
        int dx=target.Direction%3-1,dy=target.Direction/3-1;
        int step=dx*dy!=0?1:target.Distance;
        int x=p.x+(dx==0?(size-1)/2:dx<0?-step:size-1+step);
        int y=p.y+(dy==0?(size-1)/2:dy<0?-step:size-1+step);
        var next=new Vector2Int(Math.Max(0,Math.Min(x,map.Size-1)),Math.Max(0,Math.Min(y,map.Size-1)));
        if(SensorShield(next)||eye.Positioned&&SensorCrossing(eye.Cell,next))return false;
        eye.Cell=next;eye.Positioned=true;
        return true;
    }
    bool ScryDue=>sensor?.Scry!=null&&sensor.Casting!=null&&worldRounds>=sensor.Casting.Finish;
    IEnumerator FinishScry(bool instant=false)
    {
        if(!instant&&!ScryDue||sensor?.Scry==null)yield break;
        var eye=sensor;
        var target=eye.Scry;
        var clock=eye.Casting;
        bool busy=rolling;rolling=true;
        try{
            if(!instant&&!clock.Ready(worldRounds)||!PlayerCanSustainCast||eye.Scene!=map.SceneOf(0)||!SyncScryPosition(eye)){
                EndConcentration("探知术未完成或目标已不可探知");yield break;
            }
            if(!target.Place){
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(target.Actor,0,target.Dc,failed,"探知术 · 目标感到不安",3,
                    effectModifier:target.SaveModifier);
                if(sensor!=eye)yield break;
                if(!failed.Contains(target.Actor)){
                    scryLocks[target.Actor]=(target.Identity,worldRounds+14400);
                    EndConcentration("目标豁免成功，24小时内不能再次对其使用探知术");yield break;
                }
                if(!SyncScryPosition(eye)){EndConcentration("目标已不可探知");yield break;}
            }
            concentrationSpell=ScryTitle;concentrationExpiresWorld=(instant?worldRounds:clock.Finish)+100;
            eye.Casting=null;
            history.Insert(0,"探知术的隐形感官已建立，可同时看见和听见，专注至多10分钟。");
        }finally{rolling=busy;}
    }
    void DrawScryReport()
    {
        GUILayout.Label("探知术 · "+GridName(sensor.Cell)+(sensor.Scry.Place?" · 固定":" · 跟随"+TransitActorName(sensor.Scry.Actor))+
            " · 剩余"+(concentrationExpiresWorld-worldRounds)*6+"秒",small);
        GUILayout.Label("感官隐形且无实体，能看见隐形物件的观察者可见拳头大小的发光球体。",small);
        foreach(int id in BreathActors()){
            if(!map.SceneBody(id,out var p,out int n))continue;
            bool sight=SensorSight(p.x,p.y,n,ActorInvisible(id),id)<2,heard=SensorHears(id);
            if(sight||heard)GUILayout.Label((sight?heard?"看见并听见":"看见":"听见")+TransitActorName(id)+(sight?" · "+GridName(p):""),small);
        }
    }
}
