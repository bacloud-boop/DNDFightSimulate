using System;
using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    int dragonElement,fiendElement,landType;
    int draftDragon,draftFiend,draftLand;
    int nextFiend,nextLand;
    int wholenessUses;
    Vector2 subclassScroll;

    bool SubclassActive(int job,int path,int level=3)
        =>!PlayerFormReplacesStatistics&&SubclassRules.Has(classes,job,path,level);
    int CriticalThreshold=>PlayerFormReplacesStatistics?20:SubclassRules.ChampionCritical(classes);
    bool ChampionSurvivor=>SubclassActive(0,1,18);
    bool SubclassSpell(int job,string name)=>SubclassRules.Prepared(classes,job,landType,name);
    bool LandPoisonImmune(int actor)=>actor==0&&SubclassActive(11,0,10);
    bool SubclassResistance(int type)=>
        SubclassActive(3,2,6)&&type==SubclassRules.DragonTypes[dragonElement]||
        SubclassActive(4,2,10)&&type==SubclassRules.FiendTypes[fiendElement]||
        SubclassActive(11,0,10)&&type==SubclassRules.LandTypes[landType];
    void ApplySubclassChoices()
    {
        ResetDevotion();
        hunterDefense=draftHunterDefense;ResetHunterTurns();
        dragonElement=draftDragon;
        fiendElement=nextFiend=draftFiend;
        landType=nextLand=draftLand;
        clericChannelsSpent=wholenessUses=0;preserveAllocation.Clear();
        SyncArmorEquipment();
    }
    void RenewSubclassUses(bool longRest)
    {
        clericChannelsSpent=longRest?0:Math.Max(0,clericChannelsSpent-1);
        paladinChannelsSpent=longRest?0:Math.Max(0,paladinChannelsSpent-1);
        hunterDefense=draftHunterDefense=nextHunterDefense;
        fiendElement=draftFiend=nextFiend;
        if(!longRest)return;
        landType=draftLand=nextLand;
        wholenessUses=0;nimbusUsed=false;
    }
    void ResetSubclassUses()
    {
        clericChannelsSpent=wholenessUses=0;preserveAllocation.Clear();
        ResetDevotion();ResetHunterTurns();
        nextFiend=fiendElement;nextLand=landType;
        draftFiend=fiendElement;draftLand=landType;draftDragon=dragonElement;
    }
    void DarkOnesBlessing(int? source)
    {
        if(!SubclassActive(4,2)||combat.PlayerDead||!source.HasValue)return;
        if(source!=0&&(!map.SameScene(0,-1)||map.DistanceFeet>10))return;
        int amount=Math.Max(1,classes[4]+AcidSplash.Modifier(EffectivePlayerAbility(5)));
        combat.GrantPlayerTemporaryHp(amount);
        history.Insert(0,"邪魔 · 黑暗赐福提供 "+amount+" 点临时生命，当前保留 "+combat.PlayerTemporaryHp+" 点。");
    }
    void ChampionRally()
    {
        if(!ChampionSurvivor||combat.Aftermath||combat.PlayerDead||combat.PlayerHp<1||
            combat.PlayerHp>combat.PlayerMaxHp/2||combat.Hp<=0)return;
        int amount=Math.Max(0,5+AcidSplash.Modifier(EffectivePlayerAbility(2)));
        int healed=combat.HealPlayer(amount);
        history.Insert(0,"勇士 · 英勇振奋，恢复 "+healed+" HP。");
    }
    int WholenessRemaining=>Math.Max(0,Math.Max(1,AcidSplash.Modifier(EffectivePlayerAbility(3)))-wholenessUses);
    bool CanUseWholeness=>SubclassActive(8,3,6)&&PlayerTurnAllowed&&combat.PlayerCanAct&&
        !rolling&&!spellTargeting&&!summonTurns.Active&&WholenessRemaining>0&&combat.BonusActionAvailable;
    IEnumerator UseWholeness()
    {
        if(!CanUseWholeness||!combat.TryUseBonusAction())yield break;
        int sides=SubclassRules.MartialDie(classes[8]),mod=AcidSplash.Modifier(EffectivePlayerAbility(3));
        wholenessUses++;rolling=true;panel="";
        try{
            int face=UnityEngine.Random.Range(1,sides+1);
            int amount=RollHealingAmount(0,Math.Max(1,face+mod),Math.Max(1,sides+mod));
            yield return PresentRoll(sides,new[]{face},"混元体 · 感知调整值 "+mod+"，治疗 "+amount);
            int actual=combat.HealPlayer(amount);
            history.Insert(0,"散打武者 · 混元体恢复 "+actual+" HP，剩余 "+WholenessRemaining+" 次。");
        }finally{rolling=false;}
    }
    int ChooseResistance(string title,int[] types,int index)
    {
        GUILayout.Label(title,small);
        return GUILayout.SelectionGrid(index,Array.ConvertAll(types,i=>DamageTypes.Names[i]),3,new GUIStyle(button){fontSize=16,fixedHeight=32});
    }
    void DrawSubclassOptions(int job,int path,int level)
    {
        if(job==2&&path==3&&level>=7)draftHunterDefense=ChooseHunterDefense(draftHunterDefense);
        if(job==3&&path==2&&level>=6)draftDragon=ChooseResistance("元素亲和 · 选择抗性",SubclassRules.DragonTypes,draftDragon);
        if(job==4&&path==2&&level>=10)draftFiend=ChooseResistance("邪魔韧性 · 选择抗性",SubclassRules.FiendTypes,draftFiend);
        if(job==11&&path==0){
            GUILayout.Label("结社地域 · 长休后可以更换",small);
            draftLand=GUILayout.SelectionGrid(draftLand,SubclassRules.LandNames,4,new GUIStyle(button){fontSize=16,fixedHeight=32});
        }
        DrawSubclassFeatures(job,path,level,true);
    }
    void DrawSubclassRest()
    {
        if(SubclassRules.Has(classes,2,3,7))nextHunterDefense=ChooseHunterDefense(nextHunterDefense);
        if(SubclassRules.Has(classes,4,2,10))nextFiend=ChooseResistance("邪魔韧性 · 本次短休或长休完成时更换",SubclassRules.FiendTypes,nextFiend);
        if(SubclassRules.Has(classes,11,0)){
            GUILayout.Label("大地结社 · 本次长休完成时更换",small);
            nextLand=GUILayout.SelectionGrid(nextLand,SubclassRules.LandNames,4,new GUIStyle(button){fontSize=16,fixedHeight=32});
        }
    }
    void DrawSubclassFeatures(int job,int path,int level,bool draft)
    {
        bool any=false;
        void Show(int minimum,string text)
        {
            any=true;
            GUILayout.Label((level>=minimum?"已解锁 · ":"需 "+minimum+" 级 · ")+text,small);
        }
        if(job==0&&path==1){
            Show(3,"强化重击 · 武器攻击19或20暴击。力量（运动）检定具有优势。");
            Show(15,"卓越重击 · 武器攻击18至20暴击。");
            Show(18,"幸存者 · 死亡豁免有优势，18至20恢复1 HP。回合开始时若负伤过半但仍有生命，恢复5＋体质调整值。");
        }
        if(job==1&&path==2){
            Show(3,"强效戏法 · 造成伤害的戏法失手或被豁免时仍造成半伤，且不会附加命中效果。");
            Show(6,"法术塑形 · 已支持的塑能范围法术可保护至多1＋环阶名可见的其他生物。");
            Show(10,"强效塑能 · 法师塑能法术的一次伤害掷骰可加智力调整值。");
        }
        if(job==2&&path==3){
            Show(3,"猎人学识 · 查看猎人印记目标的伤害免疫、抗性与易伤。");
            Show(3,"巨像屠夫 · 使用武器命中受伤目标时额外造成1d8同类伤害，每个回合限一次。");
            Show(7,(draft?draftHunterDefense:hunterDefense)==0?"逃离围攻 · 对你的借机攻击具有劣势。":"多重攻击防御 · 被命中后，该生物本回合再次攻击你时具有劣势。");
        }
        if(job==3&&path==2){
            Show(3,"龙族韧性 · 每级术士增加1 HP。未穿甲时可用10＋敏捷调整值＋魅力调整值作为基础AC。");
            Show(6,"元素亲和 · "+DamageTypes.Names[SubclassRules.DragonTypes[draft?draftDragon:dragonElement]]+"抗性，同类法术的一次伤害掷骰可加魅力调整值。");
        }
        if(job==4&&path==2)Show(3,"黑暗赐福 · 击倒敌人或其他生物击倒你10尺内的敌人时，获得契术师等级＋魅力调整值的临时生命，至少1点。");
        if(job==4&&path==2)Show(10,"邪魔韧性 · "+DamageTypes.Names[SubclassRules.FiendTypes[draft?draftFiend:fiendElement]]+"抗性。");
        if(job==5&&path==2)Show(3,"额外熟练 · 在技能配置中选择三项技能。");
        if(job==6&&path==0){
            Show(3,"生命门徒 · 施法当回合的法术治疗额外恢复2＋环阶。维持生命可消耗引导神力治疗多名目标。");
            Show(6,"神佑医者 · 施法治疗其他生物时，自身恢复2＋环阶，每次施法至多一次。");
            Show(17,"至高治疗 · 已接入的治疗法术取治疗骰最大值。");
        }
        if(job==8&&path==3)Show(6,"混元体 · 附赠动作治疗自身1颗武艺骰＋感知调整值，至少1 HP。长休恢复次数。");
        if(job==9&&path==0){
            Show(3,"神圣武器 · 消耗1次圣武士引导神力，为近战武器命中加魅力调整值（最低1），命中可改光耀。发出20尺明亮和额外20尺微光。");
            Show(7,"奉献灵光 · 你和"+(level>=18?30:10)+"尺内盟友免疫魅惑，失能时暂停。");
            Show(15,"守护斩 · 施放神圣斩后，灵光内自身和盟友获得半掩护至下回合开始。");
            Show(20,"神圣光轮 · 附赠动作开启10分钟阳光，邪魔与亡灵迫使你进行的豁免具有优势。敌人在灵光中开始回合时受魅力调整值＋熟练加值的光耀伤害。");
        }
        if(job==11&&path==0)Show(10,"自然守护 · 免疫中毒状态，获得"+DamageTypes.Names[SubclassRules.LandTypes[draft?draftLand:landType]]+"抗性。");
        foreach(var row in SubclassRules.Grants)if(row.Matches(job,path,draft?draftLand:landType)){
            var names=Array.ConvertAll(row.Names,name=>SpellInfo(name)?.chineseName??name);
            Show(row.Level,"常备法术 · "+string.Join("、",names));
        }
        if(!any)GUILayout.Label("本子职业当前仅保存选择。",small);
    }
    void DrawSubclassPanel()
    {
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,630));
        subclassScroll=GUILayout.BeginScrollView(subclassScroll);
        GUILayout.Label("子职业能力",heading);
        GUILayout.Label("按各职业等级解锁，仅列出已接入的效果。常备法术沿用法术面板的施放限制。",small);
        if(PlayerFormReplacesStatistics)GUILayout.Label("当前形态替换角色数据，职业能力暂停。",small);
        for(int job=0;job<PlayerClasses.Names.Length;job++){
            int path=classes.Subclass(job);
            if(path<0)continue;
            GUILayout.Space(10);
            GUILayout.Label(PlayerClasses.Names[job]+" "+classes[job]+"级 · "+Subclasses2024.Names[job][path],label);
            DrawSubclassFeatures(job,path,classes[job],false);
            if(job==1&&path==2&&classes[job]>=10)useEmpowerment=GUILayout.Toggle(useEmpowerment,"强效塑能 · 自动应用正加值",label);
            if(job==3&&path==2&&classes[job]>=6)useAffinity=GUILayout.Toggle(useAffinity,"元素亲和 · 自动应用正加值",label);
            if(job==2&&path==3)DrawHunterActions();
            if(job==6&&path==0)DrawPreserveLife();
            if(job==9&&path==0)DrawDevotionActions();
            if(job==8&&path==3&&classes[job]>=6){
                bool previous=GUI.enabled;GUI.enabled=previous&&CanUseWholeness;
                if(GUILayout.Button("混元体 · 1d"+SubclassRules.MartialDie(classes[8])+" · 剩余 "+WholenessRemaining,button))StartCoroutine(UseWholeness());
                GUI.enabled=previous;
            }
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
