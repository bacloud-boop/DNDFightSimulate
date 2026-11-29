using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    const string EnthrallTitle="注目术";
    readonly EnthrallEffect enthrall=new EnthrallEffect();
    readonly HashSet<int> enthrallTargets=new HashSet<int>{-1};bool enthrallCasting;
    void EndEnthrall()=>enthrall.Clear();
    void RefreshEnthrall(){foreach(int actor in enthrall.Actors())if(!LaughterAlive(actor))enthrall.Remove(actor);if(!enthrallCasting&&concentrationSpell==EnthrallTitle&&(enthrall.Count==0||worldRounds>=enthrall.Expires))EndConcentration("注目术目标均结束或持续时间到期");}
    string EnthrallError(){if(!EnthrallEffect.ValidTime(worldRounds))return "世界时间超出范围。";if(enthrallTargets.Count<1)return "请选择至少一名目标。";foreach(int actor in enthrallTargets)if(!CharmCanSelect(actor,"Enthrall",60))return "目标必须在60尺内可见，且符合场景与吞咽边界。";return "";}
    void DrawEnthrallChoices(){GUILayout.Label("60尺内任意数量的可见生物，分别感知豁免；施法前正在与玩家或伙伴交战的目标自动成功。失败者感知（察觉）与被动察觉减10，专注至多1分钟。不是魅惑，不造成失能，不要求目标听见。升环不增强。",small);foreach(int actor in BreathActors()){bool chosen=GUILayout.Toggle(enthrallTargets.Contains(actor),TransitActorName(actor)+(CharmCanSelect(actor,"Enthrall",60)?"":"（当前不合法）"),label);if(chosen)enthrallTargets.Add(actor);else enthrallTargets.Remove(actor);}}
    HashSet<int> CaptureEnthrallFighting(IEnumerable<int> targets,bool engaged){var result=new HashSet<int>();if(engaged)foreach(int actor in targets)if(CharmEngagementTarget(actor))result.Add(actor);return result;}
    IEnumerator CastEnthrall(List<int> targets,int caster,HashSet<int> fighting)
    {
        EndConcentration("开始新的专注法术");if(!enthrall.Begin(worldRounds))yield break;
        concentrationSpell=EnthrallTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=enthrall.Expires;long revision=enthrall.Revision;
        long dc=8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);enthrallCasting=true;
        try{foreach(int actor in targets){if(concentrationSpell!=EnthrallTitle||enthrall.Revision!=revision)yield break;if(!CharmCanSelect(actor,"Enthrall",60))continue;
            if(fighting.Contains(actor)){history.Insert(0,TransitActorName(actor)+"正在与施法者或伙伴交战，注目术豁免自动成功。");continue;}
            var failed=new HashSet<int>();yield return RollMappedAbilitySave(actor,0,dc,failed,EnthrallTitle,3);
            if(concentrationSpell==EnthrallTitle&&enthrall.Revision==revision&&failed.Contains(actor)&&LaughterAlive(actor))enthrall.Add(actor);
        }}finally{enthrallCasting=false;}
        if(concentrationSpell==EnthrallTitle&&enthrall.Revision==revision){if(enthrall.Count==0)EndConcentration("没有目标受到注目术影响");else history.Insert(0,"注目术："+enthrall.Count+"名目标的感知（察觉）与被动察觉减10；受伤或之后开始交战不会自动结束，也不追加重复豁免。");}
    }
    string EnthrallStatus(int actor)=>enthrall.Active(actor,worldRounds)?" · 注目术／察觉−10":"";
}
