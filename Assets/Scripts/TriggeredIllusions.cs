using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string ProgramName="Programmed Illusion",MouthName="Magic Mouth";
    enum Cue { Movement,Speech,Visual,Sound }
    static readonly string[] cueLabels={"可见生物移动","说话或声音施法","自定义视觉事件","自定义声音事件"};
    sealed class Performance
    {
        public Cue Trigger;
        public string Condition,Voice;
        public int Rounds,Slot;
        public bool Repeat;
        public long Ready,Ends;
        public EquipmentObjectRecord Object;
        public Projection Image;
        public bool Mouth=>Object!=null;
        public string Title=>Mouth?"魔嘴术 · "+Object.Name:"预置幻象 · "+ImagePosition(Image);
    }
    readonly List<Performance> performances=new List<Performance>();
    int cueMode,mouthItem;
    bool mouthRepeats;
    string cueCondition="",cueRounds="1",mouthVolume="正常";
    void ResetPerformances()
    {
        performances.Clear();cueMode=mouthItem=0;mouthRepeats=false;
        cueCondition="";cueRounds="1";mouthVolume="正常";
    }
    bool MouthAllowed(EquipmentObjectRecord item)
    {
        if(item==null||item.Destroyed||item.AnimatedActor.HasValue||!EquipmentObjectPose(item,out var pose)||
            pose.Carrier.HasValue&&pose.Carrier!=0||HeatDistance(pose)>30||!ItemVisible(item,pose))return false;
        return !WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(pose.X/5+.5,pose.Y/5+.5));
    }
    string PerformanceError(bool mouth)
    {
        if(cueMode>=2&&string.IsNullOrWhiteSpace(cueCondition))return "请描述触发事件。";
        if(!int.TryParse(cueRounds,out int rounds)||rounds<1||rounds>(mouth?100:50))
            return "持续轮数应为1至"+(mouth?100:50)+"的整数。";
        if(worldRounds>long.MaxValue-160)return "世界时间超出范围。";
        if(!mouth)return ImageError(ProgramName,6);
        if(minuteCast?.Name==MouthName)return "正在施放魔嘴术，请继续或取消。";
        if(!MouthAllowed(equipmentObjects.Find(mouthItem)))return "请选择30尺内可见、没有被其他生物穿戴或携带的物件。";
        if(string.IsNullOrWhiteSpace(imageSound)||SendingWords(imageSound)>25)return "请填写1至25词的留言。";
        return string.IsNullOrWhiteSpace(mouthVolume)?"请填写留言音量。":"";
    }
    Performance CapturePerformance(bool mouth)
    {
        int.TryParse(cueRounds,out int rounds);
        return new Performance{Trigger=(Cue)cueMode,Condition=cueMode>=2?cueCondition.Trim():cueLabels[cueMode],
            Voice=mouthVolume.Trim(),Rounds=rounds,Repeat=mouthRepeats,Object=mouth?equipmentObjects.Find(mouthItem):null,
            Image=mouth?new Projection{Name=MouthName,Size=1,Description="",Sound=imageSound.Trim()}:ImageDraft(ProgramName)};
    }
    void PlaceProgram(Performance effect,int caster,int slot=6)
    {
        effect.Slot=slot;
        var image=effect.Image;
        if(ImagePlacement(image,image.Cell,false)!="")return;
        image.Dc=RouteSaveDc(caster);
        performances.Add(effect);
        history.Insert(0,effect.Title+"等待触发 · "+effect.Condition);
    }
    IEnumerator PlaceMouth(Performance effect,int slot=2)
    {
        effect.Slot=slot;
        if(!MouthAllowed(effect.Object)){history.Insert(0,"魔嘴术失败，目标物件已不合法。");yield break;}
        performances.Add(effect);
        history.Insert(0,effect.Title+"等待触发 · "+effect.Condition);
        yield break;
    }
    bool PerformanceSource(Performance effect,out double x,out double y,out int scene)
    {
        var image=effect.Image;
        x=image.Cell.x;y=image.Cell.y;scene=image.Scene;
        if(!effect.Mouth)return true;
        if(effect.Object.Destroyed||!EquipmentObjectPose(effect.Object,out var pose)||pose.Melded||pose.Hidden)return false;
        x=pose.X/5;y=pose.Y/5;scene=pose.Scene;
        return scene>=0;
    }
    void RefreshPerformances()
    {
        for(int i=performances.Count-1;i>=0;i--){
            var effect=performances[i];
            if(!effect.Mouth)continue;
            if(effect.Object.Destroyed||!effect.Repeat&&effect.Ends>0&&worldRounds>=effect.Ends)performances.RemoveAt(i);
        }
    }
    bool CueReaches(Performance effect,Cue cue,int scene,Vector2Int origin,int size)
    {
        if(effect.Trigger!=cue||worldRounds<effect.Ready||effect.Mouth&&effect.Ends>0&&!effect.Repeat||
            !PerformanceSource(effect,out double x,out double y,out int targetScene)||scene!=targetScene)return false;
        int n=effect.Image.Size;
        double ax=Math.Max(x,Math.Min(origin.x,x+n-1)),ay=Math.Max(y,Math.Min(origin.y,y+n-1));
        double bx=Math.Max(origin.x,Math.Min(ax,origin.x+size-1)),by=Math.Max(origin.y,Math.Min(ay,origin.y+size-1));
        if(Math.Round(VisionState.Distance(ax*5,ay*5,bx*5,by*5))>30)return false;
        if(cue==Cue.Speech||cue==Cue.Sound)return !silence.BlocksSound(ax,ay,bx,by,worldRounds);
        if(WallSight(ax*5,ay*5,bx*5,by*5))return false;
        return cue!=Cue.Movement||scene!=0||vision.Quality(ax*5,ay*5,bx*5,by*5,0,worldRounds,0,false)<2;
    }
    bool StartPerformance(Performance effect,Cue cue,int scene,Vector2Int origin,int size)
    {
        if(worldRounds>long.MaxValue-150||!CueReaches(effect,cue,scene,origin,size))return false;
        var image=effect.Image;
        effect.Ends=worldRounds+effect.Rounds;
        effect.Ready=effect.Mouth?effect.Ends:effect.Ends+100;
        if(effect.Mouth){
            PerformanceSource(effect,out double x,out double y,out image.Scene);
            image.Cell=new Vector2Int((int)Math.Round(x),(int)Math.Round(y));
            history.Insert(0,effect.Title+"开始以施法者的声音复述，音量为"+effect.Voice+"。");
            EmitImageSound(image);
        }else{
            // Reuse the same identity across performances so an observer retains recognition.
            projections.Remove(image);
            image.Expires=effect.Ends;image.Examined=false;
            projections.Add(image);RevealImageContact(image);
            history.Insert(0,effect.Title+"开始表演 · "+image.Description);
            if(image.Sound!="")EmitImageSound(image);
        }
        return true;
    }
    void CueSpeech(int actor)
    {
        if(performances.Count==0||!map.SceneBody(actor,out var cell,out int size))return;
        foreach(var effect in performances)StartPerformance(effect,Cue.Speech,map.SceneOf(actor),cell,size);
    }
    void CueMovement(int actor,Vector2Int from,Vector2Int to,int size,bool landing)
    {
        if(performances.Count==0||from==to||!LaughterAlive(actor)||ActorInvisible(actor))return;
        foreach(var effect in performances){
            if(effect.Trigger!=Cue.Movement||worldRounds<effect.Ready)continue;
            if(landing)StartPerformance(effect,Cue.Movement,map.SceneOf(actor),to,size);
            else foreach(var p in BattleMap.MovementAnchors(from,to))
                if(StartPerformance(effect,Cue.Movement,map.SceneOf(actor),p,size))break;
        }
    }
}
