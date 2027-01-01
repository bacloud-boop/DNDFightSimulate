using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string WishName="Wish";
    enum WishMode { Copy, Object, Health, Resistance, Immunity, Feat, Redo }
    static readonly string[] wishModes={"复制法术","创造物件","即时康复","永久抗性","八小时法术免疫","更换专长","重掷"};
    sealed class WishPlan
    {
        public WishMode Mode;
        public List<int> Actors;
        public CraftPlan Craft;
        public int Type;
        public string Immunity;
        public SpeciesProfile Feat;
    }
    readonly Dictionary<int,HashSet<int>> wishResistance=new Dictionary<int,HashSet<int>>();
    readonly Dictionary<int,Dictionary<string,long>> wishImmunity=new Dictionary<int,Dictionary<string,long>>();
    readonly HashSet<int> wishTargets=new HashSet<int>();
    WishMode wishMode;
    int wishType;
    string wishSearch="",wishWard="Fireball",wishPrice="1";
    bool wishRevival;
    string wishCopy="";
    bool wishCasting,wishLost,wishStress;
    long wishWeakUntil;
    Func<IEnumerator> instantMinute;
    SpeciesProfile beforeWishFeat,wishFeatOwner;
    int[] wishTraining={0,1,2};
    bool WishWeak=>worldRounds<wishWeakUntil;
    bool WishCopy(string name)=>wishCopy!=""&&name==wishCopy;
    void ResetWish()
    {
        if(wishFeatOwner!=null&&ReferenceEquals(wishFeatOwner,playerSpecies)&&beforeWishFeat!=null){
            playerSpecies.OriginFeat=beforeWishFeat.OriginFeat;playerSpecies.SkilledChoices=beforeWishFeat.SkilledChoices;
            ApplySpeciesHp(true,false);
        }
        beforeWishFeat=wishFeatOwner=null;wishTargets.Clear();wishResistance.Clear();wishImmunity.Clear();
        wishCopy="";wishRevival=false;wishWeakUntil=0;wishLost=wishStress=wishCasting=false;instantMinute=null;
        wishRolls.Clear();selectedReplay=null;wishPrompt=false;
        wishMode=WishMode.Copy;wishSearch="";
    }
    // All catalog prices are copper pieces. The project has no wallet.
    static readonly int[] armorPrices={0,500,1000,4500,1000,5000,5000,40000,75000,3000,7500,20000,150000};
    static readonly Dictionary<string,int> weaponPrices=new Dictionary<string,int>{
        {"长剑",1500},{"短剑",1000},{"匕首",200},{"刺剑",2500},{"弯刀",2500},{"鞭",200},{"短棒",10},
        {"巨棒",20},{"手斧",500},{"标枪",50},{"轻锤",200},{"硬头锤",500},{"长棍",20},{"镰刀",100},{"矛",100},
        {"战斧",1000},{"链枷",1000},{"长柄刀",2000},{"巨斧",3000},{"巨剑",5000},{"戟",2000},{"骑枪",1000},
        {"巨锤",1000},{"钉头锤",1500},{"长矛",500},{"三叉戟",500},{"战镐",500},{"战锤",1500},{"长弓",5000},
        {"飞镖",5},{"轻弩",2500},{"短弓",2500},{"投石索",10},{"吹箭筒",1000},{"手弩",7500},{"重弩",5000},
        {"火铳",50000},{"手铳",25000}
    };
    int WishCopper(CraftPlan p)
    {
        if(p.Kind==EquipmentObjectKind.Weapon)return weaponPrices.TryGetValue(p.Form,out int copper)?copper:-1;
        if(p.Kind==EquipmentObjectKind.Armor)return armorPrices[p.Index];
        if(p.Kind==EquipmentObjectKind.Shield)return 1000;
        return int.TryParse(wishPrice,out int gold)&&gold>=0&&gold<=25000?gold*100:-1;
    }
    bool WishResists(int id,int type)=>wishResistance.TryGetValue(id,out var types)&&types.Contains(type);
    bool WishImmune(int id,string name)=>!string.IsNullOrEmpty(name)&&wishImmunity.TryGetValue(id,out var entries)&&
        entries.TryGetValue(name,out long until)&&until>worldRounds;

    bool WishSees(int id)=>map.SameScene(0,id)&&BanishLiving(id)&&(id==0?CanSeeOwnBody():id==-1?PlayerSeesMonster:ConjuredTargetVisible(true,id));
    SpeciesProfile WishFeat()
    {
        var p=playerSpecies.Copy();
        p.OriginFeat=p.OriginFeat==7?9:7;p.SkilledChoices=(int[])wishTraining.Clone();
        return p;
    }
    WishPlan PickWish()
    {
        var p=new WishPlan{Mode=wishMode,Actors=new List<int>(wishTargets),Type=wishType,Immunity=wishWard};
        if(p.Mode==WishMode.Health&&!p.Actors.Contains(0))p.Actors.Add(0);
        if(p.Mode==WishMode.Object){
            p.Craft=PlanProduct(WishName,9);p.Craft.Wish=true;p.Craft.Copper=WishCopper(p.Craft);
        }
        if(p.Mode==WishMode.Feat)p.Feat=WishFeat();
        return p;
    }
    string WishError(WishPlan p)
    {
        if(wishLost)return "本次训练已失去使用祈愿术的资格。";
        if(p.Mode==WishMode.Copy)return "请从下方选择要复制的法术，再确认目标与效果。";
        if(worldRounds>long.MaxValue-8*14400)return "世界时间超出范围。";
        if(p.Mode==WishMode.Object)return ProductError(p.Craft);
        if(p.Mode==WishMode.Feat){
            if(playerSpecies.Kind!=Species2024.Human||playerSpecies.OriginFeat!=7&&playerSpecies.OriginFeat!=9)
                return "目前可更换人类赠予的熟习或健壮专长。";
            if(!p.Feat.Valid())return "请选择三种不同且合法的熟练。";
            if(p.Feat.OriginFeat==7)foreach(int skill in p.Feat.SkilledChoices)if(EffectivePlayerSkillTier(skill)>0)return "已有熟练不能重复选择。";
            if(p.Feat.OriginFeat==9)foreach(int skill in playerSpecies.SkilledChoices)
                if(playerExpertiseChoices.Contains(skill)&&playerSkillTiers[skill]==0)return "原专长提供的熟练是现有专精的先决条件。";
            return "";
        }
        if(p.Mode==WishMode.Redo)return WishReplayError();
        if(p.Actors.Count<1||p.Actors.Count>(p.Mode==WishMode.Health?21:10))return "请选择限定数量内的目标。";
        foreach(int id in p.Actors)if(!(p.Mode==WishMode.Health&&id==0)&&!WishSees(id))return "目标必须存活且可见。";
        if(p.Mode==WishMode.Resistance&&(p.Type<0||p.Type>=DamageTypes.Names.Length))return "请选择伤害类型。";
        if(p.Mode==WishMode.Immunity&&DirectSpell.Find(p.Immunity)==null&&p.Immunity!="Acid Splash"&&!ReactionSpells.Contains(p.Immunity))return "请选择法术。";
        return "";
    }
    static bool CopySupported(DirectSpell s)
    {
        if(s==null||s.Level>8||RevivalRules.Supported(s.Name)||ReactionSpells.Contains(s.Name))return false;
        switch(s.Name){
            case "Lightning Arrow":case "Ensnaring Strike":
            case "Hail of Thorns":case "Searing Smite":case "Divine Smite":case "Thunderous Smite":case "Wrathful Smite":
            case "Shining Smite":case "Blinding Smite":case "Staggering Smite":case "Banishing Smite":return false;
        }
        return true;
    }
    void DrawWish()
    {
        if(wishLost){GUILayout.Label("已失去祈愿术，重置训练场后恢复。",label);return;}
        var chosen=(WishMode)GUILayout.SelectionGrid((int)wishMode,wishModes,2,button);
        if(chosen!=wishMode){wishTargets.Clear();wishMode=chosen;wishSearch="";}
        if(wishMode!=WishMode.Copy)GUILayout.Label("特殊愿望会使力量变为3，持续2d4天。长休前再施法每环受1d10死灵伤害，另有33%概率失去祈愿术。",small);
        if(wishMode==WishMode.Object){
            DrawProductDesign();var p=PlanProduct(WishName,9);
            if(p.Kind==EquipmentObjectKind.Generic){GUILayout.Label("估价（金币，0～25000）",small);wishPrice=IntegerField(wishPrice,false);}
            else GUILayout.Label("目录价 "+WishCopper(p)+" 铜币",small);
            DrawGridInput(craftPoint,"地面空位");return;
        }
        if(wishMode==WishMode.Feat){
            GUILayout.Label("人类起源专长 · "+SpeciesProfile.OriginFeats[playerSpecies.OriginFeat]+" → "+SpeciesProfile.OriginFeats[WishFeat().OriginFeat],small);
            if(playerSpecies.OriginFeat==9)for(int i=0;i<3;i++){
                GUILayout.Label("第"+(i+1)+"项 · "+SkillCreationRules.Name(wishTraining[i]),small);
                wishTraining[i]=GUILayout.SelectionGrid(wishTraining[i],Array.ConvertAll(SkillCreationRules.Range(0,55),id=>SkillCreationRules.Name(id)),3,button);
            }
            return;
        }
        if(wishMode==WishMode.Redo){DrawWishReplay();return;}
        if(wishMode!=WishMode.Copy){
            GUILayout.Label(wishMode==WishMode.Health?"自己和至多20名可见生物":"至多10名可见生物",small);
            foreach(int id in BreathActors())if((wishMode!=WishMode.Health||id!=0)&&WishSees(id)){
                if(GUILayout.Toggle(wishTargets.Contains(id),TransitActorName(id),label))wishTargets.Add(id);else wishTargets.Remove(id);
            }
        }
        if(wishMode==WishMode.Resistance)wishType=GUILayout.SelectionGrid(wishType,DamageTypes.Names,3,button);
        if(wishMode!=WishMode.Immunity&&wishMode!=WishMode.Copy)return;
        GUILayout.Label(wishMode==WishMode.Copy?"搜索可复制的法术 · 使用祈愿术的动作和施法属性":"搜索免疫法术 · 当前 "+wishWard,small);
        wishSearch=GUILayout.TextField(wishSearch,fieldStyle);
        if(wishMode==WishMode.Copy&&combat.Aftermath&&GUILayout.Button("战后复活法术 · 进入遗体选择",button)){
            panel="aftermath";selectedSpellName="";return;
        }
        foreach(var s in DirectSpell.Available){
            if(wishMode==WishMode.Copy&&!CopySupported(s)||(s.Name+s.Chinese).IndexOf(wishSearch,StringComparison.OrdinalIgnoreCase)<0)continue;
            if(!GUILayout.Button((wishMode==WishMode.Immunity&&wishWard==s.Name?"✓ ":"")+s.Chinese+" · "+s.Level+"环",button))continue;
            if(wishMode==WishMode.Immunity)wishWard=s.Name;
            else{
                selectedSpellName=wishCopy=s.Name;directSlotLevel=Math.Max(1,s.Level);directTargetPlayer=s.Healing||s.Range==0;
                directBothTargets=false;directSpellScroll=Vector2.zero;
            }
        }
        if(wishMode==WishMode.Immunity)foreach(string reaction in ReactionSpells){
            if(reaction=="Shield")continue;
            string title=SpellInfo(reaction)?.chineseName??reaction;
            if((title+reaction).IndexOf(wishSearch,StringComparison.OrdinalIgnoreCase)>=0&&GUILayout.Button(title,button))wishWard=reaction;
        }
        if(("酸液飞溅 Acid Splash").IndexOf(wishSearch,StringComparison.OrdinalIgnoreCase)>=0&&GUILayout.Button("酸液飞溅 · 戏法",button)){
            if(wishMode==WishMode.Immunity)wishWard="Acid Splash";
            else{selectedSpellName=wishCopy="Acid Splash";castingClass=directCastingClass;}
        }
    }
    void WishHealth(int id)
    {
        if(id==0)wishWeakUntil=0;
        foreach(RestorationChoice choice in Enum.GetValues(typeof(RestorationChoice)))ApplyGreaterRestoration(id,choice,true);
        var breath=id==0?playerBreathing:id==-1?monsterBreathing:id==BattleMap.RescueId?rescueCarrier.Breathing:FindSummon(id)?.Breathing;
        for(int i=0;i<5;i++)if(breath?.ReduceExhaustion()!=true)break;
        int healed=id==0?combat.HealPlayer(int.MaxValue):id==-1?combat.HealMonster(int.MaxValue):
            id==BattleMap.RescueId?rescueCarrier.Heal(int.MaxValue):FindSummon(id)?.Heal(int.MaxValue)??0;
        history.Insert(0,"祈愿术 · "+TransitActorName(id)+"恢复 "+healed+" HP 并解除高等复原术所列效果。");
    }
    IEnumerator GrantWish(WishPlan p)
    {
        string error=WishError(p);if(error!=""){history.Insert(0,error);yield break;}
        if(p.Mode==WishMode.Object)yield return FinishProduct(p.Craft);
        else if(p.Mode==WishMode.Feat){
            if(!ReferenceEquals(wishFeatOwner,playerSpecies)){wishFeatOwner=playerSpecies;beforeWishFeat=playerSpecies.Copy();}
            playerSpecies.OriginFeat=p.Feat.OriginFeat;playerSpecies.SkilledChoices=p.Feat.SkilledChoices;ApplySpeciesHp(true,false);
            history.Insert(0,"祈愿术 · 获得"+SpeciesProfile.OriginFeats[p.Feat.OriginFeat]+"。");
        }else if(p.Mode==WishMode.Redo)yield return ReplayWish();
        else foreach(int actor in p.Actors){
            if(ExcludedTarget(actor))continue;
            if(p.Mode==WishMode.Health)WishHealth(actor);
            if(p.Mode==WishMode.Resistance){
                if(!wishResistance.TryGetValue(actor,out var types))wishResistance[actor]=types=new HashSet<int>();
                types.Add(p.Type);history.Insert(0,"祈愿术 · "+TransitActorName(actor)+"获得永久"+DamageTypes.Names[p.Type]+"抗性。");
            }
            if(p.Mode==WishMode.Immunity){
                if(!wishImmunity.TryGetValue(actor,out var spells))wishImmunity[actor]=spells=new Dictionary<string,long>();
                spells[p.Immunity]=worldRounds+4800;SyncEntangleActors();history.Insert(0,"祈愿术 · "+TransitActorName(actor)+"免疫 "+p.Immunity+" 八小时。");
            }
        }
        int a=UnityEngine.Random.Range(1,5),b=UnityEngine.Random.Range(1,5),roll=UnityEngine.Random.Range(1,101);
        wishStress=true;wishWeakUntil=Math.Max(wishWeakUntil,worldRounds+(a+b)*14400L);wishLost|=roll<=33;
        yield return PresentRoll(4,new[]{a,b},"祈愿术 · 力量降为3，持续 "+(a+b)+" 天");
        history.Insert(0,"祈愿术 · d100="+roll+(wishLost?"，本次训练无法再使用祈愿术。":"，仍可施放。"));
        SyncTimedBuffs();
    }
    IEnumerator WishBacklash(int level,SpellInterruption result)
    {
        if(!wishStress||level<1)yield break;
        int total=0;var diceRolls=new int[level];
        for(int i=0;i<level;i++){diceRolls[i]=UnityEngine.Random.Range(1,11);total+=diceRolls[i];}
        yield return PresentRoll(10,diceRolls,"祈愿术反噬 · "+total+" 死灵伤害");
        combat.ApplyPlayerDamage(total,sourcePlayer:null,resolvedTypes:SingleSpellPacket(total,8),sourceActor:0,unavoidable:true);
        yield return MaintainConcentration(total);
        if(combat.PlayerHp==0||combat.PlayerDead){result.Cancelled=true;CheckBattleOutcome();}
    }
    IEnumerator RestWishDay()
    {
        if(!combat.Aftermath||!PlayerTurnAllowed||rolling||wishWeakUntil<=worldRounds)yield break;
        long start=worldRounds;panel="";
        yield return AdvanceAftermathRounds(14400);
        if(aftermathAdvanceCompleted&&worldRounds>=start+14400&&!combat.PlayerDead){
            wishWeakUntil=Math.Max(worldRounds,wishWeakUntil-14400);wishStress=false;
            history.Insert(0,"祈愿术 · 休养一天，额外缩短一天恢复期。");
        }
    }
    void DrawWishStatus()
    {
        if(wishStress||wishWeakUntil>worldRounds||wishLost)
            GUILayout.Label("祈愿术"+(wishStress?" · 施法反噬至长休":"")+(wishWeakUntil>worldRounds?" · 力量3剩余"+(wishWeakUntil-worldRounds)+"轮":"")+(wishLost?" · 已失去使用资格":""),small);
        if(combat.Aftermath&&PlayerTurnAllowed&&wishWeakUntil>worldRounds&&!rolling&&GUILayout.Button("休养一天 · 推进24小时",button))StartCoroutine(RestWishDay());
    }
}
