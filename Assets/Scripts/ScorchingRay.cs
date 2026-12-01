using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    IEnumerator ResolveEldritchBlast(int caster){
        int count=AcidSplash.DiceCount(classes.TotalLevel);var targets=new bool[count];var plan=new SanctuaryPlan(new int[count],"整次射线法术");for(int i=0;i<count;i++)plan.Targets[i]=missileTargetsPlayer[i]?0:-1;yield return PrepareSanctuary(0,plan,120,false,true,separateAttacks:true);if(!plan.Accepted)yield break;NoteDuelSpellTargets(plan.Targets);for(int i=0;i<count;i++)targets[i]=plan.Targets[i]==0;
        for(int i=0;i<count;i++){
            if(!combat.PlayerCanAct)yield break;
            if(!targets[i]&&combat.Hp==0)continue;
            var beam=new DirectSpell("Eldritch Blast Beam","魔能爆 "+(i+1)+" / "+count,"",0,120,10,attack:true,damageType:"力场",baseDice:1);
            yield return ResolveDirectSpell(beam,targets[i],caster,1,true,true);
        }
    }
    IEnumerator ResolveScorchingRays(int caster,int slot)
    {
        int count=slot+1;var targets=new bool[count];var plan=new SanctuaryPlan(new int[count],"整次射线法术");for(int i=0;i<count;i++)plan.Targets[i]=missileTargetsPlayer[i]?0:-1;yield return PrepareSanctuary(0,plan,120,false,true,separateAttacks:true);if(!plan.Accepted)yield break;NoteDuelSpellTargets(plan.Targets);for(int i=0;i<count;i++)targets[i]=plan.Targets[i]==0;
        for(int i=0;i<count;i++){
            if(!combat.PlayerCanAct){history.Insert(0,"灼热射线中止：施法者不能继续行动或战斗已结束。");yield break;}
            if(!targets[i]&&combat.Hp==0){history.Insert(0,"灼热射线跳过已死亡目标。");continue;}
            var beam=new DirectSpell("Scorching Ray Beam","灼热射线 "+(i+1)+" / "+count,"",2,120,6,attack:true,damageType:"火焰",baseDice:2);
            yield return ResolveDirectSpell(beam,targets[i],caster,2,true,true);
        }
    }
}
