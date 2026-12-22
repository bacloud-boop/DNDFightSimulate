using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string PhantasmName="Phantasmal Force",PhantasmTitle="魅影之力";
    sealed class MentalImage
    {
        public int Actor,Size,Scene;
        public Vector2Int Origin;
        public string Details,Perceived;
        public bool Dangerous,Opaque;
        public object Identity;
        public long Dc,LastDamage=-1;
    }
    MentalImage phantasm;
    int phantasmTarget=-1,phantasmWidth=2;
    bool dangerousPhantasm,opaquePhantasm;
    string phantasmDescription="",apparentDamage="";
    MentalImage CapturePhantasm()=>new MentalImage{Actor=phantasmTarget,Size=phantasmWidth,
        Scene=map.SceneOf(0),Origin=SelectedSpellPoint(),Details=phantasmDescription.Trim(),
        Dangerous=dangerousPhantasm,Opaque=opaquePhantasm,Perceived=apparentDamage.Trim()};
    bool PhantasmTarget(int id,bool hazard)=>SanctuaryLegal(0,id,60,sight:true,includeRescue:true,harmful:hazard)&&
        !WallAttackBlocked(0,id,spell:true)&&!(bestialSpirit.Active&&bestialSpirit.Unit.Id==id)&&
        !(id>0&&Animated(FindSummon(id))!=null);
    string PhantasmError()
    {
        if(!PhantasmTarget(phantasmTarget,dangerousPhantasm))return "选择60尺内可见且施法路径畅通的目标。";
        if(!VisionPoint(out var p)||!map.Inside(p,phantasmWidth))return "请选择能容纳整个魅影的地图位置。";
        if(string.IsNullOrWhiteSpace(phantasmDescription))return "请填写目标感知到的幻象。";
        return worldRounds>long.MaxValue-10?"世界时间超出范围。":"";
    }
    void DrawPhantasm()
    {
        foreach(int id in BreathActors()){
            bool old=GUI.enabled;
            GUI.enabled=old&&PhantasmTarget(id,dangerousPhantasm);
            if(GUILayout.Button((id==phantasmTarget?"✓ ":"")+TransitActorName(id),button))phantasmTarget=id;
            GUI.enabled=old;
        }
        GUILayout.Label("仅目标感知 · 左上角列／行",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        phantasmWidth=1+GUILayout.SelectionGrid(phantasmWidth-1,new[]{"5尺","10尺"},2,button);
        GUILayout.Label("形象、声音、温度等感受",small);
        phantasmDescription=GUILayout.TextField(phantasmDescription,120,fieldStyle);
        opaquePhantasm=GUILayout.Toggle(opaquePhantasm,"在目标眼中填满区域并遮挡视线",label);
        dangerousPhantasm=GUILayout.Toggle(dangerousPhantasm,"危险生物或危险环境",label);
        if(dangerousPhantasm){
            GUILayout.Label("表观伤害（结算仍为心灵）",small);
            apparentDamage=GUILayout.TextField(apparentDamage,40,fieldStyle);
        }
    }
    IEnumerator CastPhantasm(MentalImage image,int caster)
    {
        if(!PhantasmTarget(image.Actor,image.Dangerous))yield break;
        if(image.Dangerous){
            var plan=new SanctuaryPlan(image.Actor,PhantasmTitle);
            yield return CheckSanctuary(0,plan,(id,i)=>PhantasmTarget(id,true));
            if(!plan.Accepted)yield break;
            image.Actor=plan.Targets[0];
        }
        image.Identity=FriendsIdentity(image.Actor);
        image.Dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(image.Actor,0,image.Dc,failed,PhantasmTitle,4);
        if(!failed.Contains(image.Actor)||!LaughterAlive(image.Actor))yield break;
        phantasm=image;
        concentrationSpell=PhantasmTitle;
        concentrationExpiresWorld=worldRounds+10;
        concentrationExpiresRound=int.MaxValue;
        history.Insert(0,TransitActorName(image.Actor)+"将魅影视为真实 · "+image.Details);
    }
    bool BelievesPhantasm(int actor)=>phantasm!=null&&phantasm.Actor==actor&&concentrationSpell==PhantasmTitle&&
        worldRounds<concentrationExpiresWorld&&ReferenceEquals(phantasm.Identity,FriendsIdentity(actor))&&LaughterAlive(actor);
    bool PhantasmCanHurt()
    {
        if(phantasm==null||!phantasm.Dangerous||!BelievesPhantasm(phantasm.Actor)||phantasm.LastDamage==worldRounds||
            map.SceneOf(phantasm.Actor)!=phantasm.Scene||!map.SceneBody(phantasm.Actor,out var cell,out int n))return false;
        return BattleMap.BodyDistance(cell,n,phantasm.Origin,phantasm.Size)<=5;
    }
    bool MentalActionWindow=>!rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&
        (combat.Aftermath?combat.PlayerMovementReady:combat.PlayerCanAct);
    IEnumerator HarmWithPhantasm()
    {
        if(!MentalActionWindow||!PhantasmCanHurt())yield break;
        var effect=phantasm;
        effect.LastDamage=worldRounds;
        rolling=true;
        try{
            if(effect.Perceived!="")history.Insert(0,TransitActorName(effect.Actor)+"感到"+effect.Perceived+"伤害。");
            yield return NightmareDamage(PhantasmTitle,new[]{effect.Actor},new HashSet<int>{effect.Actor},2,8,showSave:false);
            if(PendingDamageEffects)yield return DrainDamageEffects();
        }finally{rolling=false;}
    }
    IEnumerator InvestigatePhantasm(int actor)
    {
        if(!BelievesPhantasm(actor))yield break;
        var effect=phantasm;
        yield return StudyInvestigation(actor,effect.Dc,"研究魅影",success=>{
            if(success&&phantasm==effect)EndConcentration("识破魅影");
        });
    }
    void DrawMentalCounter(int actor)
    {
        bool illusion=BelievesPhantasm(actor);
        if(!illusion&&!CanResistProbe(actor))return;
        bool old=GUI.enabled;
        bool available=actor==0?PlayerTurnAllowed&&combat.ActionAvailable:
            actor==BattleMap.RescueId?rescueCarrier.TurnActive&&rescueCarrier.ActionsRemaining>0:FindSummon(actor)?.ActionAvailable==true;
        GUI.enabled=old&&!rolling&&!reactionPending&&!summonActing&&available;
        if(GUILayout.Button(illusion?"研究魅影 · 智力（调查）消耗1动作":"抵抗探查 · 智力（奥秘）消耗1动作",button)){
            panel="";StartCoroutine(illusion?InvestigatePhantasm(actor):ResistThoughtProbe(actor));
        }
        GUI.enabled=old;
    }
    void DrawPhantasmControls()
    {
        if(phantasm==null||!BelievesPhantasm(phantasm.Actor))return;
        GUILayout.Label(PhantasmTitle+" · "+TransitActorName(phantasm.Actor)+" · "+phantasm.Details,small);
        if(phantasm.Actor==-1)investigateLooks=GUILayout.Toggle(investigateLooks,"木桩每回合优先尝试调查魅影",label);
        if(phantasm.Actor==0)DrawMentalCounter(0);
        if(!phantasm.Dangerous)return;
        bool old=GUI.enabled;
        GUI.enabled=old&&MentalActionWindow&&PhantasmCanHurt();
        if(GUILayout.Button(phantasm.LastDamage==worldRounds?"本回合已造成伤害":"魅影造成2d8心灵伤害（无需动作）",button)){
            panel="";StartCoroutine(HarmWithPhantasm());
        }
        GUI.enabled=old;
    }
    void DrawPhantasmMarker(Rect board)
    {
        bool drafting=panel=="spells"&&selectedSpellName==PhantasmName;
        if(!drafting&&(phantasm==null||map.Scene!=phantasm.Scene))return;
        Vector2Int cell;int side;
        if(drafting){
            if(!VisionPoint(out cell)||!map.Inside(cell,phantasmWidth))return;
            side=phantasmWidth;
        }else{cell=phantasm.Origin;side=phantasm.Size;}
        var rect=BodyRect(board,cell,side);
        Fill(rect,new Color(.68f,.26f,.63f,.35f));
        GUI.Label(rect,"魅",centered);
    }
    void ResetPhantasm()
    {
        phantasm=null;phantasmTarget=-1;phantasmWidth=2;dangerousPhantasm=opaquePhantasm=false;
        phantasmDescription=apparentDamage="";
    }
}
