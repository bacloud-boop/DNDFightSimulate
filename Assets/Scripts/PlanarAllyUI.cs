using System;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    static readonly string[] envoyOptions={"天界复仇者","天界守护者","邪魔 · 魔鬼","气元素","土元素","火元素","水元素"};
    bool ServiceEnded(int id)=>alliesById.TryGetValue(id,out var contract)&&
        (contract.Finished||contract.Until<=worldRounds)&&ActiveService(id)==null;
    string AllySummary(AllyContract contract)
    {
        var t=contract.Terms;
        string status=contract.Finished||contract.Until<=worldRounds?
            ActiveService(contract.Unit.Id)!=null?"仍受异界誓缚约束":"等待返回原位面":
            "剩余 "+(contract.Until-worldRounds)+" 轮";
        return "异界誓盟 #"+contract.Unit.Id+" · "+contract.Unit.Name+" · "+status+"\n"+
            t.Patron+" · "+t.Task+" · "+t.Price;
    }
    void DrawPlanarAlly()
    {
        foreach(var ally in alliesById.Values.ToArray()){
            GUILayout.Label(AllySummary(ally),small);
            if(!rolling&&PlayerTurnAllowed&&!ally.Finished&&!summonTurns.Active&&GUILayout.Button("任务已完成，返回原位面",button))
            {StartCoroutine(FinishAllyTask(ally));return;}
        }
        var t=allyDraft;
        GUILayout.Label("施法10分钟。填写认识的异界存在，以及希望派来的使者姓名（可留空）。",small);
        t.Patron=GUILayout.TextField(t.Patron,40,fieldStyle);
        t.Requested=GUILayout.TextField(t.Requested,40,fieldStyle);
        GUILayout.Label("代为裁定实际来使 · 使用六环灵魄数据，升环不会增强。",small);
        t.Template=GUILayout.SelectionGrid(t.Template,envoyOptions,2,button);
        var stats=CreateEnvoy(t,directCastingClass).Unit;
        GUILayout.Label("HP "+stats.MaxHp+" · AC "+stats.Armor+" · "+stats.Spaces+"×"+stats.Spaces+"格",small);
        DrawSurveyPoint("60尺内空位左上格");
        DrawSummonHitDiceChoices(AllyName);
        GUILayout.Label("约定的任务与期限，最多10天。",small);
        t.Task=GUILayout.TextField(t.Task,90,fieldStyle);
        t.Quantity=IntegerField(t.Quantity,false);
        t.TimeUnit=GUILayout.SelectionGrid(t.TimeUnit,new[]{"分钟","小时","天"},3,button);
        t.Discount=GUILayout.SelectionGrid(t.Discount,new[]{"一般任务","无危险任务"},2,button);
        GUILayout.Label("参考报酬 "+Math.Max(0,t.Fee)+" 金币。留空按参考价，另可写明赠礼、免除或自定价格，仅记入协议。",small);
        t.Payment=GUILayout.TextField(t.Payment,70,fieldStyle);
        t.Language=GUILayout.SelectionGrid(t.Language,new[]{"不懂语言","语言不通","共同语言"},3,button);
        t.Sign=GUILayout.Toggle(t.Sign,"使用双方能看见的手语",label);
        t.Accepted=GUILayout.Toggle(t.Accepted,"代为裁定使者同意协议与报酬",label);
        t.Assist=GUILayout.Toggle(t.Assist,"协议包含协助战斗，否则默认闪避",label);
        GUILayout.Label("使者抵达时重新检查落位和沟通。无法沟通或未达成协议时，使者会尝试立即离去。",small);
    }
}
