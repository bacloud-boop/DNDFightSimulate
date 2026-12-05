using System.Collections;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    const string BanishingSmiteTitle="放逐斩";
    static int BanishingSmiteDice(int slot,bool critical)=>slot>=5&&slot<=9?(critical?10:5):0;
    static bool BanishingSmiteThreshold(int before,int after)=>after>=0&&after<=50&&before>after;
    bool BanishingSmiteReady=>BanishmentEffect.ValidTime(worldRounds)&&nextDemiplane<int.MaxValue;
    void EndEmptyBanishingSmite(string reason)
    {if(concentrationSpell==BanishingSmiteTitle)EndConcentration(reason);}
    IEnumerator ResolveBanishingSmiteHit(int target,SmiteHitResult hit)
    {
        if(!hit.Banishing||concentrationSpell!=BanishingSmiteTitle)yield break;
        if(!BanishLiving(target)||!BanishingSmiteThreshold(hit.HpBefore,hit.HpAfter))
        {
            history.Insert(0,"放逐斩：此次攻击须实际扣除至少1点HP，且结算后HP不超过50，才触发放逐豁免；已结算的力场伤害保留。");
            EndEmptyBanishingSmite("没有符合放逐条件的存活目标");yield break;
        }
        if(!PlayerCanSustainCast){EndEmptyBanishingSmite("施法者无法维持专注");yield break;}
        var failed=new HashSet<int>();yield return RollMappedAbilitySave(target,0,hit.BanishingDc,failed,"放逐斩",5);
        if(concentrationSpell!=BanishingSmiteTitle)yield break;
        if(!PlayerCanSustainCast||!failed.Contains(target)||!BanishLiving(target))
        {EndEmptyBanishingSmite("目标豁免成功、死亡或施法者无法维持专注");yield break;}
        if(!BeginBanishmentTrip(9,5,new[]{new BanishmentEffect.Target(target,BanishType(target))},BanishingSmiteTitle,false,hit.BanishStarted))
            EndEmptyBanishingSmite("放逐目标或场景已失效");
    }
}
