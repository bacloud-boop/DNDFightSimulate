using UnityEngine;

public sealed partial class TrainingGame
{
    static readonly string[] plantRequests={"仅交谈","疏通植被","形成困难地形"};
    void DrawPlantSpeech()
    {
        plantRequest=GUILayout.SelectionGrid(plantRequest,plantRequests,2,button);
        GUILayout.Label("固定在施法位置周围30尺。点选预览图可标出没有植物的格子。疏通只消除植物造成的困难地形，不会解除束缚、荆棘伤害或四倍消耗。",small);
        if(GUILayout.Button("清空无植物标记",button))barrenCells.Clear();
        var board=GUILayoutUtility.GetRect(320,320,GUILayout.ExpandWidth(false));
        DrawMap(board,false);
        var e=Event.current;
        if(e.type!=EventType.MouseDown||e.button!=0||!board.Contains(e.mousePosition))return;
        var p=new Vector2Int((int)((e.mousePosition.x-board.x)*map.Size/board.width),
            (int)((e.mousePosition.y-board.y)*map.Size/board.height));
        if(PlantReach(p)&&PlantGround(p)&&!barrenCells.Add(p))barrenCells.Remove(p);
        e.Use();
    }
    void DrawPlantAudiences(Rect board)
    {
        foreach(var a in audiences){
            if(a.Scene!=map.Scene||a.Until<=worldRounds)continue;
            foreach(var p in a.Vegetation)Fill(CellRect(board,p),a.Mode==2?
                new Color(.24f,.43f,.11f,.45f):new Color(.66f,.94f,.37f,.17f));
        }
        if(panel!="spells"||selectedSpellName!=PlantSpeechSpell)return;
        var draft=PlanPlantSpeech();
        foreach(var p in draft.Area)Fill(CellRect(board,p),draft.Vegetation.Contains(p)?
            new Color(.52f,.9f,.32f,.42f):new Color(.9f,.82f,.43f,.19f));
    }
    void DrawPlantDialogue()
    {
        if(audiences.Count==0)return;
        audiences.RemoveAll(a=>a.Until<=worldRounds);
        bool old=GUI.enabled,first=true;
        foreach(var a in audiences){
            if(a.Scene!=map.Scene)continue;
            if(first){
                GUILayout.Label("植物交谈 · 可请枝叶配合，不能让植物拔根移动。具体动作由玩家裁定。",small);
                plantWords=GUILayout.TextField(plantWords,120,fieldStyle);
                first=false;
            }
            GUILayout.Label(plantRequests[a.Mode]+" · "+a.Vegetation.Count+"格 · 剩余"+(a.Until-worldRounds)+"轮",small);
            bool ready=old&&!rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&PlantsHear(a);
            GUI.enabled=ready&&!ActorDeafened(0);
            if(GUILayout.Button("询问过去一天的情况",button))AskPlants(a,false);
            GUI.enabled=ready&&!string.IsNullOrWhiteSpace(plantWords);
            if(GUILayout.Button("向植物发出简单指令",button))AskPlants(a,true);
            GUI.enabled=old;
        }
    }
}
