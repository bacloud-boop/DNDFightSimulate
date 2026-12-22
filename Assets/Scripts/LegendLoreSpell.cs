using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string LegendName="Legend Lore";
    static readonly string[] legendKinds={"人物","地点","物件"};
    int legendKind;
    string legendSubject="",legendClues="";
    bool legendary;
    AudioClip failedLegend;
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
            if(!ReferenceEquals(sfx,null)&&!ActorDeafened(0)){
                if(failedLegend==null)failedLegend=FallingBrass();
                sfx.pitch=1;sfx.PlayOneShot(failedLegend);
            }
            yield break;
        }
        oracleSessions.Add(new OracleSession{Name=LegendName,Title="通晓传奇",Question=topic,Remaining=1,Until=long.MaxValue});
        history.Insert(0,"通晓传奇 · "+topic+"，请在法术面板记录获得的传说。");
    }
    static AudioClip FallingBrass()
    {
        const int rate=44100;
        var data=new float[rate*2];
        var notes=new[]{207.65f,196f,185f,164.81f};
        float phase=0;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)rate;
            int k=Mathf.Min(3,(int)(t/.4f));
            float elapsed=t-k*.4f;
            float gain=Mathf.Min(1,elapsed*40)*Mathf.Min(1,((k==3?.8f:.4f)-elapsed)*12);
            float pitch=notes[k]-(k==3?elapsed*19+2*Mathf.Sin(28*t):0);
            phase+=2*Mathf.PI*pitch/rate;
            data[i]=gain*(.15f*Mathf.Sin(phase)+.08f*Mathf.Sin(2*phase)+.045f*Mathf.Sin(3*phase)+.025f*Mathf.Sin(4*phase));
        }
        var clip=AudioClip.Create("Legend",data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
}
