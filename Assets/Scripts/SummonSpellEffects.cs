using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    List<SummonedUnit> SummonsInBurst(Vector2Int center,int radius)
    {
        var found=new List<SummonedUnit>();foreach(var unit in map.SceneSummons)if(unit.Alive&&BattleMap.BodyDistance(center,1,new Vector2Int(unit.X,unit.Y),unit.Spaces)<=radius&&!WallBetween(center,1,new Vector2Int(unit.X,unit.Y),unit.Spaces)&&!ExcludedTarget(unit.Id))found.Add(unit);return found;
    }
    sealed class SummonSave {public bool Failed;}
    ArmorSaveRoll RollSummonSavingThrow(SummonedUnit unit,int ability,bool advantage=false,bool disadvantage=false,bool magical=true)
    {
        advantage|=magical&&unit.MagicResistance;
        advantage|=HolyAura(unit.Id)||Foresight(unit.Id)||ability==1&&haste.Active(unit.Id);
        advantage|=ability==1&&unit.Dodging&&unit.EffectiveSpeed>0||ability==3&&BeaconHope(unit.Id);
        disadvantage|=CursedAbility(unit.Id,ability)||ContagionPenalty(unit.Id,ability)||ability==1&&(unit.Restrained||DancePenalty(unit.Id))||CurrentBeastBody(unit.Id)==null&&Undead(unit)!=null&&Undead(unit).ArmorIndex>0&&(ability==0||ability==1);
        return RollSavingThrowDice(advantage,disadvantage);
    }
    IEnumerator RollSummonSave(SummonedUnit unit,int ability,int dc,Vector2Int center,SummonSave result,int? sourceId=null)
    {
        NoteFriendsSave(sourceId??0);if((unit.Helpless||unit.Stunned)&&(ability==0||ability==1)){result.Failed=true;yield break;}
        int modifier=BondBonus(unit.Id)+SummonSaveModifier(unit,ability)+unit.Breathing.D20Penalty;
        if(ability==1)modifier+=sourceId.HasValue?map.CreatureCoverBonus(sourceId.Value,unit.Id):map.CreatureCoverFromPoint(center,unit.Id);
        var roll=RollSummonSavingThrow(unit,ability,PowerBenefits(unit.Id));
        yield return PresentRoll(20,roll.Dice,unit.Name+" · "+PlayerAttributes.Names[ability]+"豁免："+roll.Value+" + "+modifier+" / DC "+dc);
        result.Failed=roll.Value+modifier<dc;
    }
    int ApplySummonSpellDamage(SummonedUnit unit,int raw,string type,bool? sourcePlayer=true,string context="",int? sourceActor=null)
    {
        int damage=SilenceUnitImmune(unit,type)?0:raw;
        if(!sourceActor.HasValue&&sourcePlayer==true&&damage>0&&CurseDamageReady(unit.Id)){
            int before=unit.Hp;
            int total=ApplyMappedDamagePacket(unit.Id,0,SingleSpellPacket(damage,DamageTypes.Index(type)));
            history.Insert(0,unit.Name+"承受共"+total+"点伤害。");
            return before-unit.Hp;
        }
        int actual=unit.Damage(damage,DamageTypes.Index(type),sourceActor:sourceActor??(sourcePlayer.HasValue?(int?)(sourcePlayer.Value?0:-1):null));damage=unit.LastDamageReceived;if(damage>0&&sourcePlayer.HasValue)BreakOrdinaryInvisibility(sourcePlayer.Value,"造成伤害");
        history.Insert(0,(context==""?"":context+"：")+unit.Name+"承受 "+damage+" "+type+"伤害（扣除HP "+actual+"）。");return actual;
    }
}
