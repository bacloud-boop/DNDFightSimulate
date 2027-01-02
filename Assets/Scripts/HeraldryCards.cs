using UnityEngine;

public sealed partial class TrainingGame
{
    Texture2D brassTexture,ironTexture,gemTexture;
    Texture2D[] emblems;
    int lastPlayerHp=-1,lastMonsterHp=-1;
    float playerFlashUntil,monsterFlashUntil;
    bool playerHealed,monsterHealed;
    void InitializeHeraldry()
    {
        brassTexture=Grain(new Color(.60f,.40f,.17f),false);
        ironTexture=Grain(new Color(.30f,.28f,.25f),true);
        gemTexture=HeraldryArt.Gem();emblems=new Texture2D[PlayerClasses.Names.Length+1];
        for(int i=0;i<emblems.Length;i++)emblems[i]=HeraldryArt.Create(i);
    }
    void ObserveVitalChanges()
    {
        if(lastPlayerHp>=0 && lastPlayerHp!=combat.PlayerHp){playerHealed=combat.PlayerHp>lastPlayerHp;playerFlashUntil=Time.unscaledTime+.65f;}
        if(lastMonsterHp>=0 && lastMonsterHp!=combat.Hp){monsterHealed=combat.Hp>lastMonsterHp;monsterFlashUntil=Time.unscaledTime+.65f;}
        lastPlayerHp=combat.PlayerHp;lastMonsterHp=combat.Hp;
    }
    GUIStyle PlaqueText(bool player,int size=18,TextAnchor alignment=TextAnchor.MiddleLeft)
    {
        return new GUIStyle(label){fontSize=size,alignment=alignment,normal={textColor=player?new Color(1,.88f,.60f):new Color(.88f,.84f,.75f)}};
    }
    void Rivet(float x,float y,bool player)
    {
        Fill(new Rect(x-4,y-4,9,9),new Color(.08f,.06f,.04f));
        Fill(new Rect(x-2,y-2,5,5),player?new Color(.85f,.65f,.3f):new Color(.5f,.46f,.4f));
        Fill(new Rect(x-1,y-1,3,1),new Color(.95f,.85f,.65f,.65f));
    }
    void EngravedRow(float x,float y,string name,string value,bool player)
    {
        GUI.Label(new Rect(x+20,y,128,25),name,PlaqueText(player,16));
        GUI.Label(new Rect(x+137,y,113,25),value,PlaqueText(player,17,TextAnchor.MiddleRight));
        Fill(new Rect(x+20,y+25,230,1),new Color(0,0,0,.13f));
    }
    void CardTab(Rect rect,string name,string destination,bool player)
    {
        var style=new GUIStyle(button){fontSize=18,normal={background=player?brassTexture:ironTexture,textColor=new Color(1,.91f,.72f)},hover={background=hoverTexture,textColor=Color.white}};
        bool before=GUI.enabled;GUI.enabled=panel==""&&draggingToken<0;
        if(GUI.Button(rect,name,style))OpenPanel(destination);
        GUI.enabled=before;
        Fill(new Rect(player?rect.x:rect.xMax-3,rect.y+6,3,rect.height-12),new Color(.9f,.65f,.28f,.6f));
    }
    void DrawHeraldryCard(bool player)
    {
        float x=player?35:1295;
        Color trim=player?new Color(.84f,.61f,.25f):new Color(.44f,.40f,.34f);
        Fill(new Rect(x+5,118,270,745),new Color(0,0,0,.4f));
        Fill(new Rect(x,110,270,745),trim);
        GUI.DrawTexture(new Rect(x+4,114,262,737),player?brassTexture:ironTexture);
        Fill(new Rect(x+12,122,246,721),player?new Color(.13f,.075f,.03f,.74f):new Color(.055f,.05f,.045f,.75f));
        for(int i=0;i<8;i++) {float y=163+i*83;Fill(new Rect(x+15,y,240,1),new Color(1,.85f,.6f,.045f));}
        Rivet(x+9,119,player);Rivet(x+261,119,player);Rivet(x+9,846,player);Rivet(x+261,846,player);
        GUI.Label(new Rect(x+17,132,236,35),player?"冒险者铭牌":"训练木桩",PlaqueText(player,26,TextAnchor.MiddleCenter));
        Fill(new Rect(x+35,177,200,169),new Color(0,0,0,.23f));
        GUI.DrawTexture(new Rect(x+53,182,164,164),emblems[player?classes.InitialClass:PlayerClasses.Names.Length],ScaleMode.ScaleToFit);
        GUI.Label(new Rect(x+18,352,234,49),player?ClassSummary():"木桩靶心 · 训练目标",PlaqueText(player,17,TextAnchor.MiddleCenter));
        int hp=player?combat.PlayerHp:combat.Hp,maxHp=player?combat.PlayerMaxHp:combat.MaxHp;
        float flash=(player?playerFlashUntil:monsterFlashUntil)-Time.unscaledTime;
        bool healed=player?playerHealed:monsterHealed;
        Color old=GUI.color;GUI.color=flash>0?(healed?new Color(.3f,1,.45f):new Color(1,.22f,.15f)):new Color(.75f,.12f,.14f);
        GUI.DrawTexture(new Rect(x+25,410,42,50),gemTexture,ScaleMode.ScaleToFit);GUI.color=old;
        GUI.Label(new Rect(x+78,407,169,24),"生命",PlaqueText(player,15));
        GUI.Label(new Rect(x+78,430,169,32),hp+" / "+maxHp,PlaqueText(player,25));
        if((player?combat.PlayerTemporaryHp:combat.MonsterTemporaryHp)>0)GUI.Label(new Rect(x+78,458,169,19),"临时生命 +"+(player?combat.PlayerTemporaryHp:combat.MonsterTemporaryHp),PlaqueText(player,13));
        Fill(new Rect(x+20,477,230,38),trim*new Color(.65f,.65f,.65f,1));
        GUI.Label(new Rect(x+28,479,214,32),"护甲等级  ·  "+(player?combat.PlayerArmorClass:combat.MonsterArmorClass),PlaqueText(player,21,TextAnchor.MiddleCenter));
        if(player){
            EngravedRow(x,530,"当前武器",selectedWeapon.Name,player);
            EngravedRow(x,554,"伤害 / 射程",PlayerWeaponDamageDice+" / "+selectedWeapon.RangeText,player);
            EngravedRow(x,578,"剩余动作",combat.ActionsRemaining+" / "+combat.ActionsThisRound,player);
            EngravedRow(x,602,"附赠动作",(combat.BonusActionAvailable?1:0)+" / 1",player);
            if(jumpEffect.Active(true,worldRounds)&&!combat.Aftermath||NativeLeapDistance(0)>0){if(Btn(new Rect(x+20,626,230,24),"跳跃 · 移动 "+map.MovementRemaining+"尺",!rolling&&!spellTargeting&&panel==""&&draggingToken<0))panel="jump";}
            else EngravedRow(x,626,"移动力",map.MovementRemaining+" / "+map.PlayerSpeed+"尺",player);
            EngravedRow(x,650,"战术转进移动",map.TacticalMovementRemaining+" 尺",player);
            EngravedRow(x,674,"反应",combat.PlayerReactionsBlocked?"禁用至回合开始":combat.PlayerReactionAvailable?"1 / 1":"0 / 1",player);
            EngravedRow(x,698,"本动作剩余攻击",fighter.AttacksRemaining.ToString(),player);
            EngravedRow(x,722,"回气",classes[0]>=1?fighter.WindRemaining(classes[0])+" / "+fighter.WindMaximum(classes[0]):"未解锁",player);
            EngravedRow(x,746,"动作如潮",classes[0]>=2?fighter.SurgeRemaining(classes[0])+" / "+(classes[0]>=17?2:1):"未解锁",player);
            GUI.Label(new Rect(x+20,769,230,55),ActorStunned(0)?StunStatusText(0):FleshStopped(0)?"石化术 · 速度0":PowerStunSpeedZero(0)?"律令震慑 · 速度0至施法者下回合":contactIncapacitated?"异界探知 · 失能至长休或高等复原术":Hypnotized(0)?"催眠图纹 · 失能／等待摇醒":Tentacled(0)?"黑触手束缚 · 技能面板动作脱困":Ensnared(0)?"捕获打击束缚 · 动作脱困":web.Restrained(0,worldRounds)?"蛛网束缚 · 技能面板动作脱困":combat.PlayerProne?"倒地 · 可起身或爬行":sizeChange.Applies(true)?(sizeChange.Delta>0?"变巨":"缩小")+" · "+CreatureProfile.SizeNames[EffectiveCreatureSize(true)]+" · 移动 "+map.MovementRemaining+"尺":enfeeblement.Active(true,worldRounds,combat.Round)?"衰弱射线 · "+(RayWeakened(true)?"力量劣势 / 伤害减d8":"下次攻击劣势"):combat.PlayerHp>0&&!playerBreathing.CanBreathe?(worldRounds<playerBreathing.BreathEndsAt?"屏息剩余 "+(playerBreathing.BreathEndsAt-worldRounds)+" 回合":"窒息 · 力竭 "+playerBreathing.SuffocationExhaustion+"级"):combat.PlayerHp>0&&hiding.Hidden(0)?"躲藏 · 发现DC "+hiding.Dc(0):combat.PlayerHp>0&&InvisibleWithFaerie(true)?"隐形 · 位置仍已知":combat.PlayerHp>0&&senses.Blurred(worldRounds)?"朦胧术 · 攻击者劣势":combat.PlayerHp>0&&combat.PlayerRevivalPenalty<0?"复活减值 "+combat.PlayerRevivalPenalty+" · d20检定":combat.PlayerHp>0&&combat.PlayerPoisoned?"中毒 · 攻击与属性检定劣势":combat.PlayerHp>0&&mirrorImage.Count(worldRounds)>0?"镜像术 · 剩余替身 "+mirrorImage.Count(worldRounds):PlayerPolymorphed?BeastAttack.Find(polymorph.Form).Chinese+" · 变形术":IsWildShaped?BeastAttack.Find(wildForm.name).Chinese+" · 荒野形态":combat.PlayerHp==0?combat.PlayerLifeLabel+"\n死亡豁免 成功"+combat.DeathSuccesses+" / 失败"+combat.DeathFailures: fighter.NextAttackAdvantage?"究明攻击 · 下次优势":fighter.SurgedThisRound?"动作如潮 · 本回合已用":"本场状态 · "+(combat.BattleStarted?"配置锁定":"可调整配置"),PlaqueText(player,16,TextAnchor.MiddleCenter));
            if(classes.HasSubclass)
                CardTab(new Rect(x+270,130,60,62),"特\n性","subclass",true);
            CardTab(new Rect(x+270,206,60,62),"属\n性","attributes",true);
            CardTab(new Rect(x+270,282,60,62),"武\n器","weapons",true);
            CardTab(new Rect(x+270,358,60,62),"职\n业","classes",true);
            CardTab(new Rect(x+270,434,60,62),"法\n术","spells",true);
            if(classes[11]>0)CardTab(new Rect(x+270,510,60,62),"兽\n形","druid",true);
            CardTab(new Rect(x+270,586,60,62),"技\n能","skills",true);
            CardTab(new Rect(x+270,662,60,62),"护\n甲","armor",true);
            CardTab(new Rect(x+270,738,60,62),"种\n族","speciesActions",true);
        }else{
            EngravedRow(x,540,"熟练加值",combat.MonsterProficiencyBonus.ToString(),false);
            EngravedRow(x,575,"挑战等级","CR "+ChallengeRatings.Names[monsterProfile.ChallengeIndex],false);
            EngravedRow(x,610,"移动力",map.MonsterMovementRemaining+" / "+combat.MonsterSpeed+"尺",false);
            EngravedRow(x,645,"与玩家距离",map.DistanceFeet+" 尺",false);
            EngravedRow(x,680,"攻击距离",(combat.MonsterAttackIsMelee?"近战 ":"远程 ")+combat.MonsterAttackRange+" 尺",false);
            EngravedRow(x,715,"反应",combat.MonsterReactionsBlocked?"禁用至回合开始":combat.MonsterReactionAvailable?"1 / 1":"0 / 1",false);
            GUI.Label(new Rect(x+20,755,230,64),ActorStunned(-1)?StunStatusText(-1):FleshStopped(-1)?"石化术 · 速度0":PowerStunSpeedZero(-1)?"律令震慑 · 速度0至施法者下回合":Hypnotized(-1)?"催眠图纹 · 失能／等待摇醒":combat.MonsterSuspended?"隔离术 · 昏迷":combat.MonsterSleepStage==2?(GazeActive?"摄心目光 · 昏迷":"睡眠术 · 昏迷"):combat.MonsterSleepStage==1?"睡眠术 · 失能":Entangled(false)?(BindingIce(-1)!=null?"冰层束缚":Tentacled(-1)?"黑触手束缚":Ensnared(-1)?"捕获打击束缚":web.Restrained(-1,worldRounds)?"蛛网束缚":"纠缠束缚")+" · 优先动作脱困":sizeChange.Applies(false)?(sizeChange.Delta>0?"变巨":"缩小")+" · "+CreatureProfile.SizeNames[EffectiveCreatureSize(false)]:enfeeblement.Active(false,worldRounds,combat.Round)?"衰弱射线 · "+(RayWeakened(false)?"力量劣势 / 伤害减d8":"下次攻击劣势"):hiding.Hidden(-1)?"躲藏 · 发现DC "+hiding.Dc(-1):InvisibleWithFaerie(false)?"隐形 · 位置仍已知":combat.MonsterRevivalPenalty<0?"复活减值 "+combat.MonsterRevivalPenalty+" · d20检定":combat.MonsterPoisoned?"中毒 · 攻击检定劣势":combat.MonsterParalyzed?"麻痹 · 回合结束可豁免":combat.MonsterProne?"倒地 · 下个回合起身":rolling?"战斗结算中":monsterProfile.Label+"\n配置 · "+(combat.BattleStarted?"已锁定":"可编辑"),PlaqueText(false,17,TextAnchor.MiddleCenter));
            CardTab(new Rect(x-60,206,60,62),"伤\n害","monster",false);
            CardTab(new Rect(x-60,282,60,62),"属\n性","monsterAttributes",false);
            CardTab(new Rect(x-60,358,60,62),"技\n能","monsterSkills",false);
            CardTab(new Rect(x-60,434,60,62),"生\n前","originalMonster",false);
            CardTab(new Rect(x-60,510,60,62),"护\n甲","monsterArmor",false);
            if(Btn(new Rect(x-60,586,60,62),"法\n术",!rolling&&panel==""))OpenMonsterSpells();
        }
        DrawSilenceStatus(x,player);
    }
    void DisposeHeraldry()
    {
        if(brassTexture)Destroy(brassTexture);if(ironTexture)Destroy(ironTexture);if(gemTexture)Destroy(gemTexture);
        if(emblems!=null)foreach(var emblem in emblems)if(emblem)Destroy(emblem);
    }
}
