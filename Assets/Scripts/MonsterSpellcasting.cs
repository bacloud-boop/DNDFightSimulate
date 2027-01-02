using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    sealed class MonsterSpellTurn {public bool Attempted,Cast,Bonus;}
    int MonsterTurnReach
    {
        get{foreach(int kind in monsterActions.Order)if(monsterActions.Enabled(kind)){
            if(kind==(int)MonsterActionKind.Species&&BreathReady(-1))return 30;
            if(kind==(int)MonsterActionKind.DragonBreath&&DragonBreathReady(-1))return 15;
            if(kind==(int)MonsterActionKind.SpellCycle){var entry=monsterSpells.Next;var spell=entry==null?null:MonsterSpellCatalog.Find(entry.Name);if(MonsterSpellReady&&spell!=null&&!spell.Healing)return SpellChaseReach(spell);}
            if(kind==(int)MonsterActionKind.CustomAttack)return MonsterAttackReach;
        }return MonsterAttackReach;}
    }
    bool MonsterSpellNeedsSight(DirectSpell spell)=>spell.Name=="Befuddlement"||spell.Name=="Power Word Stun"||spell.Name=="Dissonant Whispers"||spell.Name=="Command"||spell.Name=="Sacred Flame"||spell.Name=="Toll the Dead"||spell.Name=="Magic Missile"||spell.Name=="Blight"||spell.Name=="Power Word Kill";
    bool MonsterCanSeeTarget(int id)
    {
        if(id==0)return MonsterSeesPlayer;var unit=FindSummon(id);
        return unit!=null&&unit.Alive&&VisibilityBetween(false,map.Monster.x,map.Monster.y,map.MonsterSpaces,unit.X,unit.Y,unit.Spaces,ActorInvisible(unit.Id))<2;
    }
    int MonsterSpellTarget(DirectSpell spell,int? slot=null)
    {
        if(spell.Healing||spell.Name=="Glibness")return -1;
        bool low=(slot??spell.Level)<=3;
        int target=-2,best=int.MaxValue;
        if((!low||!HutCrossing(-1,0))&&MonsterLocatedEnemy(0)&&!combat.PlayerDead&&!map.IsContained(true)&&map.DistanceFeet<=spell.Range&&ShellSpellError(-1,0,spell.Name)==""&&(!MonsterSpellNeedsSight(spell)||MonsterSeesPlayer)){target=0;best=map.DistanceFeet;}
        foreach(var unit in map.SceneSummons)if(unit.Alive&&(!low||!HutCrossing(-1,unit.Id))&&MonsterLocatedEnemy(unit.Id)&&(spell.Name!="Melf’s Acid Arrow"||!AcidArrowIsolated(-1,unit.Id))){int distance=BattleMap.BodyDistance(map.Monster,map.MonsterSpaces,new Vector2Int(unit.X,unit.Y),unit.Spaces);if(distance<=spell.Range&&distance<best&&ShellSpellError(-1,unit.Id,spell.Name)==""&&(!MonsterSpellNeedsSight(spell)||MonsterCanSeeTarget(unit.Id))){target=unit.Id;best=distance;}}
        return target;
    }
    IEnumerator TryMonsterTurnSpell(MonsterSpellTurn result)
    {
        if(!combat.MonsterCanAct)yield break;
        var upcoming=monsterSpells.Next;var choice=upcoming==null?null:MonsterSpellCatalog.Find(upcoming.Name);
        if(choice!=null&&(choice.Bonus?!combat.MonsterBonusActionAvailable:!combat.MonsterActionAvailable))yield break;
        var entry=monsterSpells.Take();if(entry==null)yield break;
        result.Attempted=true;
        var spell=MonsterSpellCatalog.Find(entry.Name);bool area=MonsterSpellCatalog.IsArea(spell),cone=MonsterSpellCatalog.IsCone(spell)||MonsterSpellCatalog.IsLine(spell);Vector2Int areaCenter=default(Vector2Int);BreathTemplate conePlan=default(BreathTemplate);
        System.Collections.Generic.List<FireStormRules.Block> stormPlan=null;bool storm=spell!=null&&spell.Name=="Fire Storm";
        System.Collections.Generic.List<Vector2Int> meteorPlan=null;
        bool meteors=spell?.Name=="Meteor Swarm";
        var divineVictims=spell!=null&&spell.Name=="Divine Word"?MonsterDivineTargets():null;
        var commandVictims=spell!=null&&spell.Name=="Command"?MonsterCommandTargets(entry.Slot):null;
        if(entry.Slot<=3&&HutHere)commandVictims?.RemoveAll(id=>HutCrossing(-1,id));
        int target=spell==null?-2:meteors?(PlanMonsterMeteors(out meteorPlan)?-6:-2):divineVictims!=null?(divineVictims.Count>0?divineVictims[0]:-2):storm?(TryPlanMonsterFireStorm(out stormPlan)?-5:-2):commandVictims!=null?(commandVictims.Count>0?commandVictims[0]:-2):cone?((MonsterSpellCatalog.IsLine(spell)?TryPlanMonsterLightningBolt(out conePlan):spell.Name=="Conjure Barrage"?TryPlanMonsterBarrage(out conePlan):spell.Name=="Cone of Cold"?TryPlanMonsterConeOfCold(out conePlan):TryPlanMonsterBurningHands(out conePlan))?-4:-2):area?(TryPlanMonsterArea(spell,out areaCenter,entry.Slot)?-3:-2):MonsterSpellTarget(spell,entry.Slot);
        if(!MonsterSpellReady||spell==null||spell.Name=="Befuddlement"&&worldRounds>long.MaxValue-BefuddlementInterval||target==-2||spell.Name=="Power Word Stun"&&!powerWordStun.CanAdd(-1)||spell.Bonus&&!combat.MonsterBonusActionAvailable||!SpellVoiceAllowed(false,spell.Name)){history.Insert(0,"木桩本轮法术无法施放，改用自定义攻击；循环已移至下一项。");yield break;}
        if(!(spell.Bonus?combat.TryUseMonsterBonusAction():combat.TryUseMonsterAction()))yield break;
        result.Cast=true;result.Bonus=spell.Bonus;
        combat.MarkBattleStarted();
        history.Insert(0,"木桩施放"+spell.Chinese+"（"+(entry.Slot==0?"戏法":entry.Slot+"环")+"），消耗"+(spell.Bonus?"附赠动作":"动作")+"。");
        if(meteors){monsterMeteors=meteorPlan;monsterAreaChoosing=true;yield return new WaitForSecondsRealtime(fastAnimation?.2f:1f);monsterAreaChoosing=false;}
        if(storm){activeFireStorm=stormPlan;monsterAreaChoosing=true;yield return new WaitForSecondsRealtime(fastAnimation?.2f:1f);monsterAreaChoosing=false;}
        if(area){ShowMonsterArea(spell,areaCenter);monsterAreaChoosing=true;yield return new WaitForSecondsRealtime(fastAnimation?.2f:1f);monsterAreaChoosing=false;}
        if(cone){burningPreview=true;burningTemplate=conePlan;burningSource=-1;monsterAreaChoosing=true;history.Insert(0,"木桩"+spell.Chinese+(MonsterSpellCatalog.IsLine(spell)?"：选择避开自身、覆盖最多敌人的100×5尺线形。":spell.Name=="Conjure Barrage"?"：选择覆盖最多可见敌人的60尺锥形，不将自身列为目标。":spell.Name=="Cone of Cold"?"：选择避开自身、覆盖最多敌人的60尺锥形。":"：选择避开自身、覆盖最多敌人的15尺锥形。"));yield return new WaitForSecondsRealtime(fastAnimation?.2f:1f);monsterAreaChoosing=false;}
        var info=SpellInfo(spell.Name);
        if(info!=null&&System.Array.IndexOf(info.components,"声音")>=0){
            ObserveWaterBreathing();
            if(map.MonsterAquatic.Submerged&&!monsterBreathing.CanBreathe){monsterBreathing.Observe(false,worldRounds,EffectiveMonsterAbility(2),true,BodyHoldBreathRounds(-1));history.Insert(0,"木桩水下声音施法，立即结束屏息并呛水。");}
        }
        var stopped=new SpellInterruption();yield return TryInterruptSpell(false,spell.Name,stopped);
        if(!stopped.Cancelled){
            var sanctuaryTargets=new SanctuaryPlan(new System.Collections.Generic.List<int>{target},"整次木桩法术");if(spell.Name=="Scorching Ray")for(int i=1;i<spell.DiceCount(monsterSpells.CasterLevel,entry.Slot);i++)sanctuaryTargets.Targets.Add(target);bool guarded=spell.Name!="Melf’s Acid Arrow"&&spell.Name!="Dissonant Whispers"&&!area&&!cone&&!storm&&!meteors&&!spell.Healing&&(spell.Attack||!string.IsNullOrEmpty(spell.DamageType));if(guarded){yield return CheckSanctuary(-1,sanctuaryTargets,(id,index)=>MonsterHostileTo(id)&&ShellSpellError(-1,id,spell.Name)==""&&SanctuaryLegal(-1,id,spell.Range,MonsterSpellNeedsSight(spell)),true,separateAttacks:spell.Name=="Scorching Ray");if(!sanctuaryTargets.Accepted)stopped.Cancelled=true;else target=sanctuaryTargets.Targets[0];}
            if(!stopped.Cancelled){
            using(BeginSpellImpact(-1,entry.Slot,name:spell.Name)){
            commandVictims?.RemoveAll(ExcludedTarget);
            divineVictims?.RemoveAll(ExcludedTarget);
            if(narration!=null){
                int id=narration.Actor;
                bool hit=commandVictims!=null?commandVictims.Contains(id):divineVictims!=null?divineVictims.Contains(id):
                    meteors?meteorPlan.Exists(p=>DuelCovers(id,(x,y,n)=>BattleMap.BodyDistance(p,1,new Vector2Int(x,y),n)<=40)):
                    storm?DuelCovers(id,(x,y,n)=>FireStormRules.Covers(stormPlan,x,y,n)):
                    cone?DuelCovers(id,conePlan.Intersects):area?MonsterAreaTargets(areaCenter,MonsterSpellCatalog.Radius(spell),spell.EmanationRadius>0?map.MonsterSpaces:1,spell.Name=="Word of Radiance").Contains(id):sanctuaryTargets.Targets.Contains(id);
                if(hit&&!ExcludedTarget(id))BreakMemory(id,"成为木桩法术的目标");
            }
            bool single=target>=-1&&commandVictims==null&&divineVictims==null&&spell.Name!="Scorching Ray"&&
                spell.Name!="Melf’s Acid Arrow"&&spell.Name!="Dissonant Whispers";
            if(single&&ExcludedTarget(target))dice=spell.Chinese+" · 结界内无效";
            else if(spell.Name=="Befuddlement")yield return ResolveBefuddlement(-1,target,0);
            else if(meteors)yield return ResolveMeteors(false,0,meteorPlan);
            else if(storm)yield return ResolveFireStorm(false,0,stormPlan);
            else if(spell.Name=="Melf’s Acid Arrow")yield return ResolveAcidArrow(-1,0,entry.Slot,target);
            else if(spell.Name=="Dissonant Whispers")yield return ResolveDissonantWhispers(-1,0,entry.Slot,target);
            else if(spell.Name=="Glibness")ApplyGlibness(-1);
            else if(spell.Name=="Divine Word")yield return ResolveDivineWord(-1,MonsterSpellDc,divineVictims);
            else if(spell.Name=="Power Word Stun"){if(PowerStunTargetLegal(target,-1))ApplyPowerWordStun(target,-1,MonsterSpellDc);}
            else if(spell.Name=="Command")yield return ResolveCommandCast(-1,0,(CommandWord)entry.CommandMode,commandVictims);
            else if(MonsterSpellCatalog.IsLine(spell))yield return ResolveLightningBolt(false,0,entry.Slot,conePlan);
            else if(spell.Name=="Conjure Barrage"||spell.Name=="Conjure Volley")yield return ResolveConjuredWeapons(false,0,entry.Slot,spell.Name=="Conjure Volley",conePlan,areaCenter,MonsterConjuredSelection());
            else if(cone&&spell.Name=="Cone of Cold")yield return ResolveConeOfCold(false,0,entry.Slot,conePlan);
            else if(cone&&spell.Name=="Color Spray")yield return ResolveColorSpray(false,0,conePlan);
            else if(cone)yield return ResolveBurningHands(false,0,entry.Slot,conePlan);
            else if(spell.Name=="Flame Strike")yield return ResolveFlameStrike(false,0,entry.Slot,areaCenter);
            else if(spell.Name=="Sunburst")yield return ResolveSunburst(false,0,areaCenter);
            else if(spell.Name=="Vitriolic Sphere")yield return ResolveVitriolicSphere(false,0,entry.Slot,areaCenter);
            else if(spell.Name=="Ice Storm")yield return ResolveIceStorm(false,0,entry.Slot,areaCenter);
            else if(area)yield return ResolveMonsterAreaSpell(spell,entry.Slot,areaCenter);
            else if(spell.Name=="Magic Missile")yield return MonsterMagicMissile(spell,entry.Slot,target);
            else if(spell.Name=="Scorching Ray")for(int n=0;n<spell.DiceCount(monsterSpells.CasterLevel,entry.Slot);n++){
                if(!MonsterSpellReady)break;int victim=sanctuaryTargets.Targets[n];if(!LivingSpellTarget(victim))break;if(ExcludedTarget(victim))continue;
                yield return MonsterNumericSpell(spell,entry.Slot,victim,2);
            }
            else yield return MonsterNumericSpell(spell,entry.Slot,target);
            }
            }
        }
        monsterMeteors=null;activeFireStorm=null;monsterAreaPreview=false;burningPreview=false;BreakOrdinaryInvisibility(false,"施法");RefreshBestialSpirit();CheckBattleOutcome();
    }
    IEnumerator MonsterMagicMissile(DirectSpell spell,int slot,int target)
    {
        if(target==0){yield return OfferShield(false);if(combat.ShieldActive){history.Insert(0,"护盾术阻挡木桩的魔法飞弹，伤害0。");yield break;}}
        int amount=0;for(int n=0;n<spell.DiceCount(monsterSpells.CasterLevel,slot);n++){
            int value=Random.Range(1,5);dice="木桩魔法飞弹 · 第"+(n+1)+"枚";yield return PresentRoll(4,new[]{value},value+" + 1");
            var reduced=new RayDamage();yield return ReduceRayDamage(false,value+1,"力场","木桩魔法飞弹第"+(n+1)+"枚",reduced);amount+=reduced.Amount;
        }
        yield return ApplyMonsterSpellDamage(target,amount,spell.DamageType,false);
    }
    IEnumerator MonsterNumericSpell(DirectSpell spell,int slot,int target,int fixedCount=0)
    {
        bool player=target==0;var unit=target>0?FindSummon(target):null;
        int distance=player?map.DistanceFeet:unit==null?0:BattleMap.BodyDistance(map.Monster,map.MonsterSpaces,new Vector2Int(unit.X,unit.Y),unit.Spaces);
        if(spell.Name=="Power Word Kill"&&(player?combat.PlayerHp:unit.Hp)<=100){
            if(player)combat.KillPlayer();else unit.Dismiss();
            BreakOrdinaryInvisibility(false,"造成伤害或死亡效果");
            history.Insert(0,"木桩律令死亡：目标生命不超过100，触发直接死亡；防死结界按原有规则抵消。");yield break;
        }
        bool critical=false,half=false;
        if(spell.Attack){
            bool sees=MonsterCanSeeTarget(target),targetSees=player?PlayerSeesMonster:SpiritSees(unit,-1,map.Monster,map.MonsterSpaces);
            bool advantage=FaerieAdvantage(target,sees,-1)||unit!=null&&unit.Helpless||unit!=null&&unit.Prone&&distance<=5||player&&Entangled(true)||unit!=null&&unit.Restrained||!targetSees||player&&(combat.PlayerHelpless||combat.PlayerProne&&distance<=5);
            bool disadvantage=EvilGoodAttackPenalty(-1,target)||MentalDisadvantage(false)||Entangled(false)|RayAttackDisadvantage(false,monsterSpells.Ability)||unit!=null&&unit.Prone&&distance>5||!sees||combat.MonsterPoisoned||combat.MonsterProne||player&&BlurDisadvantage(false,true)||player&&combat.PlayerProne&&distance>5||unit!=null&&unit.Dodging&&targetSees&&unit.EffectiveSpeed>0;
            if(player)advantage=combat.ConsumeGuidingLight(true)||advantage;
            if(!spell.Melee){
                if(combat.PlayerCanAct&&map.DistanceFeet<=5&&PlayerSeesMonster)disadvantage=true;
                foreach(var ally in map.SceneSummons)if(ally.Alive&&BattleMap.BodyDistance(map.Monster,map.MonsterSpaces,new Vector2Int(ally.X,ally.Y),ally.Spaces)<=5&&SpiritSees(ally,-1,map.Monster,map.MonsterSpaces))disadvantage=true;
            }
            if(player)disadvantage|=HunterAttackPenalty(-1);
            NoteSanctuaryAttack(-1,target);advantage|=Foresight(-1);int first=Random.Range(1,21),second=advantage!=disadvantage?Random.Range(1,21):0,value=second==0?first:advantage?Mathf.Max(first,second):Mathf.Min(first,second);
            BreakOrdinaryInvisibility(false,"进行攻击检定");
            long bonus=MonsterSpellSequence.AttackBonus(combat.MonsterProficiencyBonus,EffectiveMonsterAbility(monsterSpells.Ability))+combat.MonsterRevivalPenalty+monsterBreathing.D20Penalty;
            int staticDie=StaticPenalty(-1);
            if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(-1,staticDie);}
            int bless=combat.MonsterBlessed?Random.Range(1,5):0,bane=combat.MonsterBaned?Random.Range(1,5):0,ward=player&&combat.PlayerBladeWard?Random.Range(1,5):0;
            long total=value+bonus+bless-bane-ward;int cover=map.CreatureCoverBonus(-1,target),armor=(player?combat.PlayerArmorClass:unit.Armor)+cover;
            mirrorIntercepted=false;
            if(player&&value!=1&&(value==20||total>=armor)){yield return ResolvePlayerHitDefense(value,total,sees,PerceivesWithSpecialSense(false,true),cover);armor=combat.PlayerArmorClass+cover;}
            dice="木桩"+spell.Chinese+" · 命中";
            yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},"采用 "+value+" + "+bonus+" + 祝福 "+bless+" - 灾祸 "+bane+" - 剑刃防护 "+ward+" = "+total+" / AC "+armor);
            if(bless>0)yield return PresentRoll(4,new[]{bless},"祝福术 +"+bless);
            if(bane>0)yield return PresentRoll(4,new[]{bane},"灾祸术 -"+bane);
            if(ward>0)yield return PresentRoll(4,new[]{ward},"剑刃防护 -"+ward);
            if(mirrorIntercepted||value==1||value!=20&&total<armor){history.Insert(0,"木桩"+spell.Chinese+"未命中本体，伤害0。");yield break;}
            if(player)HunterHitBy(-1);
            if(spell.Melee)yield return MeleeContact(-1,target);
            critical=value==20||player&&(combat.PlayerHelpless)&&distance<=5||unit!=null&&unit.Helpless&&distance<=5;
        }
        if(spell.SaveAbility>=0){
            bool automatic=(spell.SaveAbility==0||spell.SaveAbility==1)&&(player?combat.PlayerHelpless||combat.IsStunned(true):unit.Helpless||unit.Stunned);
            int modifier=player?PlayerSavingThrowModifier(spell.SaveAbility):BondBonus(target)+SummonSaveModifier(unit,spell.SaveAbility)+unit.Breathing.D20Penalty;
            var roll=player?RollArmorSave(true,spell.SaveAbility,advantage:NimbusAdvantage(0,-1)):RollSummonSavingThrow(unit,spell.SaveAbility,PowerBenefits(unit.Id));
            int value=roll.Value;int[] shown=roll.Dice;
            if(player){var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(true,automatic,adjustment,spell.SaveAbility,map.Monster,spell.Name=="Sacred Flame",map.MonsterSpaces);modifier+=adjustment.Value;}
            else if(spell.SaveAbility==1&&spell.Name!="Sacred Flame")modifier+=map.CreatureCoverBonus(-1,target);
            dice="木桩"+spell.Chinese+" · 目标"+PlayerAttributes.Names[spell.SaveAbility]+"豁免";
            if(!automatic)yield return PresentRoll(20,shown,value+" + "+modifier+" / DC "+MonsterSpellDc);
            bool success=!automatic&&(long)value+modifier>=MonsterSpellDc;
            if(success&&(!spell.HalfSave||PowerBenefits(target))){history.Insert(0,"目标通过豁免，"+spell.Chinese+"伤害0。");yield break;}half=success;
        }
        int sides=spell.Name=="Toll the Dead"&&(player?combat.PlayerHp<combat.PlayerMaxHp:unit.Hp<unit.MaxHp)?12:spell.Sides;
        int count=(fixedCount>0?fixedCount:spell.DiceCount(monsterSpells.CasterLevel,slot))*(critical?2:1),amount=0;int[] rolls=new int[count];
        for(int i=0;i<count;i++){rolls[i]=Random.Range(1,sides+1);amount+=rolls[i];}
        if(spell.Healing){int modifier=AcidSplash.Modifier(EffectiveMonsterAbility(monsterSpells.Ability));amount=RollHealingAmount(-1,Mathf.Max(0,amount+modifier),(long)count*sides+modifier);}
        dice="木桩"+spell.Chinese+(critical?" · 暴击":"");yield return PresentRoll(sides,rolls,"结算 "+amount+(spell.Healing?" 治疗":" "+spell.DamageType));
        if(spell.Healing){history.Insert(0,"木桩"+spell.Chinese+"实际恢复 "+combat.HealMonster(amount)+" HP。");yield break;}
        var rayDamage=new RayDamage();yield return ReduceRayDamage(false,amount,spell.DamageType,"木桩法术",rayDamage);amount=rayDamage.Amount;
        if(half)amount/=2;
        var retaliation=player&&spell.Attack&&spell.Melee?CaptureHitRetaliation(-1,true):null;
        if(spell.Name=="Starry Wisp")BindStarryWisp(-1,target);
        yield return ApplyMonsterSpellDamage(target,amount,spell.DamageType,critical);
        if(retaliation!=null)yield return ResolveHitRetaliation(-1,retaliation);
    }
    IEnumerator ApplyMonsterSpellDamage(int target,int raw,string type,bool critical)
    {
        if(target==0){int amount=combat.AdjustIncomingTypedDamage(true,raw,DamageTypes.Index(type));combat.ApplyPlayerDamage(amount,critical);history.Insert(0,"木桩法术对玩家造成 "+amount+" "+type+"伤害。");yield return MaintainConcentration(amount);}
        else {var unit=FindSummon(target);if(unit==null||!unit.Alive)yield break;int amount=SilenceUnitImmune(unit,type)?0:raw;unit.Damage(amount,DamageTypes.Index(type),critical:critical,sourceActor:-1);amount=unit.LastDamageReceived;history.Insert(0,"木桩法术对"+unit.Name+"造成 "+amount+" "+type+"伤害。");BreakOrdinaryInvisibility(false,"造成伤害");}
    }
    IEnumerator FinishMonsterSpellTurn()
    {
        yield return DrainObjectOverflows();
        if(!combat.PlayerDead){yield return RepeatHoldPersonSave();FinishWaterBreathingTurn(false);yield return RepeatSensorySaves(false);combat.FinishMonsterTurnEffects();EndPhantomRideTurn(-1);if(blinkTrip!=null)yield return ReturnFromBlink();combat.EndRound();fighter.EndRound();lightAttacksThisTurn.Clear();map.RefreshMovement();tacticalMovement=false;RefreshConcentration();yield return PlayerDeathSave();}
        rolling=false;
    }
}
