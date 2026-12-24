using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const int PrismGlare=23,PrismPass=24,PrismIndigo=25,PrismViolet=26;
    static readonly Color[] PrismColors={Color.red,new Color(1,.54f,.08f),Color.yellow,Color.green,
        new Color(.26f,.59f,1),new Color(.43f,.33f,.9f),new Color(.83f,.34f,1)};
    static readonly string[] PrismNames={"红","橙","黄","绿","蓝","靛","紫"};
    static readonly int[] PrismTypes={5,3,7,9,4};
    sealed class PrismCondition
    {
        public int Actor,Success,Failure;
        public long Revision,Dc;
        public bool Spray;
    }
    readonly HashSet<int> prismFriends=new HashSet<int>(),petrified=new HashSet<int>();
    readonly List<PrismCondition> indigo=new List<PrismCondition>(),violet=new List<PrismCondition>();
    readonly Dictionary<int,long> glareUntil=new Dictionary<int,long>();
    bool PrismBlocksSpells=>walls.Exists(w=>w.Prism&&LiveWall(w)&&w.Layer<=5);
    bool PrismBlind(int actor)=>glareUntil.TryGetValue(actor,out long end)&&worldRounds<end||violet.Exists(e=>e.Actor==actor);
    int ClearPrismBlind(int actor)=>violet.RemoveAll(e=>e.Actor==actor)+(glareUntil.Remove(actor)?1:0);
    bool IndigoBound(int actor)=>FleshRestrained(actor)||indigo.Exists(e=>e.Actor==actor);
    bool Petrified(int actor)=>petrified.Contains(actor)||FleshPetrified(actor);
    static int PrismLight(WallGeometry wall)=>-1000000-(int)(wall.Revision%1000000);
    void ResetPrisms()
    {
        foreach(var w in walls)if(w.Prism)vision.ClearLightGroup(PrismLight(w));
        StopStoneCurse();prismFriends.Clear();indigo.Clear();violet.Clear();petrified.Clear();glareUntil.Clear();
        startStatuses.RemoveAll(e=>e.Kind>=PrismGlare&&e.Kind<=PrismViolet);
    }
    bool PrismDeflects(WallGeometry wall,int actor)
    {
        if(actor==0&&selectedWeapon!=null&&!selectedWeapon.IsMelee&&!PlayerInBeastForm)
            return wall.Layer<=(WeaponObjectMagical(PlayerWeaponObject(selectedWeapon))?1:0);
        if(actor==-1&&!MonsterMeleeAttack)return wall.Layer<=(!combat.MonsterAttackIsWeapon||!combat.OrdinaryProjectile?1:0);
        return false;
    }
    void CastPrism(WallPlan plan,int caster)
    {
        if(plan.Error!="")return;
        if(plan.Hits.Count>0){history.Insert(0,"虹光法墙与生物占地相交，立即失效。");return;}
        var w=plan.Wall;
        w.Expires=worldRounds+100;w.Slot=9;w.Dc=RouteSaveDc(caster);w.Revision=++wallRevision;
        walls.Add(w);
        var points=new List<double[]>();
        foreach(var edge in w.Edges)
        {
            int steps=Math.Max(1,(int)Math.Ceiling(edge.Length));
            for(int i=0;i<=steps;i++)
            {
                var q=P.Lerp(edge.A,edge.B,(double)i/steps);
                points.Add(new[]{q.X*5-2.5,q.Y*5-2.5});
            }
        }
        if(w.Scene==0)vision.SetLightGroup(PrismLight(w),points,100,200,9,w.Expires,worldRounds);
        history.Insert(0,"虹光法墙显现，七层完整，持续10分钟。");
    }
    bool NearPrism(WallGeometry wall,int actor,Vector2Int p,int n)
    {
        if(ActorBlinded(actor)||!map.OnScene(actor))return false;
        var observer=P.Center(p,n);
        foreach(var e in wall.Edges)
        {
            var point=P.Lerp(e.A,e.B,Math.Max(0,Math.Min(1,e.Along(observer)/e.Length)));
            double dist=observer.Distance(point);
            if(dist>4+(n-1)*.5+wall.Half)continue;
            var front=P.Lerp(point,observer,Math.Min(1,.04/Math.Max(.001,dist)));
            if(walls.Exists(w=>w!=wall&&LiveWall(w)&&w.Opaque&&w.Cross(observer,front)))continue;
            if(dist<.05||vision.Quality((observer.X-.5)*5,(observer.Y-.5)*5,(front.X-.5)*5,(front.Y-.5)*5,0,worldRounds)<2)return true;
        }
        return false;
    }
    void ObservePrismMove(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(!LaughterAlive(id))return;
        foreach(var w in walls)
        {
            if(!w.Prism||!LiveWall(w)||w.Protected.Contains(id))continue;
            if(NearPrism(w,id,to,n))startStatuses.Add(new StartStatus{Kind=PrismGlare,Actor=id,Revision=w.Revision});
            bool crossed=oldN>0&&(!landing||map.MovementIsJump)&&w.Cross(P.Center(from,oldN),P.Center(to,n),n*.5);
            if((oldN==0||!w.Cuts(from,oldN))&&(crossed||w.Cuts(to,n)))
                startStatuses.Add(new StartStatus{Kind=PrismPass,Actor=id,Revision=w.Revision});
        }
    }
    void QueuePrismStart(int actor)
    {
        if(actor==0&&fleshStopped!=int.MaxValue)EndConcentration("石化术减速结束");
        if(actor==0)foreach(var c in violet)
            startStatuses.Add(new StartStatus{Kind=PrismViolet,Actor=c.Actor,Revision=c.Revision});
        if(!WallBody(actor,out var p,out int n))return;
        foreach(var w in walls)if(w.Prism&&LiveWall(w)&&!w.Protected.Contains(actor)&&NearPrism(w,actor,p,n))
            startStatuses.Add(new StartStatus{Kind=PrismGlare,Actor=actor,Revision=w.Revision});
    }
    void QueuePrismEnd(int actor)
    {
        if(FleshRestrained(actor))startStatuses.Add(new StartStatus{Kind=PrismIndigo,Actor=actor,Revision=fleshProgress.Revision});
        foreach(var c in indigo)if(c.Actor==actor)startStatuses.Add(new StartStatus{Kind=PrismIndigo,Actor=actor,Revision=c.Revision});
    }
    void PrismDepart(int id,bool spray=false)
    {
        if(PlanarWard(id)){history.Insert(0,"私人密室阻止了位面旅行。");return;}
        if(map.SceneOf(id)<0)return;
        if(map.HasContainedCreature&&(id==0||id==-1))
        {
            var options=map.MandatoryReleasePlans();
            if(options.Count>0)map.ApplyMandatoryReleasePlan(options[0]);else map.SeparatePlanarContainment();
        }
        if(map.Riding&&(id==0||map.RiderMountId==id))map.SeparatePlanarRider();
        if(map.RescueCargoId.HasValue&&(id==BattleMap.RescueId||id==map.RescueCargoId))
        {map.ForceReleaseRescueCargo();rescueCarrier.Load.Clear();rescueDropMode=false;}
        banishment.Displace(id);planarHomes.RemoveAll(h=>h.Actor==id);acidArrows.RemoveTarget(id);
        map.SetActorScene(id,-1);SyncBanishmentFlags();ObserveWaterBreathing();
        history.Insert(0,TransitActorName(id)+(spray?"因虹光喷射紫光":"因虹光法墙紫层")+"离场，不生成遗体，重置战斗后恢复。");
        CheckBattleOutcome();
    }

    IEnumerator ResolvePrism(StartStatus entry)
    {
        int id=entry.Actor;
        if(entry.Kind==PrismIndigo&&fleshProgress?.Revision==entry.Revision){yield return RepeatStoneCurse(id);yield break;}
        if(!LaughterAlive(id)||map.SceneOf(id)<0)yield break;
        var failed=new HashSet<int>();
        if(entry.Kind==PrismViolet||entry.Kind==PrismIndigo)
        {
            bool purple=entry.Kind==PrismViolet;
            var states=purple?violet:indigo;
            var state=states.Find(s=>s.Actor==id&&s.Revision==entry.Revision);
            if(state==null)yield break;
            yield return RollMappedAbilitySave(id,0,state.Dc,failed,(state.Spray?"虹光喷射":"虹光法墙")+(purple?" · 紫光":" · 靛光"),purple?3:2,otherPurityCondition:purple);
            if(purple)
            {
                states.Remove(state);
                if(failed.Contains(id))PrismDepart(id,state.Spray);
            }
            else
            {
                if(failed.Contains(id))state.Failure++;else state.Success++;
                history.Insert(0,"靛层 · "+TransitActorName(id)+"成功"+state.Success+"次，失败"+state.Failure+"次。");
                if(state.Failure>=3){if(FindSummon(id)?.PetrificationImmune!=true)petrified.Add(id);indigo.RemoveAll(s=>s.Actor==id);RefreshConcentration();}
                else if(state.Success>=3)states.Remove(state);
            }
            SyncTimedBuffs();yield break;
        }
        var wall=walls.Find(w=>w.Prism&&w.Revision==entry.Revision&&LiveWall(w));
        if(wall==null||wall.Protected.Contains(id))yield break;
        if(entry.Kind==PrismGlare)
        {
            yield return RollMappedAbilitySave(id,0,wall.Dc,failed,"虹光法墙 · 炫光",2,otherPurityCondition:true);
            if(failed.Contains(id))glareUntil[id]=worldRounds+10;
            yield break;
        }
        outcomeDeferDepth++;
        try
        {
            for(int i=wall.Layer;i<7&&LaughterAlive(id);i++)
            {
                failed.Clear();
                string title="虹光法墙 · "+PrismNames[i]+"层";
                yield return RollMappedAbilitySave(id,0,wall.Dc,failed,title,1,otherPurityCondition:i==6);
                bool full=failed.Contains(id);
                if(i>=5)
                {
                    if(!full||i==5&&MovementFreedom(id))continue;
                    var list=i==5?indigo:violet;
                    if(!list.Exists(s=>s.Actor==id&&s.Revision==wall.Revision))
                        list.Add(new PrismCondition{Actor=id,Dc=wall.Dc,Revision=wall.Revision});
                    continue;
                }
                var rolls=new int[12];int sum=0;
                for(int j=0;j<12;j++)sum+=rolls[j]=Random.Range(1,7);
                yield return PresentRoll(6,rolls,title+" 12d6 "+DamageTypes.Names[PrismTypes[i]]+" "+sum);
                var reduced=new RayDamage();yield return ReduceRayDamage(true,sum,DamageTypes.Names[PrismTypes[i]],title,reduced);
                ApplyMappedAreaDamage(id,0,full?reduced.Amount:reduced.Amount/2,PrismTypes[i],title,full);
                RefreshBestialSpirit();ReconcileFallenRescue();
            }
            SyncTimedBuffs();
        }
        finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
