using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly GlibnessEffect glibness=new GlibnessEffect();
    bool glibnessPending;int glibnessDecision;string glibnessOriginal="";
    sealed class GlibnessCheck {public int Die;public bool Replaced;}
    string GlibnessError(bool self)=>!self?"花言巧语只能作用于自身。":!GlibnessEffect.ValidTime(worldRounds)?"世界时间超出范围。":"";
    void ApplyGlibness(int actor)
    {
        if(!glibness.Apply(actor,worldRounds))return;
        history.Insert(0,"花言巧语："+TransitActorName(actor)+"在1小时内可将魅力属性／技能／工具检定的骰值替换为15；魔法测谎反馈为诚实。无需专注，不改变攻击或豁免。");dice="花言巧语 · 持续1小时";
    }
    IEnumerator ChooseGlibnessCheck(int ability,int original,GlibnessCheck result)
    {
        result.Die=original;if(!glibness.CanReplace(0,ability,worldRounds))yield break;
        glibnessOriginal="保留本次采用骰值 "+original+"，或替换为15？其他调整值及指引术仍正常相加；不是将最终总值设为15。";
        glibnessDecision=0;glibnessPending=true;
        try{
            while(glibnessDecision==0)yield return null;
            result.Replaced=glibnessDecision==1&&glibness.CanReplace(0,ability,worldRounds);
            result.Die=glibness.CheckDie(0,ability,original,result.Replaced,worldRounds);
        }finally{glibnessPending=false;glibnessOriginal="";}
    }
    string GlibnessStatus(int actor)=>glibness.MagicReportsTruthful(actor,worldRounds)?" · 花言巧语：魅力检定可选15／魔法测谎诚实":"";
    void DrawGlibnessPrompt()
    {
        Surface(new Rect(430,250,740,350),paperTexture);GUILayout.BeginArea(new Rect(460,280,680,290));
        GUILayout.Label("花言巧语 · 魅力检定",heading);GUILayout.Label(glibnessOriginal,label);
        if(GUILayout.Button("将骰值替换为15",button))glibnessDecision=1;
        if(GUILayout.Button("保留原采用骰值",button))glibnessDecision=2;
        GUILayout.EndArea();
    }
}
