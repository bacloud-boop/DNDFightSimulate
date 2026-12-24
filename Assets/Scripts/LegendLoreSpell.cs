using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string LegendName="Legend Lore";
    static readonly string[] legendKinds={"人物","地点","物件"};
    int legendKind;
    string legendSubject="",legendClues="";
    bool legendary;
    void DrawLegend()
    {
        legendKind=GUILayout.SelectionGrid(legendKind,legendKinds,3,button);
        GUILayout.Label("名称或描述",small);
        string subject=GUILayout.TextField(legendSubject,fieldStyle);
        if(subject!=legendSubject){legendary=false;legendSubject=subject;}
        GUILayout.Label("已知线索（可留空）",small);legendClues=GUILayout.TextField(legendClues,fieldStyle);
        legendary=GUILayout.Toggle(legendary,"裁定该对象有名望",label);
        GUILayout.Label("知之越多，传说可越具体。完成施法后在法术面板填写裁定的答复。",small);
    }
    string LegendError()=>minuteCast?.Name==LegendName?"正在施放通晓传奇。":
        string.IsNullOrWhiteSpace(legendSubject)?"请填写对象。":worldRounds>long.MaxValue-101?"世界时间超出范围。":"";
    string LegendTopic()=>legendKinds[legendKind]+" · "+legendSubject.Trim()+
        (string.IsNullOrWhiteSpace(legendClues)?"":" · 线索 "+legendClues.Trim());
    IEnumerator ResolveLegend(string topic,bool famous)
    {
        if(!famous){
            history.Insert(0,"通晓传奇 · "+topic+"没有名望，只听到悲伤的长号声。");
            yield break;
        }
        oracleSessions.Add(new OracleSession{Name=LegendName,Title="通晓传奇",Question=topic,Remaining=1,Until=long.MaxValue});
        history.Insert(0,"通晓传奇 · "+topic+"，请在法术面板记录获得的传说。");
    }
}
