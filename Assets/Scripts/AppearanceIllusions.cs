using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class IllusionChoice
    {
        public int Actor,Height=1;
        public bool Willing,Anatomy;
        public string Description="";
        public IllusionChoice Copy()=> (IllusionChoice)MemberwiseClone();
    }
    sealed class AppearanceIllusion
    {
        public IllusionChoice Look;
        public object Body;
        public string Spell;
        public int Slot;
        public long Expires,Dc;
        public bool ExaminedByMonster;
        public readonly Dictionary<int,object> Recognized=new Dictionary<int,object>();
    }
    readonly List<AppearanceIllusion> appearances=new List<AppearanceIllusion>();
    readonly Dictionary<int,IllusionChoice> seemingChoices=new Dictionary<int,IllusionChoice>();
    readonly IllusionChoice selfAppearance=new IllusionChoice{Actor=0,Willing=true};
    static readonly string[] heightLabels={"矮1尺","原身高","高1尺"};
    bool investigateLooks;

    void ClearAppearances()
    {
        appearances.Clear();
        seemingChoices.Clear();
        selfAppearance.Description="";
        selfAppearance.Anatomy=investigateLooks=false;
        selfAppearance.Height=1;
    }
    bool SeemingTarget(int actor)=>CharmCanSelect(actor,"Seeming")&&!WallAttackBlocked(0,actor,spell:true);
    void DrawLook(IllusionChoice choice)
    {
        GUILayout.Label("外观描述（身体、衣物、装备和胖瘦）",small);
        choice.Description=GUILayout.TextField(choice.Description,100,fieldStyle);
        choice.Height=GUILayout.SelectionGrid(choice.Height,heightLabels,3,button);
        choice.Anatomy=GUILayout.Toggle(choice.Anatomy,"保持原有肢体布局",label);
    }
    void DrawAppearanceChoices(bool self)
    {
        if(self){DrawLook(selfAppearance);return;}
        var present=new HashSet<int>();
        foreach(int id in BreathActors()){
            present.Add(id);
            bool selected=seemingChoices.TryGetValue(id,out var choice);
            if(!GUILayout.Toggle(selected,TransitActorName(id)+(SeemingTarget(id)?"":"（不可选）"),label)){
                seemingChoices.Remove(id);continue;
            }
            if(!selected)seemingChoices[id]=choice=new IllusionChoice{Actor=id,Willing=id!=-1};
            choice.Willing=GUILayout.Toggle(choice.Willing,"自愿接受（不作魅力豁免）",label);
            DrawLook(choice);
        }
        foreach(int id in new List<int>(seemingChoices.Keys))if(!present.Contains(id))seemingChoices.Remove(id);
    }
    List<IllusionChoice> CaptureLooks(bool self)
    {
        var result=new List<IllusionChoice>();
        if(self)result.Add(selfAppearance.Copy());
        else foreach(var choice in seemingChoices.Values)result.Add(choice.Copy());
        return result;
    }
    string AppearanceError(bool self)
    {
        if(worldRounds>long.MaxValue-(self?600:4800))return "超出世界时间范围。";
        if(!self&&seemingChoices.Count==0)return "至少选择一名可见生物。";
        foreach(var look in CaptureLooks(self)){
            if(!self&&!SeemingTarget(look.Actor))return "目标须在30尺内可见且路径畅通。";
            if(!look.Anatomy||string.IsNullOrWhiteSpace(look.Description))return "请填写外观并确认肢体布局保持不变。";
        }
        return "";
    }
    IEnumerator CastAppearance(bool self,int caster,List<IllusionChoice> choices,int slot=0)
    {
        long dc=RouteSaveDc(caster);
        string title=self?"易容术":"伪装术";
        foreach(var look in choices){
            int actor=look.Actor;
            if(self?actor!=0:!SeemingTarget(actor))continue;
            if(!self&&!look.Willing){
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(actor,0,dc,failed,title,5);
                if(!failed.Contains(actor))continue;
            }
            if(!LaughterAlive(actor))continue;
            var effect=new AppearanceIllusion{Slot=System.Math.Max(self?1:5,slot),Look=look,Body=FriendsIdentity(actor),Spell=title,Dc=dc,
                Expires=worldRounds+(self?600:4800)};
            appearances.Add(effect);
            history.Insert(0,title+" · "+TransitActorName(actor)+"显现为"+look.Description+"（"+heightLabels[look.Height]+"）。");
        }
    }
    AppearanceIllusion VisibleLook(int actor)
    {
        for(int i=appearances.Count-1;i>=0;i--){
            var effect=appearances[i];
            if(effect.Look.Actor==actor&&worldRounds<effect.Expires&&ReferenceEquals(effect.Body,FriendsIdentity(actor)))return effect;
        }
        return null;
    }
    void RefreshAppearances()
    {
        for(int i=appearances.Count-1;i>=0;i--){
            var effect=appearances[i];
            if(worldRounds>=effect.Expires||!ReferenceEquals(effect.Body,FriendsIdentity(effect.Look.Actor)))appearances.RemoveAt(i);
        }
    }
    string AppearanceStatus(int actor)
    {
        var effect=VisibleLook(actor);
        if(effect==null)return "";
        string text=effect.Look.Description;
        return " · "+effect.Spell+"（"+(text.Length>12?text.Substring(0,12)+"…":text)+"）";
    }
    bool RecognizesLook(int observer,AppearanceIllusion effect)
    {
        if(observer==0)return true;
        if(effect.Recognized.TryGetValue(observer,out object who)&&ReferenceEquals(who,FriendsIdentity(observer)))return true;
        int target=effect.Look.Actor;
        return observer==-1&&senses.TrueSight(false,worldRounds)&&map.SameScene(observer,target)&&
            HidingBody(target,out var cell,out int n)&&BattleMap.BodyDistance(map.Monster,map.MonsterSpaces,cell,n)<=120&&
            HidingRawVisibility(observer,target)<2;
    }
    bool CanExamine(int observer,AppearanceIllusion effect)
    {
        int target=effect.Look.Actor;
        if(observer==target||!map.SameScene(observer,target)||VisibleLook(target)!=effect||RecognizesLook(observer,effect))return false;
        if(observer==-1)return combat.MonsterCanAct&&combat.MonsterActionAvailable&&MonsterCanSeeTarget(target);
        var unit=FindSummon(observer);
        return unit!=null&&unit.TurnActive&&unit.ActionAvailable&&HidingBody(target,out var cell,out int n)&&
            SpiritSees(unit,target,cell,n);
    }
    IEnumerator ExamineLook(int observer,AppearanceIllusion effect)
    {
        if(!CanExamine(observer,effect))yield break;
        yield return StudyInvestigation(observer,effect.Dc,"调查"+effect.Spell,success=>{
            if(observer==-1)effect.ExaminedByMonster=true;
            if(!success||VisibleLook(effect.Look.Actor)!=effect)return;
            effect.Recognized[observer]=FriendsIdentity(observer);
            history.Insert(0,TransitActorName(observer)+"识破了"+TransitActorName(effect.Look.Actor)+"的"+effect.Spell+"，幻术继续生效。");
        });
    }
    IEnumerator MonsterExamineLook()
    {
        if(!investigateLooks)yield break;
        if(BelievesPhantasm(-1)){yield return InvestigatePhantasm(-1);yield break;}
        foreach(var image in projections)
            if(!image.Examined&&CanStudyImage(-1,image)){
                yield return StudyImage(-1,image);
                yield break;
            }
        foreach(var effect in appearances)
            if(!effect.ExaminedByMonster&&CanExamine(-1,effect)){
                yield return ExamineLook(-1,effect);
                yield break;
            }
    }
    void DrawLookInvestigation(int actor)
    {
        if(summonActing||reactionPending||combat.Aftermath)return;
        foreach(var image in projections)
            if(CanStudyImage(actor,image)&&GUILayout.Button("调查 "+image.Title+ImagePosition(image)+"（动作）",button))
                StartCoroutine(StudyImage(actor,image));
        foreach(var effect in appearances)
            if(CanExamine(actor,effect)&&GUILayout.Button("调查 "+TransitActorName(effect.Look.Actor)+" 的外观（动作）",button))
                StartCoroutine(ExamineLook(actor,effect));
    }
    void DrawAppearanceReport()
    {
        if(appearances.Count==0&&projections.Count==0)return;
        GUILayout.Label("外观幻术 · 触碰不能产生对应的实体触感",small);
        investigateLooks=GUILayout.Toggle(investigateLooks,"木桩优先调查每个可感知幻象一次（动作）",label);
        foreach(var effect in appearances){
            var look=effect.Look;
            bool visible=VisibleLook(look.Actor)==effect;
            GUILayout.Label(TransitActorName(look.Actor)+" · "+effect.Spell+" · "+(effect.Expires-worldRounds)+"轮 · "+
                heightLabels[look.Height]+" · "+look.Description+(!visible?"（被新外观覆盖）":
                look.Actor!=-1&&RecognizesLook(-1,effect)?"（木桩已识破）":""),small);
        }
    }
}
