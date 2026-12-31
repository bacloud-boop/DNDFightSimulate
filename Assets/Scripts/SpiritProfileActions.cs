using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int SpiritStartKind=35;
    readonly Dictionary<int,(int Source,long End)> slaadWounds=new Dictionary<int,(int,long)>();
    readonly List<int> defenderCandidates=new List<int>();
    bool defenderPending;
    int defenderChoice;
    Vector2 defenderScroll;

    void ClearSpiritActions()
    {
        ghostFears.Clear();
        ClearFiendActions();
        ClearConstructActions();
        slaadWounds.Clear();
        defenderPending=false;
        defenderCandidates.Clear();
        startStatuses.RemoveAll(s=>s.Kind==SpiritStartKind);
    }
    bool SpiritThreatened(SummonedUnit u)=>combat.MonsterCanAct&&MonsterHostileTo(u.Id)&&
        SummonTarget(-1,out var cell,out var n,out _)&&BattleMap.BodyDistance(new Vector2Int(u.X,u.Y),u.Spaces,cell,n)<=5&&
        TargetSeesSpirit(-1,u);
    void SlaadHit(SummonedUnit u,int target)
    {
        slaadWounds[target]=(u.Id,worldRounds+2);
        combat.SpiritHealingBlocked=SpiritHealingBlocked;
        var victim=FindSummon(target);
        if(victim!=null)victim.SpiritHealingBlocked=SpiritHealingBlocked;
        history.Insert(0,"史拉蟾爪击 · "+TransitActorName(target)+"不能恢复生命，至灵魄下回合开始。");
    }
    bool SpiritHealingBlocked(int actor)=>MummyCursed(actor)||slaadWounds.TryGetValue(actor,out var wound)&&worldRounds<wound.End;
    void SpiritTurnStart(int actor)
    {
        if(turnConditions.StartTurn(actor))SyncTimedBuffs();
        StoneTurnStart(actor);
        QueuePutridAura(actor);
        if(slaadWounds.Count!=0){
            foreach(var pair in new Dictionary<int,(int Source,long End)>(slaadWounds))
                if(pair.Value.Source==actor||worldRounds>=pair.Value.End)slaadWounds.Remove(pair.Key);
        }
        var unit=bestialSpirit.Unit;
        if(unit==null||!unit.Alive||unit.Id!=actor||!map.OnScene(actor))return;
        var profile=ProfileFor(unit);
        if(profile==null||profile.Kind!=SpiritKind.Slaad&&profile.Kind!=SpiritKind.MindFlayer)return;
        if(profile.Kind==SpiritKind.Slaad&&unit.Hp>=unit.MaxHp)return;
        if(profile.Kind==SpiritKind.MindFlayer&&(unit.ConditionIncapacitated||unit.SleepStage>0||unit.Stunned||unit.FeignDeath))return;
        startStatuses.Add(new StartStatus{Kind=SpiritStartKind,Actor=actor,Revision=terrainTurn});
    }
    IEnumerator ResolveSpiritStart(StartStatus entry)
    {
        if(entry.Group<0){yield return ResolvePutridAura(entry);yield break;}
        if(entry.Group>0){yield return ResolveStone(entry);yield break;}
        var unit=FindSummon(entry.Actor);
        var rules=ProfileFor(unit);
        if(rules==null||entry.Revision!=terrainTurn)yield break;
        if(rules.Kind==SpiritKind.Slaad){
            int healed=unit.Heal(5);
            history.Insert(0,"史拉蟾再生 · 恢复"+healed+" HP。");
            yield break;
        }
        if(rules.Kind!=SpiritKind.MindFlayer)yield break;
        var center=new Vector2Int(unit.X,unit.Y);
        var failed=new HashSet<int>();
        foreach(int id in BreathActors()){
            if(id==0||id==unit.Id||!LivingBodyOnScene(id)||!map.SceneBody(id,out var p,out int size)||
                BattleMap.BodyDistance(center,unit.Spaces,p,size)>5||WallBetween(center,unit.Spaces,p,size))continue;
            yield return RollMappedAbilitySave(id,unit.Id,rules.Dc,failed,"夺心魔 · 低语灵光",3);
        }
        if(failed.Count==0)yield break;
        int[] rolls={Random.Range(1,7),Random.Range(1,7)};
        int total=rolls[0]+rolls[1];
        yield return PresentRoll(6,rolls,"低语灵光 · 2d6 = "+total+" 心灵");
        foreach(int id in failed)ApplyMappedAreaDamage(id,unit.Id,total,10,"低语灵光",true);
        ReconcileFallenRescue();
        CheckBattleOutcome();
    }

    bool CanSpiritHeal(SummonedUnit unit,int target)
    {
        var rules=ProfileFor(unit);
        return rules!=null&&rules.Celestial&&!rules.HealingSpent&&unit.Alive&&unit.TurnActive&&unit.ActionAvailable&&
            !combat.Aftermath&&!summonActing&&unit.Orders.Kind==SummonCommandKind.AssistCombat&&
            target!=unit.Id&&HealingHandsCanTouch(unit.Id,target)&&!WallAttackBlocked(unit.Id,target,spell:true);
    }
    IEnumerator SpiritHealingTouch(SummonedUnit unit,int target)
    {
        if(!CanSpiritHeal(unit,target)||!unit.TryUseAction())yield break;
        var rules=ProfileFor(unit);
        rules.HealingSpent=true;
        summonActing=true;
        try{
            int[] rolls={Random.Range(1,9),Random.Range(1,9)};
            int total=RollHealingAmount(target,rolls[0]+rolls[1]+rules.Slot,16+rules.Slot);
            yield return PresentRoll(8,rolls,"治疗之触 · 2d8＋"+rules.Slot+" = "+total);
            int restored=HealRegenerationTarget(target,total);
            history.Insert(0,"治疗之触 · "+TransitActorName(target)+"恢复"+restored+" HP。");
            ObserveDeaths();
        }finally{summonActing=false;}
    }
    void DrawProfileControl(SummonedUnit unit)
    {
        var rules=ProfileFor(unit);
        if(rules==null)return;
        if(rules.Fiend)DrawFiendControl(rules);
        if(rules.Insect)DrawGiantInsect(unit,rules);
        GUILayout.Label(rules.StrikeName+" · "+rules.Range+"尺 · "+rules.StrikeDice+"d"+rules.StrikeSides+"＋"+
            rules.FixedDamage+DamageTypes.Names[rules.StrikeType],small);
        if(!rules.Celestial)return;
        bool old=GUI.enabled;
        GUI.enabled=old&&CanSpiritHeal(unit,summonTarget);
        if(GUILayout.Button(rules.HealingSpent?"治疗之触 · 已使用":"治疗之触 · 1动作 · 接触所选目标",button))
            StartCoroutine(SpiritHealingTouch(unit,summonTarget));
        GUI.enabled=old;
    }
    IEnumerator DefenderWard(SummonedUnit unit,Vector2Int cell,int spaces,CreatureCover.Body? projected)
    {
        defenderCandidates.Clear();
        defenderCandidates.Add(unit.Id);
        var origin=projected??new CreatureCover.Body(cell.x,cell.y,spaces);
        foreach(int id in BreathActors()){
            if(id==unit.Id||!SummonTarget(id,out var p,out var n,out _))continue;
            if(SummonGeometry.Distance(origin,new CreatureCover.Body(p.x,p.y,n))<=10&&SpiritSees(unit,id,p,n)&&
                !WallAttackBlocked(unit.Id,id,spell:true))defenderCandidates.Add(id);
        }
        defenderChoice=-1;
        defenderPending=true;
        try{while(defenderPending&&defenderChoice<0)yield return null;}
        finally{defenderPending=false;}
        if(defenderChoice<0||defenderChoice>=defenderCandidates.Count)yield break;
        int recipient=defenderCandidates[defenderChoice];
        if(!LaughterAlive(recipient))yield break;
        int amount=Random.Range(1,11);
        yield return PresentRoll(10,new[]{amount},"光耀锤 · "+TransitActorName(recipient)+" · 临时生命 "+amount);
        yield return OfferActorTemporaryHp(recipient,amount,"光耀锤");
    }
    void DrawDefenderWard()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.93f));
        Surface(new Rect(430,160,740,580),paperTexture);
        GUILayout.BeginArea(new Rect(460,190,680,520));
        GUILayout.Label("光耀锤 · 分配1d10临时生命",heading);
        defenderScroll=GUILayout.BeginScrollView(defenderScroll);
        for(int i=0;i<defenderCandidates.Count;i++){
            int id=defenderCandidates[i];
            if(GUILayout.Button(TransitActorName(id)+" · 已有 "+ActorTemporaryHp(id)+" 临时生命",button))defenderChoice=i;
        }
        GUILayout.EndScrollView();
        if(GUILayout.Button("放弃本次临时生命",button))defenderChoice=defenderCandidates.Count;
        GUILayout.EndArea();
    }
}
