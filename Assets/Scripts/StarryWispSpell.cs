using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly StarryWispEffect starryWisp=new StarryWispEffect();
    readonly HashSet<int> starryLightGroups=new HashSet<int>();
    int starryTarget=-1;
    string StarryWispError()
    {
        if(CharmBlocksHarm(0,starryTarget))return CharmTargetError;
        Vector2Int cell;int spaces;string name;
        if(!SummonTarget(starryTarget,out cell,out spaces,out name))return "请选择仍在场的生物。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)>60)return "目标超出60尺。";
        return worldRounds<0||worldRounds>long.MaxValue-2?"世界时间超出范围。":"";
    }
    void DrawStarryChoices()
    {
        foreach(int id in new[]{0,-1})if(GUILayout.Button((starryTarget==id?"✓ ":"")+(id==0?"玩家（自身）":"木桩"),button))starryTarget=id;
        foreach(var unit in map.SceneSummons)if(unit.Alive&&GUILayout.Button((starryTarget==unit.Id?"✓ ":"")+unit.Name,button))starryTarget=unit.Id;
        GUILayout.Label("命中后发出10尺微光，至施法者下个回合结束不能获得隐形收益；不额外给予攻击优势。物件攻击等待环境物件受损系统。",small);
    }
    void BindStarryWisp(int caster,int target)
    {
        if(!starryWisp.Bind(caster,target,worldRounds))return;
        RefreshStarryWisp();history.Insert(0,"点点星芒："+TransitActorName(target)+"发出10尺微光，至施法者下个回合结束不能获得隐形收益；原隐形法术及其专注保留。");
    }
    void RefreshStarryWisp()
    {
        var keep=new HashSet<int>();
        foreach(var mark in starryWisp.Active(worldRounds)){
            if(vision.ConsumeDispelledLightGroup(mark.Group)){starryWisp.Remove(mark.Group);continue;}
            Vector2Int cell;int spaces;
            if(mark.Target==0||mark.Target==-1){bool player=mark.Target==0;cell=player?map.Player:map.Monster;spaces=map.IsContained(player)?0:map.IsCarried(player)?map.RescueSpaces:player?map.PlayerSpaces:map.MonsterSpaces;}
            else {var unit=FindSummon(mark.Target);if(unit==null||!unit.Alive){starryWisp.Remove(mark.Group);continue;}cell=new Vector2Int(unit.X,unit.Y);spaces=unit.Spaces;}
            var points=new List<double[]>();AddFaeriePoints(points,cell,spaces);
            if(vision.SetDimLightGroup(mark.Group,points,10,0,mark.EndWorld,worldRounds))keep.Add(mark.Group);else starryWisp.Remove(mark.Group);
        }
        foreach(int group in starryLightGroups)if(!keep.Contains(group))vision.ClearLightGroup(group);
        starryLightGroups.Clear();foreach(int group in keep)starryLightGroups.Add(group);
    }
    void ClearStarryWisp(){starryWisp.Clear();foreach(int group in starryLightGroups)vision.ClearLightGroup(group);starryLightGroups.Clear();}
    void DrawStarryMap(Rect board)
    {
        foreach(var mark in starryWisp.Active(worldRounds)){
            Vector2Int cell;int spaces;string name;
            if(!SummonTarget(mark.Target,out cell,out spaces,out name))continue;
            var rect=BodyRect(board,cell,spaces);Fill(rect,new Color(.6f,.72f,1f,.25f));GUI.Label(new Rect(rect.x,rect.y,150,20),"星芒 · 微光10尺",small);
        }
    }
    IEnumerator ResolvePlayerStarryWisp(int caster,int target,string attackName="点点星芒",bool bindGlow=true,string damageType="光耀")
    {
        var sanctuary=new SanctuaryPlan(target,"本次法术攻击");yield return PrepareSanctuary(0,sanctuary,60);if(!sanctuary.Accepted)yield break;target=sanctuary.Targets[0];if(ExcludedTarget(target))yield break;
        Vector2Int cell;int spaces;string name;if(!SummonTarget(target,out cell,out spaces,out name))yield break;
        var unit=target>0?FindSummon(target):null;bool primary=target==0||target==-1,player=target==0;
        bool sees=primary?Visibility(true,player)<2:VisibilityAt(true,cell,spaces)<2;
        bool targetSees=primary?Visibility(player,true)<2:SpiritSees(unit,0,map.Player,map.PlayerSpaces);
        int distance=BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces);
        bool helpless=primary?player?combat.PlayerHelpless:combat.MonsterHelpless:unit.Helpless;
        bool prone=primary?player?combat.PlayerProne:combat.MonsterProne:unit.Prone;
        bool restrained=primary?Entangled(player):unit.Restrained;
        bool advantage=fighter.ConsumeAdvantage(classes[0])|FaerieAdvantage(target,sees)|!targetSees|helpless|(prone&&distance<=5)|restrained;
        if(primary)advantage|=combat.ConsumeGuidingLight(player);
        bool disadvantage=EvilGoodAttackPenalty(0,target)||(target==-1&&MonsterDodgeAgainst(0))||!sees||combat.PlayerPoisoned||combat.PlayerProne||ResurrectionD20Disadvantage(true)||MentalDisadvantage(true)||Entangled(true)||RayAttackDisadvantage(true,SpellAbilityIndex(caster))||prone&&distance>5;
        disadvantage|=combat.MonsterCanAct&&MonsterSeesPlayer&&map.DistanceFeet<=5;
        if(player)disadvantage|=senses.Blurred(worldRounds);
        if(unit!=null)disadvantage|=unit.Dodging&&unit.EffectiveSpeed>0&&targetSees;
        advantage|=Foresight(0);NoteSanctuaryAttack(0,target);int first=UnityEngine.Random.Range(1,21),second=advantage!=disadvantage?UnityEngine.Random.Range(1,21):0,value=second==0?first:advantage?Math.Max(first,second):Math.Min(first,second);
        int bless=combat.PlayerBlessed?UnityEngine.Random.Range(1,5):0,bane=combat.PlayerBaned?UnityEngine.Random.Range(1,5):0,ward=player&&combat.PlayerBladeWard?UnityEngine.Random.Range(1,5):0;
        int bonus=classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)])+PlayerAquaticD20Penalty+bless-bane-ward;
        int staticDie=StaticPenalty(0);
        if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(0,staticDie);}
        int cover=map.CreatureCoverBonus(0,target),armor=(primary?player?combat.PlayerArmorClass:combat.MonsterArmorClass:unit.Armor)+cover;
        BreakOrdinaryInvisibility(true,"进行攻击检定");mirrorIntercepted=false;
        if(player&&value!=1&&(value==20||(long)value+bonus>=armor)){yield return ResolvePlayerHitDefense(value,(long)value+bonus,sees,PerceivesWithSpecialSense(true,true),cover);armor=combat.PlayerArmorClass+cover;}
        dice=attackName+" · 远程法术攻击";yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},"采用 "+value+" + "+bonus+" / AC "+armor);
        if(bless>0)yield return PresentRoll(4,new[]{bless},"祝福术 +"+bless);if(bane>0)yield return PresentRoll(4,new[]{bane},"灾祸术 -"+bane);if(ward>0)yield return PresentRoll(4,new[]{ward},"剑刃防护 -"+ward);
        bool miss=value==1||value!=20&&(long)value+bonus<armor;
        if(mirrorIntercepted||miss){
            if(!mirrorIntercepted)fighter.RecordMiss(classes[0]);
            history.Insert(0,attackName+"："+(mirrorIntercepted?"镜像拦截":PotentCantrip?"未命中，强效戏法半伤":"未命中")+"，不附加后续效果。");
            if(mirrorIntercepted||!PotentCantrip)yield break;
        }
        bool critical=!miss&&(value==20||helpless&&distance<=5);int[] rolls=new int[AcidSplash.DiceCount(classes.TotalLevel)*(critical?2:1)];int raw=0;
        for(int i=0;i<rolls.Length;i++){rolls[i]=UnityEngine.Random.Range(1,9);raw+=rolls[i];}
        yield return PresentRoll(8,rolls,rolls.Length+"d8="+raw+" "+damageType+(critical?"（暴击）":""));
        raw=SubclassSpellDamage(bindGlow?"Starry Wisp":"Produce Flame",caster,damageType,raw);
        var packet=new long[DamageTypes.Names.Length];packet[DamageTypes.Index(damageType)]=raw;
        if(!miss)yield return AddMinorDamage(target,critical,packet);
        if(!miss&&primary){var extra=new ExtraMarkDamage();yield return RollMarkDamage(player,critical,extra);if(extra.Raw>0)packet[mark.DamageType]+=extra.Raw;}
        var reduced=new RayDamage();yield return ReduceRayPacket(true,packet,true,attackName+"",reduced);
        if(miss){
            for(int i=0;i<reduced.Raw.Length;i++)reduced.Raw[i]/=2;
        }else{
            if(bindGlow)BindStarryWisp(0,target);
            reduced.Raw=WithCurseDamage(target,reduced.Raw,critical);
        }
        if(primary){int amount=ResolveRayPacket(player,reduced.Raw);if(player){combat.ApplyPlayerDamage(amount,critical,sourcePlayer:true);yield return MaintainConcentration(amount);}else combat.ApplyDamage(amount);history.Insert(0,attackName+"对"+name+"造成 "+amount+" 点结算伤害。");}
        else {reduced.Raw=unit.PrepareIncomingDamage(reduced.Raw);int amount=0;for(int i=0;i<reduced.Raw.Length;i++)amount+=(int)Math.Min(int.MaxValue-amount,(unit.ResistsType(i)||i==5&&unit.Aquatic.Submerged)?reduced.Raw[i]/2:reduced.Raw[i]);var resolved=(long[])reduced.Raw.Clone();for(int i=0;i<resolved.Length;i++)if(unit.ResistsType(i)||i==5&&unit.Aquatic.Submerged)resolved[i]/=2;unit.Damage(amount,type:DamageTypes.Index(damageType),resolvedTypes:resolved,critical:critical,prepared:true,sourceActor:0);history.Insert(0,attackName+"对"+name+"造成 "+amount+" "+damageType+"伤害。");}
        RefreshStarryWisp();CheckBattleOutcome();
    }
}
