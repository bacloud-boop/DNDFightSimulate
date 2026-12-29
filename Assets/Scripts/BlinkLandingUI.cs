using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly List<Vector2Int> blinkChoices=new List<Vector2Int>();
    readonly Dictionary<Vector2Int,string> blinkView=new Dictionary<Vector2Int,string>();
    Vector2Int? blinkChoice;
    void BuildBlinkView()
    {
        blinkView.Clear();
        int view=map.Scene;
        try{
            map.ViewScene(blinkTrip.Home);
            for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
                var p=new Vector2Int(x,y);
                if(!BlinkHomeVisible(p,1))continue;
                blinkView[p]=map.IsWater(p)?"水":"";
            }
            void Mark(int id,string glyph,bool invisible){
                if(!map.OnScene(id)||!LocationKnown(0,id)||!map.SceneBody(id,out var cell,out int n)||
                    !BlinkHomeVisible(cell,n,invisible))return;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    var at=cell+new Vector2Int(x,y);
                    if(blinkView.ContainsKey(at))blinkView[at]=glyph;
                }
            }
            Mark(-1,"桩",InvisibleWithFaerie(false));
            if(map.RescuePosition.HasValue)Mark(BattleMap.RescueId,"援",false);
            foreach(var u in map.SceneSummons)if(u.Alive)Mark(u.Id,"召",ActorInvisible(u.Id));
        }finally{map.ViewScene(view);}
    }
    void DrawBlinkLanding()
    {
        var board=new Rect(455,114,690,690);
        GUI.Label(new Rect(350,24,900,65),"闪现术 · 选择返回的空位",lightTitle);
        GUI.Label(new Rect(245,815,1110,50),"灰色为离开位面所见区域 · 亮格为10尺内可返回的左上格 · 圆点标出离开位置",centered);
        var glyph=new GUIStyle(centered){fontSize=18,normal={textColor=Color.white}};
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);var rect=CellRect(board,p);
            rect.width-=1;rect.height-=1;
            bool seen=blinkView.TryGetValue(p,out var text);
            float gray=seen?.35f:.10f;
            Fill(rect,new Color(gray,gray,gray,1));
            if(blinkChoices.Contains(p)){
                Fill(rect,new Color(.87f,.76f,.48f,1));
                if(GUI.Button(rect,p==blinkTrip.Origin?"●":"＋",button))blinkChoice=p;
            }else if(seen)GUI.Label(rect,text,glyph);
        }
    }
}
