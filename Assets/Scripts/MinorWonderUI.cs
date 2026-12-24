using UnityEngine;

public sealed partial class TrainingGame
{
    string wonderDraft="",wonderText="";
    int wonderMode;
    EquipmentObjectRecord wonderItem;
    MinorWonder wonderReplace;
    bool wonderVisual;
    void ResetWonders()
    {
        activeWonders.Clear();
        ChooseWonder("",0);
    }
    void ChooseWonder(string name,int mode)
    {
        wonderDraft=name;
        wonderMode=mode;
        wonderText="";
        wonderReplace=null;
        wonderItem=null;
        wonderVisual=false;
    }
    MinorWonder CaptureWonder(string name)
    {
        bool selected=wonderDraft==name;
        var option=wonders[name][selected?wonderMode:0];
        return new MinorWonder{Spell=name,Option=option,Cell=SelectedSpellPoint(),Scene=map.SceneOf(0),
            Detail=selected?wonderText.Trim():"",Replace=selected?wonderReplace:null,
            Visual=selected&&wonderVisual,Item=selected&&option.Kind==WonderKind.Mark?wonderItem:null};
    }
    void DrawWonder(string name)
    {
        if(wonderDraft!=name)ChooseWonder(name,0);
        var options=wonders[name];
        int mode=GUILayout.SelectionGrid(wonderMode,System.Array.ConvertAll(options,o=>o.Title),2,button);
        if(mode!=wonderMode)ChooseWonder(name,mode);
        var current=options[mode];
        GUILayout.Label(current.Hint,small);
        if(current.Kind==WonderKind.Environment)return;
        if(current.Kind==WonderKind.Mark){
            SyncEquipmentObjects();
            if(GUILayout.Button((wonderItem==null?"✓ ":"")+"标记表面",button))wonderItem=null;
            foreach(var item in equipmentObjects.Objects)
                if(EquipmentObjectPose(item,out var pose)&&!pose.Hidden&&!pose.Melded&&!item.Destroyed&&HeatDistance(pose)<=10&&
                    GUILayout.Button((item==wonderItem?"✓ ":"")+"标记 "+item.Name,button))wonderItem=item;
        }
        if(!current.OnCaster&&wonderItem==null){
            GUILayout.Label("目标格 · 列 / 行",small);
            visionColumn=IntegerField(visionColumn,false);
            visionRow=IntegerField(visionRow,false);
        }
        if(current.Kind!=WonderKind.Voice){
            GUILayout.Label(current.Kind==WonderKind.Forecast?"未来24小时天气裁定（留空沿用室外风暴设置）":"效果描述或声音内容",small);
            wonderText=GUILayout.TextField(wonderText,100,fieldStyle);
            if(wonderText.Trim()!=""&&current.Kind!=WonderKind.Sound&&performances.Count>0)
                wonderVisual=GUILayout.Toggle(wonderVisual,"可见事件 · 匹配同名的视觉触发条件",label);
        }
        if(current.Rounds>0&&WonderFull(name)){
            GUILayout.Label("已有三项持续效果，选择要替换的一项。",small);
            foreach(var w in activeWonders)
                if(w.Spell==name&&LiveWonder(w)&&GUILayout.Button((w==wonderReplace?"✓ ":"")+w.Label,button))wonderReplace=w;
        }
    }
    void DrawActiveWonders()
    {
        foreach(var w in activeWonders){
            if(!LiveWonder(w))continue;
            string where=WonderLocation(w,out var cell,out int scene)&&scene==map.Scene?
                " · ("+(cell.x+1)+", "+(cell.y+1)+")":"";
            GUILayout.Label(w.Label+where+" · "+(w.Turns>0?(w.Turns==1?"本回合末消失":"下个自己回合末消失"):
                "剩余"+(w.Until-worldRounds)+"轮"),small);
        }
    }
    void DrawWonderMarkers(Rect board)
    {
        foreach(var w in activeWonders){
            if(!LiveWonder(w)||w.Option.OnCaster||!WonderLocation(w,out var cell,out int scene)||scene!=map.Scene||!map.Inside(cell,1))continue;
            var rect=BodyRect(board,cell,1);
            Fill(rect,new Color(.28f,.81f,.75f,.33f));
            GUI.Label(rect,w.Option.Kind==WonderKind.Mark?"印":"奇",centered);
        }
        if(panel=="spells"&&selectedSpellName!=null&&wonders.ContainsKey(selectedSpellName)){
            var preview=CaptureWonder(selectedSpellName);
            if(!preview.Option.OnCaster&&WonderError(preview)==""&&WonderLocation(preview,out var cell,out int scene)&&scene==map.Scene)
                Fill(BodyRect(board,cell,1),new Color(.9f,.76f,.34f,.4f));
        }
    }
}
