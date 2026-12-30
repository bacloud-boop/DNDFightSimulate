using UnityEngine;

public sealed partial class TrainingGame
{
    readonly GridInput gateNear=new GridInput(),gateFar=new GridInput(),gateAim=new GridInput();
    int nearFace,farFace,shootEnd;
    static readonly string[] gateFacing={"↑ 上","→ 右","↓ 下","← 左"};
    GatePair CopyGates()=>new GatePair{
        A=new Portal{Anchor=gateNear.Cell,Direction=nearFace},
        B=new Portal{Anchor=gateFar.Cell,Direction=farFace}};
    void DrawGateSettings(bool first)
    {
        if(first)DrawGridInput(gateNear,"近门 · 10尺内2×2左上格");
        else GUILayout.Label("近门朝向",small);
        nearFace=GUILayout.SelectionGrid(nearFace,gateFacing,4,button);
        if(first)DrawGridInput(gateFar,"远门 · 500尺内2×2左上格");
        else GUILayout.Label("远门朝向",small);
        farFace=GUILayout.SelectionGrid(farFace,gateFacing,4,button);
    }
    void DrawGateControls()
    {
        if(!GateActive)return;
        GUILayout.Label("秘法门 · 从箭头一侧进入",heading);
        DrawGateSettings(false);
        if(MotionReady&&GUILayout.Button("改变朝向 · 附赠动作",button))RotateGate(nearFace,farFace);
        if(combat.Aftermath||PlayerInBeastForm)return;
        var w=fighter.AttacksRemaining>0?actionWeapon:selectedWeapon;
        if(w==null||w.IsMelee)return;
        shootEnd=GUILayout.SelectionGrid(shootEnd,new[]{"近门射入","远门射入"},2,button);
        DrawGridInput(gateAim,"隔门射击 · 出口外的目标格");
        var shot=PlanGateShot(gateAim.Cell,shootEnd==0);
        if(shot==null){GUILayout.Label("射手和目标格须分别位于两门正面，弹道不能穿墙。",small);return;}
        GUILayout.Label(w.Name+" · 两段合计"+shot.Range+"尺 · 按不可见目标攻击",small);
        if(MotionReady&&GUILayout.Button("向指定格射击 · 攻击动作",button))FireGateShot(w,shot);
    }
    void DrawGateMarkers(Rect board)
    {
        if(!GateActive)return;
        void Mark(Portal end,string title,Color ink){
            var rect=BodyRect(board,end.Anchor,2);
            Fill(rect,new Color(ink.r,ink.g,ink.b,.18f));
            bool vertical=end.Normal.x!=0;
            Fill(vertical?new Rect(rect.x+rect.width/2-2,rect.y,4,rect.height):
                new Rect(rect.x,rect.y+rect.height/2-2,rect.width,4),ink);
            GUI.Label(new Rect(rect.x+rect.width*.25f*end.Normal.x,rect.y+rect.height*.25f*end.Normal.y,rect.width,rect.height),
                title+gateFacing[end.Direction].Substring(0,1),new GUIStyle(centered){normal={textColor=Color.white}});
        }
        Mark(gates.A,"近",new Color(.22f,.78f,.95f,1));Mark(gates.B,"远",new Color(1,.67f,.16f,1));
    }
}
