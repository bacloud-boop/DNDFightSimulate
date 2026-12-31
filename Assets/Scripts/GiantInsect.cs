using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool VenomPoisoned(int id)=>(PotionPoison(id)||turnConditions.Has(id,3,worldRounds))&&!ResistsPoison(id);
    void ClearVenom(int id){if(drinks.TryGetValue(id,out var buff))buff.Poison=0;turnConditions.End(id,3,worldRounds);}
    bool CanSpewVenom(SummonedUnit unit,int target)
    {
        if(ProfileFor(unit)?.Kind!=SpiritKind.Centipede||!unit.Alive||!unit.TurnActive||unit.Banished||
            !unit.ControllerReady||unit.FeignDeath||unit.SleepStage>0||!unit.BonusAvailable||combat.Aftermath||
            combat.BattleFinished||summonActing||unit.Orders.Kind!=SummonCommandKind.AssistCombat||
            target==unit.Id||CharmBlocksHarm(unit.Id,target))return false;
        return SummonTarget(target,out var p,out int n,out _)&&SpiritSees(unit,target,p,n)&&
            BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,p,n)<=10&&!WallAttackBlocked(unit.Id,target);
    }
    IEnumerator SpewVenom(SummonedUnit unit,int target)
    {
        if(!CanSpewVenom(unit,target)||!unit.TryUseBonus())yield break;
        summonActing=true;
        try{
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(target,unit.Id,ProfileFor(unit).Dc,failed,"巨型蜈蚣 · 喷毒",2,avoidsPoisoned:true,magical:false);
            if(!failed.Contains(target))yield break;
            if(Petrified(target)||FindSummon(target)?.PoisonImmune==true){
                history.Insert(0,TransitActorName(target)+"免疫中毒。");
                yield break;
            }
            if(turnConditions.AddUntilStart(unit.Id,target,3,worldRounds))
                history.Insert(0,TransitActorName(target)+"中毒，持续至巨型蜈蚣下回合开始。");
        }finally{summonActing=false;}
    }
    void DrawGiantInsect(SummonedUnit unit,SpiritProfile rules)
    {
        bool old=GUI.enabled;
        if(rules.Kind==SpiritKind.Spider){
            GUI.enabled=old&&!summonActing;
            rules.WebSelected=GUILayout.SelectionGrid(rules.WebSelected?1:0,new[]{"毒刺 · 近战","蛛网弹 · 远程"},2,button)==1;
        }
        GUILayout.Label(rules.WebBolt?"命中后目标速度降为0，至蜘蛛下回合开始。":"毒刺另加1d4毒素伤害。",small);
        if(rules.Kind==SpiritKind.Centipede){
            GUI.enabled=old&&CanSpewVenom(unit,summonTarget);
            if(GUILayout.Button("喷毒 · 附赠动作 · 10尺 · 体质 DC "+rules.Dc,button))
                StartCoroutine(SpewVenom(unit,summonTarget));
        }
        GUI.enabled=old;
    }
}
