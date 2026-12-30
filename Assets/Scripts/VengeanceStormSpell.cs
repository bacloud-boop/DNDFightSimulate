using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string VengeanceName="Storm of Vengeance";
    sealed class VengeanceStorm
    {
        public int Scene,Stage=1;
        public long Dc,Until,LastTurn;
        public Vector2Int Origin;
        public readonly HashSet<int> Deaf=new HashSet<int>();
    }
    VengeanceStorm tempest;
    bool TempestLive=>tempest!=null&&worldRounds<tempest.Until;
    bool HurricaneHere=>TempestLive&&tempest.Scene==map.Scene&&tempest.Stage>=5;
    bool TempestDeaf(int id)=>TempestLive&&tempest.Deaf.Contains(id);
    // The largest arena fits inside any 300-foot radius centered on it.
    bool InTempest(int actor)
    {
        if(!TempestLive||map.SceneOf(actor)!=tempest.Scene||!map.OnScene(actor)||
            InsideActor(map,actor).HasValue||InOrb(actor))return false;
        return tempest.Stage==1||tempest.Stage==3||!ActorDiving(actor);
    }
    bool TempestWind(int actor)=>TempestLive&&tempest.Stage>=5&&InTempest(actor);
    bool ExposedToStorm(EquipmentObjectRecord item)
    {
        if(!TempestLive||item==null||item.Integrity==null||item.Destroyed||item.AnimatedActor.HasValue||
            !EquipmentObjectPose(item,out var pose)||pose.Scene!=tempest.Scene||pose.InternalContainer.HasValue||
            pose.Melded||pose.Hidden||pose.Submerged&&tempest.Stage!=3)return false;
        if(pose.Carrier.HasValue)return HeatContact(item).HasValue&&InTempest(pose.Carrier.Value);
        return LooseGround(item)?.Dropped==true;
    }
    string TempestError()
    {
        if(worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(!VisionPoint(out var p)||!InSpellPath(p,1,1500,false))return "选择1500尺内路径畅通的风暴中心。";
        return CharmSafeCircle(0,p,1,300)?"":CharmTargetError;
    }
    IEnumerator BeginTempest(Vector2Int p,int caster)
    {
        StartMotionFocus("复仇风暴",10);
        tempest=new VengeanceStorm{Scene=map.Scene,Origin=p,Until=worldRounds+10,Dc=RouteSaveDc(caster),LastTurn=terrainTurn};
        yield return StormPulse(tempest);
    }
    IEnumerator NextStormRound()
    {
        var s=tempest;
        if(!TempestLive||s.Stage>=10||s.LastTurn==terrainTurn)yield break;
        s.LastTurn=terrainTurn;s.Stage++;
        int savedScene=map.Scene;map.ViewScene(s.Scene);
        try{yield return StormPulse(s);}finally{map.ViewScene(savedScene);}
    }
    IEnumerator StormPulse(VengeanceStorm s)
    {
        int stage=s.Stage;
        if(stage==5){
            vision.Zones.RemoveAll(z=>z.Fog);
            if(stinkingCloud.Scene==map.Scene&&stinkingCloud.Active(worldRounds))EndStinkingCloud();
            if(CloudActive&&surfaceHazard.Scene==map.Scene)EndSurfaceHazard();
            history.Insert(0,"暴风与冰雨 · 水面及陆地成为困难地形，重度遮蔽，无法使用远程武器。");
        }
        var actors=BreathActors().FindAll(InTempest);
        var items=new List<EquipmentObjectRecord>();
        if(stage==2||stage==3){
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)if(ExposedToStorm(item))items.Add(item);
        }
        if(stage==3){
            foreach(int id in new List<int>(actors))if(CharmBlocksHarm(0,id))actors.Remove(id);
            yield return ChooseStormBolts(actors,items);
        }
        if(tempest!=s||actors.Count+items.Count==0)yield break;
        var failed=new HashSet<int>();
        string label="复仇风暴 · 第"+stage+"轮"+(stage==1?"雷鸣":stage==2?"酸雨":stage==3?"闪电":stage==4?"冰雹":"冰雨");
        int type=stage==1?12:stage==2?3:stage==3?7:stage==4?0:4;
        if(stage==1||stage==3)foreach(int id in actors)
            yield return RollMappedAbilitySave(id,0,s.Dc,failed,label,stage==1?2:1,s.Origin);
        if(stage==1){
            actors.RemoveAll(id=>!failed.Contains(id));
            foreach(int id in actors)s.Deaf.Add(id);
            if(actors.Count==0){history.Insert(0,"雷鸣阶段所有目标均通过体质豁免。");yield break;}
        }
        int count=stage==2?4:stage==3?10:stage<5?2:1,sum=0;
        var rolls=new int[count];for(int i=0;i<count;i++){rolls[i]=Random.Range(1,7);sum+=rolls[i];}
        dice=label;yield return PresentRoll(6,rolls,label+" · "+sum+"点"+DamageTypes.Names[type]);
        var reduced=new RayDamage();yield return ReduceRayDamage(true,sum,DamageTypes.Names[type],label,reduced);
        int self=0;outcomeDeferDepth++;
        try{
            foreach(int id in actors){
                bool full=stage!=3||failed.Contains(id);
                int actual=ApplyMappedAreaDamage(id,0,full?reduced.Amount:reduced.Amount/2,type,label,
                    stage==3||stage==1?(bool?)full:null);
                if(id==0)self=actual;
            }
            foreach(var item in items){
                long amount=item.Integrity.EligibleDamage(reduced.Raw);
                if(amount>0)objectOverflows.Enqueue(new ObjectOverflow{Item=item,Damage=amount,Reason=label});
            }
            if(objectOverflows.Count>0){yield return DrainObjectOverflows();SyncTimedBuffs();}
            if(self>0)yield return MaintainConcentration(self);
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }

    sealed class BoltChoice
    {
        public readonly HashSet<int> Actors=new HashSet<int>(),Items=new HashSet<int>();
        public List<int> Available;
        public List<EquipmentObjectRecord> Gear;
        public bool Done;
        public int Count=>Actors.Count+Items.Count;
        public void Toggle(HashSet<int> selected,int id)
        {
            if(!selected.Remove(id)&&Count<6)selected.Add(id);
        }
    }
    BoltChoice bolts;
    Vector2 boltScroll;
    IEnumerator ChooseStormBolts(List<int> actors,List<EquipmentObjectRecord> gear)
    {
        if(actors.Count+gear.Count==0)yield break;
        var choice=new BoltChoice{Available=actors,Gear=gear};
        bolts=choice;boltScroll=Vector2.zero;
        try{
            while(!choice.Done&&TempestLive)yield return null;
            actors.RemoveAll(id=>!choice.Actors.Contains(id));
            gear.RemoveAll(item=>!choice.Items.Contains(item.Id));
            history.Insert(0,"复仇风暴 · 降下"+choice.Count+"束闪电，其余消散。");
        }finally{bolts=null;}
    }
    void DrawBoltChoice()
    {
        bool enabled=GUI.enabled;GUI.enabled=true;
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.86f));
        Surface(new Rect(380,100,840,700),paperTexture);
        GUILayout.BeginArea(new Rect(422,136,756,620));
        GUILayout.Label("复仇风暴 · 选择闪电目标  "+bolts.Count+" / 6",heading);
        GUILayout.Label("每个目标最多一束。敏捷豁免成功时伤害减半，无属性的物件自动失败。",small);
        boltScroll=GUILayout.BeginScrollView(boltScroll);
        foreach(int id in bolts.Available)
            if(GUILayout.Button((bolts.Actors.Contains(id)?"✓ ":"")+TransitActorName(id),button))bolts.Toggle(bolts.Actors,id);
        foreach(var item in bolts.Gear){
            EquipmentObjectPose(item,out var pose);
            if(GUILayout.Button((bolts.Items.Contains(item.Id)?"✓ ":"")+item.Name+" #"+item.Id+
                " · "+pose?.Location+" · HP "+item.Integrity.Hp,button))bolts.Toggle(bolts.Items,item.Id);
        }
        GUILayout.EndScrollView();
        if(GUILayout.Button(bolts.Count==0?"放弃所有闪电":"确认降下 "+bolts.Count+" 束闪电",button))bolts.Done=true;
        GUILayout.EndArea();GUI.enabled=enabled;
    }
    void DrawStormWeather(Rect board)
    {
        if(!TempestLive||map.Scene!=tempest.Scene)return;
        Fill(board,new Color(.25f,.34f,.51f,HurricaneHere?.25f:.13f));
        Fill(CellRect(board,tempest.Origin),new Color(.65f,.78f,1,.32f));
    }
}
