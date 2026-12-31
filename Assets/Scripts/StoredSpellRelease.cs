using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    IEnumerator ReleaseStoredSpell(int id,string name,int caster,int slot,bool personal,bool focus)
    {
        var def=DirectSpell.Find(name);
        if(def==null||!LaughterAlive(id))yield break;
        if(focus&&personal){
            EndConcentration("触发术开始新的专注");
            if(combat.ConditionIncapacitated(true)||combat.PlayerParalyzed||combat.PlayerHp<=0){
                history.Insert(0,"触发术 · 无法维持专注，储存法术立即结束。");yield break;
            }
        }
        bool self=id==0,primary=self||id==-1;
        history.Insert(0,(personal?"触发术":"守卫刻纹")+"释放"+def.Chinese+"。");
        dispelLevels[(name,id)]=slot;
        switch(name){
            case "Summon Beast":ReleaseRuneBeast(id,caster,slot);break;
            case "Cure Wounds":{
                var rolls=Enumerable.Range(0,slot*2).Select(i=>Random.Range(1,9)).ToArray();
                int n=Math.Max(0,rolls.Sum()+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]));
                yield return PresentRoll(8,rolls,"疗伤术 · "+n);
                int healed=self?combat.HealPlayer(n):id==-1?combat.HealMonster(n):id==BattleMap.RescueId?rescueCarrier.Heal(n):FindSummon(id)?.Heal(n)??0;
                history.Insert(0,TransitActorName(id)+"恢复"+healed+"点生命。");break;
            }
            case "Water Breathing":
                if(primary)waterBreathingExpires[self?0:1]=worldRounds+14400;
                else if(FindSummon(id) is SummonedUnit unit)unit.WaterBreathingExpires=worldRounds+14400;
                break;
            case "Water Walk":waterWalk.Begin(new[]{id},worldRounds);break;
            case "Freedom of Movement":freedomMovement.Begin(new[]{id},slot,worldRounds);break;
            case "Mirror Image":mirrorImage.Cast(worldRounds);break;
            case "See Invisibility":senses.SeeInvisible(worldRounds);break;
            case "Haste":ApplyHaste(0);break;
            case "Invisibility":case "Greater Invisibility":case "Blur":case "Bless":case "Blade Ward":
                int duration=name=="Invisibility"?600:10;
                concentrationSpell=def.Chinese;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+duration;
                if(name=="Invisibility")senses.NormalInvisibility(true,worldRounds);
                if(name=="Greater Invisibility")senses.GreaterInvisible(true,worldRounds);
                if(name=="Blur")senses.Blur(worldRounds);
                if(name=="Bless")combat.PlayerBlessed=true;
                if(name=="Blade Ward")combat.PlayerBladeWard=true;
                break;
            default:
                if(storedBursts.Contains(name)){yield return ReleaseRuneBurst(def,id,caster,slot);break;}
                if(!primary){history.Insert(0,def.Chinese+"无法影响此类目标。");yield break;}
                switch(name){
                    case "Aid":ApplyAid(self,slot,false);break;
                    case "Mage Armor":ApplyMageArmor(self);SyncArmorEquipment();break;
                    case "Longstrider":timedBuffs.Longstrider(self,worldRounds);break;
                    case "Darkvision":vision.GrantDarkvision(self,worldRounds);break;
                    case "Death Ward":ApplyDeathWard(self);break;
                    case "Protection from Poison":ApplyPoisonProtection(self);break;
                    case "True Seeing":senses.TrueSeeing(self,worldRounds);break;
                    case "Barkskin":timedBuffs.Barkskin(self,worldRounds);break;
                    case "Jump":ApplyJumpSpell(self);break;
                }
                break;
        }
        if(personal&&focus)RecordNewFocus(def,true,slot);
        ObserveWaterBreathing();SyncTimedBuffs();RefreshConcentration();
    }
    static bool RuneBurstTouches(Vector2Int source,int size,Vector2Int dest,int spaces,int radius)
    {
        double x=source.x+(size-1)*.5,y=source.y+(size-1)*.5;
        double dx=Math.Max(0,Math.Max(dest.x-x,x-dest.x-spaces+1));
        double dy=Math.Max(0,Math.Max(dest.y-y,y-dest.y-spaces+1));
        return (dx*dx+dy*dy)*25<=radius*radius;
    }
    IEnumerator ReleaseRuneBurst(DirectSpell def,int id,int caster,int slot)
    {
        if(!map.MovementBody(id,out var source,out int size))yield break;
        var targets=new List<int>();
        foreach(int a in BreathActors())
            if(map.SameScene(id,a)&&map.MovementBody(a,out var pos,out int n)&&RuneBurstTouches(source,size,pos,n,def.BurstRadius)&&
                !WallBetween(source,size,pos,n))targets.Add(a);
        var failed=new HashSet<int>();
        foreach(int a in targets)yield return RollMappedAbilitySave(a,0,RouteSaveDc(caster),failed,def.Chinese,def.SaveAbility,source,size);
        int[] rolls=new int[def.DiceCount(classes.TotalLevel,slot)];
        for(int i=0;i<rolls.Length;i++)rolls[i]=Random.Range(1,def.Sides+1);
        int raw=rolls.Sum(),self=0;
        yield return PresentRoll(def.Sides,rolls,def.Chinese+" · "+raw);
        foreach(int a in targets){
            bool full=failed.Contains(a);
            int damage=ApplyMappedAreaDamage(a,0,full?raw:raw/2,DamageTypes.Index(def.DamageType),def.Chinese,full,creatureSource:false);
            if(a==0)self=damage;
        }
        yield return MaintainConcentration(self);
        RefreshBestialSpirit();CheckBattleOutcome();
    }
    sealed class RuneBeast
    {
        public int Target;public object Body;public long Until;
        public BestialSpiritRules Rules;
    }
    readonly Dictionary<int,RuneBeast> runeBeasts=new Dictionary<int,RuneBeast>();
    IEnumerable<Vector2Int> NearestCells(Vector2Int origin,int n,int size)
    {
        var cells=new List<Vector2Int>();
        for(int y=0;y<=map.Size-size;y++)for(int x=0;x<=map.Size-size;x++)cells.Add(new Vector2Int(x,y));
        return cells.OrderBy(p=>BattleMap.BodyDistance(origin,n,p,size));
    }
    void ReleaseRuneBeast(int id,int caster,int slot)
    {
        if(nextSummonId==int.MaxValue||!map.MovementBody(id,out var origin,out int size))return;
        var rules=new BestialSpiritRules(slot,classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]));
        var u=rules.CreateLandUnit(nextSummonId,"刻纹守卫");
        foreach(var cell in NearestCells(origin,size,1)){
            if(!map.AddSummon(u,cell))continue;
            nextSummonId++;ConfigureSummonHitDice(u.Id,"Summon Beast");
            runeBeasts[u.Id]=new RuneBeast{Target=id,Body=FriendsIdentity(id),Until=worldRounds+600,Rules=rules};
            u.ReceiveVerbalOrders(SummonCommand.AssistCombat,out _);
            ObserveGreaseMovement(u.Id,new Vector2Int(-100,-100),cell,0,u.Spaces,true);
            return;
        }
        history.Insert(0,"刻纹守卫无合法落点。");
    }
    void RefreshRuneBeasts()
    {
        if(runeBeasts.Count==0)return;
        foreach(int id in runeBeasts.Keys.ToArray())
            if(worldRounds>=runeBeasts[id].Until||FindSummon(id)==null){map.RemoveSummon(id);runeBeasts.Remove(id);}
    }
    IEnumerator ActRuneBeast(SummonedUnit u,RuneBeast beast)
    {
        int id=beast.Target;
        if(!map.SameScene(u.Id,id)||!LaughterAlive(id)||!ReferenceEquals(beast.Body,FriendsIdentity(id))||
            !map.MovementBody(id,out var dest,out int size)){u.Dodge();yield break;}
        int w=map.Size;
        Vector2Int Cell(int i)=>new Vector2Int(i%w,i/w);
        int Range(int i)=>BattleMap.BodyDistance(Cell(i),1,dest,size);
        var steps=FearRoute.Plan(w,u.Y*w+u.X,u.MovementRemaining,(a,b)=>map.CommandStepCost(u.Id,Cell(a),Cell(b)),
            i=>-Range(i),(a,b)=>0,i=>map.CommandCanEnd(u.Id,Cell(i)),i=>0);
        foreach(int step in steps){
            if(!u.Alive||!map.CanMoveSummon(u.Id,Cell(step)))break;
            yield return MoveSpiritWithReactions(u,Cell(step));
            if(Range(u.Y*w+u.X)<=5)break;
        }
        if(Range(u.Y*w+u.X)>5||WallBetween(new Vector2Int(u.X,u.Y),1,dest,size)){u.Dodge();yield break;}
        for(int a=0;a<beast.Rules.Attacks&&LaughterAlive(id)&&u.Attack();a++){
            int die=Random.Range(1,21);
            int ac=id==0?combat.PlayerArmorClass:id==-1?combat.MonsterArmorClass:FindSummon(id)?.Armor??10;
            bool hit=die==20||die!=1&&die+beast.Rules.AttackBonus>=ac;
            yield return PresentRoll(20,new[]{die},"刻纹守卫 · "+(hit?"命中":"未命中"));
            if(!hit)continue;
            var rolls=die==20?new[]{Random.Range(1,9),Random.Range(1,9)}:new[]{Random.Range(1,9)};
            int raw=rolls.Sum()+beast.Rules.FixedDamage;
            yield return PresentRoll(8,rolls,"撕裂 · "+raw);
            int damage=ApplyMappedAreaDamage(id,u.Id,raw,1,"刻纹守卫",spellDamage:false);
            if(id==0)yield return MaintainConcentration(damage);
            CheckBattleOutcome();
        }
    }
}
