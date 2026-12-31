using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string MinorImage="Minor Illusion",SilentImage="Silent Image",MajorImage="Major Image";
    sealed class Projection
    {
        public string Name,Description,Sound;
        public int Scene,Size,Slot;
        public Vector2Int Cell;
        public bool Opaque,Examined,Continuous;
        public Landscape Land;
        public long Dc,Expires;
        public readonly Dictionary<int,object> Known=new Dictionary<int,object>();
        public string Title=>DirectSpell.Find(Name).Chinese;
        public bool IsDouble=>Name==MisleadName||Name==ProjectName;
        public int Range=>Name==MinorImage?30:Name==SilentImage?60:120;
        public bool SoundOnly=>Name==MinorImage&&Sound!="";
        public bool Audible=>Sound!=""&&Continuous;
    }
    readonly List<Projection> projections=new List<Projection>();
    Projection focusedImage,examiningImage;
    string imageDescription="",imageSound="";
    bool imageOpaque,continuousSound=true;
    int imageSize=1,minorMode;
    static int ImageLimit(string name)=>name==ProgramName?6:name==MinorImage?1:name==SilentImage?3:4;
    static bool ImageFocus(string name,int slot)=>name==SilentImage||name==MajorImage&&slot<4;
    Projection ImageDraft(string name)
    {
        VisionPoint(out var p);
        bool audio=name==MinorImage&&minorMode==1;
        return new Projection{Name=name,Scene=map.SceneOf(0),Cell=p,Size=Mathf.Clamp(imageSize,1,ImageLimit(name)),
            Description=audio?"":imageDescription.Trim(),Opaque=!audio&&imageOpaque,
            Sound=audio||name==MajorImage||name==ProgramName?imageSound.Trim():"",Continuous=name==ProgramName||continuousSound};
    }
    string ImagePlacement(Projection image,Vector2Int cell,bool moving)
    {
        if(image.Scene!=map.SceneOf(0))return "幻象不在当前位面。";
        if(cell.x<0||cell.y<0||cell.x>map.Size-image.Size||cell.y>map.Size-image.Size)return "幻象超出地图。";
        if(map.IsContained(true)&&!BattleMap.Overlap(map.Monster,map.MonsterSpaces,cell,1))return "被吞咽时只能选择体内。";
        if(map.DistanceToCell(true,cell)>image.Range)return "超出施法距离。";
        if(WallBetween(map.Player,map.PlayerSpaces,cell,1))return "墙面阻挡路径。";
        if(image.Name==MajorImage){
            if(!moving&&VisibilityAt(true,cell,1)>=2)return "高级幻影须放在可见位置。";
            if(moving&&map.DistanceToCell(true,image.Cell)>image.Range)return "须在原幻影120尺内。";
        }
        return "";
    }
    string ImageError(string name,int slot)
    {
        if(!VisionPoint(out var p))return "请填写地图内的列和行。";
        var image=ImageDraft(name);
        if(image.Description==""&&!image.SoundOnly)return "请填写幻象内容。";
        if(name==MinorImage&&minorMode==1&&image.Sound=="")return "请填写声音。";
        if(worldRounds>long.MaxValue-100&&!(name==MajorImage&&slot>=4))return "世界时间超出范围。";
        return ImagePlacement(image,p,false);
    }
    void CastImage(Projection image,int caster,int slot)
    {
        if(image.Name==MinorImage)projections.RemoveAll(i=>i.Name==MinorImage);
        if(ImagePlacement(image,image.Cell,false)!="")return;
        image.Dc=RouteSaveDc(caster);
        image.Slot=image.Name==MinorImage?0:slot;
        image.Expires=image.Name==MajorImage&&slot>=4?long.MaxValue:worldRounds+(image.Name==MinorImage?10:100);
        if(ImageFocus(image.Name,slot)){
            focusedImage=image;
            concentrationSpell=image.Title;
            concentrationExpiresWorld=image.Expires;
            concentrationExpiresRound=int.MaxValue;
        }
        projections.Add(image);
        RevealImageContact(image);
        history.Insert(0,image.Title+" · "+(image.SoundOnly?image.Sound:image.Description)+" · "+ImagePosition(image));
        if(image.Audible)EmitImageSound(image);
    }
    void EndFocusedImage()
    {
        if(focusedImage!=null)projections.Remove(focusedImage);
        focusedImage=null;
    }
    void ResetImages()
    {
        ResetPerformances();
        terrainCorner=terrainLook=0;terrainObvious=false;terrainDetail=terrainSound="";
        focusedImage=examiningImage=null;projections.Clear();
        imageDescription=imageSound="";imageOpaque=false;continuousSound=true;minorMode=0;imageSize=1;
    }
    void RefreshImages(){projections.RemoveAll(i=>i.Expires<=worldRounds);RefreshPerformances();}
    static string ImagePosition(Projection image)=>"("+ (image.Cell.x+1)+", "+(image.Cell.y+1)+")";
    bool RecognizesImage(int actor,Projection image)=>actor==0||
        image.Known.TryGetValue(actor,out object body)&&ReferenceEquals(body,FriendsIdentity(actor));
    void LearnImage(int actor,Projection image,string reason)
    {
        if(image.Name==MisleadName||RecognizesImage(actor,image))return;
        image.Known[actor]=FriendsIdentity(actor);
        history.Insert(0,TransitActorName(actor)+"通过"+reason+"识破"+image.Title+"。");
    }
    bool TouchesImage(Projection image,int actor,Vector2Int cell,int size)=>!image.SoundOnly&&
        image.Scene==map.SceneOf(actor)&&image.Expires>worldRounds&&
        (image.Land!=null?image.Land.Obvious&&image.Land.Covers(cell,size):BattleMap.Overlap(image.Cell,image.Size,cell,size));
    void RevealImageContact(Projection image)
    {
        if(image.SoundOnly)return;
        foreach(int actor in BreathActors())
            if(map.SceneBody(actor,out var cell,out int size)&&TouchesImage(image,actor,cell,size))LearnImage(actor,image,"接触");
    }
    void ObserveImageContact(int actor,Vector2Int from,Vector2Int to,int size,bool landing)
    {
        CueMovement(actor,from,to,size,landing);
        if(projections.Count==0)return;
        foreach(var image in projections){
            if(image.SoundOnly||RecognizesImage(actor,image)||image.Scene!=map.SceneOf(actor))continue;
            if(TouchesImage(image,actor,to,size)){LearnImage(actor,image,"接触");continue;}
            if(!landing)foreach(var step in BattleMap.MovementAnchors(from,to))
                if(TouchesImage(image,actor,step,size)){LearnImage(actor,image,"穿过幻象");break;}
        }
    }
    // Clip each sight ray to the open square. Grazing an outside edge is clear.
    static bool ImageSlab(double a,double b,double low,double high,ref double enter,ref double exit)
    {
        if(a==b)return a>low&&a<high;
        double x=(low-a)/(b-a),y=(high-a)/(b-a);
        enter=System.Math.Max(enter,System.Math.Min(x,y));
        exit=System.Math.Min(exit,System.Math.Max(x,y));
        return enter<exit;
    }
    static bool IntersectsImage(Vector2Int cell,int size,double ax,double ay,double bx,double by,out double enter)
    {
        double left=cell.x*5-2.5,top=cell.y*5-2.5,exit=1;
        enter=0;
        return ImageSlab(ax,bx,left,left+size*5,ref enter,ref exit)&&ImageSlab(ay,by,top,top+size*5,ref enter,ref exit);
    }
    bool ImageBlocksSight(int actor,double ax,double ay,double bx,double by,bool trueSight=false)
    {
        if(FortSight(actor,ax,ay,bx,by,trueSight))return true;
        if(ReliefLine(new WallGeometry.Point(ax/5+.5,ay/5+.5),new WallGeometry.Point(bx/5+.5,by/5+.5),trueSight:trueSight))return true;
        if(phantasm!=null&&phantasm.Opaque&&phantasm.Scene==map.SceneOf(actor)&&BelievesPhantasm(actor)&&
            IntersectsImage(phantasm.Origin,phantasm.Size,ax,ay,bx,by,out _))return true;
        if(actor==0||projections.Count==0)return false;
        foreach(var image in projections){
            if(!image.Opaque||image==examiningImage||image.Expires<=worldRounds||
               image.Scene!=map.SceneOf(actor)||RecognizesImage(actor,image))continue;
            if(!IntersectsImage(image.Cell,image.Size,ax,ay,bx,by,out double enter))continue;
            if(trueSight&&VisionState.Distance(ax,ay,ax+(bx-ax)*enter,ay+(by-ay)*enter)<=120)continue;
            return true;
        }
        return false;
    }
    bool HearsImage(int actor,Projection image)
    {
        if(image.Sound==""||image.Scene!=map.SceneOf(actor)||!map.SceneBody(actor,out var p,out int n)||ActorDeafened(actor))return false;
        if(image.Land!=null){
            foreach(var cell in image.Land.Cells)
                if(!silence.BlocksSound(p.x+(n-1)*.5,p.y+(n-1)*.5,cell.x,cell.y,worldRounds))return true;
            return false;
        }
        return !silence.BlocksSound(p.x+(n-1)*.5,p.y+(n-1)*.5,image.Cell.x,image.Cell.y,worldRounds);
    }
    void EmitImageSound(Projection image)
    {
        var listeners=new List<string>();
        foreach(int actor in BreathActors())if(HearsImage(actor,image))
            listeners.Add(TransitActorName(actor)+(image.Name!=MouthName&&RecognizesImage(actor,image)?image.Name==ProjectName||image.Name==ProgramName?"（空洞）":"（微弱）":""));
        history.Insert(0,image.Title+" · "+image.Sound+" · "+(listeners.Count==0?"无人听见":string.Join("、",listeners)));
    }
    bool CanStudyImage(int actor,Projection image)
    {
        if(image.Name==MisleadName||image.Expires<=worldRounds||image.Scene!=map.SceneOf(actor)||RecognizesImage(actor,image))return false;
        if(actor==-1?!combat.MonsterActionAvailable||!combat.MonsterCanAct:FindSummon(actor)?.ActionAvailable!=true)return false;
        if(image.Land!=null)return CanStudyLandscape(actor,image);
        if(image.Audible&&HearsImage(actor,image))return true;
        if(image.SoundOnly)return false;
        examiningImage=image;
        try{
            if(actor==-1){
                if(senses.TrueSight(false,worldRounds)&&map.DistanceToCell(false,image.Cell)<=120)return false;
                return VisibilityAt(false,image.Cell,image.Size)<2;
            }
            var unit=FindSummon(actor);
            return unit!=null&&SpiritSeesAt(unit,actor,unit.X,unit.Y,image.Cell.x,image.Cell.y,image.Size,pointTarget:true);
        }finally{examiningImage=null;}
    }
    IEnumerator StudyImage(int actor,Projection image)
    {
        if(!CanStudyImage(actor,image))yield break;
        yield return StudyInvestigation(actor,image.Dc,"调查"+image.Title,success=>{
            if(actor==-1)image.Examined=true;
            if(success&&projections.Contains(image))LearnImage(actor,image,"调查");
        });
    }
    bool CanControlImage(Projection image)=>image.Scene==map.SceneOf(0)&&PlayerTurnAllowed&&
        !rolling&&!reactionPending&&!summonTurns.Active&&image.Expires>worldRounds&&projections.Contains(image);
    bool MoveImage(Projection image,Vector2Int cell,string description)
    {
        if(image.Land!=null||image.IsDouble||image.Name==ProgramName||!CanControlImage(image)||image.Name==MinorImage||ImagePlacement(image,cell,true)!=""||
            !combat.TryUseAftermathMagicAction())return false;
        image.Cell=cell;
        if(!string.IsNullOrWhiteSpace(description))image.Description=description.Trim();
        RevealImageContact(image);
        history.Insert(0,image.Title+"移动到"+ImagePosition(image)+" · "+image.Description);
        return true;
    }
}
