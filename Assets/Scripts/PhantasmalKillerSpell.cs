using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string KillerName="Phantasmal Killer";
    const int KillerSaveKind=16;
    int killerChoice=-1;
    // Both illusions share a concentration clock and recurring saves. Each
    // recipient retains its own identity and can end its effect independently.
    sealed class Nightmare
    {
        public bool Weird;
        public string Title=>Weird?"怪影杀手":"魅影杀手";
        public int RepeatDice;
        public long Dc, End, Revision;
        public readonly Dictionary<int,object> Targets=new Dictionary<int,object>();
    }
    Nightmare nightmare;
    bool NightmareActive(int actor) => nightmare!=null && worldRounds<nightmare.End &&
        nightmare.Targets.TryGetValue(actor,out var identity) && LaughterAlive(actor) &&
        ReferenceEquals(identity,FriendsIdentity(actor));
    bool KillerPenalty(int actor)=>NightmareActive(actor)&&!nightmare.Weird;
    bool WeirdFear(int actor)=>!HolyShield(actor,0)&&NightmareActive(actor)&&nightmare.Weird&&!FearConditionImmune(actor);
    bool MentalDisadvantage(bool player)=>MentalDisadvantage(player?0:-1);
    bool MentalDisadvantage(int actor)=>WightSunPenalty(actor)||SymbolAffects(actor,MagicGlyph.Effect.Discord)||KillerPenalty(actor)||FearDisadvantage(actor);
    void EndNightmare()
    {
        nightmare=null;
        startStatuses.RemoveAll(e=>e.Kind==KillerSaveKind);
    }
    void RefreshNightmare()
    {
        if(nightmare==null)return;
        foreach(int actor in nightmare.Targets.Keys)if(NightmareActive(actor))return;
        EndConcentration(nightmare.Title+"已到期或所有目标均已解除效果");
    }
    void RemoveWeirdFear(int actor)
    {
        if(nightmare==null||!nightmare.Weird||!nightmare.Targets.Remove(actor))return;
        startStatuses.RemoveAll(e=>e.Kind==KillerSaveKind&&e.Actor==actor);
        RefreshNightmare();
    }
    bool KillerTargetLegal(int actor) => SanctuaryLegal(0,actor,120,sight:true) &&
        !(bestialSpirit.Active&&actor==bestialSpirit.Unit.Id) && !(actor>0&&Animated(FindSummon(actor))!=null);
    string KillerError() => worldRounds>long.MaxValue-10?"世界时间超出范围。":
        !KillerTargetLegal(killerChoice)?"需要120尺内可见、切换专注后仍存在的合法生物。":"";
    void DrawKillerChoices()
    {
        foreach(int actor in BreathActors()){
            bool legal=KillerTargetLegal(actor);
            if(GUILayout.Toggle(killerChoice==actor,TransitActorName(actor)+(legal?"":" · 不可选"),label))killerChoice=actor;
        }
        GUILayout.Label("感知豁免，首次成功只受半伤。失败受到"+directSlotLevel+"d10心灵伤害，攻击和属性检定具有劣势。每回合末重新豁免，失败再次受伤，成功结束。",small);
    }
    IEnumerator CastKiller(int actor,int caster,int slot)
    {
        var plan=new SanctuaryPlan(actor,"魅影杀手");
        yield return CheckSanctuary(0,plan,(id,index)=>KillerTargetLegal(id));
        if(!plan.Accepted||combat.ConditionIncapacitated(true))yield break;
        yield return BeginNightmare(plan.Targets,caster,slot,false);
    }
    void QueueKillerSave(int actor)
    {
        if(!KillerPenalty(actor)&&!WeirdFear(actor))return;
        startStatuses.Add(new StartStatus{Actor=actor,Kind=KillerSaveKind,
            Revision=nightmare.Revision,Group=nightmare.Weird?1:0});
    }
    IEnumerator RepeatKillerSave(int actor,long revision)
    {
        var effect=nightmare;
        if(effect==null||effect.Revision!=revision||!(effect.Weird?WeirdFear(actor):KillerPenalty(actor)))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,0,effect.Dc,failed,effect.Title+" · 回合末",3,avoidsFrightened:effect.Weird);
        if(nightmare!=effect||!NightmareActive(actor))yield break;
        if(!failed.Contains(actor)){
            effect.Targets.Remove(actor);
            history.Insert(0,TransitActorName(actor)+"通过感知豁免，摆脱"+effect.Title+"。");
            RefreshNightmare();
            yield break;
        }
        yield return NightmareDamage(effect.Title,new[]{actor},failed,effect.RepeatDice);
    }
    IEnumerator BeginNightmare(IList<int> actors,int caster,int slot,bool weird)
    {
        if(actors.Count==0||combat.ConditionIncapacitated(true))yield break;
        var effect=new Nightmare{Weird=weird,RepeatDice=weird?5:slot,End=worldRounds+10,
            Dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),Revision=spellCastSequence};
        var failed=new HashSet<int>();
        foreach(int actor in actors){
            yield return RollMappedAbilitySave(actor,0,effect.Dc,failed,effect.Title,3,avoidsFrightened:weird);
            if(!failed.Contains(actor))continue;
            if(weird&&NewFearImmune(actor,0)){
                history.Insert(0,TransitActorName(actor)+"免疫恐慌，仍承受初始心灵伤害。");
                continue;
            }
            effect.Targets.Add(actor,FriendsIdentity(actor));
        }
        if(effect.Targets.Count>0){
            nightmare=effect;
            concentrationSpell=effect.Title;
            concentrationExpiresRound=int.MaxValue;
            concentrationExpiresWorld=effect.End;
        }
        yield return NightmareDamage(effect.Title,actors,failed,weird?10:slot);
    }
    IEnumerator NightmareDamage(string title,IList<int> actors,HashSet<int> failed,int count,int sides=10,bool showSave=true)
    {
        int sum=0;
        var rolls=new int[count];
        for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,sides+1);sum+=rolls[i];}
        dice=title+" · 心灵伤害";
        yield return PresentRoll(sides,rolls,count+"d"+sides+" = "+sum);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,sum,"心灵",title,reduced);
        int self=0;
        outcomeDeferDepth++;
        try{
            foreach(int actor in actors){
                bool saved=!failed.Contains(actor);
                var packet=new long[13];packet[10]=saved?reduced.Amount/2:reduced.Amount;
                int dealt=ApplyMappedDamagePacket(actor,0,packet);
                if(actor==0)self=dealt;
                history.Insert(0,title+" · "+TransitActorName(actor)+(!showSave?"":saved?"首次豁免成功，半伤后结束":"感知豁免失败")+"，受到"+dealt+"点心灵伤害。");
            }
            yield return MaintainConcentration(self);
            RefreshUndeadFollowers();RefreshBestialSpirit();ReconcileFallenRescue();RefreshNightmare();RefreshHiding();
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
