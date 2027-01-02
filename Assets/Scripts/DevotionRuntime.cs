using System;
using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    int paladinChannelsSpent;
    int PaladinChannels=>Math.Max(0,(classes[9]>=11?3:classes[9]>=3?2:0)-paladinChannelsSpent);
    bool sacredArmed;
    int sacredId;
    long sacredUntil,sacredRevision;
    WeaponInventory.Item sacredItem;
    int sacredChoice;
    bool sacredPrompt;
    int protectionRound=-1;
    bool checkingDevotion;
    void InitializeDevotion()
    {
        map.DefenderHalfCover=ProtectionSmiteCovers;
        vision.NaturalLight=(x,y)=>NimbusSunlight(x,y)?0:Math.Min(BeastIlluminationAt(x,y),SacredLightAt(x,y));
    }
    void ResetDevotion()
    {
        paladinChannelsSpent=0;protectionRound=-1;
        nimbusUsed=false;nimbusUntil=0;
        sacredArmed=sacredPrompt=false;
        EndSacredWeapon();
    }
    void EndSacredWeapon()
    {
        sacredId=0;sacredItem=null;sacredUntil=0;
    }
    bool SacredCarried=>sacredItem!=null&&worldRounds<sacredUntil&&
        sacredItem.Location==WeaponLocation.Carried&&sacredItem.CarryRevision==sacredRevision;
    int SacredBonus(Weapon weapon)=>SacredCarried&&SubclassActive(9,0)&&weapon!=null&&
        weapon.InventoryKey==sacredItem.Key&&!AntiItem(sacredId)?
        Math.Max(1,AcidSplash.Modifier(EffectivePlayerAbility(5))):0;
    void BeginSacredWeapon(Weapon weapon)
    {
        if(worldRounds>long.MaxValue-100||!sacredArmed||!SubclassActive(9,0)||PaladinChannels==0||weapon==null||
            !weapon.IsMelee||!carriedWeapons.Carried(weapon.Name)||weaponGrip.Stowed||PlayerInBeastForm)return;
        sacredItem=carriedWeapons.Find(weapon.Name);
        sacredId=PlayerWeaponObject(weapon);
        sacredRevision=sacredItem.CarryRevision;
        sacredUntil=worldRounds+100;
        paladinChannelsSpent++;sacredArmed=false;
        history.Insert(0,"神圣武器 · "+weapon.Name+"，持续10分钟，圣武士引导神力剩余 "+PaladinChannels+" 次。");
    }
    int SacredLightAt(double x,double y)
    {
        if(!SacredCarried||!map.OnScene(0)||AntiItem(sacredId))return 2;
        var item=equipmentObjects.Find(sacredId);
        if(item==null||item.Covered||!EquipmentObjectPose(item,out var pose)||pose.Melded||pose.Hidden)return 2;
        double distance=VisionState.Distance(pose.X,pose.Y,x,y);
        return distance<=20?0:distance<=40?1:2;
    }
    IEnumerator ChooseSacredDamage()
    {
        sacredChoice=0;sacredPrompt=true;
        try{while(sacredChoice==0)yield return null;}
        finally{sacredPrompt=false;}
    }
    void DrawSacredDamage()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.84f));
        Surface(new Rect(470,305,660,275),paperTexture);
        GUI.Label(new Rect(505,340,590,70),"神圣武器 · 选择本次命中的武器伤害",heading);
        GUI.Label(new Rect(505,403,590,50),"附加法术和独立伤害类型保持不变。",small);
        if(Btn(new Rect(505,470,280,60),"保持原类型"))sacredChoice=1;
        if(Btn(new Rect(813,470,280,60),"改为光耀"))sacredChoice=2;
    }
    bool DevotionAura(int actor)
    {
        if(!SubclassActive(9,0,7)||actor==-1||combat.PlayerDead||combat.PlayerHp<=0||
            combat.PlayerBanished||combat.PlayerFeignDeath||combat.PlayerHelpless)return false;
        // Hypnotic Pattern queries charm immunity during the incapacitation check.
        // Ignore that charm itself when deciding if another condition disabled the aura.
        if(checkingDevotion)return actor==0;
        checkingDevotion=true;
        try{if(combat.ConditionIncapacitated(true))return false;}
        finally{checkingDevotion=false;}
        if(actor==0)return true;
        if(!map.SameScene(0,actor)||map.IsContained(true)||!HidingAllies(0,actor)||!LaughterAlive(actor))return false;
        return map.SceneBody(actor,out var cell,out int spaces)&&
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,spaces)<=(classes[9]>=18?30:10)&&
            !WallBetween(map.Player,map.PlayerSpaces,cell,spaces);
    }
    void StartProtectionSmite()
    {
        if(!SubclassActive(9,0,15))return;
        protectionRound=combat.PlayerRound;
        history.Insert(0,"守护斩 · 灵光内自身与盟友获得半掩护，持续至你的下一回合开始。");
    }
    bool ProtectionSmiteCovers(int actor)=>protectionRound==combat.PlayerRound&&DevotionAura(actor);

    const int NimbusStartKind=615;
    long nimbusUntil;
    bool nimbusUsed;
    bool NimbusActive=>worldRounds<nimbusUntil&&SubclassActive(9,0,20)&&DevotionAura(0);
    bool CanStartNimbus=>SubclassActive(9,0,20)&&!nimbusUsed&&worldRounds<=long.MaxValue-100&&
        PlayerTurnAllowed&&combat.PlayerCanAct&&!summonTurns.Active&&combat.BonusActionAvailable&&!rolling&&!spellTargeting;
    bool StartNimbus()
    {
        if(!CanStartNimbus||!combat.TryUseBonusAction())return false;
        nimbusUsed=true;nimbusUntil=worldRounds+100;
        history.Insert(0,"神圣光轮 · 30尺内充满阳光，持续10分钟。");
        return true;
    }
    bool NimbusSunlight(double x,double y)
    {
        if(!NimbusActive||!map.OnScene(0)||map.IsContained(true))return false;
        double px=Math.Max(map.Player.x*5,Math.Min(x,(map.Player.x+map.PlayerSpaces-1)*5));
        double py=Math.Max(map.Player.y*5,Math.Min(y,(map.Player.y+map.PlayerSpaces-1)*5));
        return VisionState.Distance(px,py,x,y)<=30&&
            !WallBetween(map.Player,map.PlayerSpaces,new Vector2Int((int)Math.Round(x/5),(int)Math.Round(y/5)),1);
    }
    bool NimbusAdvantage(int target,int caster)
    {
        if(target!=0||caster==0||!NimbusActive)return false;
        int type=DivineCreatureType(caster);
        return type==7||type==13;
    }
    bool NimbusThreatensMonster=>NimbusActive&&combat.Hp>0&&map.SameScene(0,-1)&&
        !map.IsContained(true)&&!map.IsContained(false)&&map.DistanceFeet<=30&&
        !WallBetween(map.Player,map.PlayerSpaces,map.Monster,map.MonsterSpaces);
    void QueueNimbus(int actor)
    {
        if(actor==-1&&NimbusThreatensMonster)
            startStatuses.Add(new StartStatus{Kind=NimbusStartKind,Actor=-1,Revision=nimbusUntil});
    }
    void ResolveNimbus(long end)
    {
        if(end!=nimbusUntil||!NimbusThreatensMonster)return;
        int damage=Math.Max(0,classes.ProficiencyBonus+AcidSplash.Modifier(EffectivePlayerAbility(5)));
        int actual=combat.AdjustIncomingTypedDamage(false,damage,11);
        combat.ApplyDamage(actual,sourceActor:0);
        history.Insert(0,"神圣光轮 · 木桩回合开始，受到 "+actual+" 点光耀伤害。");
        CheckBattleOutcome();
    }
    void DrawNimbus()
    {
        bool previous=GUI.enabled;
        if(nimbusUntil>worldRounds){
            if(GUILayout.Button("结束神圣光轮 · 剩余 "+(nimbusUntil-worldRounds)+" 轮",button))nimbusUntil=0;
        }else{
            if(nimbusUsed){
                GUI.enabled=previous&&!rolling&&PlayerTurnAllowed&&combat.PlayerCanAct;
                if(GUILayout.Button("使用5环法术位恢复次数（当前法术位不限）",button)){
                    nimbusUsed=false;
                    history.Insert(0,"神圣光轮 · 使用5环法术位恢复1次。");
                }
            }
            GUI.enabled=previous&&CanStartNimbus;
            if(GUILayout.Button("开启神圣光轮 · 附赠动作",button)&&StartNimbus())panel="";
        }
        GUI.enabled=previous;
    }

    void DrawDevotionActions()
    {
        GUILayout.Label("圣武士引导神力剩余 "+PaladinChannels+" 次，短休恢复1次，长休回满。",small);
        if(SacredCarried){
            GUILayout.Label("神圣武器 · "+sacredItem.Key+"，剩余 "+(sacredUntil-worldRounds)+" 轮",small);
            if(GUILayout.Button("结束神圣武器",button))EndSacredWeapon();
        }
        if(PaladinChannels>0)sacredArmed=GUILayout.Toggle(sacredArmed,"下次以近战武器开始攻击动作时启用",label);
        if(classes[9]>=20)DrawNimbus();
        if(classes[9]>=7)GUILayout.Label("奉献灵光 · "+(DevotionAura(0)?"生效中":"暂停")+
            (ProtectionSmiteCovers(0)?" · 守护斩生效":""),small);
    }
}
