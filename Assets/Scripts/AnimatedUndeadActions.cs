using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    bool IssueUndeadOrder(SummonedUnit unit,SummonCommand command)
    {
        if(unit==null||rolling||reactionPending||summonTurns.Active||!PlayerTurnAllowed||combat.PlayerHp<=0||combat.PlayerDead||combat.PlayerParalyzed||combat.PlayerFeignDeath)return false;
        int order=command.Kind==SummonCommandKind.AssistCombat?1:command.Kind==SummonCommandKind.Dodge?2:0;
        if(!undeadControl.Command(new[]{unit.Id},order,worldRounds,id=>map.SameScene(0,id)&&BattleMap.BodyDistance(map.Player,map.PlayerSpaces,new Vector2Int(unit.X,unit.Y),unit.Spaces)<=undeadControl.CommandRange(id),()=>combat.Aftermath?combat.TryUseAftermathBonusAction():combat.TryUseBonusAction()))return false;
        bool changed;unit.ReceiveVerbalOrders(command,out changed);history.Insert(0,"附赠动作精神命令："+unit.Name+"，无需声音；旧指令跨回合保留。");return true;
    }
    bool UndeadLightReady(UndeadFollower f)=>f.Equipped!=null&&f.Equipped.Definition!=null&&f.Equipped.Definition.HasLight&&f.LightRound==combat.Round&&f.LastLightKey!=null&&f.LastLightKey!=f.Equipped.Definition.InventoryKey;
    int UndeadOpportunityReach(SummonedUnit unit){var profile=ProfileFor(unit);if(profile!=null&&!profile.RangedOnly)return profile.Form.Range;if(CurrentBeastBody(unit.Id)!=null||NativePlant(unit)!=null)return SummonNaturalAttack(unit)?.Reach??5;var f=SnowUnit(unit)?snow.Gear:Undead(unit);return f!=null&&f.Equipped!=null&&f.Equipped.Melee?f.Equipped.Reach:5;}
    int UndeadReach(UndeadFollower f)=>f.Equipped==null?(IsWightBow(f)?600:5):f.Equipped.Reach;
    void DrawUndeadEquipment(UndeadFollower f)
    {
        var unit=f.Unit;GUILayout.Label(NeutralUnit(unit.Id)?"中立失控：不移动、不攻击、不接受指令。":f.Verbal?"永久服从口头指令 · 更改指令时需要开口":"受控 · 精神指令保留至更改或控制到期",small);
        DrawRaisedActions(f);
        if(f.ArmorIndex>0)GUILayout.Label("继承护甲未受训：力量／敏捷D20检定劣势；继承盾牌不提供受训AC加值。",small);
        GUILayout.Label("装备负重 "+WeightUnits.Format(f.Weight.GearOunces)+" · "+(f.Shield?"持盾；双手武器不可用":"未持盾"),small);
        bool old=GUI.enabled;GUI.enabled=old&&!unit.ConditionIncapacitated&&unit.ControllerReady&&unit.TurnActive&&!summonActing;
        if(GUILayout.Button(f.Equipped==null?"✓ 徒手／自然攻击":"改用徒手／自然攻击",button))if(f.Grip.TrySetStowed(true,combat.Round,worldRounds,()=>SpendHaste(unit.Id)||unit.TryUseAction()))f.Equipped=null;
        foreach(var item in f.Items){
            if(item.Ground.Dropped){
                bool near=item.Ground.WithinReach(unit.X,unit.Y,1)&&(!item.Ground.Submerged||unit.Aquatic.Submerged);
                bool before=GUI.enabled;GUI.enabled=before&&near&&f.Equipped==null;
                if(GUILayout.Button("拾回 "+item.Object.Name+(item.Ground.Submerged?"（水下，须潜水）":"（5尺内）"),button)){
                    Func<bool> pay=()=>f.Grip.TryInteract(combat.Round,worldRounds,()=>SpendHaste(unit.Id)||unit.TryUseAction());Func<long,bool> fits=ounces=>CarryingRules.CanCarryOunces(f.Rules.Ability(0),2,f.Weight.GearOunces,ounces);
                    bool picked=item.Inventory!=null?carriedWeapons.FollowerPickUp(item.Inventory.Key,unit.Id,fits,pay,unit.Aquatic.Submerged):item.Ground.PickUp(item.Ground.Owner,unit.X,unit.Y,1,true,true,()=>fits(item.Ounces),pay,unit.Aquatic.Submerged);
                    if(picked){f.Equipped=item;f.Grip.TrySetStowed(false,combat.Round,worldRounds,()=>true,true);RefreshUndeadFollowers();}
                }GUI.enabled=before;continue;
            }
            bool allowed=!f.Shield||item.Definition==null||!item.Definition.RequiresTwoHands,enabled=GUI.enabled;GUI.enabled=enabled&&allowed;
            if(GUILayout.Button((f.Equipped==item?"✓ ":"")+item.Object.Name+(!allowed?"（持盾不可用）":""),button)&&f.Grip.TryInteract(combat.Round,worldRounds,()=>SpendHaste(unit.Id)||unit.TryUseAction())){f.Equipped=item;f.Grip.TrySetStowed(false,combat.Round,worldRounds,()=>true,true);}
            GUI.enabled=enabled;
            if(item.Definition!=null&&item.Definition.InventoryKey=="长剑")foreach(var grip in Weapon.Available)if(grip.InventoryKey=="长剑"){
                bool gripEnabled=GUI.enabled;GUI.enabled=gripEnabled&&(!f.Shield||!grip.RequiresTwoHands);
                if(GUILayout.Button((item.Definition==grip?"✓ ":"")+grip.Name,button)&&f.Grip.TryInteract(combat.Round,worldRounds,()=>SpendHaste(unit.Id)||unit.TryUseAction())){item.Definition=grip;f.Equipped=item;}
                GUI.enabled=gripEnabled;
            }
        }
        if(f.Equipped!=null&&GUILayout.Button("放下当前武器",button))DropUndeadItem(f,f.Equipped);
        if(UndeadLightReady(f)&&unit.BonusAvailable&&GUILayout.Button("轻型附赠攻击 · 不触发额外攻击",button))StartCoroutine(ResolveUndeadAttack(f,summonTarget,bonusAttack:true));
        GUI.enabled=old;
    }
    IEnumerator ResolveUndeadAttack(UndeadFollower f,int target,bool opportunity=false,CreatureCover.Body? targetAt=null,bool bonusAttack=false,bool hasteAttack=false)
    {
        if(f!=null&&CharmBlocksHarm(f.Unit.Id,target)){history.Insert(0,CharmTargetError);yield break;}
        var unit=f.Unit;Vector2Int cell;int spaces;string name;
        if(!unit.Alive||!unit.ControllerReady||combat.Aftermath||combat.BattleFinished||target==unit.Id||!SummonTarget(target,out cell,out spaces,out name))yield break;
        if(f.Equipped!=null&&f.Equipped.Object.Destroyed){history.Insert(0,"武器已毁坏，请改用其他武器或自然攻击。");yield break;}
        var weapon=f.Equipped;
        bool innate=weapon==null&&f.Rules!=null&&f.Rules.Kind!=AnimateDeadControl.Creation.None;
        bool bow=!opportunity&&IsWightBow(f);
        bool claw=innate&&!opportunity&&f.Strike==1&&!bow;
        bool melee=weapon==null?!bow:weapon.Melee;
        int distance=targetAt.HasValue?SummonGeometry.Distance(new CreatureCover.Body(unit.X,unit.Y,unit.Spaces),targetAt.Value):BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,cell,spaces),reach=UndeadReach(f);
        if(opportunity&&!melee){weapon=null;melee=true;reach=5;}
        if(!melee&&TempestWind(f.Unit.Id)){history.Insert(0,"复仇风暴中不能使用远程武器。");yield break;}
        if(!opportunity&&distance>reach||f.Shield&&weapon!=null&&weapon.Definition!=null&&weapon.Definition.RequiresTwoHands)yield break;
        var definition=weapon==null?null:weapon.Definition;bool freeHand=definition!=null&&definition.RequiresTwoHands||!f.Shield;
        if(definition!=null&&!f.Ammo.CanFire(definition.Name,freeHand))yield break;
        if(claw&&f.Rules.Kind==AnimateDeadControl.Creation.Ghoul&&!unit.ActionAvailable)yield break;
        if(!opportunity){if(bonusAttack){if(!UndeadLightReady(f)||!unit.TryUseBonus())yield break;}else if((!Dominated(unit.Id)&&!CrownActive(unit.Id)&&!Confused(unit.Id)&&unit.Orders.Kind!=SummonCommandKind.AssistCombat)||!(hasteAttack?SpendHaste(unit.Id):unit.Attack()))yield break;}
        if(claw&&f.Rules.Kind==AnimateDeadControl.Creation.Ghoul&&!hasteAttack)unit.FinishMultiattack();
        if(definition!=null)f.Ammo.Fire(definition.Name,freeHand);
        if(!opportunity&&!bonusAttack&&definition!=null&&definition.HasLight){f.LastLightKey=definition.InventoryKey;f.LightRound=combat.Round;}
        bool busy=summonActing;summonActing=true;
        try{
            var sanctuary=new SanctuaryPlan(target,"本次"+unit.Name+"攻击");yield return CheckSanctuary(unit.Id,sanctuary,(id,index)=>id!=unit.Id&&(opportunity?id==target:SanctuaryLegal(unit.Id,id,reach)),redirect:!opportunity);if(!sanctuary.Accepted)yield break;target=sanctuary.Targets[0];if(!SummonTarget(target,out cell,out spaces,out name))yield break;distance=targetAt.HasValue?distance:BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,cell,spaces);
            bool sees=targetAt.HasValue?SpiritSeesAt(unit,target,unit.X,unit.Y,targetAt.Value.X,targetAt.Value.Y,spaces):SpiritSees(unit,target,cell,spaces),targetSees=TargetSeesSpirit(target,unit);
            if(targetAt.HasValue&&target==-1)targetSees=VisibilityBetween(false,targetAt.Value.X,targetAt.Value.Y,spaces,unit.X,unit.Y,unit.Spaces,ActorInvisible(unit.Id))<2;
            var other=FindSummon(target);bool helpless=target==0?combat.PlayerHelpless:target==-1?combat.MonsterHelpless:other!=null&&other.Helpless;
            bool prone=target==0?combat.PlayerProne:target==-1?combat.MonsterProne:other!=null&&other.Prone;
            bool restrained=target==0||target==-1?Entangled(target==0):other!=null&&other.Restrained;
            bool advantage=FaerieAdvantage(target,sees,unit.Id)||!targetSees||helpless||restrained||prone&&distance<=5;
            bool disadvantage=EvilGoodAttackPenalty(unit.Id,target)||(target==-1&&MonsterDodgeAgainst(unit.Id))||unit.Poisoned!=null&&unit.Poisoned()||HeatDisadvantage(unit.Id)||!sees||unit.Prone||unit.Restrained||MentalDisadvantage(unit.Id)||prone&&distance>5||f.ArmorIndex>0;
            if(!melee){disadvantage|=WindPenalty(unit.Id);disadvantage|=definition!=null&&definition.HasRangeDisadvantage(distance);disadvantage|=combat.MonsterCanAct&&BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),1,map.Monster,map.MonsterSpaces)<=5&&VisibilityBetween(false,map.Monster.x,map.Monster.y,map.MonsterSpaces,unit.X,unit.Y,1,ActorInvisible(unit.Id))<2;}
            int type=innate?RaisedStrikeType(f,claw,bow):weapon==null?0:weapon.Type,normal=bow?150:definition==null?reach:definition.ReachFeet;
            disadvantage|=bow&&distance>150||WightSunPenalty(unit.Id);
            disadvantage|=UnderwaterCombatRules.Disadvantage(unit.Aquatic.Submerged,true,melee,SummonSwimSpeed(unit),type==1);
            if(target==0)disadvantage|=senses.Blurred(worldRounds)||HunterAttackPenalty(unit.Id,opportunity);if(other!=null)disadvantage|=other.Dodging&&other.EffectiveSpeed>0&&targetSees;
            NoteSanctuaryAttack(unit.Id,target);advantage|=Foresight(unit.Id);int first=UnityEngine.Random.Range(1,21),second=advantage!=disadvantage?UnityEngine.Random.Range(1,21):0,value=second==0?first:advantage?Math.Max(first,second):Math.Min(first,second);
            int modifier=innate?RaisedStrikeBonus(f):weapon==null?AcidSplash.Modifier(SummonAbility(unit,0)):UndeadWeaponModifier(f),bonus=(SnowUnit(unit)?snow.Proficiency:2)+modifier+unit.Breathing.D20Penalty+EnchantedWeaponAttack(weapon==null?0:weapon.Object.Id);
            int staticDie=StaticPenalty(unit.Id);
            if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(unit.Id,staticDie);}
            int cover=targetAt.HasValue?map.CreatureCoverAt(unit.Id,target,new CreatureCover.Body(unit.X,unit.Y,1),targetAt.Value):map.CreatureCoverBonus(unit.Id,target),armor=(target==0?combat.PlayerArmorClass:target==-1?combat.MonsterArmorClass:other.Armor)+cover;
            mirrorIntercepted=false;if(target==0&&value!=1&&(value==20||(long)value+bonus>=armor)){yield return ResolvePlayerHitDefense(value,(long)value+bonus,sees,false,cover);armor=combat.PlayerArmorClass+cover;}
            dice=unit.Name+" · "+(innate?RaisedStrikeName(f,claw,bow):weapon==null?"徒手／猛击":weapon.Object.Name);yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},"采用 "+value+" + "+bonus+" / AC "+armor);
            if(mirrorIntercepted||value==1||value!=20&&(long)value+bonus<armor||UnderwaterCombatRules.AutoMiss(unit.Aquatic.Submerged,true,melee,distance,normal)){history.Insert(0,unit.Name+"未命中，伤害0。");yield break;}
            if(target==0)HunterHitBy(unit.Id);
            if(melee)yield return MeleeContact(unit.Id,target);
            bool critical=value==20||helpless&&distance<=5;long[] raw=new long[13];
            if(innate)yield return RollRaisedStrike(f,claw,bow,critical,raw);
            else if(weapon!=null&&weapon.Custom){var sides=new List<int>();var rolls=new List<int[]>();string details;weapon.Damage.Roll(out details,critical,(s,v,c)=>{sides.Add(s);rolls.Add(v);});raw=weapon.Damage.LastRawTypedDamage;for(int i=0;i<sides.Count;i++)yield return PresentRoll(sides[i],rolls[i],details);}
            else{
                int sides=definition!=null?definition.DiceSides:(f.Rules==null||f.Rules.Skeleton)?0:8,count=definition!=null?definition.DiceCount:(f.Rules==null||f.Rules.Skeleton)?0:1,damage=definition!=null?definition.FixedDamage:(f.Rules==null||f.Rules.Skeleton)?1:0;
                if(sides>0){var rolls=new int[count*(critical?2:1)];for(int i=0;i<rolls.Length;i++){rolls[i]=UnityEngine.Random.Range(1,sides+1);damage+=rolls[i];}yield return PresentRoll(sides,rolls,"伤害骰合计 "+damage+(critical?"（暴击骰翻倍）":""));}
                raw[type]=Math.Max(0,damage+(bonusAttack?Math.Min(0,modifier):modifier)+timedBuffs.MagicObjectBonus(weapon==null?0:weapon.Object.Id,worldRounds));
            }
            yield return AddEnchantedWeaponDamage(weapon==null?0:weapon.Object.Id,type,critical,raw,weapon!=null&&weapon.Custom);
            yield return AddCrusaderMantleDamage(unit.Id,critical,raw);
            var reduced=new RayDamage{Raw=raw};
            if(target==0||target==-1){var resolved=combat.ResolveIncomingPacket(target==0,reduced.Raw);int amount=PacketAmount(resolved);if(target==0){var retaliation=CaptureHitRetaliation(unit.Id,melee,distance);combat.ApplyPlayerDamage(amount,critical,sourcePlayer:null,resolvedTypes:resolved,sourceActor:unit.Id);yield return ResolveHitRetaliation(unit.Id,retaliation);yield return MaintainConcentration(amount);}else combat.ApplyDamage(amount,sourcePlayer:null,resolvedTypes:resolved,sourceActor:unit.Id);}
            else{var resolved=(long[])other.PrepareIncomingDamage(reduced.Raw).Clone();for(int i=0;i<resolved.Length;i++)if(other.ResistsType(i)||i==5&&other.Aquatic.Submerged)resolved[i]/=2;other.Damage(PacketAmount(resolved),resolvedTypes:resolved,critical:critical,prepared:true,sourceActor:unit.Id);}
            if(innate)yield return RaisedHit(f,target,claw);
            RefreshUndeadFollowers();yield return DrainUndeadSaves();CheckBattleOutcome();
        }finally{summonActing=busy;}
    }
}
