using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const long BefuddlementInterval=30L*24*60*10;
    sealed class Befuddlement
    {
        public int Target, Source;
        public object Identity;
        public long Dc, Next;
    }
    readonly List<Befuddlement> befuddlements=new List<Befuddlement>();
    int befuddlementTarget=-1;

    bool Befuddled(int actor)=>befuddlements.Exists(e=>e.Target==actor&&ReferenceEquals(e.Identity,FriendsIdentity(actor)));
    int ClearBefuddlement(int actor)=>befuddlements.RemoveAll(e=>e.Target==actor);
    void DrawBefuddlementChoices()
    {
        foreach(int actor in BreathActors()){
            bool legal=SanctuaryLegal(0,actor,150,sight:true);
            if(GUILayout.Toggle(actor==befuddlementTarget,TransitActorName(actor)+(legal?"":" · 不可选"),label))befuddlementTarget=actor;
        }
        GUILayout.Label("智力豁免失败受到10d12心灵伤害，不能施法或使用魔法动作。成功只受半伤。每30天重试，医疗术或高等复原术可以解除。",small);
    }
    string BefuddlementError()=>worldRounds>long.MaxValue-BefuddlementInterval?"世界时间超出范围。":
        SanctuaryLegal(0,befuddlementTarget,150,sight:true)?"":"需要150尺内可见的合法目标。";

    IEnumerator ResolveBefuddlement(int source,int target,int caster)
    {
        if(source==0){
            var plan=new SanctuaryPlan(target,"摧心术");
            yield return PrepareSanctuary(0,plan,150,sight:true);
            if(!plan.Accepted)yield break;
            target=plan.Targets[0];
        }
        long dc=source==0?8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]):MonsterSpellDc;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(target,source,dc,failed,"摧心术",4);
        bool blocked=failed.Contains(target);
        var rolls=new int[10];int sum=0;
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,13);sum+=rolls[i];}
        dice="摧心术 · 心灵伤害";
        yield return PresentRoll(12,rolls,"10d12 = "+sum);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(source==0,sum,"心灵","摧心术",reduced);
        var raw=new long[13];raw[10]=blocked?reduced.Amount:reduced.Amount/2;
        if(blocked){
            befuddlements.Add(new Befuddlement{Target=target,Source=source,Identity=FriendsIdentity(target),
                Dc=dc,Next=worldRounds+BefuddlementInterval});
        }
        int damage=!blocked&&PowerBenefits(target)?0:ApplyMappedDamagePacket(target,source,raw);
        history.Insert(0,"摧心术 · "+TransitActorName(target)+(blocked?"智力豁免失败，禁止施法与魔法动作":"智力豁免成功")+"，受到"+damage+"点心灵伤害。");
        yield return MaintainConcentration(target==0?damage:0);
        RefreshUndeadFollowers();RefreshBestialSpirit();CheckBattleOutcome();
    }
    IEnumerator RepeatBefuddlementSaves()
    {
        if(befuddlements.Count==0)yield break;
        foreach(var effect in new List<Befuddlement>(befuddlements)){
            if(!ReferenceEquals(effect.Identity,FriendsIdentity(effect.Target))){
                befuddlements.Remove(effect);
                continue;
            }
            while(worldRounds>=effect.Next){
                if(LaughterAlive(effect.Target)){
                    var failed=new HashSet<int>();
                    yield return RollMappedAbilitySave(effect.Target,effect.Source,effect.Dc,failed,"摧心术 · 每30日",4);
                    if(!failed.Contains(effect.Target)){
                        befuddlements.Remove(effect);
                        history.Insert(0,TransitActorName(effect.Target)+"通过智力豁免，解除该次摧心术。");
                        break;
                    }
                }
                if(effect.Next>long.MaxValue-BefuddlementInterval){effect.Next=long.MaxValue;break;}
                effect.Next+=BefuddlementInterval;
            }
        }
    }
}
