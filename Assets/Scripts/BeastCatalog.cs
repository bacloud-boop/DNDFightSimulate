using System;
using UnityEngine;

[Serializable] public sealed class BeastRecord
{
    public string name,size,challengeLabel,source;
    public bool noSleep,exhaustionImmune;
    public float challenge;
    public int armor,hp,walk,climb,swim,fly,burrow,darkvision,blindsight;
    // Same order as player attributes: Str, Dex, Con, Wis, Int, Cha.
    public int[] abilities,saves,skillModifiers;
    public string[] actionNames;
    public bool EligibleForBaseWildShape(int druidLevel)
    {
        if(druidLevel<2 || fly>0)return false;
        return challenge<=(druidLevel>=8?1f:druidLevel>=4?.5f:.25f);
    }
}
[Serializable] public sealed class BeastRecords {public string description;public BeastRecord[] entries;}

public sealed partial class TrainingGame
{
    BeastRecords beastRecords;
    Vector2 beastScroll;
    bool eligibleBeastsOnly;
    void DrawBeastCatalog()
    {
        if(beastRecords==null)beastRecords=JsonUtility.FromJson<BeastRecords>(Resources.Load<TextAsset>("Rules2024/Beasts").text);
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="features";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));
        GUILayout.Label("官方免费野兽资料",heading);
        GUILayout.Label(beastRecords.entries.Length+"种，CR≤4。"+BeastAttack.Supported.Length+"种形态已接入当前地面战斗；其他野兽效果仍待接入。",label);
        eligibleBeastsOnly=GUILayout.Toggle(eligibleBeastsOnly,"仅显示符合当前等级基础荒野形态限制的资料",label);
        GUILayout.Label("飞行、立体攀爬及掘穴暂缓，相关形态保留特性说明，使用已接入的平面移动与攻击。獾与巨獾保留毒素抗性。此筛选不包括月亮结社的额外许可。",small);
        beastScroll=GUILayout.BeginScrollView(beastScroll);
        foreach(var beast in beastRecords.entries){
            if(eligibleBeastsOnly&&!beast.EligibleForBaseWildShape(classes[11]))continue;
            GUILayout.Label(beast.name+" · "+beast.size+" · CR "+beast.challengeLabel,heading);
            GUILayout.Label("护甲 "+beast.armor+" · 生命 "+beast.hp+" · 步行 "+beast.walk+" 尺"+(beast.fly>0?" · 飞行暂缓":""),label);
            string values="";for(int i=0;i<6;i++)values+=PlayerAttributes.Names[i]+" "+beast.abilities[i]+(i==2?"\n":"  ");
            GUILayout.Label(values,small);
            GUILayout.Label("攀爬 "+beast.climb+" · 游泳 "+beast.swim+" · 掘穴 "+beast.burrow+" 尺",small);
            GUILayout.Label("特性/动作索引："+string.Join("、",beast.actionNames)+(BeastAttack.Find(beast.name)!=null?"（当前地面战斗可用）":"（效果待接入）"),small);
            if(BeastAttack.Find(beast.name)?.WoundedPrey==true)GUILayout.Label("攻击当前HP低于上限的目标时具有优势；临时生命不参与此判定。",small);
            if(beast.actionNames!=null&&Array.IndexOf(beast.actionNames,"Pack Tactics")>=0)GUILayout.Label("协同战术：目标5尺内有未失能的其他盟友时，攻击检定具有优势；不同场景或中立单位不计入。",small);
            if(beast.name=="Giant Fire Beetle")GUILayout.Label("火焰抗性；身体提供10尺明亮、外围再10尺微光，随形态和位置变化，不会被黑暗术驱散。",small);
            var attack=BeastAttack.Find(beast.name);if(attack!=null)GUILayout.Label("自然攻击触及 "+attack.Reach+"尺",small);if(attack!=null&&attack.KnockProne)GUILayout.Label("啮咬命中后使"+CreatureProfile.SizeNames[attack.ProneMaximumSize]+"或更小目标倒地。",small);
            int? hold=BeastBreathRules.FixedRounds(beast.name);if(hold.HasValue)GUILayout.Label("屏息上限 "+(hold.Value/10)+" 分钟；变形保留本次屏息已用时间，已呛水或窒息时不重新屏息。",small);
            GUILayout.Space(15);
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
