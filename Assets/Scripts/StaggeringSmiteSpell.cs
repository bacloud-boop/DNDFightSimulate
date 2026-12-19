using System.Collections;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    static int StaggeringSmiteDice(int slot,bool critical)=>slot>=4&&slot<=9?slot*(critical?2:1):0;
    IEnumerator ResolveStaggeringSmiteHit(int target,SmiteHitResult hit)
    {
        if(!hit.Staggering||!BanishLiving(target))yield break;
        var failed=new HashSet<int>();yield return RollMappedAbilitySave(target,0,hit.StaggeringDc,failed,"惊惧斩",3,otherPurityCondition:true);
        if(!BanishLiving(target))yield break;
        if(failed.Contains(target)&&turnConditions.Add(0,target,4,worldRounds))
        {
            SyncTimedBuffs();RefreshConcentration();RefreshWildShape();
            history.Insert(0,"惊惧斩：感知豁免失败，震慑至施法者下回合结束；无回合末重复豁免，不需专注。");
        }
        else history.Insert(0,"惊惧斩：感知豁免成功，不附加震慑；此前心灵伤害保留。");
    }
}
