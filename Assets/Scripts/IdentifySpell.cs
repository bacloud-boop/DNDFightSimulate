using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string IdentifyName="Identify";
    // A cast keeps the actual body, piece of equipment or letter, never a mutable UI index.
    sealed class IdentifySubject
    {
        public int Actor;
        public object Body;
        public EquipmentObjectRecord Item;
        public Letter Manuscript;
        public string Name;
        public bool IsCreature=>Body!=null;
        public bool Same(IdentifySubject other)=>other!=null&&Actor==other.Actor&&
            ReferenceEquals(Body,other.Body)&&Item==other.Item&&Manuscript==other.Manuscript;
    }
    IdentifySubject identifyChoice;
    string identifyReport="";
    int identifyTab;

    void ResetIdentify()
    {
        identifyChoice=null;identifyReport="";identifyTab=0;
    }
    IdentifySubject IdentifyBody(int actor)=>new IdentifySubject{Actor=actor,Body=FriendsIdentity(actor),Name=TransitActorName(actor)};
    IdentifySubject IdentifyGear(EquipmentObjectRecord item)=>new IdentifySubject{Item=item,Name=item.Name+" #"+item.Id};
    string IdentifyContact(IdentifySubject target)
    {
        if(target==null)return "请选择要持续接触的生物或物件。";
        if(target.IsCreature){
            int actor=target.Actor;
            if(!ReferenceEquals(target.Body,FriendsIdentity(actor))||!map.SameScene(0,actor)||
                !HealingHandsCanTouch(0,actor)||actor!=0&&WallAttackBlocked(0,actor,spell:true))
                return "无法保持与该生物的接触。";
            if(ConcealedFromSensor(actor))return "该生物受到预言防护。";
            return "";
        }
        if(target.Manuscript!=null){
            if(!letters.Contains(target.Manuscript)||worldRounds>=target.Manuscript.Until)return "该手稿已消失。";
            return ScreenOnActor(SiteWard.Screen.Divination,0)?"密室阻止鉴定随身手稿。":"";
        }
        var item=target.Item;
        if(item==null||equipmentObjects.Find(item.Id)!=item||item.AnimatedActor.HasValue||item.Destroyed||
            !EquipmentObjectPose(item,out var pose)||!EquipmentInTouch(pose))return "无法保持与该装备的接触。";
        if(pose.Carrier!=0&&!pose.InternalContainer.HasValue&&
            (WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(pose.X/5+.5,pose.Y/5+.5))||
            pose.Carrier.HasValue&&!ShellTouchAllowed(0,pose.Carrier.Value)))return "物件与施法者之间有阻隔。";
        var p=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));
        if(Sequestered(item)||Signature(item.Id,true)?.ProtectedUntil>worldRounds||ScreenAt(SiteWard.Screen.Divination,pose.Scene,p,1))
            return "该物件受到预言防护。";
        return "";
    }
    string IdentifyError()
    {
        if(worldRounds>long.MaxValue-11)return "世界时间超出范围。";
        if(minuteCast?.Name==IdentifyName)return "正在持续施放鉴定术。";
        return IdentifyContact(identifyChoice);
    }
    void OfferIdentify(IdentifySubject target,string extra="")
    {
        if(IdentifyContact(target)!="")return;
        if(GUILayout.Button((target.Same(identifyChoice)?"✓ ":"")+target.Name+extra,button))identifyChoice=target;
    }
    void DrawIdentify()
    {
        GUILayout.Label("连续接触10轮。目标离开触及范围或受到预言防护时，施法中断。",small);
        int tab=GUILayout.SelectionGrid(identifyTab,new[]{"生物","物件"},2,button);
        if(tab!=identifyTab){identifyTab=tab;identifyChoice=null;}
        if(tab==0){
            foreach(int id in BreathActors())OfferIdentify(IdentifyBody(id));
        }else{
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)if(EquipmentObjectPose(item,out var pose))
                OfferIdentify(IdentifyGear(item)," · "+pose.Location);
            for(int i=0;i<letters.Count;i++)
                OfferIdentify(new IdentifySubject{Manuscript=letters[i],Name="随身手稿 #"+(i+1)});
        }
        if(identifyReport!="")GUILayout.Label("上次鉴定记录（施法完成时）\n"+identifyReport,small);
    }
    void BeginIdentify(IdentifySubject target)
    {
        if(IdentifyContact(target)!="")return;
        StartMinuteCasting(IdentifyName,()=>FinishIdentify(target)," · "+target.Name,contact:()=>IdentifyContact(target));
    }
    IEnumerator FinishIdentify(IdentifySubject target)
    {
        string error=IdentifyContact(target);
        if(error!=""){history.Insert(0,"鉴定中断 · "+error);yield break;}
        var names=new SortedSet<string>(StringComparer.Ordinal);
        string properties="";
        if(target.IsCreature)CollectBodySpells(target.Actor,names);
        else if(target.Manuscript!=null){
            names.Add("迷幻手稿");
            properties="随身文字受幻术保护，指定读者可阅读原文。";
        }else properties=IdentifyEquipment(target.Item,names);
        identifyReport=target.Name+" · "+(names.Count==0?"未发现持续法术":"持续法术有"+string.Join("、",names))+
            (properties==""?"":"。"+properties);
        history.Insert(0,"鉴定术 · "+identifyReport);
        yield break;
    }
}
