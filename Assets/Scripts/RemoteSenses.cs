using System.Collections;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    sealed class RemoteSensor
    {
        public Vector2Int Cell;
        public int Scene;
        public bool Fixed,Hearing,Positioned;
        public int? Animal;
        public ScryTarget Scry;
        public Projection Double;
        public object Identity;
        public AnimateDeadCasting Casting;
    }
    RemoteSensor sensor;
    bool chooseHearing;
    bool SensorReady=>sensor!=null&&sensor.Casting==null&&(sensor.Animal.HasValue||sensor.Scene==map.SceneOf(0))&&map.Scene==map.SceneOf(0)
        &&worldRounds<concentrationExpiresWorld&&(sensor.Scry==null||SyncScryPosition(sensor));
    string SensorError(bool fixedPoint,bool moving=false)
    {
        if(worldRounds>long.MaxValue-600)return "世界时间超出范围。";
        if(!VisionPoint(out var p)||!map.OnScene(0)||map.IsContained(true))return "请指定场内的格子。";
        if(SensorShield(p)||moving&&sensor!=null&&SensorCrossing(sensor.Cell,p))return "私人密室阻挡预言感官。";
        if(fixedPoint)return WardAt(p)?"该地点受回避侦测保护。":"";
        if(moving&&(!SensorReady||sensor.Fixed))return "当前没有可移动的秘法眼。";
        var from=moving?sensor.Cell:map.Player;
        int size=moving?1:map.PlayerSpaces;
        if(BattleMap.BodyDistance(from,size,p,1)>30)return "超出30尺。";
        if(walls.Exists(w=>LiveWall(w)&&w.Solid&&w.Cross(P.Center(from,size),P.Center(p,1))))return "实体屏障阻挡秘法眼。";
        return "";
    }
    void DrawSensor(bool fixedPoint)
    {
        DrawSurveyPoint(fixedPoint?"熟悉或显而易见的地点":"秘法眼位置");
        if(fixedPoint)chooseHearing=GUILayout.SelectionGrid(chooseHearing?1:0,new[]{"视觉","听觉"},2,button)==1;
    }
    void StartSensor(Vector2Int p,bool fixedPoint,bool hearing)
    {
        sensor=new RemoteSensor{Cell=p,Scene=map.Scene,Fixed=fixedPoint,Hearing=fixedPoint&&hearing};
        if(wishCasting&&fixedPoint){concentrationSpell="鹰眼术";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+100;return;}
        if(fixedPoint)sensor.Casting=new AnimateDeadCasting(combat.PlayerRound,worldRounds,100);
        concentrationSpell=fixedPoint?"鹰眼术（施法中）":"秘法眼";
        concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+(fixedPoint?101:600);
        history.Insert(0,concentrationSpell+" · "+GridName(p));
    }
    static string GridName(Vector2Int p)=>(p.x+1)+"列"+(p.y+1)+"行";
    string SensorChannelTitle=>sensor?.Scry==null?"鹰眼术":ScryTitle;
    void SensorCastingEnd()
    {
        if(sensor?.Casting!=null&&!sensor.Casting.EndTurn(combat.PlayerRound))EndConcentration("本回合未继续"+SensorChannelTitle);
    }
    void FinishSensor()
    {
        if(sensor?.Casting==null||sensor.Scry!=null||worldRounds<sensor.Casting.Finish)return;
        if(!sensor.Casting.Ready(worldRounds)||sensor.Scene!=map.SceneOf(0)||WardAt(sensor.Cell)||SensorShield(sensor.Cell)||!PlayerCanSustainCast){
            EndConcentration("鹰眼术中断");return;
        }
        concentrationExpiresWorld=sensor.Casting.Finish+100;
        concentrationSpell="鹰眼术";sensor.Casting=null;
        history.Insert(0,"鹰眼术感官已建立，持续10分钟。");
    }
    IEnumerator SustainSensor()
    {
        var clock=sensor?.Casting;
        string spell=sensor?.Scry==null?"Clairvoyance":ScrySpell;
        if(clock==null||rolling||!PlayerTurnAllowed||!PlayerCanSustainCast||!CanCastInCurrentForm||
            !playerResurrectionCaster.CanCast||!SpellVoiceAllowed(true,spell)||!ArmorSpellAllowed(spell)
            ||!clock.CanContinue(combat.PlayerRound,worldRounds))yield break;
        if(!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))yield break;
        clock.Continue(combat.PlayerRound,worldRounds);
        rolling=true;
        try{
            PlayerCastWhileSubmerged(spell);
            var stopped=new SpellInterruption();
            yield return TryInterruptSpell(true,spell,stopped,castLevel:0);
            if(stopped.Cancelled&&clock==sensor?.Casting)EndConcentration(SensorChannelTitle+"被反制");
        }finally{rolling=false;}
    }
    void DrawSensorControls()
    {
        if(sensor==null)return;
        if(sensor.Casting!=null){
            GUILayout.Label(SensorChannelTitle+" · 已完成 "+sensor.Casting.Actions+" / 100 次施法动作",small);
            if(sensor.Casting.CanContinue(combat.PlayerRound,worldRounds)&&GUILayout.Button("继续"+SensorChannelTitle+"（魔法动作）",button))StartCoroutine(SustainSensor());
            if(GUILayout.Button("取消"+SensorChannelTitle,button))EndConcentration("取消施法");
            return;
        }
        if(!SensorReady){
            if(sensor.Scry!=null)GUILayout.Label("探知术 · 当前无法感知目标",small);
            return;
        }
        if(sensor.Double!=null){DrawDoubleReport(sensor.Double);return;}
        if(sensor.Scry!=null){DrawScryReport();return;}
        if(sensor.Animal.HasValue){
            int animal=sensor.Animal.Value;
            GUILayout.Label("野兽感官 · "+(AnimalSensing(animal)?TransitActorName(animal):"当前无法感知"),small);
            foreach(int id in BreathActors())if(id!=animal&&map.SceneBody(id,out var cell,out int size)){
                bool sees=SensorSight(cell.x,cell.y,size,ActorInvisible(id),id)<2;
                if(sees||SensorHears(id))GUILayout.Label((sees?"看见":"听见")+TransitActorName(id),small);
            }
            return;
        }
        GUILayout.Label(concentrationSpell+" · "+GridName(sensor.Cell)+(sensor.Hearing?" · 听觉":" · 视觉"),small);
        if(!sensor.Fixed)DrawSurveyPoint("秘法眼移动至");
        bool ready=!rolling&&PlayerTurnAllowed&&combat.BonusActionAvailable;
        string error=sensor.Fixed?"":SensorError(false,true);
        if(error!="")GUILayout.Label(error,small);
        else if(ready&&GUILayout.Button((sensor.Fixed?"切换感官":"移动秘法眼")+"（附赠动作）",button)&&combat.TryUseBonusAction()){
            if(sensor.Fixed)sensor.Hearing=!sensor.Hearing;else sensor.Cell=SelectedSpellPoint();
        }
        foreach(int id in BreathActors())if(id!=0&&map.SceneBody(id,out var p,out int n)&&LaughterAlive(id)&&map.OnScene(id)&&
            (sensor.Hearing?SensorHears(id):SensorSight(p.x,p.y,n,ActorInvisible(id),id)<2))
            GUILayout.Label((sensor.Hearing?"听见":"看见")+TransitActorName(id)+(sensor.Hearing?"":" · "+GridName(p)),small);
    }
    bool SensorHears(int id)=>SensorReady&&!HiddenFromRemoteView(id)&&
        (sensor.Animal.HasValue?sensor.Animal.Value!=0&&AnimalSensing(sensor.Animal.Value)&&HidingCanHear(sensor.Animal.Value,id):
        (sensor.Hearing||sensor.Scry!=null||sensor.Double!=null)&&!ActorDeafened(0)
        &&map.OnScene(id)&&map.SceneBody(id,out var p,out int n)
        &&!silence.BlocksSound(sensor.Cell.x,sensor.Cell.y,p.x+(n-1)*.5,p.y+(n-1)*.5,worldRounds));
    int SensorSight(double x,double y,int size,bool invisible,int? actor=null)
    {
        if(!SensorReady||sensor.Hearing||actor.HasValue&&HiddenFromRemoteView(actor.Value))return 2;
        if(sensor.Animal.HasValue)return AnimalSight(sensor.Animal.Value,x,y,size,invisible,actor);
        if(sensor.Fixed&&ActorOtherBlinded(0))return 2;
        int best=2;
        double ax=sensor.Cell.x*5,ay=sensor.Cell.y*5;
        for(int i=0;i<size;i++)for(int j=0;j<size;j++){
            double bx=(x+i)*5,by=(y+j)*5,d=VisionState.Distance(ax,ay,bx,by);
            bool truesight=sensor.Fixed&&senses.TrueSight(true,worldRounds)&&d<=120;
            if(!actor.HasValue&&WardAt(new Vector2Int((int)x+i,(int)y+j)))continue;
            if(invisible&&(!sensor.Fixed||!senses.RevealsInvisible(true,d,worldRounds,0)))continue;
            if(WallSight(ax,ay,bx,by)||StinkingBlocks(true,ax,ay,bx,by)
                ||sleetStorm.Scene==map.Scene&&sleetStorm.Blocks(ax,ay,bx,by,worldRounds)
                ||!truesight&&hadar.Scene==map.Scene&&hadar.Blocks(ax,ay,bx,by,worldRounds))continue;
            int quality=map.Scene>0?0:vision.Quality(ax,ay,bx,by,sensor.Fixed?PlayerDarkvision:30,worldRounds,0,truesight);
            if(quality==0&&InsectObscured(0,bx,by))quality=1;
            best=Mathf.Min(best,quality);
        }
        return best;
    }
    int RemoteVisibility(double x,double y,int size,bool invisible)
    {
        if(!SensorReady||sensor.Hearing)return 2;
        foreach(int id in BreathActors())if(id!=0&&map.OnScene(id)&&map.SceneBody(id,out var p,out int n)&&p.x==x&&p.y==y&&n==size)
            return SensorSight(x,y,size,invisible,id);
        return SensorSight(x,y,size,invisible);
    }
    void DrawSensorMap(Rect board)
    {
        if(!SensorReady||sensor.Animal.HasValue||sensor.Double!=null)return;
        Rect r=BodyRect(board,sensor.Cell,1);
        if(sensor.Scry!=null){
            // A small orb is the caster's marker for the invisible sensor.
            float x=r.x+r.width*.5f,y=r.y+r.height*.5f;
            Fill(new Rect(x-3,y-5,6,10),new Color(.65f,.9f,1,.88f));
            Fill(new Rect(x-5,y-3,10,6),new Color(.65f,.9f,1,.88f));
            Fill(new Rect(x-2,y-2,4,4),Color.white);
            return;
        }
        Fill(new Rect(r.x+2,r.y+2,r.width-4,5),new Color(.65f,.9f,1,.95f));
    }
}
