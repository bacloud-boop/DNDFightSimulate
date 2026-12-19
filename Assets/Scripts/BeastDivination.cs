using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    int sharedBeast=-1;
    bool sharedWilling;
    string soughtNature="野兽";
    string BeastSenseError(int id,bool willing)
    {
        if(!willing)return "请确认野兽自愿。";
        if(!LaughterAlive(id)||MagicalType(id)!=1||!HealingHandsCanTouch(0,id)||Nondetected(id))
            return "需要接触可被预言法术选取的野兽。";
        if(id>0&&(bestialSpirit.Active&&id==bestialSpirit.Unit.Id||Animated(FindSummon(id))!=null))
            return "新的专注将使该目标消失。";
        return SurveyError(600);
    }
    void DrawBeastSense()
    {
        foreach(int id in BreathActors())if(BeastSenseError(id,true)==""&&
            GUILayout.Button((sharedBeast==id?"✓ ":"")+TransitActorName(id),button)&&id!=sharedBeast){
                sharedBeast=id;sharedWilling=false;
            }
        sharedWilling=GUILayout.Toggle(sharedWilling,"确认野兽自愿共享感官",label);
    }
    void ShareSenses(int id)
    {
        if(BeastSenseError(id,true)!="")return;
        sensor=new RemoteSensor{Animal=id,Identity=FriendsIdentity(id),Scene=map.Scene};
        concentrationSpell="野兽感官";concentrationExpiresWorld=worldRounds+600;concentrationExpiresRound=int.MaxValue;
        history.Insert(0,"野兽感官 · 同时使用自身和"+TransitActorName(id)+"的感官。");
    }
    bool AnimalSensing(int animal)=>map.OnScene(animal)&&map.SameScene(0,animal)&&
        ReferenceEquals(sensor.Identity,FriendsIdentity(animal))&&HidingObserverAwake(animal);
    int AnimalSight(int id,double x,double y,int size,bool invisible,int? target)
    {
        if(!AnimalSensing(id)||id==0||!map.SceneBody(id,out var p,out int n))return 2;
        if(id==-1)return VisibilityBetween(false,p.x,p.y,n,x,y,size,invisible,remote:false);
        if(id!=BattleMap.RescueId){
            var unit=FindSummon(id);
            return unit!=null&&SpiritSeesAt(unit,target??0,p.x,p.y,x,y,size,pointTarget:!target.HasValue)?0:2;
        }
        int range=BodyDarkvision(id,rescueCarrier.Species.Darkvision,0),blind=BodyBlindsight(id);
        for(int a=0;a<n;a++)for(int b=0;b<n;b++)for(int i=0;i<size;i++)for(int j=0;j<size;j++){
            double ax=(p.x+a)*5,ay=(p.y+b)*5,bx=(x+i)*5,by=(y+j)*5;
            if(WallSight(ax,ay,bx,by))continue;
            if(blind>0&&VisionState.Distance(ax,ay,bx,by)<=blind)return 0;
            if(!ActorOtherBlinded(id)&&!invisible&&!CloudBlocks(id,ax,ay,bx,by)&&vision.Quality(ax,ay,bx,by,range,worldRounds)<2)return 0;
        }
        return 2;
    }
    void DrawNatureSearch()
    {
        GUILayout.Label("输入种类或选择训练场内支持的野兽。自定义木桩可填写野兽或植物。",small);
        soughtNature=GUILayout.TextField(soughtNature,fieldStyle);
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("野兽",button))soughtNature="野兽";
        if(GUILayout.Button("植物",button))soughtNature="植物";
        GUILayout.EndHorizontal();
        int i=0;
        foreach(var attack in BeastAttack.Supported){
            if(i%3==0)GUILayout.BeginHorizontal();
            if(GUILayout.Button(attack.Chinese,button))soughtNature=attack.Chinese;
            if(++i%3==0)GUILayout.EndHorizontal();
        }
        if(i%3!=0)GUILayout.EndHorizontal();
    }
    string NatureReport(string kind)
    {
        int nearest=int.MaxValue;
        string bearing="";
        foreach(int id in BreathActors()){
            if(ConcealedFromSensor(id)||!map.SameScene(0,id)||!map.SceneBody(id,out var p,out int n))continue;
            int type=MagicalType(id);
            if(type!=1&&type!=12)continue;
            var beast=CurrentBeastBody(id);
            string species=beast==null||type!=1?CreatureProfile.TypeNames[type]:beast.name;
            if(kind!=species&&kind!=CreatureProfile.TypeNames[type]&&kind!=BeastAttack.Find(species)?.Chinese&&
                (type!=1||id<=0||kind!=TransitActorName(id)))continue;
            int d=BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n);
            if(d>7500||d>=nearest)continue;
            nearest=d;
            bearing=Direction(p.x-map.Player.x+(n-map.PlayerSpaces)*.5,p.y-map.Player.y+(n-map.PlayerSpaces)*.5);
        }
        return nearest==int.MaxValue?"未感知到指定种类。":kind+" · "+bearing+" · "+nearest+"尺";
    }
}
