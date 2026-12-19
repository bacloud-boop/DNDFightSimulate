using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const int ElementTrigger=28;
    const string ElementTitle="咒唤元素";
    static readonly string[] ElementOptions={"气 · 闪电","土 · 雷鸣","火 · 火焰","水 · 寒冷"};
    static readonly int[] ElementTypes={7,12,5,4};
    sealed class ElementSpirit
    {
        public Vector2Int Cell;
        public int Scene,Slot,Element;
        public long Dc,Revision;
        public int? Captive;
        public object Identity;
    }
    ElementSpirit element;
    int elementChoice,elementVictim;
    bool elementPrompt;
    bool? elementAccept;
    bool ElementActive=>element!=null&&worldRounds<concentrationExpiresWorld;
    bool ElementHeld(int id)=>ElementActive&&element.Captive==id&&LaughterAlive(id)
        && ReferenceEquals(element.Identity,FriendsIdentity(id))&&!MovementFreedom(id);
    void RefreshElement()
    {
        if(element?.Captive is int id&&!ElementHeld(id))
        {
            element.Captive=null;
            element.Identity=null;
        }
    }
    void EndElement()
    {
        element=null;
        elementPrompt=false;
        startStatuses.RemoveAll(s=>s.Kind==ElementTrigger);
    }
    string ElementError(Vector2Int p)
    {
        if(worldRounds>long.MaxValue-100)return "世界时间超出范围。";
        if(map.IsContained(true)||!map.CanPlaceSummon(p,2))return "请指定空闲的2×2区域。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,2)>60)return "超出60尺施法距离。";
        return WallBetween(map.Player,map.PlayerSpaces,p,2)?"施法路径受阻。":"";
    }
    void DrawElementChoices()
    {
        elementChoice=GUILayout.SelectionGrid(elementChoice,ElementOptions,2,button);
        GUILayout.Label("元素灵体占地的起始列、行。施法后生物可以穿过该区域。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
    }
    void CastElement(Vector2Int p,int kind,int slot,int caster)
    {
        if(ElementError(p)!="")return;
        element=new ElementSpirit{Cell=p,Scene=map.Scene,Slot=slot,Element=kind,Dc=RouteSaveDc(caster),Revision=++wallRevision};
        concentrationSpell=ElementTitle;
        concentrationExpiresWorld=worldRounds+100;
        concentrationExpiresRound=int.MaxValue;
        history.Insert(0,ElementTitle+" · "+ElementOptions[kind]+"灵体显现，至多束缚一名生物。");
    }
    void DrawElementMap(Rect board)
    {
        if(panel=="spells"&&selectedSpellName=="Conjure Elemental"&&VisionPoint(out var p)&&p.x+1<map.Size&&p.y+1<map.Size)
            Fill(BodyRect(board,p,2),new Color(.38f,.83f,.94f,.45f));
        if(!ElementActive||element.Scene!=map.Scene)return;
        var box=BodyRect(board,element.Cell,2);
        Fill(box,new Color(.53f,.39f,.83f,.48f));
        GUI.Label(box,ElementOptions[element.Element]+(element.Captive.HasValue?"\n束缚中":""),small);
    }
    bool ElementCanCatch(int id) => ElementActive && !element.Captive.HasValue && map.SceneOf(id)==element.Scene
        && map.SameScene(0,id) && !map.IsContained(true) && (id!=-1||!map.IsContained(false))
        && !CharmBlocksHarm(0,id) && LaughterAlive(id) && ConjuredTargetVisible(true,id);
    void QueueElement(int id,bool repeat)
    {
        startStatuses.Add(new StartStatus{Kind=ElementTrigger,Actor=id,Revision=element.Revision,Group=repeat?1:0});
    }
    void ElementStart(int id)
    {
        if(!ElementActive)return;
        RefreshElement();
        if(ElementHeld(id)){QueueElement(id,true);return;}
        if(ElementCanCatch(id)&&map.SceneBody(id,out var p,out int n)
            &&BattleMap.BodyDistance(element.Cell,2,p,n)<=5&&!WallBetween(element.Cell,2,p,n)) QueueElement(id,false);
    }
    void ObserveElementMove(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(!ElementActive||element.Scene!=map.Scene||BattleMap.Overlap(from,oldN,element.Cell,2)
            ||!BattleMap.Overlap(to,n,element.Cell,2))return;
        RefreshElement();
        if(ElementCanCatch(id))QueueElement(id,false);
    }
    void DrawElementPrompt()
    {
        Surface(new Rect(430,255,740,340),paperTexture);
        GUILayout.BeginArea(new Rect(465,290,670,265));
        GUILayout.Label(ElementTitle+" · "+TransitActorName(elementVictim),heading);
        GUILayout.Label("是否要求该生物进行敏捷豁免？失败将受伤并被束缚。",small);
        if(GUILayout.Button("触发灵体",button))elementAccept=true;
        if(GUILayout.Button("放过本次机会",button))elementAccept=false;
        GUILayout.EndArea();
    }
    IEnumerator ResolveElement(StartStatus item)
    {
        if(!ElementActive||item.Revision!=element.Revision)yield break;
        int actor=item.Actor;
        bool repeat=item.Group==1;
        var spirit=element;
        if(repeat)
        {
            if(!ElementHeld(actor))yield break;
        }
        else
        {
            if(!ElementCanCatch(actor))yield break;
            elementVictim=actor;
            elementAccept=null;
            elementPrompt=true;
            try {while(!elementAccept.HasValue&&spirit==element)yield return null;}
            finally {elementPrompt=false;}
            if(elementAccept!=true||spirit!=element)yield break;
        }
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,spirit.Dc,failed,ElementTitle,1,spirit.Cell,2);
        if(spirit!=element)yield break;
        if(!failed.Contains(actor))
        {
            if(repeat)
            {
                spirit.Captive=null;
                spirit.Identity=null;
                SyncEntangleActors();
                SyncTimedBuffs();
                history.Insert(0,TransitActorName(actor)+"摆脱元素灵体的束缚。");
            }
            yield break;
        }
        int type=ElementTypes[spirit.Element];
        int count=(repeat?4:8)+spirit.Slot-5,sum=0;
        var rolls=new int[count];
        for(int i=0;i<count;i++)sum+=rolls[i]=Random.Range(1,9);
        yield return PresentRoll(8,rolls,ElementTitle+" · "+count+"d8 = "+sum+" "+DamageTypes.Names[type]);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,sum,DamageTypes.Names[type],ElementTitle,reduced);
        int amount=ApplyMappedAreaDamage(actor,0,reduced.Amount,type,ElementTitle,true);
        if(!repeat&&element==spirit&&LaughterAlive(actor)&&!MovementFreedom(actor))
        {
            spirit.Captive=actor;
            spirit.Identity=FriendsIdentity(actor);
            history.Insert(0,TransitActorName(actor)+"被元素灵体束缚，在自己回合开始时重复敏捷豁免。");
        }
        if(actor==0)yield return MaintainConcentration(amount);
        RefreshElement();
        SyncEntangleActors();
        SyncTimedBuffs();
        RefreshBestialSpirit();
        ReconcileFallenRescue();
        CheckBattleOutcome();
    }
}
