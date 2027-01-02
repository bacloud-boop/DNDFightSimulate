using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    bool ConfusionVictim(int actor,int target)
    {
        if(actor==target||target==BattleMap.RescueId||CharmBlocksHarm(actor,target)||
           !map.SameScene(actor,target)||!SummonTarget(target,out var p,out int n,out _)||
           !CommandBody(actor,out var from,out int m)||WallAttackBlocked(actor,target))return false;
        int distance=BattleMap.BodyDistance(from,m,p,n);
        if(actor==-1)return !MonsterAvoidsTarget(target)&&combat.MonsterCanAct&&combat.MonsterActionAvailable&&
            monsterActions.Enabled((int)MonsterActionKind.CustomAttack)&&MonsterMeleeAttack&&MonsterCanCastAttack&&
            distance<=MonsterAttackReach&&MonsterShellAttackAllowed(target);
        if(actor==0){
            bool natural=UseAlterNatural||PlayerInBeastForm;
            int reach=natural?PlayerMeleeReach:selectedWeapon.ReachFeet;
            return combat.ActionAvailable&&PlayerWeaponReactionReady&&(natural||selectedWeapon.IsMelee)&&
                distance<=reach&&ShellAttackAllowed(0,target,reach,false,!natural&&selectedWeapon.HasReach);
        }
        return CanForceSummonMelee(actor,target,distance);
    }
    IEnumerator ConfusionStrike(int actor)
    {
        var victims=new List<int>();
        foreach(int id in BreathActors())if(ConfusionVictim(actor,id))victims.Add(id);
        if(victims.Count==0){history.Insert(0,"困惑术 · 没有可执行的近战攻击。");yield break;}
        int target=victims.Count==1?victims[0]:victims[Random.Range(0,victims.Count)];
        history.Insert(0,"困惑术 · "+TransitActorName(actor)+"随机攻击"+TransitActorName(target));
        if(actor==-1){
            if(!combat.TryUseMonsterAction())yield break;
            if(target==0)yield return Counterattack(false,true);
            else yield return ResolveMonsterSpiritAttack(FindSummon(target));
        }else if(actor!=0)yield return ResolveSpiritAttack(FindSummon(actor),target);
        else if(combat.TryUseAction()){
            if(target!=-1)yield return StrikeAlliedSummon(FindSummon(target));
            else if(UseAlterNatural||PlayerInBeastForm)yield return RollNaturalAttack(false,UseAlterNatural);
            else yield return Roll(selectedWeapon,selectedWeapon.AttackModifier(attributes),classes.ProficiencyBonus,
                selectedWeapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",false,"困惑术近战");
        }
    }
    // The normal player weapon coroutine is hard-wired to the training dummy.
    // Resolve friendly fire against the actual unit, including its own AC and resistances.
    IEnumerator StrikeAlliedSummon(SummonedUnit unit)
    {
        if(unit==null||!unit.Alive)yield break;
        var ward=new SanctuaryPlan(unit.Id,"困惑术近战");
        yield return CheckSanctuary(0,ward,(id,i)=>id==unit.Id,redirect:false);
        if(!ward.Accepted||!unit.Alive)yield break;
        NoteSanctuaryAttack(0,unit.Id);
        var natural=UseAlterNatural?AlterNaturalWeapon():PlayerInBeastForm?BeastAttack.Find(PlayerBeast.name):null;
        var weapon=selectedWeapon;
        var point=new Vector2Int(unit.X,unit.Y);
        int distance=BattleMap.BodyDistance(map.Player,map.PlayerSpaces,point,unit.Spaces);
        bool seen=SpiritSees(unit,0,map.Player,map.PlayerSpaces);
        bool advantage=Foresight(0)||!seen||unit.Helpless||unit.Restrained||unit.Prone&&distance<=5;
        bool disadvantage=Entangled(true)||MentalDisadvantage(true)||combat.PlayerPoisoned||combat.PlayerProne||
            unit.Dodging&&seen||unit.Prone&&distance>5||!PlayerSeesSpellTarget(unit.Id);
        int first=Random.Range(1,21),second=advantage==disadvantage?0:Random.Range(1,21);
        int die=SkillCheckRules.SelectDie(first,second,advantage,disadvantage);
        int weaponId=natural==null?PlayerWeaponObject(weapon):0;
        int enchanted=natural!=null?0:elementalWeapon.AttackBonus(weaponId,worldRounds)+timedBuffs.MagicObjectBonus(weaponId,worldRounds);
        int mod=natural?.Fixed??(weapon.AttackModifier(attributes)+enchanted);
        int sacred=natural==null?SacredBonus(weapon):0;
        int hit=(natural?.HitBonus??(mod+classes.ProficiencyBonus))+PlayerAquaticD20Penalty+sacred;
        int armor=unit.Armor+map.CreatureCoverBonus(0,unit.Id);
        bool success=die==20||die!=1&&die+hit>=armor;
        bool critical=die==20||success&&unit.Helpless&&distance<=5;
        yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},unit.Name+" · "+(die+hit)+" / AC "+armor+
            (critical?" 重击":success?" 命中":" 未命中"));
        if(!success)yield break;
        if(sacred>0)yield return ChooseSacredDamage();
        int count=(natural?.Count??weapon.DiceCount)*(critical?2:1),sides=natural?.Sides??weapon.DiceSides;
        int total=mod+(natural==null?weapon.FixedDamage:0);
        var rolls=new int[count];
        for(int i=0;i<count;i++){rolls[i]=Random.Range(1,sides+1);total+=rolls[i];}
        if(count>0)yield return PresentRoll(sides,rolls,"困惑术近战 · "+System.Math.Max(0,total));
        var packet=new long[DamageTypes.Names.Length];
        packet[DamageTypes.Index(sacred>0&&sacredChoice==2?"光耀":natural?.DamageType??weapon.DamageType)]=System.Math.Max(0,total);
        if(natural!=null&&natural.ExtraCount>0){
            var extra=new int[natural.ExtraCount*(critical?2:1)];
            for(int i=0;i<extra.Length;i++){extra[i]=Random.Range(1,natural.ExtraSides+1);packet[9]+=extra[i];}
            yield return PresentRoll(natural.ExtraSides,extra,"额外毒素伤害");
        }
        int amount=ApplyMappedDamagePacket(unit.Id,0,packet,critical);
        history.Insert(0,unit.Name+"受到困惑术近战伤害 "+amount+" 点。");
        if(PendingDamageEffects)yield return DrainDamageEffects();
        RefreshBestialSpirit();RefreshUndeadFollowers();
    }
}
