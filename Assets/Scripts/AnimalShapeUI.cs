using System.Collections.Generic;
using System;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string AnimalShapesName="Animal Shapes";
    readonly HashSet<int> animalDraftTargets=new HashSet<int>{0};
    readonly Dictionary<int,string> animalDraftForms=new Dictionary<int,string>();
    readonly Dictionary<int,Vector2Int> animalDraftAnchors=new Dictionary<int,Vector2Int>();
    bool animalDraftWilling,animalDraftLater;int animalDraftFocus;
    AnimalShapesSession animalDraftSession;

    string AnimalDraftForm(int actor)
    {
        string form;if(animalDraftForms.TryGetValue(actor,out form))return form;
        return animalDraftLater?animalDraftSession?.Find(actor,FriendsIdentity(actor),worldRounds)?.Form??"Wolf":"Wolf";
    }
    bool TryPrepareAnimalDraft(out PreparedAnimalShape prepared,out string error)
    {
        prepared=null;error="";
        if(!animalDraftWilling){error="请确认所有选中目标自愿接受变形。";return false;}
        if(animalDraftLater)
        {
            var changes=new List<AnimalShapesSession.Change>();foreach(int actor in animalDraftTargets)changes.Add(new AnimalShapesSession.Change(actor,FriendsIdentity(actor),AnimalDraftForm(actor),true));
            error=AnimalLaterTargetsError(changes);if(error!="")return false;
            return TryPrepareAnimalLater(animalDraftSession,changes,animalDraftAnchors,out prepared,out error);
        }
        var targets=new List<AnimalShapesSession.Target>();foreach(int actor in animalDraftTargets)
        {var form=FindBeast(AnimalDraftForm(actor));if(form==null){error="缺少所选形态资料。";return false;}targets.Add(new AnimalShapesSession.Target(actor,FriendsIdentity(actor),form.name,form.hp));}
        error=AnimalInitialTargetsError(targets);if(error!="")return false;
        return TryPrepareAnimalBegin(targets,animalDraftAnchors,out prepared,out error);
    }
    string AnimalDraftCastError()
    {if(animalDraftLater)return "再次转形请使用详情中的魔法动作按钮，不必重新施法。";PreparedAnimalShape prepared;string error;return TryPrepareAnimalDraft(out prepared,out error)?"":error;}
    void ResetAnimalDraft()
    {animalDraftTargets.Clear();animalDraftTargets.Add(0);animalDraftForms.Clear();animalDraftAnchors.Clear();animalDraftSession=null;animalDraftLater=false;animalDraftWilling=false;animalDraftFocus=0;}
    void SelectAnimalSource(AnimalShapesSession session)
    {
        animalDraftSession=session;animalDraftTargets.Clear();animalDraftForms.Clear();animalDraftAnchors.Clear();animalDraftWilling=false;
        foreach(var target in session.Targets)if(object.ReferenceEquals(FriendsIdentity(target.Actor),target.Identity)&&AnimalInitialGrantAllowed(target.Actor))
        {animalDraftTargets.Add(target.Actor);animalDraftForms[target.Actor]=target.Form;animalDraftFocus=target.Actor;}
    }
    void DrawAnimalShapeAnchorChoices(int actor)
    {
        if(actor==0&&map.Riding||(actor==0||actor==-1)&&map.IsCarried(actor==0)){GUILayout.Label("骑乘与肩扛位置由整批落位自动处理。",small);return;}
        Vector2Int old;int occupied;if(!map.TryGetShapeBody(actor,out old,out occupied))return;
        PreparedAnimalShape prepared;string error;IReadOnlyDictionary<int,BeastRecord> visible;
        if(animalDraftLater)
        {
            var changes=new List<AnimalShapesSession.Change>();foreach(int selected in animalDraftTargets)changes.Add(new AnimalShapesSession.Change(selected,FriendsIdentity(selected),AnimalDraftForm(selected),true));
            if(!TryPreviewAnimalLaterForms(animalDraftSession,changes,out visible,out error))return;
        }
        else
        {
            var targets=new List<AnimalShapesSession.Target>();foreach(int selected in animalDraftTargets){var form=FindBeast(AnimalDraftForm(selected));if(form==null)return;targets.Add(new AnimalShapesSession.Target(selected,FriendsIdentity(selected),form.name,form.hp));}
            if(!TryPreviewAnimalBeginForms(targets,out visible,out error))return;
        }
        BeastRecord body;if(!visible.TryGetValue(actor,out body))return;var profile=PreviewAnimalCarryProfile(actor,body);if(profile==null)return;int spaces=CreatureProfile.SpacesForSize(profile.BodySize);
        GUILayout.Label("落位（左上格，必须与原占地重叠）",small);
        if(GUILayout.Button(animalDraftAnchors.ContainsKey(actor)?"改为自动选择":"✓ 自动选择",button))animalDraftAnchors.Remove(actor);
        for(int y=System.Math.Max(0,old.y-spaces+1);y<=System.Math.Min(map.Size-spaces,old.y+occupied-1);y++)
        {
            GUILayout.BeginHorizontal();
            for(int x=System.Math.Max(0,old.x-spaces+1);x<=System.Math.Min(map.Size-spaces,old.x+occupied-1);x++)
            {var cell=new Vector2Int(x,y);Vector2Int pinned;bool chosen=animalDraftAnchors.TryGetValue(actor,out pinned)&&pinned==cell;if(GUILayout.Button((chosen?"✓ ":"")+(x+1)+","+(y+1),button))animalDraftAnchors[actor]=cell;}
            GUILayout.EndHorizontal();
        }
        // Individual choices may conflict; the final whole-batch preview remains the authority.
        if(TryPrepareAnimalDraft(out prepared,out error))foreach(var projection in prepared.Geometry.Projections)if(projection.Actor==actor)GUILayout.Label("最终落位："+(projection.Anchor.x+1)+","+(projection.Anchor.y+1)+"；占地 "+projection.OccupiedSpaces+"×"+projection.OccupiedSpaces,small);
    }
    void DrawAnimalShapesChoices()
    {
        DrawAnimalExitControl(0,combat.BonusActionAvailable,combat.TryUseAftermathBonusAction);
        bool later=GUILayout.Toggle(animalDraftLater,"操作已有法术（后续回合魔法动作）",label);
        if(later!=animalDraftLater){animalDraftLater=later;animalDraftAnchors.Clear();animalDraftWilling=false;}
        if(animalDraftLater)
        {
            int number=0;foreach(var cast in AnimalShapesLifetimeState.Casts)
            {number++;if(!cast.Session.Active(worldRounds))continue;if(GUILayout.Button((animalDraftSession==cast.Session?"✓ ":"")+"法术 "+number+" · 剩余 "+(cast.Session.Expires-worldRounds)+" 回合",button))SelectAnimalSource(cast.Session);}
            if(animalDraftSession==null){GUILayout.Label("请选择原施法者仍控制的法术。",small);return;}
        }
        GUILayout.Label(animalDraftLater?"选择原法术连接的目标与新形态":"选择30尺内可见的自愿目标，每名目标可选择不同形态",small);
        var available=new HashSet<int>();
        foreach(int actor in BreathActors())
        {
            if(animalDraftLater&&animalDraftSession.Find(actor,FriendsIdentity(actor),worldRounds)==null)continue;
            available.Add(actor);string invalid=animalDraftLater?(AnimalInitialGrantAllowed(actor)?"":"已死亡"):AnimalInitialTargetError(actor);
            bool selected=GUILayout.Toggle(animalDraftTargets.Contains(actor),TransitActorName(actor)+(invalid==""?"":"（"+invalid+"）"),label);
            if(selected){animalDraftTargets.Add(actor);if(GUILayout.Button((animalDraftFocus==actor?"✓ ":"")+"编辑"+TransitActorName(actor)+"的形态与落位",button))animalDraftFocus=actor;}
            else {animalDraftTargets.Remove(actor);animalDraftAnchors.Remove(actor);}
        }
        animalDraftTargets.RemoveWhere(actor=>!available.Contains(actor));
        var stale=new List<int>();foreach(int actor in animalDraftAnchors.Keys)if(!animalDraftTargets.Contains(actor))stale.Add(actor);foreach(int actor in stale)animalDraftAnchors.Remove(actor);
        if(animalDraftTargets.Count>0&&!animalDraftTargets.Contains(animalDraftFocus))foreach(int actor in animalDraftTargets){animalDraftFocus=actor;break;}
        if(animalDraftTargets.Contains(animalDraftFocus))
        {
            GUILayout.Label(TransitActorName(animalDraftFocus)+" · 形态",heading);
            foreach(var attack in BeastAttack.Supported)
            {
                var form=FindBeast(attack.Form);if(AnimalPreviewFormError(form)!="")continue;
                if(GUILayout.Button((AnimalDraftForm(animalDraftFocus)==form.name?"✓ ":"")+attack.Chinese+" · CR "+form.challengeLabel+" · "+CreatureProfile.SizeNames[BeastSizeIndex(form)]+" · HP "+form.hp,button))
                {animalDraftForms[animalDraftFocus]=form.name;animalDraftAnchors.Remove(animalDraftFocus);}
            }
            DrawAnimalShapeAnchorChoices(animalDraftFocus);
        }
        animalDraftWilling=GUILayout.Toggle(animalDraftWilling,"确认所有选中目标自愿接受本次变形",label);
        PreparedAnimalShape prepared;string error;bool valid=TryPrepareAnimalDraft(out prepared,out error);
        if(animalDraftLater)
        {
            string actionError=AnimalLaterActionError(animalDraftSession);bool enabled=GUI.enabled;GUI.enabled=enabled&&valid&&actionError==""&&!rolling&&!reactionPending;
            if(GUILayout.Button("消耗1魔法动作：再次转形",button)){panel="";StartCoroutine(UseAnimalLater(prepared));}GUI.enabled=enabled;
            if(actionError!="")GUILayout.Label(actionError,small);
        }
        if(!valid)GUILayout.Label(error,small);
        GUILayout.Label("大型或更小、CR≤4；飞行和掘穴移动仍暂缓。保留自身HP，装备融入，不能施法。首次真正生效时才选择临时生命，之后转形不刷新；持续24小时，无需专注。",small);
    }
    void DrawAnimalShapesPreview(Rect board)
    {
        if(panel!="spells"||selectedSpellName!=AnimalShapesName)return;PreparedAnimalShape prepared;string error;
        if(!TryPrepareAnimalDraft(out prepared,out error))return;
        foreach(var body in prepared.Geometry.Projections)if(body.OccupiedSpaces>0)Fill(BodyRect(board,body.Anchor,body.OccupiedSpaces),new Color(.25f,.7f,.3f,.35f));
    }
    void DrawAnimalExitControl(int actor,bool ready,Func<bool> spendBonus)
    {
        if(animalShapeLayers==null||!animalShapeLayers.CanRevertAll(actor,FriendsIdentity(actor),worldRounds))return;
        PreparedAnimalShape prepared;string error;bool legal=TryPrepareAnimalRevert(actor,null,out prepared,out error),enabled=GUI.enabled;
        GUI.enabled=enabled&&ready&&legal&&!rolling&&!reactionPending;
        if(GUILayout.Button("退出动物形态（1附赠动作）",button)){panel="";StartCoroutine(UseAnimalRevert(actor,prepared,spendBonus));}GUI.enabled=enabled;
        if(!legal)GUILayout.Label(error,small);
    }
    void TryPlayerAnimalExit()
    {PreparedAnimalShape prepared;string error;if(TryPrepareAnimalRevert(0,null,out prepared,out error))StartCoroutine(UseAnimalRevert(0,prepared,combat.TryUseAftermathBonusAction));}
}
