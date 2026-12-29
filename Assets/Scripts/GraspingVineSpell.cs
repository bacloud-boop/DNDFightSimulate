using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    sealed class Vine
    {
        public Vector2Int Cell;
        public int Scene,Caster,Limit;
        public long Dc,Turn;
        public readonly Dictionary<int,object> Held=new Dictionary<int,object>();
    }
    Vine vine;
    int vineTarget=-1,vineChoice,vineCandidate;
    bool vinePrompt;
    bool VineActive=>vine!=null&&worldRounds<concentrationExpiresWorld;
    bool VineHeld(int actor)=>VineActive&&vine.Held.TryGetValue(actor,out var body)&&ReferenceEquals(body,FriendsIdentity(actor))
        &&map.SceneOf(actor)==vine.Scene&&LaughterAlive(actor)&&!MovementFreedom(actor)
        &&(palm==null||PalmActive&&map.MovementBody(actor,out var at,out int n)&&BattleMap.BodyDistance(at,n,palm.Cell,2)<=5);
    string GripName=>palm==null?"擒抱藤":"擒拿掌";
    void EndVine(){vine=null;vinePrompt=false;}
    void CleanVine()
    {
        if(!VineActive)return;
        foreach(int id in new List<int>(vine.Held.Keys))if(!VineHeld(id))vine.Held.Remove(id);
    }
    bool VineTarget(Vector2Int origin,int actor)=>actor!=BattleMap.RescueId&&SummonTarget(actor,out var p,out int n,out _)
        &&LaughterAlive(actor)&&LocationKnown(0,actor)&&!CharmBlocksHarm(0,actor)&&map.SameScene(0,actor)
        &&BattleMap.BodyDistance(origin,1,p,n)<=30&&!WallBetween(origin,1,p,n);
    string VineError()
    {
        if(worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(!VisionPoint(out var p)||map.IsWater(p)||!map.CanPlaceSummon(p,1)||map.IsContained(true))return "请选择未占用的陆地格。";
        if(VisibilityAt(true,p,1)>=2||map.DistanceToCell(true,p)>60||WallBetween(map.Player,map.PlayerSpaces,p,1))return "藤蔓须在60尺内、可见且路径畅通。";
        return VineTarget(p,vineTarget)?"":"请选择藤蔓30尺内的目标。";
    }
    void DrawVineTargets(Vector2Int p)
    {
        foreach(int id in BreathActors())if(VineTarget(p,id)&&GUILayout.Button((vineTarget==id?"✓ ":"")+TransitActorName(id),button))vineTarget=id;
    }
    void DrawVineChoices()
    {
        GUILayout.Label("藤蔓落点列、行",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        if(VisionPoint(out var p))DrawVineTargets(p);
    }
    void ReleaseVine(int id)
    {
        if(vine==null||!vine.Held.Remove(id))return;
        history.Insert(0,TransitActorName(id)+"脱离"+GripName+"。");
        SyncTimedBuffs();
    }
    void DrawVineControl()
    {
        if(PalmActive||!VineActive||map.Scene!=vine.Scene)return;
        CleanVine();
        GUILayout.Label("擒抱藤 · 已抓住 "+vine.Held.Count+" / "+vine.Limit,small);
        foreach(int id in new List<int>(vine.Held.Keys))if(GUILayout.Button("免费释放"+TransitActorName(id),button))ReleaseVine(id);
        DrawVineTargets(vine.Cell);
        if(!rolling&&terrainActor==0&&vine.Turn!=terrainTurn&&combat.BonusActionAvailable&&VineTarget(vine.Cell,vineTarget)
            &&GUILayout.Button("擒抱藤攻击（附赠动作）",button))StartCoroutine(RepeatVine(vineTarget));
    }
    void DrawVinePrompt()
    {
        Surface(new Rect(420,155,760,590),paperTexture);
        GUILayout.BeginArea(new Rect(450,180,700,540));
        GUILayout.Label("擒抱名额已满 · 新目标 "+TransitActorName(vineCandidate),heading);
        foreach(int id in vine.Held.Keys)
            if(GUILayout.Button("释放"+TransitActorName(id)+"，抓住新目标",button))vineChoice=id;
        if(GUILayout.Button("放弃新擒抱",button))vineChoice=vineCandidate;
        GUILayout.EndArea();
    }
    IEnumerator CastVine(Vector2Int cell,int target,int caster,int slot)
    {
        vine=new Vine{Cell=cell,Scene=map.Scene,Caster=caster,Turn=terrainTurn,Limit=slot-3,Dc=RouteSaveDc(caster)};
        concentrationSpell="擒抱藤";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;
        yield return VineAttack(target);
    }
    IEnumerator RepeatVine(int target)
    {
        if(!VineActive||rolling||terrainActor!=0||vine.Turn==terrainTurn||!VineTarget(vine.Cell,target)||!combat.TryUseBonusAction())yield break;
        rolling=true;panel="";vine.Turn=terrainTurn;
        try {yield return VineAttack(target);}
        finally {rolling=false;}
    }
    IEnumerator VineAttack(int actor)
    {
        var active=vine;
        var plan=new SanctuaryPlan(actor,"擒抱藤攻击");
        yield return CheckSanctuary(0,plan,(id,i)=>VineTarget(active.Cell,id));
        if(!plan.Accepted||vine!=active)yield break;
        actor=plan.Targets[0];
        var hit=new SpellAttackResult();
        yield return RollMappedSpellAttack(0,actor,active.Caster,"擒抱藤",hit,true,active.Cell,1,sanctuaryChecked:true);
        if(!hit.Hit)yield break;
        int sum=0;
        var rolls=new int[hit.Critical?8:4];
        for(int i=0;i<rolls.Length;i++)sum+=rolls[i]=Random.Range(1,9);
        yield return PresentRoll(8,rolls,"擒抱藤 · "+rolls.Length+"d8 钝击 "+sum);
        var reduced=new RayDamage();
        yield return ReduceRayDamage(true,sum,"钝击","擒抱藤",reduced);
        var counter=actor==0?CaptureHitRetaliation(0,true):null;
        var packet=new long[13];packet[0]=reduced.Amount;
        int amount=ApplyMappedDamagePacket(actor,0,packet,hit.Critical);
        history.Insert(0,"擒抱藤命中"+TransitActorName(actor)+"，造成 "+amount+" 点钝击伤害。");
        if(counter!=null){yield return ResolveHitRetaliation(0,counter);yield return MaintainConcentration(amount);yield return MaintainRetaliationConcentration(counter);}
        RefreshBestialSpirit();RefreshUndeadFollowers();CheckBattleOutcome();
        if(vine!=active||!LaughterAlive(actor)||!map.MovementBody(actor,out var start,out int n))yield break;
        if(actor==0&&map.Riding){if(!map.DismountRider()||!map.MovementBody(actor,out start,out n))yield break;}
        foreach(var cell in BattleMap.MovementAnchors(start,active.Cell))
        {
            if(BattleMap.FeetBetween(start,cell)>30||!map.MovementBody(actor,out var current,out int size)
                ||BattleMap.Overlap(current,size,active.Cell,1)||!map.ForceWindStep(actor,cell))break;
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            if(vine!=active||!LaughterAlive(actor))yield break;
        }
        if(n>3||MovementFreedom(actor)||VineHeld(actor))yield break;
        CleanVine();
        if(active.Held.Count>=active.Limit)
        {
            vineChoice=int.MaxValue;vineCandidate=actor;vinePrompt=true;
            try{while(vineChoice==int.MaxValue&&vine==active)yield return null;}
            finally{vinePrompt=false;}
            if(vine!=active||vineChoice==actor)yield break;
            ReleaseVine(vineChoice);
        }
        active.Held[actor]=FriendsIdentity(actor);
        SyncTimedBuffs();
        history.Insert(0,TransitActorName(actor)+"被藤蔓擒抱，逃脱 DC "+active.Dc+"。");
    }
    void DrawVineEscape(int actor)
    {
        if(!VineHeld(actor))return;
        GUILayout.Label(GripName+" · 脱困 DC "+vine.Dc+"（1动作）",small);
        for(int i=0;i<2;i++)if(GUILayout.Button(i==0?"力量（运动）脱困":"敏捷（特技）脱困",button))StartCoroutine(EscapeVine(actor,i));
    }
    long VineSkill(int actor,int skill)
    {
        var animal=CurrentAnimalShapeStats(actor);
        int penalty=actor==-1?combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty:FindSummon(actor)?.Breathing.D20Penalty??0;
        if(animal!=null)return animal.Skill(skill)+penalty;
        if(actor==-1)return (MonsterPolymorphed?polymorph.Skill(skill,skill):
            AcidSplash.Modifier(EffectiveMonsterAbility(skill))+(long)EffectiveMonsterSkillTier(skill)*combat.MonsterProficiencyBonus)+penalty;
        return AcidSplash.Modifier(SummonAbility(FindSummon(actor),skill))+penalty;
    }
    IEnumerator EscapeVine(int actor,int skill)
    {
        if(!VineHeld(actor))yield break;
        var active=vine;
        if(actor==0)
        {
            if(!rolling&&PlayerTurnAllowed)yield return RollSkillCheck(active.Dc,resolved:ok=>{if(ok&&active==vine)ReleaseVine(actor);},forcedSkill:skill);
            yield break;
        }
        var unit=FindSummon(actor);
        if(actor==-1?!combat.TryUseMonsterAction():summonActing||unit==null||!unit.TryUseAction())yield break;
        bool wasBusy=rolling;
        rolling=true;summonActing=actor>0;
        try
        {
            bool adv=Foresight(actor)||actor==-1&&(SizeStrengthAdvantage(false,skill)||checkBuff.Advantage(false,skill,worldRounds));
            bool dis=CursedAbility(actor,skill)||HeatDisadvantage(actor)||MentalDisadvantage(actor)||(actor==-1?
                ArmorD20Disadvantage(false,skill)||SizeStrengthDisadvantage(false,skill)||RayStrengthDisadvantage(false,skill)
                ||mark.CheckDisadvantage(false,skill)||combat.MonsterPoisoned:unit.Poisoned?.Invoke()==true);
            var roll=RollSavingThrowDice(adv,dis);
            long total=roll.Value+VineSkill(actor,skill);
            int staticDie=StaticPenalty(actor);
            if(staticDie>0){total-=staticDie;yield return ShowStaticPenalty(actor,staticDie);}
            yield return PresentRoll(20,roll.Dice,GripName+"脱困 · "+SkillCheckRules.Names[skill]+" "+total+" / DC "+active.Dc);
            if(vine==active&&total>=active.Dc)ReleaseVine(actor);
        }
        finally{rolling=wasBusy;summonActing=false;}
    }
}
