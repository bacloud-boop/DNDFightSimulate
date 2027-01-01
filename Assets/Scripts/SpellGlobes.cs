using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string DelayedName="Delayed Blast Fireball",FreezingName="Otiluke’s Freezing Sphere";
    const string DelayedTitle="延迟爆裂火球";
    sealed class SpellGlobe
    {
        public bool Fire,Queued;
        public FixedGlobe Exclusion;
        public int Scene,Dice,Corner;
        public long Dc,Until,LastCharge=-1;
        public Vector2Int Cell;
        public int? Holder,Inside;
        public object Body;
        public string Title=>Fire?DelayedTitle:"欧提路克冰封法球";
        public int Radius=>Fire?20:60;
    }
    readonly List<SpellGlobe> globes=new List<SpellGlobe>();
    readonly Queue<SpellGlobe> globeBursts=new Queue<SpellGlobe>();
    SpellGlobe bead;
    bool drainingGlobes;
    int HeldGlobes(int actor)
    {
        int count=HeldPrisons(actor)+(HeldMorph(actor)?1:0)+(SoulInside(actor)?1:0);foreach(var v in bottles)if(v.Position.Holder==actor)count++;foreach(var g in globes)if(g.Holder==actor)count++;
        return count;
    }
    void ResetGlobes()
    {
        ResetPotions();globes.Clear();globeBursts.Clear();bead=null;iceSheets.Clear();globeGrips.Clear();
        storeGlobe=false;freezeCorner=0;orbX=orbY="1";drainingGlobes=false;
    }
    static int? InsideActor(BattleMap board,int actor)=>
        actor==0&&board.IsContained(true)?-1:actor==-1&&board.IsContained(false)?0:(int?)null;
    bool GlobeBody(int actor,out Vector2Int p,out int n)
    {
        if(!map.SceneBody(actor,out p,out n))return false;
        if(actor==0)n=map.PlayerSpaces;
        return true;
    }
    void CarryGlobe(SpellGlobe g,int id)
    {
        g.Body=FriendsIdentity(id);g.Holder=id;
        if(GlobeBody(id,out var p,out int n)){
            g.Cell=new Vector2Int(p.x+n/2,p.y+n/2);
            g.Scene=map.SceneOf(id);g.Inside=InsideActor(map,id);
        }
    }
    void SetDownGlobe(SpellGlobe g,Vector2Int cell)
    {
        g.Holder=null;g.Body=null;g.Cell=cell;
    }
    void QueueBurst(SpellGlobe g)
    {
        if(g==null||g.Queued)return;
        g.Queued=true;
        globes.Remove(g);
        if(g==bead)bead=null;
        globeBursts.Enqueue(g);
    }
    void EndFireBead()
    {
        if(bead!=null)QueueBurst(bead);
    }
    void RefreshGlobes()
    {
        RefreshVials();RefreshPrisons();
        if(globes.Count==0)return;
        for(int i=globes.Count-1;i>=0;i--){
            var g=globes[i];
            if(g.Holder.HasValue){
                int id=g.Holder.Value;
                if(ReferenceEquals(g.Body,FriendsIdentity(id)))CarryGlobe(g,id);
                if(!LaughterAlive(id)||!ReferenceEquals(g.Body,FriendsIdentity(id))||
                   CurrentBeastBody(id)!=null||!HidingObserverAwake(id)){
                    QueueBurst(g);
                    continue;
                }
            }else if(g.Inside.HasValue){
                int host=g.Inside.Value;
                if(GlobeBody(host,out var p,out int n)){g.Cell=p;g.Scene=map.SceneOf(host);}
                if(!map.IsContained(host==-1))g.Inside=null;
            }
            if(worldRounds<g.Until)continue;
            if(g==bead&&concentrationSpell==DelayedTitle)EndConcentration("光珠蓄能到期");
            else QueueBurst(g);
        }
    }
    List<int> GlobeTargets(SpellGlobe g,Vector2Int cell)
    {
        var targets=new List<int>();
        foreach(int actor in BreathActors()){
            if(map.SceneOf(actor)!=g.Scene||!GlobeBody(actor,out var p,out int n))continue;
            var inside=InsideActor(map,actor);
            if(g.Inside.HasValue){
                if(actor==g.Inside||inside==g.Inside)targets.Add(actor);
            }else if(!inside.HasValue&&BattleMap.BodyDistance(cell,1,p,n)<=g.Radius&&!WallBetween(cell,1,p,n))
                targets.Add(actor);
        }
        return targets;
    }
    string GlobeError(bool fire,Vector2Int cell,bool hold)
    {
        if(worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(!fire&&hold)return PlayerFreeHand?"":"暂存冰封法球需要空手。";
        if(!map.Inside(cell,1)||map.DistanceToCell(true,cell)>(fire?150:300))return "请选择射程内的合法落点。";
        if(map.IsContained(true)){
            if(!BattleMap.Overlap(cell,1,map.Player,map.PlayerSpaces))return "体内只能向自身所在位置施放。";
        }else if(WallBetween(map.Player,map.PlayerSpaces,cell,1))return "到法球落点的路径被阻挡。";
        var draft=new SpellGlobe{Fire=fire,Scene=map.SceneOf(0),Inside=InsideActor(map,0)};
        return CharmSafeTargets(0,GlobeTargets(draft,cell))?"":CharmTargetError;
    }
    IEnumerator CastGlobe(bool fire,Vector2Int cell,bool hold,int corner,int caster,int slot)
    {
        if(GlobeError(fire,cell,hold)!="")yield break;
        var g=new SpellGlobe{Fire=fire,Scene=map.SceneOf(0),Cell=cell,Inside=InsideActor(map,0),Corner=corner,
            Exclusion=spellExclusion?.Area,Dice=slot+(fire?5:4),Dc=RouteSaveDc(caster),Until=worldRounds+10};
        if(fire){
            bead=g;globes.Add(g);
            concentrationSpell=DelayedTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=g.Until;
            history.Insert(0,"延迟爆裂火球 · 光珠初始"+g.Dice+"d6，施法者每次结束回合再增加1d6。");
        }else if(hold){
            CarryGlobe(g,0);globes.Add(g);
            history.Insert(0,"欧提路克冰封法球 · 手中暂存，1分钟后自动爆炸。");
        }else{
            QueueBurst(g);
            yield return DrainGlobes();
        }
    }
    IEnumerator AdvanceGlobes()
    {
        if(soulJar!=null&&soulJar.Host.HasValue&&!SoulHostAlive(soulJar))yield return ResolveHostDeath(soulJar);
        if(StoneInside&&worldRounds>=stoneUntil)LeaveStone(false);
        yield return AdvanceWeather();
        ScanInfluences();RefreshInscriptions();RefreshRaisedEffects();
        RefreshIce();RefreshGlobes();TickProducts();TickLandscape();RefreshForts();ObserveCrafts();
        if(suppers.Count!=0||feastGrants.Count!=0)yield return AdvanceFeasts();
        if(globeBursts.Count>0)yield return DrainGlobes();
    }
    IEnumerator DrainGlobes()
    {
        if(drainingGlobes||globeBursts.Count==0)yield break;
        bool busy=rolling;int scene=map.Scene;
        drainingGlobes=true;rolling=true;outcomeDeferDepth++;
        try{
            while(globeBursts.Count>0){
                var g=globeBursts.Dequeue();
                map.ViewScene(g.Scene);
                yield return BurstGlobe(g);
                RefreshGlobes();
            }
        }finally{
            map.ViewScene(scene);drainingGlobes=false;rolling=busy;outcomeDeferDepth--;CheckBattleOutcome();
        }
    }
    IEnumerator BurstGlobe(SpellGlobe g)
    {
        var targets=GlobeTargets(g,g.Cell);
        if(g.Exclusion!=null&&g.Exclusion==fixedGlobe)targets.RemoveAll(InFixedGlobe);
        var failed=new HashSet<int>();
        int type=g.Fire?5:4;
        foreach(int actor in targets)
            yield return RollMappedAbilitySave(actor,0,g.Dc,failed,g.Title,g.Fire?1:2,g.Cell);
        if(!g.Inside.HasValue&&!g.Fire&&map.IsWater(g.Cell))FreezeSurface(g);
        if(!g.Inside.HasValue&&g.Fire&&g.Scene==0)
            IgniteWebArea((x,y)=>BattleMap.FeetBetween(g.Cell,new Vector2Int(x,y))<=20&&
                !WallBetween(g.Cell,1,new Vector2Int(x,y),1));
        if(targets.Count==0){history.Insert(0,g.Title+" · 爆炸范围内没有生物。");yield break;}
        var rolls=new int[g.Dice];int raw=0;
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,7);raw+=rolls[i];}
        dice=g.Title+" · 共享"+g.Dice+"d6"+DamageTypes.Names[type];
        yield return PresentRoll(6,rolls,"豁免失败 "+raw+"，成功 "+raw/2);
        var reduction=new RayDamage();
        yield return ReduceRayDamage(true,raw,DamageTypes.Names[type],g.Title,reduction);
        int self=0;bool previous=webAreaFire;
        try{
            webAreaFire=g.Fire;
            foreach(int actor in targets){
                bool full=failed.Contains(actor);
                int applied=ApplyMappedAreaDamage(actor,0,full?reduction.Amount:reduction.Amount/2,type,g.Title,full);
                if(actor==0)self=applied;
            }
        }finally{webAreaFire=previous;}
        yield return MaintainConcentration(self);
        SyncTimedBuffs();ReconcileFallenRescue();RefreshUndeadFollowers();RefreshBestialSpirit();
    }
}
