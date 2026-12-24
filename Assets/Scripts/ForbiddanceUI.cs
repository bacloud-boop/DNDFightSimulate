using UnityEngine;

public sealed partial class TrainingGame
{
    void ChooseSpeakers(ForbidArea area)
    {
        GUILayout.Label("入场时尝试说口令的生物 · 开口会解除躲藏，屏息时会呛水",small);
        foreach(int id in BreathActors()){
            bool allowed=HasPassword(area.Authorized,id);
            if(GUILayout.Toggle(allowed,TransitActorName(id),label))area.Authorized[id]=FriendsIdentity(id);
            else area.Authorized.Remove(id);
        }
    }
    void DrawForbidChoices()
    {
        var w=forbidDraft;
        GUILayout.Label("点选陆地格 · 每格25平方尺，至少一格在触及范围内。",small);
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("全选可用陆地",button)){
            w.Cells.Clear();
            for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
                var p=new Vector2Int(x,y);
                if(!map.IsWater(p)&&!prohibitions.Exists(a=>a.Here(map.Scene,worldRounds+100)&&a.Cells.Contains(p)))w.Cells.Add(p);
            }
        }
        if(GUILayout.Button("清空选区",button))w.Cells.Clear();
        GUILayout.EndHorizontal();
        var board=GUILayoutUtility.GetRect(350,350,GUILayout.ExpandWidth(false));
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            var rect=CellRect(board,p);
            var old=GUI.backgroundColor;
            bool water=map.IsWater(p),blocked=prohibitions.Exists(a=>a.Here(map.Scene,worldRounds+100)&&a.Cells.Contains(p));
            GUI.backgroundColor=water?Color.cyan:blocked?Color.red:w.Cells.Contains(p)?Color.green:Color.gray;
            string marker=BattleMap.Overlap(p,1,map.Player,map.PlayerSpaces)?"我":w.Cells.Contains(p)?"✓":"";
            if(GUI.Button(rect,new GUIContent(marker,GridName(p)))&&!water&&!blocked&&!w.Cells.Remove(p))w.Cells.Add(p);
            GUI.backgroundColor=old;
        }
        GUILayout.Label("已选 "+w.Cells.Count*25+" 平方尺 · 青色为水域，红色为已有禁制。",small);
        foreach(int type in forbidTypes){
            int flag=1<<type;
            if(GUILayout.Toggle((w.Types&flag)!=0,CreatureProfile.TypeNames[type],label))w.Types|=flag;
            else w.Types&=~flag;
        }
        w.Damage=GUILayout.SelectionGrid(w.Damage==11?0:1,new[]{"光耀","死灵"},2,button)==0?11:8;
        GUILayout.Label("口令（可留空）",small);
        w.Password=GUILayout.TextField(w.Password,32,fieldStyle);
        if(!string.IsNullOrWhiteSpace(w.Password))ChooseSpeakers(w);
    }
    void DrawForbidReport()
    {
        foreach(var w in prohibitions){
            if(!w.Here(map.Scene,worldRounds))continue;
            string types="";
            foreach(int t in forbidTypes)if(w.Affects(t))types+=(types==""?"":"、")+CreatureProfile.TypeNames[t];
            GUILayout.Label("禁制术 #"+w.Id+" · "+types+" · 5d10"+DamageTypes.Names[w.Damage]+" · "+
                (w.Until==long.MaxValue?"直至解除":(w.Until-worldRounds)+"轮"),small);
            if(w.Password!="")ChooseSpeakers(w);
        }
    }
    void DrawForbidMap(Rect board)
    {
        foreach(var w in prohibitions)if(w.Here(map.Scene,worldRounds))
            foreach(var p in w.Cells)Fill(CellRect(board,p),new Color(.75f,.28f,.85f,.23f));
        if(panel=="spells"&&selectedSpellName==ForbidName)
            foreach(var p in forbidDraft.Cells)if(map.Inside(p,1))Fill(CellRect(board,p),new Color(.34f,.94f,.54f,.32f));
    }
}
