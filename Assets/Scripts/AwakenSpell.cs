using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string AwakenName="Awaken";
    const long AwakenCharmRounds=30L*DayRounds;
    sealed class Awakening
    {
        public object Identity;
        public string Language;
        public CharmEffects.Entry Charm;
        public int Attitude;
    }
    sealed class AwakeningChoice
    {
        public int Actor,Scene,Kind;
        public Vector2Int Cell;
        public string Language;
        public object Identity;
    }
    int awakenActor=-1,awakenKind;
    string awakenLanguage="通用语";
    readonly Dictionary<int,Awakening> awakenings=new Dictionary<int,Awakening>();
    readonly Dictionary<int,AwakenedPlant> awakenedPlants=new Dictionary<int,AwakenedPlant>();
    void ResetAwakening()
    {
        attributes.AwakenedIntelligence=monsterAttributes.AwakenedIntelligence=false;
        awakenings.Clear();awakenedPlants.Clear();awakenKind=0;awakenActor=-1;awakenLanguage="通用语";
    }
    Awakening Awakened(int actor)=>awakenings.TryGetValue(actor,out var status)&&
        ReferenceEquals(status.Identity,FriendsIdentity(actor))?status:null;
    bool AwakenedIntelligence(int actor)=>Awakened(actor)!=null;
    bool SharesAwakenedLanguage(int a,int b)
    {
        var x=Awakened(a);var y=Awakened(b);
        return a==0&&y!=null||b==0&&x!=null||x!=null&&y!=null&&x.Language==y.Language;
    }
    AwakeningChoice CaptureAwakening()
    {
        var c=new AwakeningChoice{Actor=awakenActor,Kind=awakenKind,Language=awakenLanguage.Trim(),
            Identity=FriendsIdentity(awakenActor),Scene=map.SceneOf(0)};
        if(c.Kind!=0&&!VisionPoint(out c.Cell))c.Cell=new Vector2Int(-1,-1);
        return c;
    }
    bool Awakenable(int id)
    {
        if(!LaughterAlive(id)||!map.SameScene(0,id))return false;
        int type=MagicalType(id);
        return (type==1||type==12)&&TransformationAbility(id,4)<=3;
    }
    string AwakeningError(AwakeningChoice c,bool finished=false)
    {
        if(worldRounds>long.MaxValue-AwakenCharmRounds-(finished?0:4800))return "世界时间超出范围。";
        if(!finished&&minuteCast?.Name==AwakenName)return "正在施放启蒙术。";
        if(c.Language=="")return "请填写一门施法者掌握的语言。";
        if(!charms.CanAdd(worldRounds,1,AwakenCharmRounds))return "魅惑记录已满。";
        if(c.Kind!=0)return NaturalPlantError(c,finished);
        if(c.Identity==null||!ReferenceEquals(c.Identity,FriendsIdentity(c.Actor))||!Awakenable(c.Actor))
            return "目标须为智力不超过3的野兽或植物生物。";
        if(c.Actor>0&&(bestialSpirit.Active&&bestialSpirit.Unit.Id==c.Actor||animatedObjects.ContainsKey(c.Actor)))
            return "开始持续施法会结束维持该目标的专注。";
        if(finished&&(!HealingHandsCanTouch(0,c.Actor)||c.Actor!=0&&WallAttackBlocked(0,c.Actor,spell:true)))
            return "施法完成时必须能触及目标。";
        return "";
    }
    void DrawAwakening()
    {
        GUILayout.Label("施法8小时，完成时触碰目标。智力变为10，并学会一门你掌握的语言。",small);
        awakenLanguage=GUILayout.TextField(awakenLanguage,40,fieldStyle);
        awakenKind=GUILayout.SelectionGrid(awakenKind,new[]{"生物","自然灌木","自然树木"},3,button);
        if(awakenKind==0){
            foreach(int id in BreathActors())if(Awakenable(id)&&
                GUILayout.Button((awakenActor==id?"✓ ":"")+TransitActorName(id)+" · 智力"+TransformationAbility(id,4),button))awakenActor=id;
        }else{
            DrawSurveyPoint(awakenKind==1?"灌木所在格":"树木占地左上格（3×3）");
            GUILayout.Label("选择有自然植物的陆地空位。植物苏醒后是独立中立生物，魅惑不赋予指挥权。",small);
        }
    }
    IEnumerator FinishAwakening(AwakeningChoice c)
    {
        string error=AwakeningError(c,true);
        if(error!=""){history.Insert(0,"启蒙术未生效 · "+error);yield break;}
        int id=c.Actor;
        if(c.Kind!=0){
            id=GrowAwakenedPlant(c);
            if(id==0){history.Insert(0,"启蒙术未生效 · 植物没有合法占地。");yield break;}
        }
        var status=new Awakening{Identity=FriendsIdentity(id),Language=c.Language,Attitude=id==-1?2:0};
        awakenings[id]=status;
        if(id==0||id==-1)(id==0?attributes:monsterAttributes).AwakenedIntelligence=true;
        if(id!=0&&!NewCharmImmune(id,0))
            status.Charm=charms.Add("启蒙术",0,id,worldRounds,AwakenCharmRounds,false,false);
        history.Insert(0,"启蒙术 · "+TransitActorName(id)+"智力变为10，学会"+c.Language+
            (status.Charm==null?"。":"，受魅惑至多30天。"));
    }
    void DrawAwakenedContacts()
    {
        foreach(var pair in awakenings){
            int id=pair.Key;var status=pair.Value;
            if(Awakened(id)==null||!LaughterAlive(id))continue;
            GUILayout.Label(TransitActorName(id)+" · 已启蒙 · "+status.Language,small);
            if(status.Charm!=null&&charms.Contains(status.Charm)&&worldRounds<status.Charm.Expires){
                GUILayout.Label("启蒙魅惑剩余"+(status.Charm.Expires-worldRounds)+"轮，施法者或盟友造成伤害后提前结束。",small);
            }else if(id!=0){
                GUILayout.Label("魅惑结束后的社交态度（由玩家代为裁定）",small);
                status.Attitude=GUILayout.SelectionGrid(status.Attitude,influenceAttitudes,3,button);
                if(listener==id)animalAttitude=status.Attitude;
            }
        }
    }
}
