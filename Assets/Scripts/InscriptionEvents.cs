using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool InGlyphRange(MagicGlyph g,InscriptionPlan p,Vector2Int at,int n)=>
        n>0&&BattleMap.BodyDistance(g.Cell,1,at,n)<=p.Range&&!WallBetween(g.Cell,1,at,n);
    void QueueGlyph(MagicGlyph g,int id)
    {
        if(startStatuses.Exists(s=>s.Glyph==g&&(g.Armed||s.Actor==id)))return;
        startStatuses.Add(new StartStatus{Kind=GlyphEvent,Glyph=g,Actor=id});
    }
    void ObserveInscriptionMove(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(id==0)ObserveContingency();
        if(glyphs.Count==0||n<=0||!LaughterAlive(id))return;
        foreach(var g in glyphs){
            if(g.Scene!=map.SceneOf(id)||!g.Active(worldRounds))continue;
            if(!g.Armed){
                if(g.IsSymbol&&GlyphCovers(g,id)&&(oldN<=0||BattleMap.BodyDistance(g.Cell,1,from,oldN)>60||
                    WallBetween(g.Cell,1,from,oldN)))QueueGlyph(g,id);
                continue;
            }
            if(!inscriptions.TryGetValue(g,out var p))continue;
            if(p.Filter>=0&&MagicalType(id)!=p.Filter)continue;
            bool before=InGlyphRange(g,p,from,oldN);
            bool after=InGlyphRange(g,p,to,n);
            if(before&&!after)glyphPasses[g].Remove(id);
            if(!before&&after&&!glyphPasses[g].Contains(id))QueueGlyph(g,id);
        }
    }
    bool GlyphOnPath(int id,Vector2Int to)
    {
        if(glyphs.Count==0||!map.MovementBody(id,out var from,out int n))return false;
        foreach(var g in glyphs){
            if(g.Scene!=map.SceneOf(id)||!g.Active(worldRounds)||!inscriptions.TryGetValue(g,out var plan))continue;
            int radius=g.Armed?plan.Range:g.Radius;
            foreach(var step in BattleMap.MovementAnchors(from,to))
                if(BattleMap.BodyDistance(step,n,g.Cell,1)<=radius)return true;
        }
        return false;
    }
    void QueueInscriptionEnd(int id)
    {
        foreach(var g in glyphs)
            if(!g.Armed&&g.IsSymbol&&g.Active(worldRounds)&&GlyphCovers(g,id))QueueGlyph(g,id);
    }
    void RefreshInscriptions()
    {
        ObserveContingency();
        for(int i=glyphs.Count-1;i>=0;i--){
            var g=glyphs[i];
            if(!g.Active(worldRounds)||inscriptions.TryGetValue(g,out var p)&&p.OnWall&&
                (p.Panel.Broken||!walls.Contains(p.Wall)||!p.Wall.Permanent&&worldRounds>=p.Wall.Expires))EndGlyph(g);
        }
        symbolConditions.RemoveAll(x=>x.Until<=worldRounds||!ReferenceEquals(x.Body,FriendsIdentity(x.Actor)));
        RefreshRuneBeasts();
    }
    bool SpeakGlyphPassword(MagicGlyph g,int actor,string word)
    {
        if(!inscriptions.TryGetValue(g,out var p)||p.Password==""||!g.Armed||g.Scene!=map.SceneOf(actor)||
            !map.MovementBody(actor,out var pos,out int n)||Discordant(actor)||!LaughterAlive(actor))return false;
        if(actor==0||actor==-1){
            if(SilenceCentre(actor==0)||combat.ConditionIncapacitated(actor==0))return false;
            if(actor==0)PlayerVoiceWhileSubmerged("刻纹口令");
        }
        if(p.Password!=word.Trim())return false;
        glyphPasses[g].Add(actor);
        return true;
    }
    void DrawStoredControls()
    {
        if(contingency!=null&&contingency.Until>worldRounds){
            GUILayout.Label("触发术 · "+contingency.Trigger+" · "+SpellInfo(contingency.Spell.Name).chineseName,small);
            if(standingTrigger?.Event==6&&GUILayout.Button("确认自定义事件已发生",button))ObserveContingency(manual:true);
        }
        foreach(var g in glyphs){
            if(g.Scene!=map.Scene||!g.Active(worldRounds)||!inscriptions.TryGetValue(g,out var p))continue;
            GUILayout.Label(GridName(g.Cell)+" · "+g.EffectName+(g.Armed?" · 触发距离"+p.Range+"尺":" · 剩余"+(g.Until-worldRounds)+"轮"),small);
            if(!g.Armed)continue;
            if(p.Password!=""){
                passDrafts.TryGetValue(g,out var draft);
                passDrafts[g]=GUILayout.TextField(draft??"",40);
                if(GUILayout.Button("说出口令 · 本次通行",button))history.Insert(0,
                    SpeakGlyphPassword(g,0,passDrafts[g])?"本次通过不触发该刻纹。":"口令未生效。");
            }
            if(map.DistanceToCell(true,g.Cell)<=5&&GUILayout.Button("主动触碰刻纹",button)&&
                (p.Filter<0||MagicalType(0)==p.Filter)&&!glyphPasses[g].Contains(0))QueueGlyph(g,0);
        }
        foreach(int id in BreathActors()){
            if(id==0||!SymbolAsleep(id)||!HealingHandsCanTouch(0,id))continue;
            if(GUILayout.Button("摇醒"+TransitActorName(id)+"（动作）",button)&&
                (combat.Aftermath?combat.TryUseObjectAction():combat.TryUseAction()))WakeSymbol(id);
        }
    }
    void DrawInscriptionMap(Rect board)
    {
        foreach(var g in glyphs)if(g.Scene==map.Scene&&g.Active(worldRounds)){
            var rect=CellRect(board,g.Cell);
            GUI.Label(rect,g.Armed?"◇":"✧",heading);
        }
        if(panel=="spells"&&(selectedSpellName==RuneName||selectedSpellName==SymbolName)&&VisionPoint(out var cell))
            Fill(CellRect(board,cell),new Color(.95f,.66f,.07f,.45f));
    }
    bool SymbolFearActive(int actor,SymbolCondition s)=>s.Actor==actor&&s.Origin.Kind==MagicGlyph.Effect.Fear&&
        s.Until>worldRounds&&s.Origin.Scene==map.SceneOf(actor)&&ReferenceEquals(s.Body,FriendsIdentity(actor))&&!FearConditionImmune(actor);
    bool SymbolCanMove(int actor,Vector2Int to)
    {
        foreach(var s in symbolConditions)if(SymbolFearActive(actor,s)&&map.MovementBody(actor,out var at,out int n)){
            int d=BattleMap.BodyDistance(at,n,s.Origin.Cell,1);
            if(BattleMap.MovementAnchors(at,to).Any(p=>BattleMap.BodyDistance(p,n,s.Origin.Cell,1)<d))return false;
        }
        return true;
    }
    IEnumerator FleeGlyph(int actor)
    {
        foreach(var s in symbolConditions.ToArray()){
            if(!SymbolFearActive(actor,s)||!CommandCanMove(actor))continue;
            var origin=s.Origin.Cell;
            int prev=commandActor;bool busy=rolling;rolling=true;commandActor=actor;
            try{
                int moved=0;
                for(int attempt=0;attempt<2&&moved<30;attempt++){
                    if(!map.MovementBody(actor,out var pos,out int n))break;
                    int w=map.Size;
                    Vector2Int Cell(int i)=>new Vector2Int(i%w,i/w);
                    int Score(int i)=>BattleMap.BodyDistance(Cell(i),n,origin,1);
                    if(attempt!=0)FearDash(actor);
                    CommandStand(actor);
                    var path=FearRoute.Plan(w,pos.y*w+pos.x,CommandBudget(actor),
                        (a,b)=>map.CommandStepCost(actor,Cell(a),Cell(b)),Score,
                        (a,b)=>FearRisk(actor,Cell(a),Cell(b),n),i=>map.CommandCanEnd(actor,Cell(i)));
                    foreach(int step in path){
                        var next=Cell(step);
                        if(!SymbolFearActive(actor,s)||!CommandCanMove(actor)||!SymbolCanMove(actor,next))break;
                        int cost=map.CommandStepCost(actor,pos,next);
                        if(cost<1||cost>CommandBudget(actor))break;
                        if(actor==0||actor==-1)yield return ResolveMovement(actor==0,next,false,true,false,true,cost,n);
                        else if(actor==BattleMap.RescueId){
                            map.WithCreatureTransitStep(actor,()=>map.WithMovementCost(next,cost,()=>map.MoveRescue(next,rescueCarrier.Move)));
                            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                        }else yield return MoveSpiritWithReactions(FindSummon(actor),next,true,cost);
                        if(!map.MovementBody(actor,out var actual,out _)||actual!=next)break;
                        moved+=BattleMap.FeetBetween(pos,next);pos=next;if(moved>=30)break;
                    }
                }
            }finally{ObserveForcedSharedStop(actor);commandActor=prev;rolling=busy;}
        }
    }
}
