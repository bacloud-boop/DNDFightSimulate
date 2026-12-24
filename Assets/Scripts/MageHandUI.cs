using UnityEngine;

public sealed partial class TrainingGame
{
    string handColumn="1",handRow="1";
    void ResetMageHand()
    {
        spectralHand=null;
        handColumn=handRow="1";
        foreach(var choice in new[]{handCast,handMove}){
            choice.Mode=0;choice.Dive=false;choice.Item=null;
        }
    }
    HandPlan CaptureHand(bool casting)
    {
        var c=casting?handCast:handMove;
        var cell=SelectedSpellPoint();
        if(!casting){
            int.TryParse(handColumn,out int x);int.TryParse(handRow,out int y);
            cell=new Vector2Int(x-1,y-1);
        }
        return new HandPlan{Mode=c.Mode,Item=c.Item,Dive=c.Dive,Cell=cell};
    }
    void DrawHandChoices(bool casting)
    {
        var c=casting?handCast:handMove;
        if(casting){
            GUILayout.Label("生成位置 · 列 / 行，可立即操作一件物品。",small);
            visionColumn=IntegerField(visionColumn,false);
            visionRow=IntegerField(visionRow,false);
        }else{
            handColumn=IntegerField(handColumn,false);handRow=IntegerField(handRow,false);
        }
        c.Dive=GUILayout.Toggle(c.Dive,"潜水 · 每次升降花费手的5尺移动力",label);
        int mode=GUILayout.SelectionGrid(c.Mode,handOperations,2,button);
        if(mode!=c.Mode){c.Mode=mode;c.Item=null;}
        var choice=CaptureHand(casting);
        if(mode==1||mode==3){
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)
                if(HandTarget(choice,item)&&GUILayout.Button((c.Item==item?"✓ ":"")+item.Name+" #"+item.Id+
                    (mode==1?" · "+WeightUnits.Format(HandWeight(item)):item.Covered?" · 揭开":" · 遮盖"),button))c.Item=item;
        }
        if(casting)return;
        string error=HandError(choice,false);
        if(error!=""){GUILayout.Label(error,small);return;}
        if(spectralHand.StartTurn==terrainTurn){GUILayout.Label("下个自己回合起可操控。",small);return;}
        bool old=GUI.enabled;
        GUI.enabled=old&&!rolling&&!reactionPending&&PlayerTurnAllowed&&terrainActor==0&&!summonTurns.Active&&
            (combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
        if(GUILayout.Button("操控 · "+HandCost(choice)+" / 30尺（魔法动作）",button)&&UseMageHand(choice,false)){
            c.Mode=0;c.Item=null;
        }
        GUI.enabled=old;
    }
    void DrawHandControls()
    {
        var h=spectralHand;
        if(h==null||h.Scene!=map.Scene||worldRounds>=h.Until)return;
        GUILayout.Label("法师之手 · "+(h.Cell.x+1)+"列"+(h.Cell.y+1)+"行 · "+(h.Underwater?"潜水":"陆地／水面")+
            " · "+(h.Item?.Name??"空手")+" · 剩余"+(h.Until-worldRounds)+"轮",small);
        DrawHandChoices(false);
    }
    void DrawHandMarker(Rect board)
    {
        var h=spectralHand;
        if(h==null||h.Scene!=map.Scene||worldRounds>=h.Until)return;
        var rect=CellRect(board,h.Cell);
        Fill(rect,new Color(.38f,.7f,.96f,.45f));
        GUI.Label(rect,h.Underwater?"潜手":"手",centered);
    }
}
