using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string FeastName="Heroes’ Feast";
    sealed class Supper
    {
        public Vector2Int Cell;
        public int Scene;
        public long Finish;
        public readonly Dictionary<int,object> Guests=new Dictionary<int,object>();
    }
    sealed class FeastGrant
    {
        public int Id,Amount;
        public object Identity;
        public long Until;
    }
    readonly List<Supper> suppers=new List<Supper>();
    readonly List<FeastGrant> feastGrants=new List<FeastGrant>();
    readonly GridInput feastPoint=new GridInput();
    readonly HashSet<int> feastGuests=new HashSet<int>{0};
    Supper PlanFeast()
    {
        var meal=new Supper{Cell=feastPoint.Cell,Scene=map.Scene};
        foreach(int id in feastGuests)meal.Guests.Add(id,FriendsIdentity(id));
        return meal;
    }
    bool CanEat(Supper meal,int id)
    {
        if(map.SceneOf(id)!=meal.Scene||
            !map.SceneBody(id,out var p,out int n)||!ReferenceEquals(meal.Guests[id],FriendsIdentity(id))||
            BattleMap.BodyDistance(p,id==0?map.PlayerSpaces:n,meal.Cell,2)>5)return false;
        if(id==0||id==-1){
            if(map.IsContained(id==0)||combat.ExtraUnconscious?.Invoke(id==0)==true)return false;
            return id==0?combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerSuspended&&!combat.PlayerFeignDeath:
                combat.Hp>0&&!combat.MonsterSuspended&&!combat.MonsterFeignDeath&&combat.MonsterSleepStage<2;
        }
        if(id==BattleMap.RescueId)return rescueCarrier.Conscious&&rescueCarrier.ExtraUnconscious?.Invoke()!=true;
        var u=FindSummon(id);
        return u!=null&&!u.Suspended&&!u.FeignDeath&&u.SleepStage<2&&u.ExtraUnconscious?.Invoke()!=true;
    }
    string FeastError(Supper meal)
    {
        if(worldRounds>long.MaxValue-15100)return "时间超出范围。";
        if(meal.Scene!=map.SceneOf(0)||!map.Inside(meal.Cell,2)||!InSpellPath(meal.Cell,2,5,false)||
            !map.CanPlaceSummon(meal.Cell,2)||suppers.Exists(s=>s.Scene==meal.Scene&&BattleMap.Overlap(s.Cell,2,meal.Cell,2)))
            return "请在身旁选择完整空闲的2×2格。";
        int water=map.WaterCells(meal.Cell,2);
        if(water!=0&&(water!=4||map.SurfaceWaterCells(meal.Cell,2)!=0))return "宴席须完全置于陆地或完整冰面。";
        if(meal.Guests.Count<1||meal.Guests.Count>12)return "选择1至12名用餐者。";
        foreach(int id in meal.Guests.Keys)if(!CanEat(meal,id))return "每位用餐者须保持清醒且距宴席不超过5尺。";
        return "";
    }
    void DrawFeast()
    {
        DrawGridInput(feastPoint,"相邻2×2宴席起始格");
        GUILayout.Label("选定清醒的参与者 · "+feastGuests.Count+" / 12。离席或昏迷只中断本人。",small);
        foreach(int id in BreathActors()){
            if(GUILayout.Toggle(feastGuests.Contains(id),TransitActorName(id),label))feastGuests.Add(id);else feastGuests.Remove(id);
        }
        if(GUILayout.Button("清空参与者",button))feastGuests.Clear();
    }
    IEnumerator ServeFeast(Supper meal)
    {
        string error=FeastError(meal);
        if(error!=""){history.Insert(0,error);yield break;}
        meal.Finish=worldRounds+600;suppers.Add(meal);
        history.Insert(0,"英雄宴开始 · 用餐1小时后，仍在席的参与者分别掷2d10。");
    }
    void CheckDiners()
    {
        foreach(var meal in suppers){
            foreach(int id in new List<int>(meal.Guests.Keys)){
                if(CanEat(meal,id))continue;
                meal.Guests.Remove(id);
                history.Insert(0,"英雄宴 · "+TransitActorName(id)+"离席或失去意识，本次用餐中断。");
            }
        }
    }
    void SyncFeastGrants()
    {
        var refresh=new HashSet<int>();
        foreach(var g in feastGrants)refresh.Add(g.Id);
        feastGrants.RemoveAll(g=>worldRounds>=g.Until||!ReferenceEquals(g.Identity,FriendsIdentity(g.Id)));
        foreach(int id in refresh){
            int amount=0;
            foreach(var grant in feastGrants)if(grant.Id==id)amount=Math.Max(amount,grant.Amount);
            if(id==0||id==-1)combat.SetFeast(id==0,amount);
            else if(id==BattleMap.RescueId)rescueCarrier.SetFeast(amount);
            else FindSummon(id)?.SetFeast(amount);
        }
    }
    bool FeastProtected(int actor)=>actor==0?combat.PlayerFeast>0:actor==-1?combat.MonsterFeast>0:
        actor==BattleMap.RescueId?rescueCarrier.FeastHp>0:FindSummon(actor)?.FeastHp>0;
    IEnumerator AdvanceFeasts()
    {
        if(feastGrants.Count!=0)SyncFeastGrants();
        if(suppers.Count==0)yield break;
        CheckDiners();
        foreach(var meal in suppers.ToArray()){
            if(worldRounds<meal.Finish)continue;
            suppers.Remove(meal);
            foreach(var pair in meal.Guests){
                int id=pair.Key;
                int[] rolls={UnityEngine.Random.Range(1,11),UnityEngine.Random.Range(1,11)};
                int amount=rolls[0]+rolls[1];
                yield return PresentRoll(10,rolls,"英雄宴 · "+TransitActorName(id)+" · 生命上限 +"+amount);
                feastGrants.Add(new FeastGrant{Id=id,Identity=pair.Value,Until=meal.Finish+14400,Amount=amount});
                history.Insert(0,TransitActorName(id)+"完成英雄宴 · 生命上限加值 "+amount+"，获得毒素抗性、恐慌和中毒免疫，持续24小时。");
            }
            SyncFeastGrants();
        }
    }
    void DrawFeastMap(Rect board)
    {
        foreach(var meal in suppers)if(meal.Scene==map.Scene){
            Rect r=BodyRect(board,meal.Cell,2);Fill(r,new Color(.8f,.5f,.1f,.55f));GUI.Label(r,"宴",small);
        }
        if(panel=="spells"&&selectedSpellName==FeastName&&map.Inside(feastPoint.Cell,2))
            Fill(BodyRect(board,feastPoint.Cell,2),FeastError(PlanFeast())==""?new Color(.2f,.8f,.4f,.42f):new Color(.9f,.2f,.1f,.4f));
    }
    void DrawFeastStatus()
    {
        foreach(var meal in suppers)GUILayout.Label("英雄宴 · "+meal.Guests.Count+"名用餐 · 剩余"+(meal.Finish-worldRounds)+"轮",small);
        foreach(var g in feastGrants)GUILayout.Label(TransitActorName(g.Id)+" · 英雄宴 +"+g.Amount+" HP · 剩余"+(g.Until-worldRounds)+"轮（同名取高）",small);
    }
}
