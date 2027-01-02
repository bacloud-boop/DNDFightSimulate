using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool spellTargeting,spellCenterChosen;
    int castingClass=1;
    Vector2Int spellCenter;
    bool LandAcid=>SubclassSpell(11,"Acid Splash")&&!WishCopy("Acid Splash");
    bool CanCastAcid => LandAcid || classes[1]>=1 || classes[3]>=1 || PlayerSpeciesSpell("Acid Splash")!=null;
    bool AcidCastingSourceValid=>castingClass==11?LandAcid:castingClass==SpeciesSpellRules.Caster?PlayerSpeciesSpell("Acid Splash")!=null:(castingClass==1||castingClass==3)&&classes[castingClass]>0;
    void DrawAcidSpellPanel()
    {
        const float x=350;
        Surface(new Rect(x,110,480,745),paperTexture);
        if(Btn(new Rect(x+370,125,90,46),"返回")){selectedSpellName="";return;}
        GUI.Label(new Rect(x+20,180,440,40),"法术 · 戏法",heading);
        if(classes[1]>=1||classes[2]>=1) {
            GUI.Label(new Rect(x+20,565,440,40),"一环功能性法术 · 法术位暂不扣除",label);
            bool enabled=GUI.enabled;GUI.enabled=enabled&&!combat.BattleStarted;
            if(GUI.Button(new Rect(x+20,615,440,55),new GUIContent(alarmLearned?"警报术 · 已学习（不可战斗施放）":"学习警报术（游侠 / 法师）",AlarmSpell.Summary),button))alarmLearned=true;
            GUI.enabled=enabled;
        }
        if(!CanCastAcid){GUI.Label(new Rect(x+20,235,440,90),"法师、术士、热带大地结社或选中此戏法的高等精灵可使用酸液飞溅。",label);return;}
        if(!AcidCastingSourceValid)castingClass=classes[1]>=1?1:classes[3]>=1?3:LandAcid?11:SpeciesSpellRules.Caster;
        if(Btn(new Rect(x+20,235,135,48),(castingClass==1?"✓ ":"")+"法师 · 智力",classes[1]>=1))castingClass=1;
        if(Btn(new Rect(x+165,235,135,48),(castingClass==3?"✓ ":"")+"术士 · 魅力",classes[3]>=1))castingClass=3;
        if(Btn(new Rect(x+310,235,135,48),(castingClass==SpeciesSpellRules.Caster?"✓ ":"")+"血统法术",!WishCopy("Acid Splash")&&PlayerSpeciesSpell("Acid Splash")!=null))castingClass=SpeciesSpellRules.Caster;
        int dc=8+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(castingClass)]);
        if(LandAcid&&Btn(new Rect(x+20,287,440,38),(castingClass==11?"✓ ":"")+"大地结社 · 感知"))castingClass=11;
        GUI.Label(new Rect(x+20,LandAcid?327:305,440,70),"敏捷豁免 DC "+dc+" · "+AcidSplash.DiceCount(classes.TotalLevel)+"d6 强酸\n射程 60 尺 · 5 尺半径球状",label);
        bool previous=GUI.enabled;GUI.enabled=page=="battle"&&map.Locked&&!rolling&&combat.MagicActionAvailable&&playerResurrectionCaster.CanCast&&SpellVoiceAllowed(true,"Acid Splash")&&CanCastInCurrentForm&&ArmorSpellAllowed(WishCopy("Acid Splash")?WishName:"Acid Splash");
        if(GUI.Button(new Rect(x+20,400,440,65),new GUIContent("酸液飞溅 · 选择施法位置",AcidSplash.Summary),button)){
            panel="";thunderwaveTargeting=false;spellTargeting=true;spellCenterChosen=false;
        }
        GUI.enabled=previous;
        GUI.Label(new Rect(x+20,490,440,90),"悬停查看简概。点击后在地图选择格心，预览目标，再确认施法。",label);
    }
    void DrawSpellTargeting(Rect board)
    {
        if(!spellTargeting)return;
        if(thunderwaveTargeting){DrawThunderwaveTargeting(board);return;}
        Vector2 pointer=BoardPointer();var e=Event.current;
        bool hover=board.Contains(pointer);
        var cell=hover?new Vector2Int(Mathf.FloorToInt((pointer.x-board.x)/(board.width/map.Size)),Mathf.FloorToInt((pointer.y-board.y)/(board.width/map.Size))):spellCenter;
        bool inRange=map.DistanceToCell(true,cell)<=60&&!WallBetween(map.Player,map.PlayerSpaces,cell,1);
        if(hover && e.type==EventType.MouseDown && e.button==0){if(inRange){spellCenter=cell;spellCenterChosen=true;}e.Use();}
        Vector2Int preview=hover?cell:spellCenter;
        if(hover || spellCenterChosen){
            for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if(BattleMap.FeetBetween(preview,new Vector2Int(x,y))<=5)
                Fill(CellRect(board,new Vector2Int(x,y)),new Color(.28f,.8f,.12f,.35f));
            Fill(CellRect(board,preview),inRange?new Color(.1f,.8f,.2f,.35f):new Color(.9f,.1f,.05f,.4f));
        }
        bool hits=spellCenterChosen&&combat.Hp>0&&BurstReaches(spellCenter,false,5);
        Surface(new Rect(1010,110,225,410),paperTexture);
        GUI.Label(new Rect(1025,125,195,42),"酸液飞溅",heading);
        string target=spellCenterChosen?AcidTargets(spellCenter):"请点击地图选择中心";
        GUI.Label(new Rect(1025,180,195,160),"射程 60 尺\n半径 5 尺\n选定目标："+target+(hover?"\n悬停范围内："+AcidTargets(preview):"")+"\n范围内玩家也需豁免",label);
        if(Btn(new Rect(1025,355,195,48),"确认施法",spellCenterChosen&&combat.MagicActionAvailable&&!rolling&&CanCastInCurrentForm&&ArmorSpellAllowed(WishCopy("Acid Splash")?WishName:"Acid Splash")))CastAcidSplash();
        if(Btn(new Rect(1025,420,195,48),"取消施法")){spellTargeting=false;spellCenterChosen=false;}
    }
    void CastAcidSplash()
    {
        if(spellCenterChosen&&HutCrossing(0,spellCenter,1)){dice=HutPathError;return;}
        if(spellCenterChosen&&!CharmSafeCircle(0,spellCenter,1,5)){dice=CharmTargetError;return;}
        if(page!="battle" || !map.Locked || !spellTargeting || !spellCenterChosen || !CanCastAcid || !AcidCastingSourceValid || !playerResurrectionCaster.CanCast || !SpellVoiceAllowed(true,"Acid Splash") || !CanCastInCurrentForm || !ArmorSpellAllowed(WishCopy("Acid Splash")?WishName:"Acid Splash") || rolling || map.DistanceToCell(true,spellCenter)>60 || WallBetween(map.Player,map.PlayerSpaces,spellCenter,1) || !CharmSafeCircle(0,spellCenter,1,5) || !combat.TryUseMagicAction())return;
        NoteDuelCircle(spellCenter,1,5);PlayerCastWhileSubmerged(WishCopy("Acid Splash")?WishName:"Acid Splash");
        bool hits=combat.Hp>0&&BurstReaches(spellCenter,false,5);
        bool hitsPlayer=!combat.PlayerDead&&BurstReaches(spellCenter,true,5);
        int dc=8+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(castingClass)]);
        int count=AcidSplash.DiceCount(classes.TotalLevel);
        spellTargeting=false;spellCenterChosen=false;
        StartCoroutine(ResolveAcidSplash(hits,hitsPlayer,dc,count));
    }
    string AcidTargets(Vector2Int center)
    {
        bool monster=combat.Hp>0&&BurstReaches(center,false,5);
        bool player=!combat.PlayerDead&&BurstReaches(center,true,5);
        var names=new System.Collections.Generic.List<string>();if(monster)names.Add("木桩");if(player)names.Add("玩家");foreach(var unit in SummonsInBurst(center,5))names.Add(unit.Name);return names.Count>0?string.Join("、",names):"无目标";
    }
    bool DexteritySaveProficient => classes.SavingThrowProficient(1);
    IEnumerator ResolveAcidSplash(bool hitsMonster,bool hitsPlayer,int dc,int count){long token=senses.Token(true,worldRounds);yield return ResolveAcidSplashCore(hitsMonster,hitsPlayer,dc,count);BreakOrdinaryInvisibility(true,"施法",token);}
    IEnumerator ResolveAcidSplashCore(bool hitsMonster,bool hitsPlayer,int dc,int count)
    {
        rolling=true;logScroll=Vector2.zero;
        bool copy=WishCopy("Acid Splash");wishCopy="";
        var interruption=new SpellInterruption();yield return TryInterruptSpell(true,copy?WishName:"Acid Splash",interruption,castLevel:copy?9:0);
        if(interruption.Cancelled){rolling=false;yield break;}
        using(BeginSpellImpact(0,copy?9:0,name:"Acid Splash")){
        hitsPlayer=hitsPlayer&&!ExcludedTarget(0);
        hitsMonster=hitsMonster&&!ExcludedTarget(-1);
        bool[] hit={hitsMonster,hitsPlayer},failed=new bool[2];
        var summonTargets=SummonsInBurst(spellCenter,5);var failedSummons=new System.Collections.Generic.List<SummonedUnit>();
        bool potent=PotentCantrip&&!copy;
        if(!copy)yield return SculptBurst("Acid Splash",0,hit,summonTargets);
        if(!hit[0]&&!hit[1]&&summonTargets.Count==0){dice="酸液飞溅：无目标，已消耗动作。";history.Insert(0,dice);rolling=false;yield break;}
        for(int i=0;i<2;i++)if(hit[i]){
            string target=i==0?"木桩":"玩家";
            NoteFriendsSave(0);var armorSave=RollArmorSave(i==1,1);int value=armorSave.Value,modifier=MonsterSavingThrowModifier(1);
            if(i==1)modifier=PlayerSavingThrowModifier(1);
            bool automaticFailure=i==0?combat.MonsterHelpless||combat.IsStunned(false):combat.PlayerHelpless||combat.IsStunned(true);
            var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(i==1,automaticFailure,adjustment,1,spellCenter);modifier+=adjustment.Value;
            if(!automaticFailure){
                dice="酸液飞溅 · "+target+"敏捷豁免";
                yield return PresentRoll(20,armorSave.Dice,"豁免："+value+" + "+modifier+" / DC "+dc);
            }
            failed[i]=automaticFailure||value+modifier<dc;
            history.Insert(0,"酸液飞溅："+target+(automaticFailure?"状态影响，敏捷豁免自动失败":("豁免 "+value+" + "+modifier+" / DC "+dc))+(failed[i]?"，失败。":potent&&!PowerBenefits(i-1)?"，成功，强效戏法半伤。":"，成功，伤害0。"));
        }
        foreach(var unit in summonTargets){var save=new SummonSave();yield return RollSummonSave(unit,1,dc,spellCenter,save);if(save.Failed)failedSummons.Add(unit);}
        if(failed[0]||failed[1]||failedSummons.Count>0||potent){
            int[] values=new int[count];for(int i=0;i<count;i++)values[i]=Random.Range(1,7);
            int damage=System.Linq.Enumerable.Sum(values);dice="酸液飞溅 · 强酸伤害";
            yield return PresentRoll(6,values,"强酸伤害："+damage+"；区域内使用同一伤害骰结果");
            if(!copy)damage=SubclassSpellDamage("Acid Splash",castingClass,"强酸",damage);
            var rayDamage=new RayDamage();yield return ReduceRayDamage(true,damage,"强酸","酸液飞溅共享伤害",rayDamage);damage=rayDamage.Amount;
            int SplashAmount(int id,bool failedSave)=>failedSave?damage:potent&&!PowerBenefits(id)?damage/2:0;
            int monsterRaw=hit[0]?SplashAmount(-1,failed[0]):0,playerRaw=hit[1]?SplashAmount(0,failed[1]):0;
            int monsterDamage=monsterRaw>0?AdjustCasterDamage(false,monsterRaw,3):0;
            int playerDamage=playerRaw>0?AdjustCasterDamage(true,playerRaw,3):0;
            if(monsterRaw>0)combat.ApplyDamage(monsterDamage);
            foreach(var unit in summonTargets){
                int raw=SplashAmount(unit.Id,failedSummons.Contains(unit));
                if(raw>0)ApplySummonSpellDamage(unit,raw,"强酸");
            }
            if(playerRaw>0){combat.ApplyPlayerDamage(playerDamage,sourcePlayer:true);yield return MaintainConcentration(playerDamage);}
            dice="酸液飞溅："+damage+" 点强酸伤害";
            history.Insert(0,count+"d6="+string.Join("+",values)+"，木桩伤害 "+monsterDamage+"，玩家伤害 "+playerDamage+"。");
        }else dice="酸液飞溅：目标全部豁免成功，伤害0。";
        RefreshBestialSpirit();CheckBattleOutcome();rolling=false;
        }
    }
    void DrawSpellTooltip()
    {
        if(string.IsNullOrEmpty(GUI.tooltip))return;
        var tooltipStyle=new GUIStyle(label){fontSize=18};
        float height=Mathf.Min(740,tooltipStyle.CalcHeight(new GUIContent(GUI.tooltip),460)+40);
        Surface(new Rect(845,80,500,height),paperTexture);
        GUI.Label(new Rect(865,100,460,height-40),GUI.tooltip,tooltipStyle);
    }
}
