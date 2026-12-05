using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    CreatureCover.Body? playerOpportunityTarget;
    bool PackBody(int actor,out CreatureCover.Body body)
    {
        Vector2Int cell;int spaces;body=default(CreatureCover.Body);
        if(!map.SceneBody(actor,out cell,out spaces))return false;
        if(actor==0)spaces=map.PlayerSpaces;
        body=new CreatureCover.Body(cell.x,cell.y,spaces);return true;
    }
    bool PackSupport(int attacker,int target,CreatureCover.Body? targetAt=null)
    {
        // The current roster has one enemy dummy; neutral uncontrolled units are not either side's allies.
        if(attacker==target||attacker==-1||NeutralUndead(attacker)||!map.SameScene(attacker,target))return false;
        CreatureCover.Body destination;if(targetAt.HasValue)destination=targetAt.Value;else if(!PackBody(target,out destination))return false;
        CreatureCover.Body ally;
        if(attacker!=0&&target!=0&&map.SameScene(attacker,0)&&combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerParalyzed&&!combat.PlayerFeignDeath&&!combat.ConditionIncapacitated(true)&&PackBody(0,out ally)&&SummonGeometry.Distance(ally,destination)<=5)return true;
        if(attacker!=BattleMap.RescueId&&target!=BattleMap.RescueId&&map.SameScene(attacker,BattleMap.RescueId)&&rescueCarrier.Conscious&&PackBody(BattleMap.RescueId,out ally)&&SummonGeometry.Distance(ally,destination)<=5)return true;
        foreach(var unit in map.Summons)
            if(unit.Id!=attacker&&unit.Id!=target&&unit.Alive&&!unit.FeignDeath&&unit.SleepStage==0&&!unit.ConditionIncapacitated&&!NeutralUndead(unit.Id)&&map.SameScene(attacker,unit.Id)&&PackBody(unit.Id,out ally)&&SummonGeometry.Distance(ally,destination)<=5)return true;
        return false;
    }
    bool BeastPackTactics(int attacker,int target)
    {
        var form=CurrentBeastBody(attacker);
        return form?.actionNames!=null&&Array.IndexOf(form.actionNames,"Pack Tactics")>=0&&PackSupport(attacker,target,attacker==0&&target==-1?playerOpportunityTarget:null);
    }
}
