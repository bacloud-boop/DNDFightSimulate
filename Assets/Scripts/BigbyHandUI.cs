using UnityEngine;

public sealed partial class TrainingGame
{
    readonly GridInput palmDest=new GridInput();
    int palmMode,palmTarget=-1;
    string palmPushFeet="30";
    bool palmCarry=true,palmMove;
    PalmOrder CopyPalm(bool first)
    {
        var from=first?SelectedSpellPoint():palm.Cell;
        return new PalmOrder{Origin=from,To=palmMove?palmDest.Cell:from,Actor=palmTarget,
            Push=int.TryParse(palmPushFeet,out int n)?n:-1,Mode=(PalmMode)palmMode,Carry=palmCarry};
    }
    void DrawPalm(bool first)
    {
        if(first)DrawSurveyPoint("巨手起点 · 2×2左上格");
        palmMode=GUILayout.SelectionGrid(palmMode,new[]{"护身掌","金刚拳","飞击掌","擒拿掌","挤压","仅移动"},3,button);
        if(palmMode==(int)PalmMode.Crush)return;
        palmMove=GUILayout.Toggle(palmMove,"指挥巨手移动",button);
        if(palmMove)DrawGridInput(palmDest,"巨手终点 · 左上格");
        if(!first&&PalmGrip().HasValue)palmCarry=GUILayout.Toggle(palmCarry,"携带被擒者 · 小型及以上每尺多耗1尺",button);
        var c=CopyPalm(first);
        if(c.Mode==PalmMode.Push){
            GUILayout.Label("推离尺数 · 最高5＋5×施法调整值",small);
            palmPushFeet=IntegerField(palmPushFeet,false);
        }
        if(c.Mode!=PalmMode.Guard&&c.Mode!=PalmMode.Move&&map.Inside(c.To,2))
            DrawMotionTargets(ref palmTarget,id=>PalmTarget(c.To,id,c.Mode));
    }
    void DrawPalmControl()
    {
        if(!PalmActive||map.Scene!=palm.Scene)return;
        GUILayout.Label("毕格比之手 · AC20 · HP "+palm.Hp+(palm.Guard?" · 护身掌":""),heading);
        if(!combat.Aftermath&&combat.PlayerCanAct&&!PlayerInBeastForm&&!map.IsContained(true)){
            var w=fighter.AttacksRemaining>0?actionWeapon:selectedWeapon;
            int range=BattleMap.BodyDistance(map.Player,map.PlayerSpaces,palm.Cell,2);
            if(w!=null&&range<=w.MaxRangeFeet&&!WallBetween(map.Player,map.PlayerSpaces,palm.Cell,2)&&
                !rolling&&GUILayout.Button("武器攻击巨手",button))StartObjectStrike(new WallTarget{Distance=range},w,palm);
        }
        CleanVine();
        int? held=PalmGrip();
        if(held.HasValue&&GUILayout.Button("免费释放 "+TransportName(held.Value),button))ReleaseVine(held.Value);
        if(palm.Turn==terrainTurn)return;
        DrawPalm(false);
        var order=CopyPalm(false);
        string error=PalmError(order,false);
        if(error!="")GUILayout.Label(error,small);
        else if(MotionReady&&GUILayout.Button("指挥巨手 · 附赠动作",button))StartCoroutine(OrderPalm(order,false));
    }
}
