using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string TsunamiName="Tsunami";
    sealed class Wave
    {
        public int Scene,Length,Stage=1;
        public long Until,Dc,LastRound;
        public Vector2Int Rear,Forward;
        public readonly Dictionary<int,long> Checked=new Dictionary<int,long>();
        public readonly HashSet<int> Swimming=new HashSet<int>();
        public bool Covers(Vector2Int p,int spaces)
        {
            int low=-(Length-1)/2;
            for(int y=0;y<spaces;y++)for(int x=0;x<spaces;x++){
                int dx=p.x+x-Rear.x,dy=p.y+y-Rear.y;
                int along=dx*Forward.x+dy*Forward.y,side=dy*Forward.x-dx*Forward.y;
                if(along>=0&&along<10&&side>=low&&side<low+Length)return true;
            }
            return false;
        }
        public int LeadingEdge(Vector2Int p,int n)=>p.x*Forward.x+p.y*Forward.y+
            (Forward.x+Forward.y>0?n-1:0);
    }
    Wave wave;
    string waveLength="10";
    int waveFacing;
    static readonly Vector2Int[] WaveAxes={new Vector2Int(1,0),new Vector2Int(0,1),new Vector2Int(-1,0),new Vector2Int(0,-1)};
    bool WaveLive=>wave!=null&&worldRounds<wave.Until;
    bool WaveHere=>WaveLive&&map.Scene==wave.Scene;
    bool WaveAt(int id,Vector2Int p,int n)=>WaveLive&&wave.Scene==map.SceneOf(id)&&
        !InsideActor(map,id).HasValue&&!InOrb(id)&&wave.Covers(p,n);
    bool InWave(int id)=>WaveLive&&map.OnScene(id)&&map.PlatformBody(id,out var p,out int n)&&WaveAt(id,p,n);
    Wave PlanWave()
    {
        if(!VisionPoint(out var p)||!int.TryParse(waveLength,out int count)||count<1||count>60)return null;
        return new Wave{Scene=map.Scene,Rear=p,Forward=WaveAxes[waveFacing],Length=count};
    }
    string WaveError(Wave plan)
    {
        if(worldRounds>long.MaxValue-16)return "世界时间超出范围。";
        if(plan==null||map.Scene!=plan.Scene||!InSpellPath(plan.Rear,1,1500,false))return "选择1500尺内起点，水墙长度1至60格。";
        var f=plan.Forward;var diff=plan.Rear-map.Player;
        if((2*diff.x-map.PlayerSpaces+1)*f.x+(2*diff.y-map.PlayerSpaces+1)*f.y<0)return "请选择远离施法者的推进方向。";
        return CharmSafeArea(0,(x,y,n)=>plan.Covers(new Vector2Int(x,y),n))?"":CharmTargetError;
    }
    void DrawWaveChoice()
    {
        DrawSurveyPoint("海啸术 · 选择水墙后沿中心格，长度1至60格，厚10格。");
        waveLength=IntegerField(waveLength,false);
        waveFacing=GUILayout.SelectionGrid(waveFacing,new[]{"向右","向下","向左","向上"},4,button);
        GUILayout.Label("完成施法时锁定方向。每轮推进50尺，水墙内视为潜水。",small);
    }
    void DrawWave(Rect board)
    {
        Wave display=WaveHere?wave:null;
        if(panel=="spells"&&selectedSpellName==TsunamiName)display=PlanWave();
        if(display==null||display.Scene!=map.Scene)return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            if(display.Covers(p,1))Fill(CellRect(board,p),new Color(.08f,.55f,.92f,.38f));
        }
        if(map.Inside(display.Rear,1)){
            var f=display.Forward;
            GUI.Label(CellRect(board,display.Rear),f.x==1?"→":f.x==-1?"←":f.y==1?"↓":"↑",label);
        }
    }
    void SyncWave()
    {
        map.SyncWaterPositions();ObserveWaterBreathing();SyncTimedBuffs();
    }
    void ClearWave()
    {
        if(wave==null)return;
        wave=null;map.SyncWaterPositions();
        ObserveWaterBreathing();
    }
    IEnumerator FinishTsunami(Wave plan,int caster)
    {
        string error=WaveError(plan);
        if(error!=""){history.Insert(0,"海啸术未成形 · "+error);yield break;}
        wave=plan;wave.Dc=RouteSaveDc(caster);wave.Until=worldRounds+6;wave.LastRound=worldRounds;
        StartMotionFocus("海啸术",6);SyncWave();
        yield return WaveImpact(BreathActors().FindAll(InWave),true);
    }
    IEnumerator WaveImpact(List<int> targets,bool initial)
    {
        var w=wave;if(w==null||targets.Count==0)yield break;
        var failed=new HashSet<int>();
        foreach(int id in targets)yield return RollMappedAbilitySave(id,0,w.Dc,failed,"海啸术",0,w.Rear);
        if(!initial&&failed.Count==0)yield break;
        int count=7-w.Stage,sum=0,self=0;var rolls=new int[count];
        for(int i=0;i<count;i++){rolls[i]=Random.Range(1,11);sum+=rolls[i];}
        dice="海啸术 · "+count+"d10";yield return PresentRoll(10,rolls,"钝击 "+sum+(initial?"，豁免成功减半":"，豁免成功免伤"));
        var reduced=new RayDamage();yield return ReduceRayDamage(true,sum,"钝击","海啸术",reduced);
        outcomeDeferDepth++;
        try{
            foreach(int id in targets){
                bool fail=failed.Contains(id);if(!initial&&!fail)continue;
                int amount=ApplyMappedAreaDamage(id,0,fail?reduced.Amount:reduced.Amount/2,0,"海啸术",fail);
                if(id==0)self=amount;
            }
            if(self>0)yield return MaintainConcentration(self);
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
    int WaveOrder(int id)
    {
        return map.PlatformBody(id,out var p,out int n)?wave.LeadingEdge(p,n):int.MinValue;
    }
    void CarryByWave(List<int> carried)
    {
        carried.Sort((a,b)=>WaveOrder(b).CompareTo(WaveOrder(a)));
        var moved=new HashSet<int>();
        foreach(int id in carried){
            if(moved.Contains(id)||id==0&&map.Riding||PhantomRiding(id)||id<=0&&map.RescueCargoId==id||
                !map.PlatformBody(id,out var p,out int n))continue;
            var step=wave.Forward;var dest=p+step;
            var group=GateGroup(id);
            if(!map.Inside(dest,n)||PhysicalWall(p,dest,n)||!HutTravel(id,p,dest,n)||
                !map.SlidePlatform(group,step,true,false))continue;
            foreach(int member in group)moved.Add(member);
            map.RefreshGateCargo();
        }
    }
    IEnumerator AdvanceWave()
    {
        if(!WaveLive||wave.LastRound==worldRounds||wave.Stage>=6)yield break;
        var current=wave;current.LastRound=worldRounds;current.Stage++;
        int scene=map.Scene;map.ViewScene(current.Scene);
        var hit=new HashSet<int>();
        try{
            for(int i=0;i<10&&wave==current;i++){
                var carried=BreathActors().FindAll(InWave);
                foreach(int id in carried)if(EnsnareSize(id)<=4)hit.Add(id);
                current.Rear+=current.Forward;
                CarryByWave(carried);
                SyncWave();
                foreach(int id in BreathActors())if(InWave(id)&&EnsnareSize(id)<=4)hit.Add(id);
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            }
            if(wave!=current)yield break;
            yield return WaveImpact(BreathActors().FindAll(hit.Contains),false);
            if(wave==current)history.Insert(0,"海啸术 · 推进50尺，高度"+(7-current.Stage)*50+"尺。");
        }finally{map.ViewScene(scene);}
    }
    IEnumerator TryWaveSwim(int actor)
    {
        if(!InWave(actor)||wave.Checked.TryGetValue(actor,out long last)&&last==terrainTurn)yield break;
        var current=wave;current.Checked[actor]=terrainTurn;current.Swimming.Remove(actor);
        bool old=rolling;rolling=true;
        try{
            yield return EscapeWithAthletics(actor,current.Dc,"海啸中游泳",()=>current.Swimming.Add(actor),free:true);
            if(!current.Swimming.Contains(actor))history.Insert(0,TransitActorName(actor)+"本回合未能游动，未扣除移动力。");
        }finally{rolling=old;}
    }
    bool SwimFailed(int id)=>InWave(id)&&wave.Checked.TryGetValue(id,out long turn)&&turn==terrainTurn&&!wave.Swimming.Contains(id);
}
