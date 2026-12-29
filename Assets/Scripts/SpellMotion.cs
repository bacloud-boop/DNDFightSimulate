using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class GridInput
    {
        public string X="1",Y="1";
        public Vector2Int Cell=>int.TryParse(X,out int x)&&int.TryParse(Y,out int y)&&x>0&&y>0?
            new Vector2Int(x-1,y-1):new Vector2Int(-1,-1);
        public void Set(Vector2Int p){X=(p.x+1).ToString();Y=(p.y+1).ToString();}
    }
    void DrawGridInput(GridInput input,string title)
    {
        GUILayout.Label(title+" · 列 / 行",small);
        GUILayout.BeginHorizontal();
        input.X=IntegerField(input.X,false);input.Y=IntegerField(input.Y,false);
        GUILayout.EndHorizontal();
    }
    bool MotionTarget(int actor,out Vector2Int cell,out int spaces)
    {
        cell=default;spaces=0;
        return LaughterAlive(actor)&&map.SameScene(0,actor)&&map.OnScene(actor)&&
            HealingHandsTarget(actor,out cell,out spaces,out _)&&
            !(actor==0||actor==-1?map.IsContained(actor==0)||map.IsCarried(actor==0):false);
    }
    void DrawMotionTargets(ref int target,Func<int,bool> valid)
    {
        var actors=new List<int>{0,-1};
        if(map.RescuePosition.HasValue)actors.Add(BattleMap.RescueId);
        foreach(var u in map.SceneSummons)if(u.Alive)actors.Add(u.Id);
        foreach(int id in actors)if(valid(id)&&GUILayout.Button((target==id?"✓ ":"")+TransportName(id),button))target=id;
    }
    void StartMotionFocus(string name,int rounds)
    {
        concentrationSpell=name;concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+rounds;
    }
    bool InSpellPath(Vector2Int p,int n,int range,bool sight=true)=>
        map.Inside(p,n)&&map.OnScene(0)&&!map.IsContained(true)&&
        BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)<=range&&
        !WallBetween(map.Player,map.PlayerSpaces,p,n)&&(!sight||VisibilityAt(true,p,n)<2);
    bool MotionStep(int actor,Vector2Int next)
    {
        if(!map.MovementBody(actor,out var from,out int n)||!map.Inside(next,n)||PhysicalWall(from,next,n))return false;
        if(PhantomRiding(actor))LeavePhantom(SeatOf(actor));
        if(actor==0&&map.Riding&&!map.DismountRider())return false;
        return map.ForceWindStep(actor,next);
    }
    bool PayMotionBonus()=>combat.Aftermath?combat.TryUseAftermathBonusAction():combat.TryUseBonusAction();
    bool MotionReady=>!rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&
        !combat.PlayerDead&&combat.PlayerHp>0&&!combat.ConditionIncapacitated(true)&&!combat.PlayerParalyzed;
}
