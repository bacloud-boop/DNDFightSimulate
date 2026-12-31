using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string ForbidName="Forbiddance";
    const int ForbidTrigger=39;
    static readonly int[] forbidTypes={0,2,5,6,7,13};
    sealed class ForbidArea
    {
        public readonly HashSet<Vector2Int> Cells=new HashSet<Vector2Int>();
        public readonly Dictionary<int,object> Authorized=new Dictionary<int,object>();
        public readonly Dictionary<int,object> Admitted=new Dictionary<int,object>();
        public readonly Dictionary<int,long> LastEntry=new Dictionary<int,long>();
        public readonly Dictionary<int,long> LastEnd=new Dictionary<int,long>();
        public int Scene,Types,Damage=11,Slot=6;
        public string Password="";
        public long Until,Id;
        public bool Here(int scene,long now)=>scene==Scene&&now<Until;
        public bool Affects(int type)=>type>=0&&type<14&&(Types&(1<<type))!=0;
        public bool Covers(Vector2Int cell,int n)
        {
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                if(Cells.Contains(new Vector2Int(cell.x+x,cell.y+y)))return true;
            return false;
        }
    }
    readonly List<ForbidArea> prohibitions=new List<ForbidArea>();
    readonly Dictionary<string,(long Day,int Days)> forbidDays=new Dictionary<string,(long,int)>();
    ForbidArea forbidDraft=new ForbidArea();
    long forbidSerial;
    void ClearProhibitions()
    {
        prohibitions.Clear();forbidDays.Clear();forbidSerial=0;forbidDraft=new ForbidArea();
        startStatuses.RemoveAll(x=>x.Kind==ForbidTrigger);
    }
    ForbidArea CopyForbid()
    {
        var c=new ForbidArea{Scene=map.SceneOf(0),Types=forbidDraft.Types,Password=forbidDraft.Password.Trim(),
            Damage=forbidDraft.Damage};
        c.Cells.UnionWith(forbidDraft.Cells);
        if(c.Password!="")foreach(var pair in forbidDraft.Authorized)c.Authorized[pair.Key]=pair.Value;
        return c;
    }
    bool ForbidLanding(int scene,Vector2Int cell,int n)
    {
        foreach(var area in prohibitions)if(area.Here(scene,worldRounds)&&area.Covers(cell,n))return true;
        return false;
    }
    string ForbidError(ForbidArea area,bool finished=false)
    {
        if(worldRounds>long.MaxValue-DayRounds-100)return "世界时间超出范围。";
        if(!finished&&minuteCast?.Name==ForbidName)return "正在持续施放禁制术。";
        if(!map.OnScene(0)||map.SceneOf(0)!=area.Scene||map.IsContained(true))return "需要接触当前场景的地面。";
        if(area.Types==0)return "请至少选择一种会受到伤害的生物。";
        if(area.Cells.Count<1||area.Cells.Count>1600)return "请选取1至1600个地面格。";
        bool touch=false;
        foreach(var cell in area.Cells){
            if(!map.Inside(cell,1)||map.IsWater(cell))return "禁制术只能选取训练场的陆地格。";
            if(map.DistanceToCell(true,cell)<=5&&!WallBetween(map.Player,map.PlayerSpaces,cell,1)&&
                ShellPointTouchAllowed(0,new AntilifeShellEffect.Body(cell.x,cell.y,1),null))touch=true;
        }
        if(!touch)return "至少需要接触所选区域内的一格。";
        foreach(var w in prohibitions)
            if(w.Here(area.Scene,worldRounds+(finished?0:100))&&w.Cells.Overlaps(area.Cells))return "不能与其他仍生效的禁制术重叠。";
        return "";
    }
    IEnumerator FinishForbid(ForbidArea w)
    {
        string error=ForbidError(w,true);
        if(error!=""){history.Insert(0,"禁制术未生效，"+error);yield break;}
        prohibitions.RemoveAll(x=>x.Until<=worldRounds);
        var sorted=new List<int>();
        foreach(var cell in w.Cells)sorted.Add(cell.y*20+cell.x);
        sorted.Sort();
        string key=w.Scene+"/"+string.Join(",",sorted);
        long day=worldRounds/DayRounds;
        int days=1;
        if(forbidDays.TryGetValue(key,out var prior))
            days=day==prior.Day?prior.Days:day==prior.Day+1?Math.Min(30,prior.Days+1):1;
        forbidDays[key]=(day,days);
        w.Until=days==30?long.MaxValue:worldRounds+DayRounds;w.Id=++forbidSerial;
        prohibitions.Add(w);
        history.Insert(0,"禁制术 #"+w.Id+"覆盖"+w.Cells.Count*25+"平方尺，"+
            (days==30?"持续至解除。":"持续24小时，已连续施放"+days+"天。"));
    }
    bool CanSpeakPassword(int id,Vector2Int cell,int n)
    {
        if(!HidingObserverAwake(id)||ActorStunned(id)||InRadianceStorm(id)||
            silence.CentreInside(cell.x,cell.y,n,worldRounds))return false;
        if(id==0||id==-1)return !combat.ConditionIncapacitated(id==0)&&!(id==0?combat.PlayerParalyzed:combat.MonsterParalyzed);
        if(id==BattleMap.RescueId)return rescueCarrier.Conscious;
        var unit=FindSummon(id);
        return unit!=null&&!unit.Paralyzed&&!unit.ConditionIncapacitated;
    }
    bool HasPassword(Dictionary<int,object> set,int actor)=>
        set.TryGetValue(actor,out var identity)&&ReferenceEquals(identity,FriendsIdentity(actor));
    void QueueForbid(ForbidArea w,int id,bool end)
    {
        if(!w.Affects(MagicalType(id))||HasPassword(w.Admitted,id))return;
        startStatuses.Add(new StartStatus{Kind=ForbidTrigger,Actor=id,Revision=w.Id,Group=end?1:0});
    }
    void CrossForbid(ForbidArea w,int id,Vector2Int p,int n,bool before)
    {
        if(!w.Covers(p,n)){w.Admitted.Remove(id);return;}
        if(before)return;
        w.Admitted.Remove(id);
        if(w.Password!=""&&HasPassword(w.Authorized,id)&&CanSpeakPassword(id,p,n)){
            SpeakAloud(id);
            w.Admitted[id]=FriendsIdentity(id);
            history.Insert(0,TransitActorName(id)+"说出禁制术口令，本次停留免受伤害。");
        }
        if(w.LastEntry.TryGetValue(id,out long turn)&&turn==terrainTurn)return;
        w.LastEntry[id]=terrainTurn;
        QueueForbid(w,id,false);
    }
    void ObserveForbid(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(prohibitions.Count==0||!map.OnScene(id)||!LaughterAlive(id)||InsideActor(map,id).HasValue)return;
        List<Vector2Int> path=null;
        foreach(var w in prohibitions){
            if(!w.Here(map.SceneOf(id),worldRounds))continue;
            bool inside=oldN>0&&w.Covers(from,oldN);
            if(!landing&&oldN>0&&from!=to){
                if(path==null)path=BattleMap.MovementAnchors(from,to);
                foreach(var p in path){CrossForbid(w,id,p,n,inside);inside=w.Covers(p,n);}
            }else CrossForbid(w,id,to,n,inside);
        }
    }
    bool ForbidEnd(int id,bool queue)
    {
        if(prohibitions.Count==0||!LaughterAlive(id)||InsideActor(map,id).HasValue||!map.SceneBody(id,out var p,out int n))return false;
        bool found=false;
        foreach(var w in prohibitions){
            if(!w.Here(map.SceneOf(id),worldRounds)||!w.Covers(p,id==0?map.PlayerSpaces:n)||
                !w.Affects(MagicalType(id))||HasPassword(w.Admitted,id))continue;
            if(w.LastEnd.TryGetValue(id,out long turn)&&turn==terrainTurn)continue;
            found=true;
            if(queue){w.LastEnd[id]=terrainTurn;QueueForbid(w,id,true);}
        }
        return found;
    }
    bool ForbidPath(Vector2Int from,Vector2Int to,int spaces)
    {
        if(prohibitions.Count==0)return false;
        foreach(var point in BattleMap.MovementAnchors(from,to))
            if(ForbidLanding(map.Scene,point,spaces))return true;
        return false;
    }
    IEnumerator ResolveForbid(StartStatus entry)
    {
        var w=prohibitions.Find(x=>x.Id==entry.Revision);
        if(w==null||worldRounds>=w.Until||!LaughterAlive(entry.Actor))yield break;
        string reason="禁制术 #"+w.Id+(entry.Group==1?" · 回合结束":" · 本回合首次进入");
        var rolls=new int[5];int total=0;
        for(int i=0;i<5;i++)total+=rolls[i]=Random.Range(1,11);
        dice=reason+" · "+TransitActorName(entry.Actor);
        yield return PresentRoll(10,rolls,"5d10 = "+total+" "+DamageTypes.Names[w.Damage]);
        var result=new RayDamage();
        yield return ReduceRayDamage(true,total,DamageTypes.Names[w.Damage],reason,result);
        int amount=ApplyMappedAreaDamage(entry.Actor,0,result.Amount,w.Damage,reason);
        yield return MaintainConcentration(entry.Actor==0?amount:0);
        ReconcileFallenRescue();RefreshBestialSpirit();NoticeCastingInterruption();CheckBattleOutcome();
    }
}
