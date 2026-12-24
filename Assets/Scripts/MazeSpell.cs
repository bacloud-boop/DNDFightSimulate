using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    int mazeTarget=-1;
    const int Investigation=6;
    bool InMaze(int actor)=>banishment.Concentrating&&banishment.Maze&&banishment.Away(actor)&&map.SceneOf(actor)>0;
    string MazeError(int actor)
    {
        if(worldRounds>long.MaxValue-100||nextDemiplane==int.MaxValue)return "世界时间或场景编号超出范围。";
        if(PlanarWard(actor))return "私人密室阻止了位面旅行。";
        if(planarHomes.Count!=0)return "请先结束当前半位面法术。";
        if(CharmBlocksHarm(0,actor))return CharmTargetError;
        if(actor==BattleMap.RescueId||!PowerStunTargetLegal(actor,0)||WallAttackBlocked(0,actor,spell:true))
            return "请选择60尺内可见且施法路径畅通的生物。";
        if(bestialSpirit.Active&&actor==bestialSpirit.Unit.Id||actor>0&&Animated(FindSummon(actor))!=null)
            return "开始新专注会使该目标消失。";
        return "";
    }
    void DrawMazeChoices()
    {
        foreach(int actor in BreathActors())
            if(MazeError(actor)==""&&GUILayout.Button((actor==mazeTarget?"✓ ":"")+TransitActorName(actor),button))
                mazeTarget=actor;
    }
    IEnumerator CastMaze(int actor,int caster,int slot)
    {
        if(MazeError(actor)!="")yield break;
        var plan=new SanctuaryPlan(actor,"迷宫术");
        yield return CheckSanctuary(0,plan,(id,i)=>MazeError(id)=="");
        if(!plan.Accepted)yield break;
        actor=plan.Targets[0];
        BeginBanishmentTrip(caster,slot,new[]{new BanishmentEffect.Target(actor,DivineCreatureType(actor))},
            "迷宫术",false,maze:true);
    }
    void DrawMazeEscape(int actor)
    {
        if(!InMaze(actor))return;
        bool prior=GUI.enabled;
        GUI.enabled=prior&&!reactionPending&&(actor==0?!rolling&&PlayerTurnAllowed&&combat.ActionAvailable:
            !summonActing&&FindSummon(actor)?.ActionAvailable==true);
        if(GUILayout.Button("研究迷宫 · 智力（调查）DC 20（1动作）",button))StartCoroutine(StudyMaze(actor));
        GUI.enabled=prior;
    }
    long MentalCheckBonus(int actor,int skill)
    {
        var animal=CurrentAnimalShapeStats(actor);
        int penalty=actor==-1?combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty:
            actor==BattleMap.RescueId?rescueCarrier.RevivalPenalty+rescueCarrier.Breathing.D20Penalty:FindSummon(actor)?.Breathing.D20Penalty??0;
        if(animal!=null)return animal.Skill(skill)+penalty;
        if(actor==BattleMap.RescueId)return rescueCarrier.SkillCheckModifier(skill,4);
        if(actor==-1){
            if(MonsterPolymorphed)return polymorph.Skill(skill,4)+penalty;
            return AcidSplash.Modifier(EffectiveMonsterAbility(4))+(long)EffectiveMonsterSkillTier(skill)*combat.MonsterProficiencyBonus+penalty;
        }
        var body=CurrentBeastBody(actor);
        if(body?.skillModifiers!=null&&body.skillModifiers.Length==18&&body.skillModifiers[skill]>-999)
            return body.skillModifiers[skill]+penalty;
        return AcidSplash.Modifier(SummonAbility(FindSummon(actor),4))+penalty;
    }
    IEnumerator StudyMaze(int actor)
    {
        if(!InMaze(actor))yield break;
        bool escaped=false;
        yield return StudyInvestigation(actor,20,"研究迷宫",success=>escaped=success);
        if(!escaped||!InMaze(actor))yield break;
        EndConcentration("调查成功，逃出迷宫");
        SyncTimedBuffs();
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
    }
    IEnumerator StudyInvestigation(int actor,long dc,string study,System.Action<bool> complete,int skill=Investigation)
    {
        bool busy=rolling,acting=summonActing;
        try
        {
            bool success=false;
            if(actor==0)
            {
                if(!PlayerTurnAllowed)yield break;
                yield return RollSkillCheck(dc,resolved:result=>success=result,forcedSkill:skill);
            }
            else
            {
                var unit=FindSummon(actor);
                if(actor==-1?!combat.TryUseMonsterAction():actor==BattleMap.RescueId?!rescueCarrier.UseAction():unit==null||!unit.TryUseAction())yield break;
                rolling=true;
                summonActing=unit!=null;
                bool advantage=Foresight(actor)||actor==-1&&checkBuff.Advantage(false,4,worldRounds);
                bool disadvantage=CursedAbility(actor,4)||MentalDisadvantage(actor)||HeatDisadvantage(actor)||
                    (actor==-1?combat.MonsterPoisoned||mark.CheckDisadvantage(false,4):unit?.Poisoned?.Invoke()==true);
                int first=Random.Range(1,21),second=advantage==disadvantage?0:Random.Range(1,21);
                int die=SkillCheckRules.SelectDie(first,second,advantage,disadvantage);
                long modifier=MentalCheckBonus(actor,skill);
                int staticDie=StaticPenalty(actor);
                if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(actor,staticDie);}
                success=die+modifier>=dc;
                string message=TransitActorName(actor)+study+" · 智力（"+SkillCheckRules.Names[skill]+"）"+die+" + "+modifier+" / DC "+dc+(success?" 成功":" 失败");
                history.Insert(0,message);
                yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},message);
            }
            complete(success);
        }
        finally {rolling=busy;summonActing=acting;}
    }
}
