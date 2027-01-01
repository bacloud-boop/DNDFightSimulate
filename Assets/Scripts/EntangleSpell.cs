using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly EntangleEffect entangle=new EntangleEffect();
    bool CanEscapeRestraint(int id)=>MagicalRestraint(id)&&(BindingIce(id)!=null||Tentacled(id)||Ensnared(id)||
        entangle.Restrained(id,worldRounds)||Webbed(id));
    bool Entangled(bool player)=>MagicalRestraint(player?0:-1);
    void InitializeEntangle(){map.FrozenCell=FrozenCell;map.EnemyTerrain=(id,x,y)=>FullDifficultTerrain(x,y,1,id)||MinorTerrain(id,x,y)||WardWebFloor(id,new Vector2Int(x,y),1);map.RestrainedActor=Entangled;}
    void SyncEntangleActors(){combat.MonsterRestrained=Entangled(false);rescueCarrier.Restrained=MagicalRestraint(BattleMap.RescueId);foreach(var unit in map.Summons)unit.Restrained=MagicalRestraint(unit.Id);}
    void EndEntangle(){entangle.Clear();SyncEntangleActors();}
    string EntangleError(){Vector2Int cell;if(!VisionPoint(out cell))return "纠缠区域左上格必须位于地图内。";if(map.DistanceToCell(true,cell)>90)return "纠缠区域起点超出90尺。";return worldRounds<0||worldRounds>long.MaxValue-10?"世界时间超出范围。":"";}
    void DrawEntangleChoices(){GUILayout.Label("20尺方形（4×4格），输入左上格列与行。水域同样生效；完整占地进入才增加地形移动消耗。初始区域内除施法者外的生物进行力量豁免，后进入者不额外束缚。",small);visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);}
    void DrawEntangleArea(Rect board)
    {
        Vector2Int preview=Vector2Int.zero;bool choosing=panel=="spells"&&selectedSpellName=="Entangle"&&VisionPoint(out preview);
        if(!choosing&&!entangle.Active(worldRounds))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            if(entangle.FullFootprint(x,y,1,worldRounds))Fill(CellRect(board,new Vector2Int(x,y)),new Color(.1f,.5f,.12f,.32f));
            if(choosing&&x>=preview.x&&x<preview.x+4&&y>=preview.y&&y<preview.y+4)Fill(CellRect(board,new Vector2Int(x,y)),new Color(.4f,.7f,.1f,.35f));
        }
    }
    IEnumerator ResolveEntangle(Vector2Int anchor,int caster)
    {
        int dc=8+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);
        entangle.Begin(anchor.x,anchor.y,dc,worldRounds);concentrationSpell="纠缠术";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;
        if(combat.Hp>0&&!WishImmune(-1,"Entangle")&&entangle.Intersects(map.Monster.x,map.Monster.y,map.MonsterSpaces,worldRounds)){
            bool automatic=combat.MonsterHelpless||combat.IsStunned(false);var roll=RollArmorSave(false,0);int modifier=MonsterSavingThrowModifier(0);var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(false,automatic,adjustment,0);modifier+=adjustment.Value;
            if(!automatic)yield return PresentRoll(20,roll.Dice,"纠缠术 · 木桩力量豁免："+roll.Value+" + "+modifier+" / DC "+dc);
            if(MovementFreedom(-1))history.Insert(0,"木桩受到行动自如保护，不会被纠缠术束缚。");
            else if(automatic||(long)roll.Value+modifier<dc){entangle.Bind(-1,worldRounds);history.Insert(0,"木桩被纠缠术束缚，需消耗动作进行力量（运动）检定脱困。");}else history.Insert(0,"木桩通过力量豁免，未被束缚；困难地形仍生效。");
        }
        foreach(var unit in map.Summons)if(unit.Alive&&!WishImmune(unit.Id,"Entangle")&&entangle.Intersects(unit.X,unit.Y,unit.Spaces,worldRounds)){
            var save=new SummonSave();yield return RollSummonSave(unit,0,dc,anchor,save);if(save.Failed&&!MovementFreedom(unit.Id))entangle.Bind(unit.Id,worldRounds);
        }
        SyncEntangleActors();SyncTimedBuffs();history.Insert(0,"纠缠术：20尺方形困难地形持续至多1分钟；初始豁免排除施法者。脱困、离开区域或区域内没有束缚目标，都不会提前移除地形。");
    }
    IEnumerator EscapeMonsterEntangle(bool useWeb=false,bool useEnsnare=false)
    {
        if(!useWeb&&!useEnsnare&&Tentacled(-1)){yield return EscapeBlackTentacles(-1);yield break;}
        if(!useWeb&&!useEnsnare&&Ensnared(-1)){yield return EscapeMonsterEntangle(false,true);yield break;}
        if(!useEnsnare&&!useWeb&&!entangle.Restrained(-1,worldRounds)&&Webbed(-1)){yield return EscapeMonsterEntangle(true);yield break;}
        if(useEnsnare&&!Ensnared(-1))yield break;
        if(!combat.TryUseMonsterAction())yield break;long dc=useEnsnare?ensnare.Dc:useWeb?WebEscapeDc(-1):entangle.Dc;
        int tier=MonsterPolymorphed?0:EffectiveMonsterSkillTier(0);long modifier=AcidSplash.Modifier(EffectiveMonsterAbility(0))+(long)tier*combat.MonsterProficiencyBonus+combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty;
        if(MonsterPolymorphed)modifier=polymorph.Skill(0,0)+combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty;
        bool advantage=Foresight(-1)||SizeStrengthAdvantage(false,0)||checkBuff.Advantage(false,0,worldRounds),disadvantage=CursedAbility(-1,0)||HeatDisadvantage(-1)||MentalDisadvantage(false)||SizeStrengthDisadvantage(false,0)||RayStrengthDisadvantage(false,0)||ArmorD20Disadvantage(false,0)||combat.MonsterPoisoned||mark.CheckDisadvantage(false,0);
        int first=Random.Range(1,21),second=advantage!=disadvantage?Random.Range(1,21):0,value=second==0?first:advantage?System.Math.Max(first,second):System.Math.Min(first,second);
        int staticDie=StaticPenalty(-1);
        if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(-1,staticDie);}
        yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},"木桩脱困 · 力量（运动）：采用 "+value+" + "+modifier+" / DC "+dc);
        if((long)value+modifier>=dc){if(useEnsnare)EndConcentration("木桩力量（运动）检定成功，解除诱捕藤蔓");else if(useWeb)Unweb(-1);else entangle.Release(-1);SyncEntangleActors();SyncTimedBuffs();map.StartMonsterMovementTurn(combat.MonsterSpeed);history.Insert(0,"木桩脱困成功，动作已消耗；可继续移动，本回合不再攻击。");}
        else history.Insert(0,"木桩脱困失败，动作已消耗，继续束缚；本回合不攻击。");
    }
    IEnumerator EscapeSpiritEntangle(SummonedUnit unit,bool useWeb=false,bool useEnsnare=false)
    {
        if(!useWeb&&!useEnsnare&&unit!=null&&BindingIce(unit.Id)!=null){yield return BreakIce(unit.Id);yield break;}
        if(!useWeb&&!useEnsnare&&unit!=null&&Tentacled(unit.Id)){yield return EscapeBlackTentacles(unit.Id);yield break;}
        if(!useWeb&&!useEnsnare&&unit!=null&&Ensnared(unit.Id)){yield return EscapeSpiritEntangle(unit,false,true);yield break;}
        if(!useEnsnare&&!useWeb&&unit!=null&&!entangle.Restrained(unit.Id,worldRounds)&&Webbed(unit.Id)){yield return EscapeSpiritEntangle(unit,true);yield break;}
        if(unit==null||!(useEnsnare?Ensnared(unit.Id):useWeb?Webbed(unit.Id):entangle.Restrained(unit.Id,worldRounds))||!unit.TryUseAction())yield break;long dc=useEnsnare?ensnare.Dc:useWeb?WebEscapeDc(unit.Id):entangle.Dc;
        summonActing=true;try{
            var roll=RollSavingThrowDice(Foresight(unit.Id),CursedAbility(unit.Id,0)||MentalDisadvantage(unit.Id));int value=roll.Value,modifier=AcidSplash.Modifier(SummonAbility(unit,0))+unit.Breathing.D20Penalty;
            int staticDie=StaticPenalty(unit.Id);
            if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(unit.Id,staticDie);}
            yield return PresentRoll(20,roll.Dice,unit.Name+"脱困 · 力量（运动）："+value+" + "+modifier+" / DC "+dc);
            if((long)value+modifier>=dc){if(useEnsnare)EndConcentration("灵魄力量（运动）检定成功，解除诱捕藤蔓");else if(useWeb)Unweb(unit.Id);else entangle.Release(unit.Id);SyncEntangleActors();history.Insert(0,unit.Name+"脱困成功，已消耗其自身动作。");}else history.Insert(0,unit.Name+"脱困失败，已消耗其自身动作。");
        }finally{summonActing=false;}
    }
}
