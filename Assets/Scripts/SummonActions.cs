using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool summonActing,summonEndRequested;
    int summonTarget=-1;
    SummonedUnit FindSummon(int id){foreach(var unit in map.Summons)if(unit.Id==id&&unit.Alive)return unit;return null;}
    bool SummonTarget(int id,out Vector2Int cell,out int spaces,out string name)
    {
        cell=Vector2Int.zero;spaces=1;name="";if(!map.OnScene(id))return false;
        if(id==0&&!combat.PlayerDead&&!map.IsContained(true)&&!map.IsCarried(true)){cell=map.Player;spaces=map.PlayerSpaces;name="玩家";return true;}
        if(id==-1&&combat.Hp>0&&!map.IsContained(false)&&!map.IsCarried(false)){cell=map.Monster;spaces=map.MonsterSpaces;name="木桩";return true;}
        var unit=FindSummon(id);if(unit==null)return false;cell=new Vector2Int(unit.X,unit.Y);spaces=unit.Spaces;name=unit.Name;return true;
    }
    bool SpiritSees(SummonedUnit unit,int id,Vector2Int target,int targetSpaces)
        =>SpiritSeesAt(unit,id,unit.X,unit.Y,target.x,target.y,targetSpaces);
    bool SpiritSeesAt(SummonedUnit unit,int id,double fromX,double fromY,double targetX,double targetY,int targetSpaces,bool ignoreHiding=false,bool pointTarget=false)
    {
        if(unit.Suspended||MemoryFixated(unit.Id))return false;
        int blind=CurrentBeastBody(unit.Id)?.blindsight??SpiritBlindsight(unit);
        int range=BodyDarkvision(unit.Id,unit.IsPhantom||IsSteed(unit)||NativePlant(unit)!=null?0:BestialSpiritRules.Darkvision,0);
        if(blind>0&&map.SameScene(unit.Id,id)&&unit.SleepStage!=2&&SummonGeometry.Distance(new CreatureCover.Body(fromX,fromY,unit.Spaces),new CreatureCover.Body(targetX,targetY,targetSpaces))<=blind)return true;
        if(!map.SameScene(unit.Id,id)||ActorOtherBlinded(unit.Id)||!WishImmune(unit.Id,"Hunger of Hadar")&&HadarBlindAt(map.SceneOf(unit.Id),fromX,fromY,unit.Spaces)||unit.SleepStage==2)return false;
        bool invisible=!pointTarget&&(ignoreHiding?IntrinsicInvisible(id):ActorInvisible(id));
        if(invisible)return false;
        bool devil=HasDevilSight(unit);
        for(int dy=0;dy<unit.Spaces;dy++)for(int dx=0;dx<unit.Spaces;dx++)
        for(int y=0;y<targetSpaces;y++)for(int x=0;x<targetSpaces;x++)
            if(!ImageBlocksSight(unit.Id,(fromX+dx)*5,(fromY+dy)*5,(targetX+x)*5,(targetY+y)*5)&&
                !WallSight((fromX+dx)*5,(fromY+dy)*5,(targetX+x)*5,(targetY+y)*5)&&!CloudBlocks(unit.Id,(fromX+dx)*5,(fromY+dy)*5,(targetX+x)*5,(targetY+y)*5)&&(hadar.Scene!=map.SceneOf(unit.Id)||!hadar.Blocks((fromX+dx)*5,(fromY+dy)*5,(targetX+x)*5,(targetY+y)*5,worldRounds))&&(map.SceneOf(unit.Id)>0?0:vision.Quality((fromX+dx)*5,(fromY+dy)*5,(targetX+x)*5,(targetY+y)*5,range,worldRounds,blind,false,devil))<2)return true;
        return false;
    }
    bool TargetSeesSpirit(int target,SummonedUnit attacker)
    {
        if(target==0||target==-1){var origin=target==0?map.Player:map.Monster;return VisibilityBetween(target==0,origin.x,origin.y,target==0?map.PlayerSpaces:map.MonsterSpaces,attacker.X,attacker.Y,attacker.Spaces,ActorInvisible(attacker.Id))<2;}
        var unit=FindSummon(target);return unit!=null&&SpiritSees(unit,attacker.Id,new Vector2Int(attacker.X,attacker.Y),attacker.Spaces);
    }
    bool SpiritPackTactics(SummonedUnit attacker,int targetId,Vector2Int target,int spaces,CreatureCover.Body? targetAt=null)
    {
        return PackSupport(attacker.Id,targetId,targetAt??new CreatureCover.Body(target.x,target.y,spaces));
    }
    IEnumerator ResolveSpiritAttack(SummonedUnit unit,int targetId,bool opportunity=false,CreatureCover.Body? targetAt=null,bool hasteAttack=false)
    {
        if(unit!=null&&CharmBlocksHarm(unit.Id,targetId)){history.Insert(0,CharmTargetError);yield break;}
        Vector2Int cell;int spaces;string target;
        if(page!="battle"||combat.Aftermath||combat.BattleFinished||unit==null||!unit.Alive||(!SnowUnit(unit)&&unit!=bestialSpirit.Unit&&AllyFor(unit)==null&&unit!=steed&&Undead(unit)==null&&Animated(unit)==null&&NativePlant(unit)==null&&ExchangeUnit(unit.Id)==null)||(IsSteed(unit)&&ControlledSteed)||targetId==unit.Id||!SummonTarget(targetId,out cell,out spaces,out target))yield break;
        var beastBody=CurrentBeastBody(unit.Id);var natural=SummonNaturalAttack(unit);
        if(beastBody!=null&&natural==null)yield break;
        if(SnowUnit(unit)&&natural==null){yield return ResolveUndeadAttack(snow.Gear,targetId,opportunity,targetAt,hasteAttack:hasteAttack);yield break;}
        if(Undead(unit)!=null&&natural==null){yield return ResolveUndeadAttack(Undead(unit),targetId,opportunity,targetAt,hasteAttack:hasteAttack);yield break;}
        var profile=ProfileFor(unit);
        var strike=opportunity?profile?.Form:profile?.Strike;
        bool webBolt=!opportunity&&profile?.WebBolt==true;
        int range=natural?.Reach??strike?.Range??5;
        bool ranged=natural==null&&profile!=null&&(profile.RangedOnly||!opportunity&&profile.Strike!=profile.Form);
        if(ranged&&TempestWind(unit.Id)&&profile.Kind==SpiritKind.Avenger){history.Insert(0,"复仇风暴中不能射箭。");yield break;}
        if(opportunity&&ranged)yield break;
        if(!ShellAttackAllowed(unit.Id,targetId,range,ranged:ranged,targetAt:targetAt)){history.Insert(0,"生命之壳阻止召唤物穿过壳面攻击，未消耗动作。");yield break;}
        if(!opportunity&&BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,cell,spaces)>range)yield break;
        if(!opportunity&&(!unit.TurnActive||(!UncontrolledForm(unit.Id)&&!Dominated(unit.Id)&&!FollowingService(unit.Id)&&!CrownActive(unit.Id)&&!Confused(unit.Id)&&unit.Orders.Kind!=SummonCommandKind.AssistCombat)||!(hasteAttack?SpendHaste(unit.Id):unit.Attack())))yield break;
        bool previousBusy=summonActing;summonActing=true;
        try{
            var sanctuary=new SanctuaryPlan(targetId,"本次召唤物攻击");yield return CheckSanctuary(unit.Id,sanctuary,(id,index)=>id!=unit.Id&&ShellAttackAllowed(unit.Id,id,range,ranged:ranged,targetAt:opportunity?targetAt:null)&&(opportunity?id==targetId:SanctuaryLegal(unit.Id,id,range)),redirect:!opportunity);if(!sanctuary.Accepted)yield break;targetId=sanctuary.Targets[0];if(!SummonTarget(targetId,out cell,out spaces,out target))yield break;
            bool sees=targetAt.HasValue?SpiritSeesAt(unit,targetId,unit.X,unit.Y,targetAt.Value.X,targetAt.Value.Y,spaces):SpiritSees(unit,targetId,cell,spaces),targetSees=TargetSeesSpirit(targetId,unit);
            if(targetAt.HasValue&&targetId==-1)targetSees=VisibilityBetween(false,targetAt.Value.X,targetAt.Value.Y,spaces,unit.X,unit.Y,unit.Spaces,ActorInvisible(unit.Id))<2;
            int attackDistance=targetAt.HasValue?SummonGeometry.Distance(new CreatureCover.Body(unit.X,unit.Y,unit.Spaces),targetAt.Value):BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,cell,spaces);
            bool advantage=FaerieAdvantage(targetId,sees,unit.Id)||(FindSummon(targetId)!=null&&FindSummon(targetId).Prone&&attackDistance<=5)||targetId==0&&combat.PlayerProne&&attackDistance<=5||targetId==-1&&combat.MonsterProne&&attackDistance<=5||(targetId==0||targetId==-1?Entangled(targetId==0):FindSummon(targetId)!=null&&FindSummon(targetId).Restrained)||((natural!=null?beastBody?.actionNames!=null&&System.Array.IndexOf(beastBody.actionNames,"Pack Tactics")>=0:unit==bestialSpirit.Unit&&bestialSpirit.Rules is BestialSpiritRules)&&SpiritPackTactics(unit,targetId,cell,spaces,targetAt))||!targetSees||(targetId==0&&(combat.PlayerHelpless))||(targetId==-1&&combat.MonsterHelpless);
            bool disadvantage=ranged&&profile.Kind==SpiritKind.Avenger&&WindPenalty(unit.Id)||attackDistance>5&&(targetId==0?combat.PlayerProne:targetId==-1?combat.MonsterProne:FindSummon(targetId)?.Prone==true)||EvilGoodAttackPenalty(unit.Id,targetId)||(targetId==-1&&MonsterDodgeAgainst(unit.Id))||unit.Poisoned!=null&&unit.Poisoned()||MentalDisadvantage(unit.Id)||unit.Prone||unit.Restrained||!sees||ranged&&SpiritThreatened(unit)||!ranged&&UnderwaterCombatRules.Disadvantage(unit.Aquatic.Submerged,true,true,SummonSwimSpeed(unit),(strike?.Type??SummonDamageType(unit))==1);
            var other=FindSummon(targetId);
            if(other?.Helpless==true)advantage=true;
            if(targetId==0)disadvantage|=senses.Blurred(worldRounds)||HunterAttackPenalty(unit.Id,opportunity);
            if(other!=null&&other.Dodging&&other.Speed>other.Breathing.SpeedPenalty&&targetSees)disadvantage=true;
            if(natural!=null)advantage|=targetId==0?natural.HasWoundedPreyAdvantage(combat.PlayerHp,combat.PlayerMaxHp):targetId==-1?natural.HasWoundedPreyAdvantage(combat.Hp,combat.MaxHp):other!=null&&natural.HasWoundedPreyAdvantage(other.Hp,other.MaxHp);
            NoteSanctuaryAttack(unit.Id,targetId);advantage|=Foresight(unit.Id);
            advantage|=UseFumingStrike(unit.Id);
            int first=Random.Range(1,21),second=advantage!=disadvantage?Random.Range(1,21):0;
            int value=second==0?first:advantage?Mathf.Max(first,second):Mathf.Min(first,second);
            int bonus=SummonAttackBonus(unit)+unit.Breathing.D20Penalty;
            int staticDie=StaticPenalty(unit.Id);
            if(staticDie>0){bonus-=staticDie;yield return ShowStaticPenalty(unit.Id,staticDie);}
            int cover=targetAt.HasValue?map.CreatureCoverAt(unit.Id,targetId,new CreatureCover.Body(unit.X,unit.Y,unit.Spaces),targetAt.Value):map.CreatureCoverBonus(unit.Id,targetId),armor=(targetId==0?combat.PlayerArmorClass:targetId==-1?combat.MonsterArmorClass:other.Armor)+cover;
            mirrorIntercepted=false;
            if(targetId==0&&value!=1&&(value==20||(long)value+bonus>=armor)){yield return ResolvePlayerHitDefense(value,(long)value+bonus,sees,false,cover);armor=combat.PlayerArmorClass+cover;}
            yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},unit.Name+" → "+target+"：采用 "+value+" + "+bonus+" / 护甲 "+armor+(cover>0?"（半掩护+2）":""));
            bool hit=value!=1&&(value==20||(long)value+bonus>=armor);
            if(!hit||mirrorIntercepted){history.Insert(0,unit.Name+"攻击"+target+"："+(mirrorIntercepted?"镜像拦截":"未命中")+"，伤害0。");if(profile?.Kind==SpiritKind.Yugoloth)yield return YugolothStep(unit);yield break;}
            if(targetId==0)HunterHitBy(unit.Id);
            if(!ranged)yield return MeleeContact(unit.Id,targetId);
            bool infected=profile?.Kind==SpiritKind.Putrid&&SpiritTargetPoisoned(targetId);
            if(profile?.Kind==SpiritKind.Slaad)SlaadHit(unit,targetId);
            bool critical=value==20||attackDistance<=5&&((other!=null&&other.Helpless)||(targetId==0&&(combat.PlayerHelpless))||(targetId==-1&&combat.MonsterHelpless));
            int damage;string damageName;long[] packet;
            if(natural!=null)
            {
                var beastDamage=CreateBeastDamagePacket(natural);string details;
                var sides=new System.Collections.Generic.List<int>();var rolls=new System.Collections.Generic.List<int[]>();
                damage=beastDamage.Roll(out details,critical,(side,values,total)=>{sides.Add(side);rolls.Add(values);});
                for(int i=0;i<sides.Count;i++)yield return PresentRoll(sides[i],rolls[i],natural.Chinese+natural.AttackName+"："+details);
                packet=beastDamage.LastRawTypedDamage;damageName=natural.DamageType+(natural.ExtraCount>0?"及毒素":"");
            }
            else
            {
                int sides=Animated(unit)!=null?Animated(unit).Rules.Sides:IsSteed(unit)?8:strike?.Sides??SpiritRulesFor(unit).StrikeSides;int count=Animated(unit)!=null?Animated(unit).Rules.Dice:IsSteed(unit)?1:SpiritRulesFor(unit).StrikeDice;int[] rolls=new int[count*(critical?2:1)];damage=SummonDamageBonus(unit);int type=strike?.Type??SummonDamageType(unit);damageName=DamageTypes.Names[type];
                for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,sides+1);damage+=rolls[i];}
                yield return PresentRoll(sides,rolls,(Animated(unit)!=null?"活化猛击":IsSteed(unit)?"异界猛击":strike?.Attack??SpiritRulesFor(unit).StrikeName)+(critical?"暴击":"")+"：骰值 + "+SummonDamageBonus(unit)+" = "+damage+" "+damageName);
                packet=new long[13];packet[type]=System.Math.Max(0,damage);
                if(webBolt){
                    turnConditions.AddUntilStart(unit.Id,targetId,TurnBoundConditions.WebSlow,worldRounds);
                    SyncTimedBuffs();
                    history.Insert(0,target+(MovementFreedom(targetId)?"以行动自如避免蛛网减速。":"被蛛网弹击中，速度为0，至蜘蛛下回合开始。"));
                }else if(profile?.Insect==true){
                    var poison=new int[critical?2:1];
                    for(int i=0;i<poison.Length;i++){poison[i]=Random.Range(1,5);packet[9]+=poison[i];}
                    damageName+="及毒素";
                    yield return PresentRoll(4,poison,"毒刺 · "+poison.Length+"d4 = "+packet[9]+" 毒素");
                }
            }
            yield return AddCrusaderMantleDamage(unit.Id,critical,packet);
            if(targetId==0){var retaliation=CaptureHitRetaliation(unit.Id,!ranged,targetAt.HasValue?(int?)SummonGeometry.Distance(new CreatureCover.Body(unit.X,unit.Y,unit.Spaces),targetAt.Value):null);var resolved=combat.ResolveIncomingPacket(true,packet);damage=PacketAmount(resolved);combat.ApplyPlayerDamage(damage,critical,sourcePlayer:null,resolvedTypes:resolved,sourceActor:unit.Id);yield return ResolveHitRetaliation(unit.Id,retaliation);yield return MaintainConcentration(damage);}
            else if(targetId==-1){var resolved=combat.ResolveIncomingPacket(false,packet);damage=PacketAmount(resolved);combat.ApplyDamage(damage,sourcePlayer:null,resolvedTypes:resolved,sourceActor:unit.Id);}
            else {var resolved=(long[])other.PrepareIncomingDamage(packet).Clone();for(int i=0;i<resolved.Length;i++)if(other.ResistsType(i)||i==5&&other.Aquatic.Submerged)resolved[i]/=2;damage=PacketAmount(resolved);other.Damage(damage,resolvedTypes:resolved,critical:critical,prepared:true,sourceActor:unit.Id);}
            if(profile?.Undead==true&&LaughterAlive(targetId))UndeadSpiritHit(unit,profile,targetId,infected);
            if(profile?.Kind==SpiritKind.Yugoloth)yield return YugolothStep(unit);
            if(profile?.Kind==SpiritKind.Defender&&unit.Alive)yield return DefenderWard(unit,cell,spaces,targetAt);
            if(natural!=null&&natural.CanKnockProne(EnsnareSize(targetId))){if(targetId==0&&combat.PlayerHp>0)combat.PlayerProne=true;else if(targetId==-1&&combat.Hp>0)combat.MonsterProne=true;else if(other!=null&&other.Alive)other.Prone=true;}
            history.Insert(0,unit.Name+"对"+target+"造成 "+damage+" "+damageName+"伤害。");yield return DrainObjectOverflows();RefreshBestialSpirit();CheckBattleOutcome();
        }finally{summonActing=previousBusy;}
    }
    IEnumerator CompletePlayerTurnWithSummons()
    {
        rolling=true;
        try{
            if(QuakeHere)yield return Tremor(true);
            bool checkedBlink=stoppedTime!=null&&blinkUntil>worldRounds;
            if(checkedBlink)yield return BlinkAtTurnEnd();
            if(TakeStoppedTurn()){yield return StartStoppedTurn();rolling=false;yield break;}
            EndSteedFearsAtPlayerTurnEnd();
            if(snow!=null&&snow.Unit.TurnActive){
                var copy=snow.Unit;
                if(copy.Orders.Kind!=SummonCommandKind.AssistCombat)copy.Dodge();
                yield return FinishSummonPassiveEffects(copy);
                copy.EndTurn();
            }
            if(ControlledSteed&&steed.TurnActive){
                yield return FinishSummonPassiveEffects(steed);
            }
            EndPhantomRideTurn(0);
            if(!checkedBlink&&blinkUntil>worldRounds)yield return BlinkAtTurnEnd();
            foreach(var horse in map.Summons)if(horse.IsPhantom&&horse.Alive&&map.SceneOf(horse.Id)>=0){
                StartTerrainTurn(horse.Id,true);
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                if(horse.Alive)yield return FinishSummonPassiveEffects(horse);
                if(horse.Alive)ApplySharedTurnEnd(horse.Id);
            }
            int continuing=steed!=null&&steed.TurnActive&&!ControlledSteed?steed.Id:0;
            var followers=new System.Collections.Generic.List<SummonedUnit>();
            foreach(var follower in map.Summons){if(SnowUnit(follower)||follower.IsPhantom||map.SceneOf(follower.Id)<0)continue;if(follower==steed&&ControlledSteed&&!follower.Banished){follower.EndTurn();continue;}followers.Add(follower);}
            web.ExpireMissingSummonOwners(id=>FindSummon(id)!=null);SyncTimedBuffs();summonTurns.Begin(followers,combat.Round,combat.Aftermath,continuing);
            while(summonTurns.Active&&!combat.Aftermath&&!combat.BattleFinished){
                var unit=summonTurns.Current;if(PendingTerrainCount>0)yield return DrainGreaseEntries();summonEndRequested=false;
                var commanded=new CommandResolution();if(!OccupiedSoul(unit.Id))yield return FollowCommand(unit.Id,commanded);
                if(UncontrolledForm(unit.Id)&&!OccupiedSoul(unit.Id)&&!commanded.Consumed&&!unit.Helpless){yield return DefendExchange(unit);summonEndRequested=true;}
                else if(OccupiedSoul(unit.Id)||NeutralUnit(unit.Id)||commanded.Consumed||unit.FeignDeath&&!MovementFreedom(unit.Id)||unit.Helpless)summonEndRequested=true;
                else if(runeBeasts.TryGetValue(unit.Id,out var guardian)){yield return ActRuneBeast(unit,guardian);summonEndRequested=true;}
                else if(unit.FeignDeath){panel="summons";while(!summonEndRequested&&unit.Alive&&!combat.Aftermath&&!combat.BattleFinished)yield return null;}
                else if(unit.Orders.Kind!=SummonCommandKind.AssistCombat){unit.Dodge();history.Insert(0,unit.Name+"本回合闪避并尝试避险。");Vector2Int retreat;if(map.ChooseSummonRetreat(unit.Id,out retreat))yield return MoveSpiritWithReactions(unit,retreat);summonEndRequested=true;}
                else {panel="summons";while(!summonEndRequested&&unit.Alive&&!combat.Aftermath&&!combat.BattleFinished)yield return null;}
                if(unit.Alive)yield return FinishSummonPassiveEffects(unit);
                EndPhantomRideTurn(unit.Id);
                if(summonTurns.Current==unit)summonTurns.EndCurrent();else summonTurns.Reconcile();
            }
        }finally{summonTurns.Cancel();panel="";summonActing=false;}
        RefreshBestialSpirit();
        if(!combat.Aftermath&&!combat.BattleFinished)yield return Counterattack();else rolling=false;
    }
}
