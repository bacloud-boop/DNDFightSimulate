using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string DispelEvilTitle="驱逐善恶";
    long dispelEvilDc;
    bool DispelEvilActive=>concentrationSpell==DispelEvilTitle&&worldRounds<concentrationExpiresWorld;
    bool DispelEvilType(int actor)
    {
        int type=ProtectionSourceType(actor);
        // Unlike Protection from Evil and Good, this spell excludes Aberrations.
        return type!=0&&EvilGoodProtectionEffect.ProtectedType(type);
    }
    void CastDispelEvil(int caster)
    {
        dispelEvilDc=RouteSaveDc(caster);
        concentrationSpell=DispelEvilTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+10;
        history.Insert(0,"驱逐善恶 · 天界、元素、妖精、邪魔和亡灵对你的攻击具有劣势。");
    }
    bool DismissalTarget(int actor)=>DispelEvilType(actor)&&
        SanctuaryLegal(0,actor,5,sight:true,includeRescue:true)&&!WallAttackBlocked(0,actor,spell:true);

    // Only remove conditions whose actual source belongs to the protected set.
    bool BreakEnchantment(int actor,bool apply)
    {
        bool changed=false;
        foreach(var e in new List<CharmEffects.Entry>(charms.Entries)){
            if(e.Target!=actor||worldRounds>=e.Expires||!DispelEvilType(e.Source))continue;
            changed=true;
            if(apply)EndCharm(e,"驱逐善恶");
        }
        foreach(var spell in influences)if(!spell.Attract&&spell.Item==null&&Influenced(spell,actor)&&DispelEvilType(spell.Anchor)){
            changed=true;if(apply)ClearInfluence(spell.Targets[actor],"驱逐善恶");
        }
        if(steed!=null&&steedFears.ContainsKey(actor)&&DispelEvilType(steed.Id)){
            changed=true;
            if(apply)steedFears.Remove(actor);
        }
        if(GhostFearActive(actor)){changed=true;if(apply)EndGhostFear(actor);}
        if(FeyFear(actor)){
            changed=true;
            if(apply)feyFearTarget=int.MaxValue;
        }
        if(DispelEvilType(0)&&(WeirdFear(actor)||fearSpell.Active(actor,worldRounds)||wrathfulSmite.Active(actor,worldRounds))){
            changed=true;
            if(apply){
                RemoveWeirdFear(actor);
                fearSpell.Remove(actor);
                wrathfulSmite.EndTarget(actor);
                RefreshFearSpell();
            }
        }
        return changed;
    }
    bool DispelEvilReady=>DispelEvilActive&&!rolling&&!reactionPending&&!spellTargeting&&draggingToken<0&&
        !summonTurns.Active&&terrainActor==0&&PlayerTurnAllowed&&
        (combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
    bool CanBreakEnchantment(int actor)=>EvilGoodTouch(actor)&&map.SameScene(0,actor)&&
        !WallAttackBlocked(0,actor,spell:true)&&BreakEnchantment(actor,false);
    void DrawDispelEvilActions()
    {
        GUILayout.Label("驱逐善恶 · 以下操作均消耗一个魔法动作并结束专注",label);
        bool previous=GUI.enabled,available=previous&&DispelEvilReady;
        foreach(int actor in BreathActors()){
            GUILayout.BeginHorizontal();
            GUI.enabled=available&&CanBreakEnchantment(actor);
            if(GUILayout.Button("解除 · "+TransitActorName(actor),button))StartCoroutine(UseDispelEvil(actor,false));
            GUI.enabled=available&&DismissalTarget(actor);
            if(GUILayout.Button("驱逐 · "+TransitActorName(actor)+"（魅力 DC "+dispelEvilDc+"）",button))StartCoroutine(UseDispelEvil(actor,true));
            GUI.enabled=previous;
            GUILayout.EndHorizontal();
        }
    }
    IEnumerator UseDispelEvil(int actor,bool dismiss)
    {
        if(!DispelEvilReady||!(dismiss?DismissalTarget(actor):CanBreakEnchantment(actor)))yield break;
        if(!combat.TryUseAftermathMagicAction())yield break;
        string saved=panel;
        rolling=true;
        panel="";
        try{
            EndConcentration(dismiss?"驱逐善恶 · 驱逐":"驱逐善恶 · 解除");
            if(!dismiss){
                if(BreakEnchantment(actor,true))history.Insert(0,"驱逐善恶 · 已解除"+TransitActorName(actor)+"身上符合来源条件的魅惑与恐慌。");
                SyncTimedBuffs();
                yield break;
            }
            var plan=new SanctuaryPlan(actor,"本次驱逐");
            yield return CheckSanctuary(0,plan,(id,index)=>DismissalTarget(id));
            if(!plan.Accepted)yield break;
            actor=plan.Targets[0];
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(actor,0,dispelEvilDc,failed,DispelEvilTitle,5);
            if(!failed.Contains(actor)||!BanishLiving(actor))yield break;
            string name=TransitActorName(actor);
            if(OnNativePlane(actor)){
                history.Insert(0,"驱逐善恶 · "+name+"已在原生位面，留在原地。");
                yield break;
            }
            int type=MagicalType(actor);
            string home=type==13?"堕影冥界":type==6?"妖精荒野":"原生位面";
            SendToHomePlane(actor,false);
            history.Insert(0,"驱逐善恶 · "+name+"被送回"+home+"。");
            CheckBattleOutcome();
        }finally{rolling=false;panel=saved;}
    }
}
