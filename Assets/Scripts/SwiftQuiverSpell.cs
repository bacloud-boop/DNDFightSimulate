using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string SwiftTitle="迅捷箭袋";
    bool SwiftActive=>concentrationSpell==SwiftTitle&&worldRounds<concentrationExpiresWorld;
    int swiftShot,swiftChoice;

    static bool UsesArrowsOrBolts(string name)=>name=="长弓"||name=="短弓"||name=="轻弩"||name=="重弩"||name=="手弩";
    string SwiftError(Weapon weapon)
    {
        if(!combat.PlayerCanAct||!map.SameScene(0,-1)||!LocationKnown(0,-1))return "当前没有可攻击的木桩。";
        if(PlayerInBeastForm||weapon==null||!UsesArrowsOrBolts(weapon.Name))return "请持握使用箭或弩矢的武器。";
        string hands=WeaponHandError(weapon);
        if(hands!="")return hands;
        if(CharmBlocksHarm(0,-1))return CharmTargetError;
        if(WallAttackBlocked(0,-1))return "实体墙阻挡攻击。";
        return weapon.CanReach(map.DistanceFeet)?"":"木桩超出武器射程。";
    }
    Weapon SwiftWeapon=>fighter.AttacksRemaining>0?actionWeapon:selectedWeapon;
    void DrawSwiftControl()
    {
        if(!SwiftActive||combat.Aftermath)return;
        string error=SwiftError(SwiftWeapon);
        if(error!=""){GUILayout.Label(SwiftTitle+" · "+error,small);return;}
        if(!rolling&&combat.BonusActionAvailable&&terrainActor==0&&GUILayout.Button("迅捷箭袋 · 射击两次（附赠动作）",button))
            StartCoroutine(SwiftVolley(false));
    }
    void DrawSwiftShot()
    {
        Surface(new Rect(435,280,730,300),paperTexture);
        GUILayout.BeginArea(new Rect(465,310,670,240));
        GUILayout.Label(SwiftTitle+" · 第 "+swiftShot+" / 2 箭",heading);
        GUILayout.Label(SwiftWeapon.Name+" · 木桩距离 "+map.DistanceFeet+"尺 · 每箭单独判定",small);
        if(GUILayout.Button("射击木桩",button))swiftChoice=1;
        if(GUILayout.Button("放弃剩余射击",button))swiftChoice=-1;
        GUILayout.EndArea();
    }
    IEnumerator SwiftVolley(bool casting)
    {
        var weapon=SwiftWeapon;
        if(casting){
            concentrationSpell=SwiftTitle;
            concentrationExpiresWorld=worldRounds+10;
            concentrationExpiresRound=int.MaxValue;
        }else if(rolling||!SwiftActive||terrainActor!=0||SwiftError(weapon)!=""||!combat.TryUseBonusAction())yield break;
        panel="";
        rolling=true;
        try{
            for(int shot=1;shot<=2&&SwiftActive;shot++){
                string error=SwiftError(weapon);
                if(error!=""){history.Insert(0,SwiftTitle+" · "+error);yield break;}
                swiftShot=shot;swiftChoice=0;
                while(swiftChoice==0&&SwiftActive)yield return null;
                swiftShot=0;
                if(swiftChoice!=1||!SwiftActive||SwiftError(weapon)!="")yield break;
                // The spell supplies ammunition, not an extra hand or a separate Attack action.
                yield return Roll(weapon,weapon.AttackModifier(attributes),classes.ProficiencyBonus,
                    weapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",false,SwiftTitle+" · 第"+shot+"箭");
                rolling=true;
            }
        }finally{swiftShot=swiftChoice=0;rolling=false;}
    }
}
