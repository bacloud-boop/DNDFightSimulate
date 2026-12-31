using System.Collections;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string MeldName="Meld into Stone";
    long stoneUntil=-1;
    Vector2Int stoneEntry;
    bool StoneInside=>map.InStone;
    bool stoneAdjudication;
    string StoneError()
    {
        if(map.SceneOf(0)!=0||map.Scene!=0||map.IsContained(true)||map.IsContained(false)||
            map.Riding||map.IsCarried(true)||PlatformOf(0)!=null||InOrb(0)||ActorDiving(0))
            return "须直接接触地面，先离开坐骑、吞咽、承载或隔离状态。";
        int n=map.PlayerSpaces;
        for(int x=0;x<n;x++)for(int y=0;y<n;y++)
            if(map.TrainingWater(map.Player+new Vector2Int(x,y)))return "完整占地须为石质陆地，冰面与水域不可融入。";
        return worldRounds>long.MaxValue-4800?"世界时间超出范围。":"";
    }
    void MeldStone()
    {
        if(StoneError()!="")return;
        stoneEntry=map.Player;stoneUntil=worldRounds+4800;
        map.EnterStone();
        if(weatherControlled)EndConcentration("融入地下");
        history.Insert(0,"融身入石 · 原位置腾空，不能移动或看见外界，聆听外界的察觉检定具有劣势。");
    }
    void ResetStone()
    {
        stoneUntil=-1;stoneAdjudication=false;
        if(StoneInside)map.ClearStone();
    }
    bool StoneSpellAllowed(DirectSpell spell,bool self)
    {
        if(!StoneInside)return true;
        if(spell.BurstRadius>0||spell.EmanationRadius>0||spell.Attack)return false;
        switch(spell.Name){
            case "Blink":case "Misty Step":case "Dimension Door":case "Tree Stride":case "Thunderwave":
            case "Burning Hands":case "Lightning Bolt":case "Cone of Cold":case "Prismatic Spray":
            case "Color Spray":case "Fear":case "Sunbeam":case "Destructive Wave":case WeatherName:return false;
            case "Death Ward":case "Lesser Restoration":case "Mage Armor":case "Protection from Poison":return bondTarget==0;
            case "Haste":return hasteTarget==0;
            case "Heal":return healTarget==0;
            case "Regenerate":return regenerateTarget==0;
            case "Greater Restoration":return greaterTarget==0;
            case "Remove Curse":return curseTarget==0;
            case "Mind Blank":return mindTarget==0;
            case "Foresight":return foresightTarget==0;
            case "Power Word Heal":return powerHealTarget==0;
            case "Sanctuary":return sanctuaryTarget==0;
            case "Heroism":return heroismTargets.Count==1&&heroismTargets.Contains(0);
            case "Water Breathing":case "Water Walk":case "Freedom of Movement":
                return DuelCastTouches(spell,true,spell.Level,0)&&!DuelCastTouches(spell,true,spell.Level,-1);
            case "Protection from Evil and Good":return evilGoodTarget==0;
            case "Bless":case "Aid":case "Darkvision":case "Barkskin":case "Jump":case "Longstrider":
            case "Invisibility":case "Enhance Ability":case "Greater Invisibility":case "True Seeing":
            case "Stoneskin":case "Protection from Energy":case "Shield of Faith":case "Guidance":
            case "Resistance":case "Cure Wounds":case "Healing Word":return self&&!directBothTargets;
        }
        return spell.Range==0;
    }
    bool CanExitStone()=>StoneInside&&!rolling&&PlayerTurnAllowed&&combat.PlayerMovementReady&&
        map.MovementRemaining>=5&&map.StoneExitFree(stoneEntry);
    bool LeaveStone(bool voluntary,bool damaged=false)
    {
        if(!StoneInside||voluntary&&!CanExitStone())return false;
        if(!map.RestoreSceneBody(0,0,stoneEntry,out bool shared))return false;
        if(voluntary)map.SpendPlayerMovement(5);
        stoneUntil=-1;stoneAdjudication=false;map.ViewActorScene(0);
        if(shared||damaged)combat.PlayerProne=true;
        map.MovementObserved?.Invoke(0,new Vector2Int(-100,-100),map.Player,0,map.PlayerSpaces,true);
        ObserveWaterBreathing();SyncTimedBuffs();
        history.Insert(0,"融身入石结束 · "+(voluntary?"消耗5尺移动力，":damaged?"石料受损，被挤出并倒地，":"")+
            "返回第"+(map.Player.x+1)+"列、第"+(map.Player.y+1)+"行。");
        return true;
    }
    IEnumerator BreakStone(bool destroyed)
    {
        if(rolling||!LeaveStone(false,true))yield break;
        rolling=true;
        try{
            int damage=50;
            if(!destroyed){
                int[] rolls=new int[6];damage=0;
                for(int i=0;i<6;i++){rolls[i]=Random.Range(1,7);damage+=rolls[i];}
                dice="融身入石 · 石料破损";
                yield return PresentRoll(6,rolls,damage+"点力场伤害");
            }
            ApplyMappedAreaDamage(0,0,damage,6,"融身入石",creatureSource:false);
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            CheckBattleOutcome();
        }finally{rolling=false;}
    }
    void DrawStoneControls()
    {
        if(!StoneInside)return;
        GUILayout.Label("融身入石 · 剩余"+System.Math.Max(0,stoneUntil-worldRounds)*6+"秒",heading);
        bool old=GUI.enabled;GUI.enabled=old&&CanExitStone();
        if(GUILayout.Button("离开石料（5尺移动力）",button))LeaveStone(true);
        GUI.enabled=old;
        if(!StoneInside)return;
        if(!map.StoneExitFree(stoneEntry))GUILayout.Label("原位置被占用，暂不能主动离开。",small);
        stoneAdjudication=GUILayout.Toggle(stoneAdjudication,"手动裁定石料受损（轻微损伤无影响）",label);
        if(!stoneAdjudication||rolling)return;
        if(GUILayout.Button("不再容身 · 挤出并承受6d6力场伤害",button))StartCoroutine(BreakStone(false));
        if(GUILayout.Button("完全损毁或变质 · 挤出并承受50力场伤害",button))StartCoroutine(BreakStone(true));
    }
}
