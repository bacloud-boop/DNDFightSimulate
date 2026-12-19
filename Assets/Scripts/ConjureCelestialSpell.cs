using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const int CelestialTrigger=29,CelestialGroup=11;
    const string CelestialTitle="咒唤圣光";
    sealed class CelestialPillar
    {
        public Vector2Int Cell;
        public int Scene,Slot,Modifier,Remaining;
        public long Dc,Revision,MoveTurn=-1;
        public readonly Dictionary<int,long> Last=new Dictionary<int,long>();
    }
    CelestialPillar pillar;
    bool pillarPrompt,pillarRequired;
    int pillarTarget,pillarChoice;
    bool PillarActive=>pillar!=null&&worldRounds<concentrationExpiresWorld;
    bool InPillar(Vector2Int p,int n)=>BattleMap.BodyDistance(p,n,pillar.Cell,1)<=10&&!WallBetween(pillar.Cell,1,p,n);
    bool PillarEligible(int actor)=>PillarActive&&map.SceneOf(actor)==pillar.Scene&&map.SameScene(0,actor)
        &&(!pillar.Last.TryGetValue(actor,out var last)||last!=terrainTurn)&&LaughterAlive(actor)
        &&!map.IsContained(true)&&(actor!=-1||!map.IsContained(false))&&ConjuredTargetVisible(true,actor);
    bool PillarEndAvailable(int actor)=>PillarEligible(actor)&&map.SceneBody(actor,out var p,out int n)&&InPillar(p,n);

    void EndPillar()
    {
        if(pillar==null)return;
        pillar=null;
        pillarPrompt=false;
        vision.ClearLightGroup(CelestialGroup);
        startStatuses.RemoveAll(e=>e.Kind==CelestialTrigger);
        if(panel=="pillar")panel="";
    }
    void UpdatePillarLight()
    {
        if(PillarActive&&pillar.Scene==0)
            vision.SetLightGroup(CelestialGroup,new[]{new[]{pillar.Cell.x*5.0,pillar.Cell.y*5.0}},10,10,
                pillar.Slot,concentrationExpiresWorld,worldRounds);
    }
    string PillarError()
    {
        if(worldRounds>long.MaxValue-100)return "世界时间超出范围。";
        if(map.IsContained(true))return "吞咽内部无法放置光柱。";
        if(!VisionPoint(out var p)||map.DistanceToCell(true,p)>90)return "请选择90尺内的中心格。";
        return WallBetween(map.Player,map.PlayerSpaces,p,1)?"施法路径受阻。":"";
    }
    void DrawPillarChoices()
    {
        GUILayout.Label("光柱中心列、行。施放时须为范围内每名可见生物分别选择治疗或灼烧。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
    }
    IEnumerator CastPillar(Vector2Int p,int caster,int slot)
    {
        pillar=new CelestialPillar{Cell=p,Scene=map.Scene,Slot=slot,Revision=++wallRevision,
            Dc=RouteSaveDc(caster),Modifier=AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)])};
        concentrationSpell=CelestialTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+100;
        UpdatePillarLight();
        foreach(int actor in BreathActors())QueuePillar(actor,true);
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
    }
    void QueuePillar(int actor,bool required=false)
    {
        if(!PillarEndAvailable(actor)||startStatuses.Exists(s=>s.Kind==CelestialTrigger&&s.Actor==actor))return;
        startStatuses.Add(new StartStatus{Kind=CelestialTrigger,Actor=actor,Revision=pillar.Revision,Group=required?1:0,Origin=pillar.Cell});
    }
    void ObservePillarMove(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(PillarActive&&(oldN==0||!InPillar(from,oldN))&&InPillar(to,n))QueuePillar(id);
    }
    void DrawPillarPrompt()
    {
        Surface(new Rect(435,245,730,410),paperTexture);
        GUILayout.BeginArea(new Rect(475,275,650,350));
        GUILayout.Label(CelestialTitle+" · "+TransitActorName(pillarTarget),heading);
        if(GUILayout.Button("治疗之光 · "+(pillar.Slot-3)+"d12 加施法调整值",button))pillarChoice=1;
        bool old=GUI.enabled;
        GUI.enabled=old&&!CharmBlocksHarm(0,pillarTarget);
        if(GUILayout.Button("灼热之光 · "+(pillar.Slot-1)+"d12 光耀，敏捷豁免成功减半",button))pillarChoice=2;
        GUI.enabled=old;
        if(!pillarRequired&&GUILayout.Button("此次不触发",button))pillarChoice=3;
        GUILayout.EndArea();
    }
    IEnumerator ResolvePillar(StartStatus item)
    {
        int id=item.Actor;
        if(!PillarEligible(id)||item.Revision!=pillar.Revision)yield break;
        var active=pillar;
        pillarTarget=id;
        pillarChoice=0;
        pillarRequired=item.Group==1;
        pillarPrompt=true;
        try {while(pillarChoice==0&&active==pillar)yield return null;}
        finally {pillarPrompt=false;}
        if(active!=pillar||pillarChoice==3||!PillarEligible(id))yield break;
        bool heal=pillarChoice==1;
        if(!heal&&CharmBlocksHarm(0,id))yield break;
        active.Last[id]=terrainTurn;
        var failed=new HashSet<int>();
        if(!heal)yield return RollMappedAbilitySave(id,0,active.Dc,failed,CelestialTitle,1,item.Origin);
        int count=active.Slot-(heal?3:1),sum=0;
        var rolls=new int[count];
        for(int i=0;i<count;i++)sum+=rolls[i]=Random.Range(1,13);
        yield return PresentRoll(12,rolls,(heal?"治疗之光":"灼热之光")+" · "+count+"d12 = "+sum);
        if(heal)
        {
            int amount=RollHealingAmount(id,Mathf.Max(0,sum+active.Modifier),12*count+active.Modifier);
            int restored=HealRegenerationTarget(id,amount);
            history.Insert(0,"治疗之光 · "+TransitActorName(id)+"恢复 "+restored+" HP。");
            yield break;
        }
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,sum,"光耀",CelestialTitle,reduced);
        bool full=failed.Contains(id);
        int damage=ApplyMappedAreaDamage(id,0,full?reduced.Amount:reduced.Amount/2,11,CelestialTitle,full);
        if(id==0)yield return MaintainConcentration(damage);
        RefreshBestialSpirit();
        ReconcileFallenRescue();
        CheckBattleOutcome();
    }

    void AllowPillarMovement()
    {
        if(!PillarActive||pillar.MoveTurn==terrainTurn)return;
        pillar.MoveTurn=terrainTurn;
        pillar.Remaining=30;
    }
    string PillarMoveError(out Vector2Int target)
    {
        target=default;
        if(!PillarActive||terrainActor!=0||!PlayerTurnAllowed||!combat.PlayerMovementReady||rolling||
            map.Scene!=pillar.Scene||!map.OnScene(0)||map.IsContained(true))return "当前不能移动光柱。";
        if(pillar.MoveTurn!=terrainTurn||pillar.Remaining==0)return "本回合需先移动，且光柱须有剩余移动距离。";
        if(!VisionPoint(out target))return "落点须在地图内。";
        int feet=BattleMap.FeetBetween(pillar.Cell,target);
        if(feet<1||feet>pillar.Remaining)return "请选择剩余距离内的另一格。";
        return WallBetween(pillar.Cell,1,target,1)?"光柱路径被墙阻挡。":"";
    }
    void DrawPillarControl()
    {
        if(!PillarActive){panel="";return;}
        Surface(new Rect(350,110,900,745),paperTexture);
        if(Btn(new Rect(1140,125,90,46),"关闭",!rolling)){panel="";return;}
        GUILayout.BeginArea(new Rect(375,190,390,620));
        GUILayout.Label("移动光柱",heading);
        GUILayout.Label("本回合可移动 "+(pillar.MoveTurn==terrainTurn?pillar.Remaining:0)+" / 30尺，选择目标列、行。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        string error=PillarMoveError(out var target);
        if(error!="")GUILayout.Label(error,small);
        else if(GUILayout.Button("移动光柱",button))StartCoroutine(MovePillar());
        GUILayout.EndArea();
        Rect board=new Rect(800,250,400,400);
        DrawMap(board,false);
        if(map.Inside(target,1))Fill(CellRect(board,target),new Color(.9f,.8f,.1f,.55f));
    }
    IEnumerator MovePillar()
    {
        if(PillarMoveError(out var target)!="")yield break;
        var active=pillar;
        var previous=active.Cell;
        var meter=map.RouteMeter(previous,target,false);
        rolling=true;
        panel="";
        try
        {
            foreach(var p in BattleMap.MovementAnchors(previous,target))
            {
                if(active!=pillar||!PillarActive)break;
                active.Remaining-=meter.Next(BattleMap.FeetBetween(previous,p),false,false);
                active.Cell=p;
                UpdatePillarLight();
                foreach(int id in BreathActors())
                    if(map.SceneBody(id,out var pos,out int n)&&
                        (BattleMap.BodyDistance(previous,1,pos,n)>10||WallBetween(previous,1,pos,n)))QueuePillar(id);
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                previous=p;
            }
        }
        finally {rolling=false;}
    }
    void DrawPillarMap(Rect board)
    {
        if(!PillarActive||pillar.Scene!=map.Scene)return;
        for(int x=0;x<map.Size;x++)for(int y=0;y<map.Size;y++)
        {
            var p=new Vector2Int(x,y);
            if(InPillar(p,1))Fill(CellRect(board,p),new Color(1,.93f,.5f,.31f));
        }
        GUI.Label(CellRect(board,pillar.Cell),"光",small);
    }
}
