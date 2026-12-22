using UnityEngine;

public sealed partial class TrainingGame
{
    string nextImageLook="";
    void DrawImageChoices(string name)
    {
        GUILayout.Label("左上角列／行 · 向右下延伸",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        if(name==MinorImage)minorMode=GUILayout.SelectionGrid(minorMode,new[]{"物件影像","声音"},2,button);
        bool audio=name==MinorImage&&minorMode==1;
        int limit=ImageLimit(name);
        if(limit>1){
            var sizes=new string[limit];
            for(int i=0;i<limit;i++)sizes[i]=(i+1)*5+"尺";
            imageSize=1+GUILayout.SelectionGrid(Mathf.Clamp(imageSize,1,limit)-1,sizes,limit,button);
        }
        if(!audio){
            GUILayout.Label(name==ProgramName?"预设表演内容与外观":name==MajorImage?"外观、气味及温度描述":"影像外观",small);
            imageDescription=GUILayout.TextField(imageDescription,100,fieldStyle);
            imageOpaque=GUILayout.Toggle(imageOpaque,"填满区域并遮挡未识破者的视线",label);
        }
        if(audio||name==MajorImage||name==ProgramName){
            GUILayout.Label(audio?"声音内容与音量（耳语至尖叫）":"附加声音（可留空）",small);
            imageSound=GUILayout.TextField(imageSound,100,fieldStyle);
            if(name!=ProgramName)continuousSound=GUILayout.Toggle(continuousSound,"持续发声（取消后可在法术面板逐次发声）",label);
        }
        if(name==MajorImage&&directSlotLevel>=4)GUILayout.Label("本次无需专注，持续至解除。",small);
    }
    void DrawProjectedImages(Rect board)
    {
        foreach(var image in projections){
            if(image.Scene!=map.Scene||image.Expires<=worldRounds)continue;
            if(image.Land!=null){DrawLandscape(board,image,false);continue;}
            var rect=BodyRect(board,image.Cell,image.Size);
            Fill(rect,image.SoundOnly?new Color(.92f,.69f,.26f,.44f):new Color(.45f,.3f,.85f,image.Opaque?.55f:.31f));
            GUI.Label(rect,image.IsDouble?"影":image.SoundOnly?"声":"幻",centered);
        }
        DrawLandscapePreview(board);
        if(panel!="spells"||!VisionPoint(out var cell)||
            selectedSpellName!=MinorImage&&selectedSpellName!=SilentImage&&selectedSpellName!=MajorImage&&selectedSpellName!=ProgramName)return;
        var draft=ImageDraft(selectedSpellName);
        if(cell.x+draft.Size<=map.Size&&cell.y+draft.Size<=map.Size)
            Fill(BodyRect(board,cell,draft.Size),new Color(.68f,.54f,.98f,.42f));
    }
    void DrawImageControls()
    {
        if(projections.Count==0)return;
        if(projections.Exists(i=>i.Name==SilentImage||i.Name==MajorImage)){
            GUILayout.Label("幻影移动 · 目标列／行及新外观（留空保持）",small);
            visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
            nextImageLook=GUILayout.TextField(nextImageLook,100,fieldStyle);
        }
        foreach(var image in projections.ToArray()){
            string duration=image.Expires==long.MaxValue?"持续至解除":"剩余 "+(image.Expires-worldRounds)+" 轮";
            GUILayout.Label(image.Title+" "+ImagePosition(image)+" · "+duration+" · "+
                (image.SoundOnly?image.Sound:image.Description)+(RecognizesImage(-1,image)?" · 木桩已识破":""),small);
            if(image.Land!=null){
                GUILayout.Label("场内"+image.Land.Cells.Count+"格 · "+(image.Land.Obvious?"触感明显":"可调查")+
                    (image.Sound==""?"":" · "+image.Sound),small);
                continue;
            }
            if(image.Name==ProgramName)continue;
            if(image.IsDouble){DrawDoubleActions(image);continue;}
            bool old=GUI.enabled;
            if(image.Name!=MinorImage){
                bool valid=VisionPoint(out var cell);
                string error=valid?ImagePlacement(image,cell,true):"请输入合法列与行。";
                GUI.enabled=old&&error==""&&CanControlImage(image)&&(combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
                if(GUILayout.Button("移动幻影（魔法动作）",button)&&MoveImage(image,cell,nextImageLook))nextImageLook="";
                if(error!="")GUILayout.Label(error,small);
            }
            GUI.enabled=old&&CanControlImage(image);
            if(image.Name==MajorImage){
                image.Sound=GUILayout.TextField(image.Sound,100,fieldStyle);
                image.Continuous=GUILayout.Toggle(image.Continuous,"持续发声",label);
            }
            if(image.Sound!=""&&!image.Continuous&&GUILayout.Button("发出声音 · "+image.Sound,button))EmitImageSound(image);
            GUI.enabled=old;
        }
    }
}
