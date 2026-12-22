using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string ThoughtName="Detect Thoughts",ThoughtTitle="侦测思想";
    const int ArcanaSkill=4;
    sealed class MindReading
    {
        public long Dc,LastAction;
        public readonly Dictionary<int,object> Detected=new Dictionary<int,object>();
        public Correspondent Focus;
        public bool Probed;
        public string Report;
    }
    sealed class ThoughtChoice
    {
        public int Mode,Actor;
        public string Content;
    }
    readonly Dictionary<int,(object Body,bool Eligible)> thinkingActors=new Dictionary<int,(object,bool)>();
    MindReading reading;
    int thoughtOption,thoughtActor=-1;
    bool monsterResistsProbe=true;
    string surfaceThought="",deepThought="";
    bool Thinking(int actor)
    {
        if(thinkingActors.TryGetValue(actor,out var trait)&&ReferenceEquals(trait.Body,FriendsIdentity(actor)))
            return trait.Eligible;
        return actor==0||actor==BattleMap.RescueId||RealType(actor)==9||actor==-1&&RealType(actor)!=1||
            channels.Exists(c=>c.Until>worldRounds&&c.Members.Exists(m=>m.Id==actor&&SameContact(m)));
    }
    bool ThoughtInRange(int actor)
    {
        if(actor==0||!ContactAlive(actor)||!map.SameScene(0,actor)||ConcealedFromSensor(actor)||
            !map.SceneBody(actor,out var p,out int n)||BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>30)return false;
        var a=P.Center(map.Player,map.PlayerSpaces);var b=P.Center(p,n);
        // Stone spell panels are three or six inches thick. A solid force barrier
        // or a prismatic layer that still blocks spells stops the connection.
        return !walls.Exists(w=>LiveWall(w)&&w.Cross(a,b)&&(w.Prism&&w.Layer<=5||
            w.Name=="Wall of Force"||w.Cage&&!w.Bars||w.Name=="Wall of Stone"&&w.Half*10>=1));
    }
    bool CanReadThought(int actor,bool priorDetection=true)
    {
        if(!ThoughtInRange(actor))return false;
        if(priorDetection&&ThoughtsActive&&reading.Detected.TryGetValue(actor,out object who)&&ReferenceEquals(who,FriendsIdentity(actor)))return true;
        return CharmCanSelect(actor,ThoughtName)&&LocationKnown(0,actor);
    }
    bool ThoughtsActive=>reading!=null&&concentrationSpell==ThoughtTitle&&worldRounds<concentrationExpiresWorld;
    bool FocusedOn(int actor)=>ThoughtsActive&&reading.Focus!=null&&reading.Focus.Id==actor&&SameContact(reading.Focus)&&
        !ConcealedFromSensor(actor);
    bool CanResistProbe(int actor)=>FocusedOn(actor)&&reading.Probed;
    ThoughtChoice CaptureThoughts(int mode)=>new ThoughtChoice{Mode=mode,Actor=mode==2?reading.Focus.Id:thoughtActor,
        Content=(mode==2?deepThought:surfaceThought).Trim()};
    string ThoughtError(int mode,bool later)
    {
        if(later){
            if(!ThoughtsActive||reading.LastAction>=worldRounds)return "下个玩家回合才能再次使用。";
            if(!MentalActionWindow||!(combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable))
                return "需要可用的魔法动作。";
        }else if(worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(mode==1&&!CanReadThought(thoughtActor,later))return "请选择30尺内可见或已感应且没有预言防护的生物。";
        if(mode==2&&(!later||reading.Focus==null||reading.Probed||worldRounds-reading.LastAction!=1||
            !FocusedOn(reading.Focus.Id)||!ThoughtInRange(reading.Focus.Id)))return "只能在读取表层的下一回合深入同一目标。";
        return "";
    }
    void ActivateThoughts(ThoughtChoice choice)
    {
        reading.Focus=null;reading.Probed=false;reading.LastAction=worldRounds;
        if(choice.Mode==0){
            int found=0;
            foreach(int actor in Correspondents()){
                if(!ThoughtInRange(actor)||!Thinking(actor))continue;
                reading.Detected[actor]=FriendsIdentity(actor);
                found++;
            }
            reading.Report=found==0?"附近未感应到其他思想。":"30尺内感应到思想，可在后续回合选择读取。";
        }else if(!CanReadThought(choice.Actor)||!Thinking(choice.Actor)){
            reading.Report="没有读到思想。";
        }else{
            reading.Focus=new Correspondent{Id=choice.Actor,Identity=FriendsIdentity(choice.Actor)};
            reading.Report=TransitActorName(choice.Actor)+" · 表层思想 · "+(choice.Content==""?"待裁定":choice.Content);
        }
        history.Insert(0,ThoughtTitle+" · "+reading.Report);
    }
    void CastThoughts(int caster,ThoughtChoice choice)
    {
        reading=new MindReading{Dc=RouteSaveDc(caster)};
        concentrationSpell=ThoughtTitle;
        concentrationExpiresWorld=worldRounds+10;
        concentrationExpiresRound=int.MaxValue;
        ActivateThoughts(choice);
    }
    IEnumerator ContinueThoughts(int mode)
    {
        if(ThoughtError(mode,true)!=""||!combat.TryUseAftermathMagicAction())yield break;
        var choice=CaptureThoughts(mode);
        if(mode!=2){ActivateThoughts(choice);yield break;}
        var current=reading;
        current.LastAction=worldRounds;
        current.Probed=true;
        var failed=new HashSet<int>();
        rolling=true;
        try{
            history.Insert(0,TransitActorName(choice.Actor)+"已察觉到心灵探查。");
            yield return RollMappedAbilitySave(choice.Actor,0,current.Dc,failed,"深入侦测思想",3);
            if(current!=reading)yield break;
            if(!failed.Contains(choice.Actor)){EndConcentration("深入探查被抵抗");yield break;}
            current.Report=TransitActorName(choice.Actor)+" · 理由、情绪与牵挂 · "+(choice.Content==""?"待裁定":choice.Content);
            history.Insert(0,current.Report);
        }finally{rolling=false;}
    }
    IEnumerator ResistThoughtProbe(int actor)
    {
        if(!CanResistProbe(actor))yield break;
        var current=reading;
        yield return StudyInvestigation(actor,current.Dc,"抵抗心灵探查",success=>{
            if(success&&reading==current&&CanResistProbe(actor))EndConcentration("目标以奥秘检定终止侦测思想");
        },ArcanaSkill);
    }
    void DrawThoughtChoices()=>DrawThoughtChoices(false);
    void DrawThoughtChoices(bool later)
    {
        thoughtOption=GUILayout.SelectionGrid(thoughtOption,new[]{"感应思想","读取表层"},2,button);
        GUILayout.Label("确认具备语言能力或心灵感应的生物（仅供判定）",small);
        foreach(int actor in Correspondents()){
            if(actor==0||!map.SameScene(0,actor))continue;
            bool before=Thinking(actor);
            bool eligible=GUILayout.Toggle(before,TransitActorName(actor),label);
            if(eligible!=before)thinkingActors[actor]=(FriendsIdentity(actor),eligible);
        }
        if(thoughtOption!=1)return;
        foreach(int actor in Correspondents()){
            if(!CanReadThought(actor,later))continue;
            string name=LocationKnown(0,actor)?TransitActorName(actor):"已感应的思想";
            if(GUILayout.Button((thoughtActor==actor?"✓ ":"")+name,button)&&thoughtActor!=actor){
                thoughtActor=actor;surfaceThought=deepThought="";
            }
        }
        GUILayout.Label("代填目标眼下最关注的事情",small);
        surfaceThought=GUILayout.TextField(surfaceThought,160,fieldStyle);
    }
    void ThoughtActionButton(int mode,string text)
    {
        string error=ThoughtError(mode,true);
        bool old=GUI.enabled;
        GUI.enabled=old&&error=="";
        if(GUILayout.Button(text+"（魔法动作）",button)){
            panel="";StartCoroutine(ContinueThoughts(mode));
        }
        GUI.enabled=old;
        if(error!="")GUILayout.Label(error,small);
    }
    void DrawThoughtControls()
    {
        if(!ThoughtsActive)return;
        GUILayout.Label(ThoughtTitle+" · "+reading.Report+" · 剩余 "+(concentrationExpiresWorld-worldRounds)+" 轮",small);
        if(CanResistProbe(-1))monsterResistsProbe=GUILayout.Toggle(monsterResistsProbe,"木桩优先用动作抵抗心灵探查",label);
        if(reading.LastAction>=worldRounds)return;
        if(reading.Focus!=null&&!reading.Probed&&worldRounds-reading.LastAction==1){
            GUILayout.Label("代填目标的理由、情绪与牵挂",small);
            deepThought=GUILayout.TextField(deepThought,200,fieldStyle);
            ThoughtActionButton(2,"深入探查");
        }
        DrawThoughtChoices(true);
        ThoughtActionButton(thoughtOption,"再次感应／读取");
    }
}
