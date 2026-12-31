using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly Dictionary<int,(object Identity,long Round)> geasDamage=new Dictionary<int,(object,long)>();
    int curseTarget;

    void BeginGeas(OrderRequest request,int caster,int slot)
    {
        int id=request.Actors[0];
        if(!CanAddress(GeasName,id)||!PlayerCanSustainCast)return;
        object identity=FriendsIdentity(id);
        StartMinuteCasting(GeasName,()=>ResolveGeas(request,caster,slot,identity)," · "+TransitActorName(id));
    }
    IEnumerator ResolveGeas(OrderRequest request,int caster,int slot,object identity)
    {
        int id=request.Actors[0];
        if(!CanAddress(GeasName,id)||!ReferenceEquals(identity,FriendsIdentity(id))){
            history.Insert(0,"指使术失败，目标已不合法。");yield break;
        }
        if(request.Fatal){history.Insert(0,"指令将导致目标必死，指使术立即结束。");yield break;}
        var plan=new SanctuaryPlan(id,GeasTitle);
        yield return CheckSanctuary(0,plan,(actor,i)=>CanAddress(GeasName,actor));
        if(!plan.Accepted)yield break;
        id=plan.Targets[0];
        int language=request.Languages.TryGetValue(id,out var lang)?lang:ListenerLanguage(id);
        if(!HearsOrder(id,language)){
            history.Insert(0,TransitActorName(id)+"无法理解指使术命令，自动通过感知豁免。");yield break;
        }
        if(NewCharmImmune(id,0)){history.Insert(0,TransitActorName(id)+"免疫指使术的魅惑。");yield break;}
        long dc=RouteSaveDc(caster);
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,0,dc,failed,GeasTitle,3,avoidsCharmed:true);
        if(failed.Contains(id)&&LaughterAlive(id)&&!NewCharmImmune(id,0))
            RememberOrder(id,GeasTitle,request.Text,dc,OrderDuration(GeasName,slot,worldRounds));
    }
    bool GeasDamageReady(SpokenOrder order)=>order.Charm.Spell==GeasTitle&&OrderActive(order)&&
        (!geasDamage.TryGetValue(order.Actor,out var last)||!ReferenceEquals(last.Identity,order.Identity)||
         worldRounds-last.Round>=OrderDay);
    IEnumerator ViolateGeas(SpokenOrder order)
    {
        if(rolling||!GeasDamageReady(order))yield break;
        int id=order.Actor;
        geasDamage[id]=(order.Identity,worldRounds);
        rolling=true;
        try{
            history.Insert(0,TransitActorName(id)+"直接违背了「"+order.Text+"」。");
            yield return NightmareDamage(GeasTitle,new[]{id},new HashSet<int>{id},5,showSave:false);
            if(PendingDamageEffects)yield return DrainDamageEffects();
        }finally{rolling=false;}
    }
    bool LiftGeas(int id,string reason)
    {
        bool changed=false;
        foreach(var order in spokenOrders.ToArray()){
            if(order.Actor!=id||order.Charm.Spell!=GeasTitle)continue;
            EndCharm(order.Charm,reason);changed=true;
        }
        return changed;
    }
    string CurseTouchError(int actor)=>HealingHandsCanTouch(0,actor)&&map.SameScene(0,actor)&&
        !WallAttackBlocked(0,actor,spell:true)?"":"请选择5尺内可触及的生物。";
    void DrawRemoveCurse()
    {
        foreach(int id in BreathActors()){
            bool old=GUI.enabled;
            GUI.enabled=old&&CurseTouchError(id)=="";
            if(GUILayout.Button((id==curseTarget?"✓ ":"")+TransitActorName(id),button))curseTarget=id;
            GUI.enabled=old;
        }
    }
    void RemoveCreatureCurses(int actor)
    {
        if(CurseTouchError(actor)!=""){history.Insert(0,"移除诅咒失败，目标已不可触及。");return;}
        RestoreMemory(actor,"移除诅咒");
        bool hex=(actor==0||actor==-1)&&mark.RemoveCurse(actor==0);
        if(hex&&concentrationSpell=="脆弱诅咒")EndConcentration("移除诅咒解除脆弱诅咒");
        bool geas=LiftGeas(actor,"移除诅咒");
        bool bestow=RemoveBestow(actor,true)|mummyRot.Remove(actor);
        history.Insert(0,"移除诅咒 · "+TransitActorName(actor)+(hex||geas||bestow?"身上的诅咒已解除。":"没有可解除的诅咒。"));
    }
}
