using System.Collections;
using System.Collections.Generic;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    List<int> SprayTargets(BreathTemplate cone) => cone.Valid ? BreathTargets(0,cone,spell:true) : new List<int>();

    IEnumerator CastPrismaticSpray(BreathTemplate cone,int caster)
    {
        if(!cone.Valid || cone.Line || cone.LengthFeet!=60) yield break;
        var targets=ImpactTargets(SprayTargets(cone));
        var failed=new HashSet<int>();
        long dc=RouteSaveDc(caster);
        bool preview=burningPreview;
        var previous=burningTemplate;
        int source=burningSource;
        burningPreview=true;
        burningTemplate=cone;
        burningSource=0;
        outcomeDeferDepth++;
        try
        {
            foreach(int actor in targets)
                yield return RollMappedAbilitySave(actor,0,dc,failed,"虹光喷射",1,otherPurityCondition:true);
            foreach(int actor in targets)
            {
                if(!LaughterAlive(actor)) continue;
                string title="虹光喷射 · "+TransitActorName(actor);
                int count=1;
                for(int index=0;index<count;index++)
                {
                    int roll=Random.Range(1,9);
                    string ray=roll==8?(count==1?"双射线":"重掷"):PrismNames[roll-1]+"光";
                    history.Insert(0,title+" 1d8 = "+roll+" · "+ray);
                    yield return PresentRoll(8,new[]{roll},title+" · "+ray);
                    if(roll==8)
                    {
                        count=2;
                        index--;
                        continue;
                    }
                    if(LaughterAlive(actor)) yield return ResolveSprayRay(actor,roll-1,dc,failed.Contains(actor));
                }
            }
            SyncTimedBuffs();
            RefreshUndeadFollowers();
            NoticeCastingInterruption();
        }
        finally
        {
            burningPreview=preview;
            burningTemplate=previous;
            burningSource=source;
            outcomeDeferDepth--;
            CheckBattleOutcome();
        }
    }

    IEnumerator ResolveSprayRay(int actor,int color,long dc,bool failed)
    {
        string title="虹光喷射 · "+PrismNames[color]+"光";
        if(color>=5)
        {
            if(!failed || color==5 && MovementFreedom(actor)) yield break;
            var effects=color==5?indigo:violet;
            effects.Add(new PrismCondition{Actor=actor,Dc=dc,Revision=++wallRevision,Spray=true});
            history.Insert(0,title+"使"+TransitActorName(actor)+(color==5?"束缚，回合末体质豁免。":"目盲，施法者下回合开始感知豁免。"));
            SyncTimedBuffs();
            yield break;
        }
        int type=PrismTypes[color],total=0;
        var rolls=new int[12];
        for(int i=0;i<rolls.Length;i++) total+=rolls[i]=Random.Range(1,7);
        yield return PresentRoll(6,rolls,title+" 12d6 "+DamageTypes.Names[type]+" "+total);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,total,DamageTypes.Names[type],title,reduced);
        int amount=ApplyMappedAreaDamage(actor,0,failed?reduced.Amount:reduced.Amount/2,type,title,failed);
        if(actor==0) yield return MaintainConcentration(amount);
        RefreshBestialSpirit();
        ReconcileFallenRescue();
    }
}
