using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    enum GlobeAction { Touch,Throw,Sling,PickUp,Pass,SetDown }
    readonly Dictionary<int,WeaponGripState> globeGrips=new Dictionary<int,WeaponGripState>();
    bool GlobeReady(int actor)
    {
        if(!map.OnScene(actor)||!LaughterAlive(actor)||!HidingObserverAwake(actor)||ActorStunned(actor))return false;
        if(actor==0)return terrainActor==0&&!summonTurns.Active&&PlayerTurnAllowed&&
            !combat.ConditionIncapacitated(true)&&!combat.PlayerParalyzed&&!PlayerInBeastForm;
        if(actor==-1)return combat.MonsterCanAct;
        if(actor==BattleMap.RescueId)return rescueCarrier.Conscious&&rescueCarrier.TurnActive;
        var unit=FindSummon(actor);
        return unit!=null&&unit.TurnActive&&unit.SleepStage==0&&!unit.Paralyzed&&!unit.ConditionIncapacitated;
    }
    bool CanTakeGlobe(int id)
    {
        if(!LaughterAlive(id)||!HidingObserverAwake(id)||CurrentBeastBody(id)!=null)return false;
        if(id==0)return PlayerFreeHand;
        if(id==-1)return false;
        return id==BattleMap.RescueId?HeldGlobes(id)==0&&!rescueCarrier.Load.Loaded:
            HeldGlobes(id)==0&&Animated(FindSummon(id))==null;
    }
    bool SpendGlobeInteraction(int actor)
    {
        if(actor==0)return weaponGrip.TryInteract(combat.PlayerRound,worldRounds,PayEquipmentAction);
        var undead=actor>0?Undead(FindSummon(actor)):null;
        if(undead==null&&!globeGrips.ContainsKey(actor))globeGrips[actor]=new WeaponGripState();
        var grip=undead?.Grip??globeGrips[actor];
        return grip.TryInteract(combat.PlayerRound,worldRounds,()=>actor==BattleMap.RescueId?rescueCarrier.UseAction():
            actor==-1?combat.TryUseMonsterAction():SpendHaste(actor)||FindSummon(actor).TryUseAction());
    }
    bool SlingReady(int id)=>id==0&&PlayerOrdinaryWeaponHeld&&selectedWeapon.Name=="投石索"&&
        !ObjectWeaponDestroyed(0,selectedWeapon.InventoryKey);
    bool GlobeWithinReach(SpellGlobe g,int actor)
    {
        if(!GlobeBody(actor,out var p,out int n)||g.Scene!=map.SceneOf(actor))return false;
        if(g.Holder.HasValue)return g.Holder==actor;
        if(g.Inside!=InsideActor(map,actor))return false;
        return BattleMap.BodyDistance(g.Cell,1,p,n)<=5&&!WallBetween(p,n,g.Cell,1)&&
            ShellPointTouchAllowed(actor,new AntilifeShellEffect.Body(g.Cell.x,g.Cell.y,1),null);
    }
    bool CanPassGlobe(int from,int to)=>from!=to&&to!=-1&&map.SameScene(from,to)&&
        CanTakeGlobe(to)&&HealingHandsCanTouch(from,to)&&ShellTouchAllowed(from,to)&&!WallAttackBlocked(from,to);
    Vector2Int GlobeImpact(int actor,Vector2Int target,out bool collision)
    {
        GlobeBody(actor,out var start,out int size);
        var origin=new Vector2Int(Mathf.Clamp(target.x,start.x,start.x+size-1),Mathf.Clamp(target.y,start.y,start.y+size-1));
        Vector2Int last=origin;
        collision=false;
        foreach(var p in BattleMap.MovementAnchors(origin,target)){
            if(WallBetween(last,1,p,1)){collision=true;return last;}
            foreach(int id in BreathActors()){
                if(id==actor||InsideActor(map,id).HasValue||!GlobeBody(id,out var cell,out int spaces))continue;
                if(BattleMap.Overlap(cell,spaces,p,1)){collision=true;return p;}
            }
            last=p;
        }
        return target;
    }
    string GlobeActionError(SpellGlobe g,int actor,GlobeAction action,Vector2Int aim,int ally=0)
    {
        if(!globes.Contains(g)||worldRounds>=g.Until||!GlobeReady(actor)||!GlobeWithinReach(g,actor))
            return "法球不在5尺触及范围内，或当前无法操作。";
        if(g.Fire?action!=GlobeAction.Touch&&action!=GlobeAction.Throw:action==GlobeAction.Touch)return "操作不适用于该法球。";
        if(!g.Fire&&!g.Holder.HasValue&&action!=GlobeAction.PickUp)return "请先拿起法球。";
        if(g.Holder.HasValue&&action==GlobeAction.PickUp)return "法球已由角色持有。";
        if(!g.Holder.HasValue&&!CanTakeGlobe(actor))return "请先腾出一只手。";
        if(action==GlobeAction.Pass&&!CanPassGlobe(actor,ally))return "同伴必须有空手且处于5尺内。";
        if(action==GlobeAction.Sling&&!SlingReady(actor))return "请先取出投石索。";
        if(action==GlobeAction.Throw||action==GlobeAction.Sling||action==GlobeAction.SetDown){
            int range=action==GlobeAction.SetDown?5:action==GlobeAction.Sling?selectedWeapon.ReachFeet:40;
            if(!map.Inside(aim,1)||!GlobeBody(actor,out var cell,out int n)||BattleMap.BodyDistance(cell,n,aim,1)>range)
                return "请选择"+range+"尺内的位置。";
            if(g.Inside.HasValue&&!BattleMap.Overlap(cell,n,aim,1))return "不能从吞咽者体内投向外界。";
            if(action==GlobeAction.SetDown)return WallBetween(cell,n,aim,1)?"放置路径被阻挡。":"";
            if(!CharmSafeTargets(actor,GlobeTargets(g,GlobeImpact(actor,aim,out _))))return CharmTargetError;
        }
        return "";
    }
    // A forced contact never changes the monster's pursuit or spends its interaction.
    bool SafeMonsterThrow(SpellGlobe g,out Vector2Int aim)
    {
        int best=0;aim=g.Cell;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);
            if(map.DistanceToCell(false,cell)>40)continue;
            var targets=GlobeTargets(g,GlobeImpact(-1,cell,out _));
            if(targets.Contains(-1)||!CharmSafeTargets(-1,targets))continue;
            int score=0;
            foreach(var t in targets)if(MonsterHostileTo(t))score++;
            if(score>best){best=score;aim=cell;}
        }
        return best>0;
    }
    IEnumerator ActOnGlobe(SpellGlobe g,int actor,GlobeAction action,Vector2Int aim,int corner=0,int ally=0,bool forced=false)
    {
        if(g==null||!globes.Contains(g))yield break;
        if(forced){
            if(!g.Fire||actor!=-1||!GlobeWithinReach(g,actor))yield break;
        }else if(rolling||reactionPending||spellTargeting||GlobeActionError(g,actor,action,aim,ally)!="")yield break;
        else if(!SpendGlobeInteraction(actor)){
            history.Insert(0,"本回合自由交互已使用，且没有剩余动作操作法球。");yield break;
        }
        bool wasBusy=rolling;rolling=true;
        try{
            if(g.Fire){
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(actor,0,g.Dc,failed,"触碰光珠",1,g.Cell);
                if(g!=bead)yield break;
                if(failed.Contains(actor)){
                    EndConcentration("触碰光珠的敏捷豁免失败");
                    yield return DrainGlobes();yield break;
                }
                if(forced)action=SafeMonsterThrow(g,out aim)?GlobeAction.Throw:GlobeAction.Touch;
                if(action==GlobeAction.Touch){
                    history.Insert(0,"触碰豁免通过，光珠留在原位。");yield break;
                }
            }
            if(action==GlobeAction.PickUp||action==GlobeAction.Pass){
                int recipient=action==GlobeAction.Pass?ally:actor;
                CarryGlobe(g,recipient);
                history.Insert(0,TransitActorName(recipient)+"接过冰封法球，计时继续。");
                yield break;
            }
            g.Corner=corner;
            if(action==GlobeAction.SetDown){
                SetDownGlobe(g,aim);history.Insert(0,"冰封法球已轻放，剩余"+(g.Until-worldRounds)+"轮。");yield break;
            }
            Vector2Int impact=GlobeImpact(actor,aim,out bool hit);
            SetDownGlobe(g,impact);
            if(g.Fire){
                if(hit)EndConcentration("光珠撞上生物或墙体");
                else history.Insert(0,"光珠已转移，蓄能继续。");
            }else QueueBurst(g);
            yield return DrainGlobes();
        }finally{rolling=wasBusy;}
    }
}
