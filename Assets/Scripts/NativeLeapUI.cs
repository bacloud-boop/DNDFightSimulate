using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class LeapDraft {public string Column="1",Row="1";}
    readonly Dictionary<int,LeapDraft> nativeLeapDrafts=new Dictionary<int,LeapDraft>();
    Vector2 leapPanelScroll;
    LeapDraft ActorLeapDraft(int actor){LeapDraft draft;if(!nativeLeapDrafts.TryGetValue(actor,out draft)){draft=new LeapDraft();nativeLeapDrafts.Add(actor,draft);}return draft;}
    void DrawNativeLeapControl(int actor)
    {
        int range=NativeLeapDistance(actor);if(range==0)return;var draft=ActorLeapDraft(actor);
        GUILayout.Label("原生跳跃 · 最远"+range+"尺",heading);
        GUILayout.Label("落点列／行（整数）",small);GUILayout.BeginHorizontal();draft.Column=IntegerField(draft.Column,false);draft.Row=IntegerField(draft.Row,false);GUILayout.EndHorizontal();
        int x,y;bool parsed=int.TryParse(draft.Column,out x)&int.TryParse(draft.Row,out y);var target=new Vector2Int(x-1,y-1);
        bool tactical=actor==0&&tacticalMovement;int cost=parsed?map.NativeLeapCost(actor,target):int.MaxValue;
        bool old=GUI.enabled;GUI.enabled=old&&!rolling&&!reactionPending&&!spellTargeting&&parsed&&CanUseNativeLeap(actor,target,tactical);
        if(GUILayout.Button(cost==int.MaxValue?"原生跳跃 · 落点超出范围":("原生跳跃 · 消耗"+cost+"尺"+(tactical?"战术移动":"移动力")),button))
        {
            if(actor==0){panel="";StartCoroutine(ResolveMovement(true,target,tacticalMovement,nativeLeap:true));}
            else if(actor==BattleMap.RescueId)StartCoroutine(ResolveRescueNativeLeap(target));
            else StartCoroutine(MoveSpiritWithReactions(FindSummon(actor),target,nativeLeap:true));
        }
        GUI.enabled=old;
        GUILayout.Label("不消耗动作或附赠动作，可在移动力内多次跳跃；须先起身／浮出水面，拖行时不可使用。高跳暂缓。",small);
    }
    void DrawJumpPanel()
    {
        Surface(new Rect(350,110,480,745),paperTexture);if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));leapPanelScroll=GUILayout.BeginScrollView(leapPanelScroll);GUILayout.Label("跳跃",heading);
        GUILayout.Label("普通移动："+map.MovementRemaining+"尺 · 战术移动："+map.TacticalMovementRemaining+"尺",label);
        tacticalMovement=GUILayout.Toggle(tacticalMovement,"使用战术转进移动力（免借机）",label);
        DrawNativeLeapControl(0);
        if(jumpEffect.Active(true,worldRounds)&&!combat.Aftermath)
        {
            GUILayout.Space(12);GUILayout.Label("跳跃术 · 最远30尺",heading);
            GUILayout.Label("落点列／行（整数）",small);GUILayout.BeginHorizontal();jumpColumn=IntegerField(jumpColumn,false);jumpRow=IntegerField(jumpRow,false);GUILayout.EndHorizontal();
            int x,y;bool parsed=int.TryParse(jumpColumn,out x)&int.TryParse(jumpRow,out y);var target=new Vector2Int(x-1,y-1);
            bool old=GUI.enabled;GUI.enabled=old&&!rolling&&!reactionPending&&parsed&&combat.PlayerCanMove&&CanUseJump(true,target,tacticalMovement);
            int cost=parsed?map.JumpMovementCost(true,target):int.MaxValue;
            if(GUILayout.Button(cost==int.MaxValue?"跳跃术 · 落点超出范围":"跳跃术 · 消耗"+cost+"尺移动力",button)){panel="";StartCoroutine(ResolveMovement(true,target,tacticalMovement,jumping:true));}GUI.enabled=old;
            GUILayout.Label("跳跃术每回合一次；原生跳跃不占用或刷新此次数。",small);
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
