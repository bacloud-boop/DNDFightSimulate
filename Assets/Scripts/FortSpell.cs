using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string FortName="Guards and Wards";
    const int FortEvent=614;
    enum FloorMark {Room,Corridor,Fork,Door,Stair}
    enum FortMagic {Lights,Mouth,Cloud,Wind,Order}
    enum FortAction {Web,Cloud,Wind,Order,Fork,Fire}
    static readonly string[] floorNames={"房间","走廊","交叉口","门","楼梯"};
    static readonly string[] fortMagicNames={"舞光术","魔嘴术","臭云术","造风术","暗示术"};
    static readonly string[] fortParts={"走廊","门锁","楼梯","附加法术"};
    readonly Dictionary<int,Dictionary<Vector2Int,FloorMark>> floorPlans=new Dictionary<int,Dictionary<Vector2Int,FloorMark>>();
    Dictionary<Vector2Int,FloorMark> ThisFloor
    {
        get{
            if(!floorPlans.TryGetValue(map.Selected,out var plan))floorPlans.Add(map.Selected,plan=new Dictionary<Vector2Int,FloorMark>());
            return plan;
        }
    }
    FloorMark FloorAt(Vector2Int p)=>ThisFloor.TryGetValue(p,out var f)?f:FloorMark.Room;
    sealed class Fort
    {
        public int Id,Slot,Mask=15,Direction;
        public long Until,Dc,LightTurn=-1;
        public FortMagic Magic;
        public string Password="",Text="";
        public bool Safe;
        public BreathTemplate Gust;
        public readonly Dictionary<Vector2Int,FloorMark> Cells=new Dictionary<Vector2Int,FloorMark>();
        public readonly HashSet<Vector2Int> Secret=new HashSet<Vector2Int>();
        public readonly List<Vector2Int> Points=new List<Vector2Int>();
        public readonly Dictionary<int,object> Guests=new Dictionary<int,object>();
        public readonly Dictionary<int,object> Speakers=new Dictionary<int,object>();
        public readonly Dictionary<Vector2Int,long> Ash=new Dictionary<Vector2Int,long>(),Dispersed=new Dictionary<Vector2Int,long>();
        public readonly HashSet<int> Bound=new HashSet<int>();
        public readonly Dictionary<int,long> WebTurns=new Dictionary<int,long>(),WindTurns=new Dictionary<int,long>();
        public int LampGroup=>-20000-Id;
        public bool Part(int i,long now)=>(Mask&(1<<i))!=0&&Until>now;
        public bool Mark(Vector2Int p,FloorMark mark)=>Cells.TryGetValue(p,out var t)&&t==mark;
        public bool Extra(FortMagic mode,long now)=>Magic==mode&&Part(3,now);
        public bool Web(Vector2Int p,long now)=>Part(2,now)&&Mark(p,FloorMark.Stair)&&(!Ash.TryGetValue(p,out long end)||end<=now);
        public bool Fog(Vector2Int p,long now)=>Part(0,now)&&(Mark(p,FloorMark.Corridor)||Mark(p,FloorMark.Fork));
        public bool Vapor(Vector2Int p,long now)=>Extra(FortMagic.Cloud,now)&&(!Dispersed.TryGetValue(p,out long end)||end<=now);
    }
    readonly List<Fort> forts=new List<Fort>();
    readonly Dictionary<string,(long Day,int Count)> fortStreaks=new Dictionary<string,(long,int)>();
    Fort fortDraft=new Fort();
    FloorMark paintFloor=FloorMark.Corridor;
    int fortSerial,fortBrush;
    bool floorEditor;
    string fortPass="";
    void ResetForts()
    {
        foreach(var fort in forts)vision.HideLightGroup(fort.LampGroup);
        forts.Clear();fortDraft=new Fort();fortSerial=0;fortStreaks.Clear();
        startStatuses.RemoveAll(e=>e.Kind==FortEvent);
    }
    static bool HitCell(Vector2Int p,int size,Vector2Int cell)=>size>0&&BattleMap.Overlap(p,size,cell,1);
    static bool FloorConnected(Fort f)
    {
        if(f.Cells.Count==0)return false;
        var queue=new Queue<Vector2Int>();var seen=new HashSet<Vector2Int>();
        var first=f.Cells.Keys.First();queue.Enqueue(first);seen.Add(first);
        var steps=new[]{new Vector2Int(0,1),new Vector2Int(0,-1),new Vector2Int(1,0),new Vector2Int(-1,0)};
        while(queue.Count!=0){
            var p=queue.Dequeue();
            foreach(var d in steps)if(f.Cells.ContainsKey(p+d)&&seen.Add(p+d))queue.Enqueue(p+d);
        }
        return seen.Count==f.Cells.Count;
    }
    Fort CopyFort()
    {
        var f=new Fort{Magic=fortDraft.Magic,Password=fortDraft.Password.Trim(),Text=fortDraft.Text.Trim(),
            Direction=fortDraft.Direction,Safe=fortDraft.Safe};
        foreach(var p in fortDraft.Cells.Keys)f.Cells[p]=FloorAt(p);
        f.Secret.UnionWith(fortDraft.Secret);f.Points.AddRange(fortDraft.Points);
        foreach(var x in fortDraft.Guests)f.Guests.Add(x.Key,x.Value);
        foreach(var x in fortDraft.Speakers)f.Speakers.Add(x.Key,x.Value);
        return f;
    }
    string FortError(Fort f)
    {
        if(worldRounds>long.MaxValue-15000||map.SceneOf(0)!=0||map.IsContained(true))return "需要在训练场内施法。";
        if(f.Cells.Count>100||!FloorConnected(f))return "请选取1至100个共边连通的陆地格。";
        if(f.Cells.Keys.Any(p=>!map.Inside(p,1)||map.IsWater(p))||!f.Cells.Keys.Any(p=>InSpellPath(p,1,5,false)))
            return "至少一格须能触及，区域不能包含水域。";
        if(f.Secret.Count>10||f.Secret.Any(p=>!f.Mark(p,FloorMark.Door)))return "至多伪装10扇区域内的门。";
        int needed=f.Magic==FortMagic.Lights?4:f.Magic==FortMagic.Cloud||f.Magic==FortMagic.Mouth?2:1;
        if(f.Points.Count!=needed||f.Points.Any(p=>!f.Cells.ContainsKey(p)))return "请在区域内指定"+needed+"个不同的附加法术位置。";
        if(f.Magic==FortMagic.Lights&&f.Points.Any(p=>!f.Mark(p,FloorMark.Corridor)&&!f.Mark(p,FloorMark.Fork)))
            return "舞光术只可选走廊或交叉口。";
        if(f.Magic==FortMagic.Order||f.Magic==FortMagic.Mouth){
            if(f.Text==""||SendingWords(f.Text)>25)return "请填写至多25词的内容。";
            if(f.Magic==FortMagic.Order&&!f.Safe)return "请确认暗示可行且无明显伤害。";
        }
        if(f.Magic==FortMagic.Wind){
            var p=f.Points[0];int d=f.Direction;
            if(f.Mark(p,FloorMark.Door)||f.Mark(p,FloorMark.Stair))return "风线起点须为走廊或房间。";
            if(!BreathTemplate.TryCreate(p.x,p.y,1,4,1,p.x+.5+(d==0?10:d==1?-10:0),
                p.y+.5+(d==2?10:d==3?-10:0),true,out f.Gust,false,60,10))return "风线方向无效。";
        }
        return "";
    }
    void RemovePart(Fort f,int part)
    {
        f.Mask&=~(1<<part);
        if(part==2)f.Bound.Clear();
        if(part==3)vision.HideLightGroup(f.LampGroup);
        if(f.Mask==0)forts.Remove(f);
        SyncWeb();
    }
    IEnumerator FinishFort(Fort f)
    {
        string error=FortError(f);
        if(error!=""){history.Insert(0,error);yield break;}
        string key=string.Join(",",f.Cells.Keys.Select(p=>p.y*20+p.x).OrderBy(i=>i));
        long day=worldRounds/14400;
        int count=1;
        if(fortStreaks.TryGetValue(key,out var last))
            count=last.Day==day?last.Count:last.Day+1==day?Math.Min(365,last.Count+1):1;
        fortStreaks[key]=(day,count);
        f.Id=++fortSerial;f.Until=count>=365?long.MaxValue:worldRounds+14400;
        // A later casting over precisely the same footprint supersedes the earlier instance.
        foreach(var old in forts.ToArray())if(old.Cells.Count==f.Cells.Count&&old.Cells.Keys.All(p=>f.Cells.ContainsKey(p))){
            vision.HideLightGroup(old.LampGroup);forts.Remove(old);
        }
        forts.Add(f);RefreshForts();
        history.Insert(0,"铜墙铁壁 #"+f.Id+" · "+f.Cells.Count*25+"平方尺 · "+fortMagicNames[(int)f.Magic]+" · 连续"+count+"天");
        if(f.Magic==FortMagic.Wind)foreach(int id in BreathActors())if(InFortWind(f,id))QueueFort(f,id,FortAction.Wind);
    }
    bool FortExempt(Fort f,int id)=>id!=int.MaxValue&&(HasPassword(f.Guests,id)||AntiActor(id));
    bool SayFortPass(Fort f,int actor,string text)
    {
        if(f.Password==""||text!=f.Password||HasPassword(f.Guests,actor)||map.SceneOf(actor)!=0||
            !map.SceneBody(actor,out var p,out int n)||!f.Cells.Keys.Any(c=>BattleMap.BodyDistance(p,n,c,1)<=5)||
            !CanSpeakPassword(actor,p,n)||HolyRite(actor,Consecration.Silence))return false;
        SpeakAloud(actor);f.Guests[actor]=FriendsIdentity(actor);f.Bound.Remove(actor);
        history.Insert(0,TransitActorName(actor)+"说出铜墙铁壁口令，免受该次施法影响。");
        return true;
    }
    void RefreshForts()
    {
        if(forts.Count==0)return;
        for(int i=forts.Count-1;i>=0;i--){
            var f=forts[i];
            if(f.Until<=worldRounds){vision.HideLightGroup(f.LampGroup);forts.RemoveAt(i);continue;}
            if(f.Extra(FortMagic.Lights,worldRounds)&&f.LightTurn!=worldRounds){
                f.LightTurn=worldRounds;
                int first=(int)(worldRounds%4);
                var points=new List<double[]>();
                for(int j=0;j<4;j++){
                    var c=f.Points[(first+j)%4];
                    points.Add(new double[]{c.x*5,c.y*5});
                }
                vision.SetDimLightGroup(f.LampGroup,points,10,f.Slot,f.Until,worldRounds);
            }
            if(f.Extra(FortMagic.Cloud,worldRounds)){
                foreach(var c in f.Points)if(f.Vapor(c,worldRounds)&&
                    (outdoors&&weather.Wind>=2||gustWind.Active(worldRounds)&&map.SceneOf(0)==0&&
                    GustWindEffect.OverlapsCloud(CurrentGust(),c.x+.5,c.y+.5,4)||
                    forts.Exists(w=>w.Extra(FortMagic.Wind,worldRounds)&&GustWindEffect.OverlapsCloud(w.Gust,c.x+.5,c.y+.5,4))))
                    f.Dispersed[c]=worldRounds+100;
            }
        }
    }
    bool FortDoor(int id,Vector2Int dest)
    {
        if(forts.Count==0||map.SceneOf(id)!=0||!map.MovementBody(id,out var from,out int n))return false;
        foreach(var f in forts)if(f.Part(1,worldRounds)&&!FortExempt(f,id))
            foreach(var c in BattleMap.MovementAnchors(from,dest))
                foreach(var pair in f.Cells)if(pair.Value==FloorMark.Door&&HitCell(c,n,pair.Key)&&!HitCell(from,n,pair.Key))return true;
        return false;
    }
    bool FortSight(int actor,double ax,double ay,double bx,double by,bool trueSight)
    {
        if(forts.Count==0||map.SceneOf(actor)!=0)return false;
        foreach(var f in forts){
            if(FortExempt(f,actor))continue;
            foreach(var cell in f.Cells.Keys)
                if((f.Fog(cell,worldRounds)||!trueSight&&f.Part(1,worldRounds)&&f.Secret.Contains(cell))&&
                    IntersectsImage(cell,1,ax,ay,bx,by,out _))return true;
            if(f.Extra(FortMagic.Cloud,worldRounds)&&!ActorDiving(actor))
                foreach(var c in f.Points)if(f.Vapor(c,worldRounds)&&VisionState.BlocksSegment(
                    new VisionZone{X=c.x*5,Y=c.y*5,Fog=true,FogRadius=20},ax,ay,bx,by))return true;
        }
        return false;
    }
    bool WardWebAt(int id,Vector2Int p,int n,Fort f)
    {
        if(!f.Part(2,worldRounds)||map.SceneOf(id)!=0||FortExempt(f,id))return false;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)if(f.Web(new Vector2Int(p.x+x,p.y+y),worldRounds))return true;
        return false;
    }
    bool WardWebFloor(int id,Vector2Int p,int n)
    {
        if(forts.Count==0||map.Scene!=0)return false;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            var c=new Vector2Int(p.x+x,p.y+y);
            if(!forts.Exists(f=>f.Web(c,worldRounds)&&!FortExempt(f,id)))return false;
        }
        return true;
    }
    Fort BindingWard(int actor)
    {
        if(forts.Count==0||!WebBody(actor,out var p,out int n))return null;
        Fort best=null;
        foreach(var f in forts)if(f.Bound.Contains(actor)&&WardWebAt(actor,p,n,f)&&(best==null||f.Dc>=best.Dc))best=f;
        return best;
    }
    bool Webbed(int actor)=>web.Restrained(actor,worldRounds)&&!WishImmune(actor,"Web")||BindingWard(actor)!=null;
    long WebEscapeDc(int actor)=>Math.Max(web.Restrained(actor,worldRounds)?web.Dc:0,BindingWard(actor)?.Dc??0);
    void Unweb(int actor)
    {
        web.Release(actor);foreach(var f in forts)f.Bound.Remove(actor);
    }
    void BurnStairs(Func<int,int,bool> exposed)
    {
        if(map.Scene!=0)return;
        foreach(var f in forts)if(f.Part(2,worldRounds))
            foreach(var c in f.Cells.Keys)if(f.Web(c,worldRounds)&&exposed(c.x,c.y)&&!ExcludedCell(c)){
                f.Ash[c]=worldRounds+100;
                foreach(int id in BreathActors())if(!FortExempt(f,id)&&WebBody(id,out var p,out int n)&&HitCell(p,n,c))
                    QueueFort(f,id,FortAction.Fire);
            }
    }
    void QueueFort(Fort f,int actor,FortAction action)
    {
        if(!startStatuses.Exists(e=>e.Kind==FortEvent&&e.Actor==actor&&e.Revision==f.Id&&e.Group==(long)action))
            startStatuses.Add(new StartStatus{Kind=FortEvent,Actor=actor,Revision=f.Id,Group=(long)action});
    }
    void FortWebTrigger(Fort f,int id)
    {
        if(f.WebTurns.TryGetValue(id,out var turn)&&turn==terrainTurn)return;
        f.WebTurns[id]=terrainTurn;QueueFort(f,id,FortAction.Web);
    }
    void FortStart(int id)
    {
        if(forts.Count==0||map.SceneOf(id)!=0||!WebBody(id,out var p,out int n))return;
        foreach(var f in forts){
            if(HasPassword(f.Speakers,id))SayFortPass(f,id,f.Password);
            if(FortExempt(f,id))continue;
            if(WardWebAt(id,p,n,f))FortWebTrigger(f,id);
            if(f.Extra(FortMagic.Cloud,worldRounds)&&!ActorDiving(id)&&
                f.Points.Exists(c=>f.Vapor(c,worldRounds)&&BattleMap.BodyDistance(p,n,c,1)<=20))QueueFort(f,id,FortAction.Cloud);
        }
    }
    void FortMoved(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(forts.Count==0||map.SceneOf(id)!=0||n<=0||!LaughterAlive(id))return;
        foreach(var f in forts){
            if(HasPassword(f.Speakers,id))SayFortPass(f,id,f.Password);
            if(FortExempt(f,id))continue;
            bool before=oldN>0&&WardWebAt(id,from,oldN,f);
            var previous=from;int oldSize=oldN;
            foreach(var p in landing||oldN<1?new List<Vector2Int>{to}:BattleMap.MovementAnchors(from,to)){
                bool stair=WardWebAt(id,p,n,f);
                if(!before&&stair)FortWebTrigger(f,id);
                if(!stair)f.Bound.Remove(id);
                before=stair;
                if(id!=0&&f.Part(0,worldRounds)&&f.Cells.Any(k=>k.Value==FloorMark.Fork&&HitCell(p,n,k.Key)&&!HitCell(previous,oldSize,k.Key)))
                    QueueFort(f,id,FortAction.Fork);
                if(f.Part(3,worldRounds))foreach(var point in f.Points){
                    if(!HitCell(p,n,point)||HitCell(previous,oldSize,point))continue;
                    if(f.Magic==FortMagic.Order)QueueFort(f,id,FortAction.Order);
                    if(f.Magic==FortMagic.Mouth&&!SacredSilence(point.x,point.y)&&!silence.Contains(point.x,point.y,worldRounds))
                        history.Insert(0,"铜墙铁壁 · 魔嘴「"+f.Text+"」");
                }
                previous=p;oldSize=n;
            }
        }
    }

    bool InFortWind(Fort f,int id)=>f.Extra(FortMagic.Wind,worldRounds)&&map.SceneOf(id)==0&&!ActorDiving(id)&&
        !FortExempt(f,id)&&WebBody(id,out var p,out int n)&&f.Gust.Intersects(p.x,p.y,n);
    bool AgainstWardWind(int id,Vector2Int a,Vector2Int b,int n)
    {
        if(forts.Count==0||map.SceneOf(id)!=0||ActorDiving(id))return false;
        return forts.Exists(f=>f.Extra(FortMagic.Wind,worldRounds)&&!FortExempt(f,id)&&
            GustWindEffect.Against(f.Gust,a.x,a.y,b.x,b.y,n));
    }
    bool WardWindEnd(int id,bool queue)
    {
        bool any=false;
        foreach(var f in forts)if(InFortWind(f,id)&&(!f.WindTurns.TryGetValue(id,out long turn)||turn!=terrainTurn)){
            if(queue){f.WindTurns[id]=terrainTurn;QueueFort(f,id,FortAction.Wind);}
            any=true;
        }
        return any;
    }
    IEnumerator ResolveFort(StartStatus e)
    {
        int id=e.Actor;var f=forts.Find(s=>s.Id==e.Revision);var kind=(FortAction)e.Group;
        if(f==null||FortExempt(f,id)||!LaughterAlive(id)||!WebBody(id,out var p,out int n))yield break;
        var failed=new HashSet<int>();
        switch(kind){
            case FortAction.Web:
                if(!WardWebAt(id,p,n,f))yield break;
                yield return RollMappedAbilitySave(id,0,f.Dc,failed,"铜墙铁壁 · 楼梯蛛网",1);
                if(failed.Contains(id)&&WardWebAt(id,p,n,f)){f.Bound.Add(id);SyncWeb();}
                break;
            case FortAction.Fire:
                if(!f.Part(2,worldRounds))yield break;
                int a=UnityEngine.Random.Range(1,5),b=UnityEngine.Random.Range(1,5);
                yield return PresentRoll(4,new[]{a,b},"楼梯蛛网燃烧 · 火焰 "+(a+b));
                ApplyMappedAreaDamage(id,0,a+b,5,"楼梯蛛网燃烧",creatureSource:false);
                CheckBattleOutcome();break;
            case FortAction.Cloud:
                if(!f.Extra(FortMagic.Cloud,worldRounds)||ActorDiving(id)||ResistsPoison(id))yield break;
                yield return RollMappedAbilitySave(id,0,f.Dc,failed,"铜墙铁壁 · 臭云",2,avoidsPoisoned:true);
                if(failed.Contains(id))stinkingCloud.Poison(id,terrainTurn,worldRounds);
                break;
            case FortAction.Wind:
                if(InFortWind(f,id))yield return RollWindPush(id,f.Dc,f.Gust.Dx,f.Gust.Dy);
                break;
            case FortAction.Order:
                if(!f.Extra(FortMagic.Order,worldRounds)||NewCharmImmune(id,0))yield break;
                yield return RollMappedAbilitySave(id,0,f.Dc,failed,"铜墙铁壁 · 心灵暗示",3,avoidsCharmed:true);
                if(failed.Contains(id))RememberOrder(id,"铜墙铁壁的暗示",f.Text,f.Dc,Math.Min(4800,f.Until-worldRounds));
                break;
            case FortAction.Fork:
                if(!f.Part(0,worldRounds))yield break;
                int coin=UnityEngine.Random.Range(1,5);
                string result=TransitActorName(id)+(coin<=2?"误认自己正往相反方向。":"辨认出正确方向。");
                yield return PresentRoll(4,new[]{coin},"交叉口 · "+result);
                history.Insert(0,result);break;
        }
    }
}
