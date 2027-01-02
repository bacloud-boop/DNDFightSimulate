using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    int wallTargetIndex;
    void DrawWallTargets()
    {
        if(combat.Aftermath||!combat.PlayerCanAct||map.IsContained(true)||walls.Count==0)return;
        DrawPrismCounters();
        if(PlayerInBeastForm)return;
        var weapon=fighter.AttacksRemaining>0?actionWeapon:selectedWeapon;
        if(weapon==null||alterAttackAction&&fighter.AttacksRemaining>0)return;
        var choices=new List<WallTarget>();
        foreach(var w in walls)if((w.Breakable||w.Prism)&&LiveWall(w))
            foreach(var section in w.Panels)
            {
                var choice=ReachPanel(map.Player,map.PlayerSpaces,w,section,weapon.MaxRangeFeet);
                if(choice!=null)choices.Add(choice);
            }
        if(choices.Count==0)return;
        wallTargetIndex%=choices.Count;
        var target=choices[wallTargetIndex];
        var p=target.Panel.Mid;
        GUILayout.Label(DirectSpell.Find(target.Wall.Name).Chinese+" · 第"+(target.Wall.Panels.IndexOf(target.Panel)+1)+
            "段（列"+(int)(p.X+1)+" 行"+(int)(p.Y+1)+"） AC "+target.Wall.Armor+(target.Wall.Prism?" · "+PrismNames[target.Wall.Layer]+"层":"  HP "+target.Panel.Hp),small);
        GUILayout.BeginHorizontal();
        if(choices.Count>1&&GUILayout.Button("换段",button))wallTargetIndex=(wallTargetIndex+1)%choices.Count;
        if(GUILayout.Button("用"+weapon.Name+"攻击墙段",button)&&!rolling)
        {
            StartObjectStrike(target,weapon);
        }
        GUILayout.EndHorizontal();
    }

    void StartObjectStrike(WallTarget target,Weapon weapon,Palm hand=null)
    {
            string error=WeaponHandError(weapon);
            if(error!=""||weaponGrip.Stowed)dice=error!=""?error:"请先取出武器。";
            else if(fighter.AttacksRemaining>0||combat.TryUseAction())
            {
                if(fighter.AttacksRemaining==0)
                {
                    fighter.BeginAttackAction(classes[0]);BeginSacredWeapon(weapon);actionWeapon=weapon;alterAttackAction=false;
                }
                fighter.ConsumeAttack();weaponGrip.BeginAttack(combat.PlayerRound,worldRounds);
                ammunition.Fire(weapon.Name,PlayerReloadHandFree);
                if(weapon.HasLight)lightAttacksThisTurn.Add(weapon);
                panel="";StartCoroutine(StrikeWall(target,weapon,hand));
            }
    }

    static int DamagePanel(WallTarget target,long[] raw)
    {
        var immune=new bool[DamageTypes.Names.Length];
        var weak=new bool[immune.Length];
        immune[9]=immune[10]=true;
        immune[4]=weak[5]=target.Wall.Name=="Wall of Ice";
        int amount=DamageTypes.Total(DamageTypes.Resolve(raw,null,immune,weak));
        target.Panel.Hp=Mathf.Max(0,target.Panel.Hp-amount);
        return amount;
    }

    IEnumerator StrikeWall(WallTarget target,Weapon weapon,Palm hand=null)
    {
        bool player=weapon!=null;
        if(player)rolling=true;
        try
        {
            var wall=target.Wall;
            int ac=hand!=null?20:wall.Armor;
            string title=hand!=null?"攻击毕格比之手":(player?"玩家":"木桩")+"攻击"+DirectSpell.Find(wall.Name).Chinese+"第"+(wall.Panels.IndexOf(target.Panel)+1)+"段";
            bool advantage=Foresight(player?0:-1);
            bool disadvantage=DancePenalty(player?0:-1)||ResurrectionD20Disadvantage(player)||MentalDisadvantage(player)||Entangled(player);
            long bonus;int mod=0,magic=0;
            bool enchanted=player&&shillelagh.Applies(weapon.Name,worldRounds);
            if(player)
            {
                mod=enchanted&&shillelaghUseCasting?AcidSplash.Modifier(attributes[shillelagh.Ability]):weapon.AttackModifier(attributes);
                int obj=PlayerWeaponObject(weapon);
                magic=timedBuffs.MagicObjectBonus(obj,worldRounds);
                bonus=classes.ProficiencyBonus+mod+PlayerAquaticD20Penalty+SacredBonus(weapon)+magic+elementalWeapon.AttackBonus(obj,worldRounds);
                advantage|=fighter.ConsumeAdvantage(classes[0]);
                disadvantage|=combat.PlayerProne||combat.PlayerPoisoned||weapon.HasRangeDisadvantage(target.Distance)||
                    PlayerUnderwaterWeaponDisadvantage(weapon)||ArmorD20Disadvantage(true,weapon.UsesDexterity(attributes)?1:0);
            }
            else
            {
                bonus=MonsterInBeastForm?CurrentMonsterNaturalAttack.HitBonus+combat.MonsterRevivalPenalty:MonsterCustomHitBonus;
                disadvantage|=combat.MonsterProne||combat.MonsterPoisoned;
            }
            BreakOrdinaryInvisibility(player,"攻击墙段");
            int first=Random.Range(1,21),second=advantage!=disadvantage?Random.Range(1,21):0;
            int hit=second==0?first:advantage?Mathf.Max(first,second):Mathf.Min(first,second);
            int staticDie=StaticPenalty(player?0:-1);
            if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(player?0:-1,staticDie);}
            bool critical=hit>=(player?CriticalThreshold:20);
            bool wind=(player?!weapon.IsMelee:!MonsterInBeastForm&&!MonsterMeleeAttack&&combat.MonsterAttackIsWeapon&&combat.OrdinaryProjectile)
                &&walls.Exists(w=>LiveWall(w)&&w.Name=="Wind Wall"&&w.Cross(player?P.Center(map.Player,map.PlayerSpaces):P.Center(map.Monster,map.MonsterSpaces),hand==null?target.Panel.Mid:P.Center(hand.Cell,2)));
            bool miss=wind||hit==1||!critical&&hit+bonus<ac||
                player&&UnderwaterCombatRules.AutoMiss(map.PlayerAquatic.Submerged,true,weapon.IsMelee,target.Distance,weapon.ReachFeet);
            yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},title+" · "+(hit+bonus)+" / AC "+ac+(miss?" 未命中":" 命中"));
            if(miss)
            {
                if(player)fighter.RecordMiss(classes[0]);
                history.Insert(0,title+(wind?"被风墙弹开。":"未命中。"));yield break;
            }
            long[] raw;
            if(player)
            {
                bool sacred=SacredBonus(weapon)>0;
                if(sacred)yield return ChooseSacredDamage();
                int sides=enchanted?ShillelaghEffect.Sides(classes.TotalLevel):weapon.DiceSides;
                int count=enchanted?ShillelaghEffect.Count(classes.TotalLevel,critical):weapon.DiceCount*(critical?2:1);
                var rolls=new int[count];
                for(int i=0;i<count;i++)rolls[i]=Random.Range(1,sides+1);
                raw=new long[DamageTypes.Names.Length];
                raw[DamageTypes.Index(sacred&&sacredChoice==2?"光耀":enchanted&&shillelaghForce?"力场":weapon.DamageType)]=rolls.Sum()+weapon.FixedDamage+magic+(count>0?mod:0);
                if(count>0)yield return PresentRoll(sides,rolls,title+" · 伤害骰 "+rolls.Sum());
                if(weapon.IsMelee)yield return AddMoonlightDamage(critical,raw);
                yield return AddEnchantedWeaponDamage(PlayerWeaponObject(weapon),DamageTypes.Index(weapon.DamageType),critical,raw,false);
            }
            else
            {
                var packet=CurrentMonsterDamage();
                var groups=new List<(int sides,int[] rolls)>();
                packet.Roll(out string details,critical,(s,v,c)=>groups.Add((s,v)));
                foreach(var group in groups)yield return PresentRoll(group.sides,group.rolls,details);
                raw=packet.LastRawTypedDamage;
            }
            var reduced=new RayDamage();
            yield return ReduceRayPacket(player,raw,player?weapon.DiceCount>0:true,title,reduced);
            if(hand!=null){
                if(palm==hand)DamagePalm(reduced.Raw);
                yield break;
            }
            if(wall.Prism)
            {
                if(PrismThreshold(wall.Layer,reduced.Raw))BreakLayer(wall,wall.Layer);
                else history.Insert(0,title+"未达到当前层要求，伤害不累积。");
                yield break;
            }
            int amount=DamagePanel(target,reduced.Raw);
            dice=title+"，造成"+amount+"点伤害，"+(target.Panel.Broken?wall.Name=="Wall of Ice"?"墙段破裂，留下一片寒气。":"墙段破裂。":"剩余"+target.Panel.Hp+" HP。");
            history.Insert(0,dice);
        }
        finally{if(player)rolling=false;}
    }
}
