using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string BlinkName="Blink";
    long blinkUntil;
    sealed class BlinkTrip
    {
        public int Home,Plane;
        public long ReturnAttempt=-1;
        public Vector2Int Origin;
        public bool Diving,Passenger,PassengerDiving;
    }
    BlinkTrip blinkTrip;
    bool blinkReturning;
    bool OnEtherealPlane=>blinkTrip!=null&&blinkTrip.Plane==map.SceneOf(0);
    void CastBlink()
    {
        blinkUntil=worldRounds+10;
        history.Insert(0,"闪现术 · 10回合内，每次玩家回合结束掷1d6。");
    }
    void ResetBlink()
    {
        blinkTrip=null;blinkUntil=0;blinkReturning=false;blinkChoices.Clear();blinkChoice=null;
    }
    bool OpenBlink(int roll)
    {
        if(worldRounds>=blinkUntil||roll<4||roll>6||map.SceneOf(0)<0)return false;
        if(OnEtherealPlane){blinkUntil=0;return false;}
        if(nextDemiplane==int.MaxValue||PlanarWard(0)){
            history.Insert(0,"闪现术 · 无法跨越位面。");return false;
        }
        var trip=new BlinkTrip{Home=map.SceneOf(0),Plane=nextDemiplane++,Origin=map.Player,
            Diving=map.PlayerAquatic.Submerged,Passenger=map.IsContained(false),PassengerDiving=map.MonsterAquatic.Submerged};
        if(map.PlaneEntryAllowed?.Invoke(0,trip.Plane)==false||
            trip.Passenger&&map.PlaneEntryAllowed?.Invoke(-1,trip.Plane)==false)return false;
        if(map.IsContained(true))map.SeparatePlanarContainment();
        if(map.Riding)map.SeparatePlanarRider();
        var disk=PlatformOf(0);
        if(disk!=null)ReleaseDiskBody(disk,0);
        blinkTrip=trip;
        map.SetActorScene(0,trip.Plane);
        if(trip.Passenger)map.SetActorScene(-1,trip.Plane);
        map.ViewActorScene(0);map.SyncWaterPositions();RefreshPhantoms();
        foreach(var f in forceCarriers.ToArray())if(f is Disk d&&d.Scene!=trip.Plane)EndForce(d,"施法者离开位面");
        ObserveWaterBreathing();
        history.Insert(0,"闪现术 · 进入以太位面，原位面60尺内呈灰色，无法跨位面交互。");
        return true;
    }
    IEnumerator BlinkAtTurnEnd()
    {
        if(StoneInside||worldRounds>=blinkUntil||combat.PlayerDead||map.SceneOf(0)<0)yield break;
        int result=Random.Range(1,7);
        yield return PresentRoll(6,new[]{result},"闪现术 · "+result+"（4～6进入以太位面）");
        if(result<4){history.Insert(0,"闪现术 · "+result+"，留在原位面。");yield break;}
        if(!OnEtherealPlane){
            foreach(var w in walls.ToArray()){
                if(!LiveWall(w)||!w.Cage||!w.Encloses(map.Player,map.PlayerSpaces))continue;
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(0,0,w.Dc,failed,"力场监牢 · 闪现脱离",5);
                if(failed.Contains(0))yield break;
            }
        }
        OpenBlink(result);
    }
    bool BlinkHomeVisible(Vector2Int p,int n,bool invisible=false)
    {
        var t=blinkTrip;
        if(t==null||BattleMap.BodyDistance(t.Origin,map.PlayerSpaces,p,n)>60)return false;
        return VisibilityBetween(true,t.Origin.x,t.Origin.y,map.PlayerSpaces,p.x,p.y,n,invisible,
            remote:false,perceivedScene:t.Home)<2;
    }
    bool BlinkSeenByMonster()
    {
        if(!OnEtherealPlane||blinkTrip.Home!=map.SceneOf(-1))return false;
        int distance=BattleMap.BodyDistance(map.Monster,map.MonsterSpaces,blinkTrip.Origin,map.PlayerSpaces);
        return (senses.SeesInvisible(false,worldRounds)||senses.TrueSight(false,worldRounds)&&distance<=120)&&
            VisibilityBetween(false,map.Monster.x,map.Monster.y,map.MonsterSpaces,blinkTrip.Origin.x,
                blinkTrip.Origin.y,map.PlayerSpaces,remote:false)<2;
    }
    // Evaluate candidates while the original scene is visible. The caster is still
    // absent, so its old cell is free unless somebody else has moved into it.
    void CollectBlinkLandings()
    {
        blinkChoices.Clear();
        var t=blinkTrip;
        if(!OnEtherealPlane||map.PlaneEntryAllowed?.Invoke(0,t.Home)==false)return;
        int view=map.Scene,n=map.PlayerSpaces;
        try{
            map.ViewScene(t.Home);
            for(int y=0;y<=map.Size-n;y++)for(int x=0;x<=map.Size-n;x++){
                var p=new Vector2Int(x,y);
                if(BattleMap.FeetBetween(t.Origin,p)>10||!map.CanPlaceSummon(p,n)||
                    map.PlaneLandingAllowed?.Invoke(p,n)==false||!BlinkHomeVisible(p,n))continue;
                blinkChoices.Add(p);
            }
        }finally{map.ViewScene(view);}
    }
    bool CloseBlink(Vector2Int? choice)
    {
        var t=blinkTrip;
        if(!OnEtherealPlane)return false;
        CollectBlinkLandings();
        if(choice.HasValue?!blinkChoices.Contains(choice.Value):blinkChoices.Count>0)return false;
        if(!map.RestoreSceneBody(0,t.Home,choice??t.Origin,out bool shared))return false;
        if(t.Passenger&&map.SceneOf(-1)==t.Plane){
            if(map.IsContained(false))map.SetActorScene(-1,t.Home);
            else map.RestoreSceneBody(-1,t.Home,t.Origin,out _);
            map.RestoreSceneWater(-1,t.PassengerDiving);
        }
        map.ViewActorScene(0);map.RestoreSceneWater(0,t.Diving);
        blinkTrip=null;blinkChoices.Clear();
        var p=map.Player;int n=map.PlayerSpaces;
        if(shared)combat.PlayerProne=true;
        map.MovementObserved?.Invoke(0,new Vector2Int(-100,-100),p,0,n,true);
        history.Insert(0,"闪现术 · "+(choice.HasValue?"返回":"自动返回最近可用位置 ")+(p.x+1)+"列"+(p.y+1)+"行。");
        ObserveWaterBreathing();SyncTimedBuffs();return true;
    }
    IEnumerator ResumeBlinkAfterBattle()
    {
        rolling=true;
        try{yield return ReturnFromBlink();}
        finally{rolling=false;}
    }
    IEnumerator ReturnFromBlink()
    {
        if(blinkTrip==null||blinkReturning)yield break;
        if(!OnEtherealPlane){blinkTrip=null;yield break;}
        blinkReturning=true;blinkTrip.ReturnAttempt=worldRounds;
        try{
            CollectBlinkLandings();blinkChoice=null;
            if(blinkChoices.Count>1){
                BuildBlinkView();
                while(!blinkChoice.HasValue&&OnEtherealPlane)yield return null;
            }else if(blinkChoices.Count==1)blinkChoice=blinkChoices[0];
            if(OnEtherealPlane&&!CloseBlink(blinkChoice)){
                history.Insert(0,"闪现术 · 原位面禁止返回，保留离场状态。");
            }
        }finally{blinkReturning=false;blinkChoice=null;blinkChoices.Clear();}
    }
}
