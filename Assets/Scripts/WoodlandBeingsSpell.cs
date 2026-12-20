using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int WoodlandKind=21;
    readonly Dictionary<int,long> woodlandSaves=new Dictionary<int,long>();
    long woodlandDc,woodlandRevision;
    int woodlandDice,woodlandChoice,woodlandTarget;
    const string RegalTitle="悠兰德王者威仪";
    bool woodlandPrompt,regalPrompt;
    int regalFeet;
    bool RegalActive=>concentrationSpell==RegalTitle&&worldRounds<concentrationExpiresWorld;
    bool ChoiceAuraActive=>WoodlandActive||RegalActive;
    string ChoiceAuraTitle=>RegalActive?RegalTitle:"咒唤林地卫士";
    bool WoodlandActive => concentrationSpell=="咒唤林地卫士" && worldRounds<concentrationExpiresWorld;

    void DrawWoodlandChoices()
    {
        GUILayout.Label("光环半径10尺，随你移动。每次新覆盖、进入或回合结束时，可选择是否影响可见生物。选择放过不会用掉本回合的豁免机会。",small);
        GUILayout.Label((directSlotLevel+1)+"d8力场 · 感知豁免成功减半。专注期间可以附赠动作撤离。",small);
    }

    void EndWoodland()
    {
        woodlandSaves.Clear();
        woodlandPrompt=regalPrompt=false;
        startStatuses.RemoveAll(s=>s.Kind==WoodlandKind);
    }

    void CastWoodland(int caster,int slot,bool regal=false)
    {
        concentrationSpell=regal?RegalTitle:"咒唤林地卫士";
        concentrationExpiresWorld=worldRounds+(regal?10:100);
        concentrationExpiresRound=int.MaxValue;
        woodlandRevision=spellCastSequence;
        woodlandDc=RouteSaveDc(caster);
        woodlandDice=regal?4:slot+1;
        foreach (int actor in BreathActors()) QueueWoodlandEnd(actor);
    }

    bool WoodlandEligible(int actor)
    {
        if (!ChoiceAuraActive || actor==0 || !map.SameScene(0,actor) || !LaughterAlive(actor) ||
            (woodlandSaves.TryGetValue(actor,out long turn) && turn==terrainTurn)) return false;
        if (map.IsContained(true) ? actor!=-1 : actor==-1 && map.IsContained(false)) return false;
        return !CharmBlocksHarm(0,actor) && !WallAttackBlocked(0,actor,spell:true) && ConjuredTargetVisible(true,actor);
    }

    bool WoodlandEndAvailable(int actor) => WoodlandEligible(actor) &&
        HealingHandsTarget(actor,out var p,out int n,out _) && BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)<=10;

    void QueueWoodland(int actor)
    {
        if (!startStatuses.Exists(s=>s.Kind==WoodlandKind && s.Actor==actor))
            startStatuses.Add(new StartStatus{Actor=actor,Kind=WoodlandKind,Revision=woodlandRevision});
    }

    void QueueWoodlandEnd(int actor)
    {
        if (WoodlandEndAvailable(actor)) QueueWoodland(actor);
    }

    void ObserveWoodlandMovement(int mover,Vector2Int from,Vector2Int to,int oldSize,int size,bool landing)
    {
        if (!ChoiceAuraActive) return;
        var path=landing && !map.MovementIsJump ? new List<Vector2Int>{to} : BattleMap.MovementAnchors(from,to);
        if (from==to && oldSize!=size) path.Add(to);
        foreach (int actor in mover==0 ? BreathActors() : new List<int>{mover})
        {
            if (!WoodlandEligible(actor) || !HealingHandsTarget(mover==0?actor:0,out var anchor,out int n,out _)) continue;
            bool inside=oldSize>0 && BattleMap.BodyDistance(from,oldSize,anchor,n)<=10;
            foreach (var p in path)
            {
                bool next=BattleMap.BodyDistance(p,size,anchor,n)<=10;
                if (!inside && next) { QueueWoodland(actor); break; }
                inside=next;
            }
        }
    }

    IEnumerator ResolveWoodland(int actor,long revision)
    {
        if (!WoodlandEligible(actor) || woodlandRevision!=revision) yield break;
        woodlandTarget=actor;
        woodlandChoice=0;
        woodlandPrompt=true;
        try { while (woodlandChoice==0 && woodlandPrompt) yield return null; }
        finally { woodlandPrompt=false; }
        if (woodlandChoice!=1 || !WoodlandEligible(actor) || woodlandRevision!=revision) yield break;
        woodlandSaves[actor]=terrainTurn;
        NoteDuelSpellTarget(actor);
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try
        {
            bool regal=RegalActive;
            int sides=regal?6:8,type=regal?10:6;
            string title=ChoiceAuraTitle;
            yield return RollMappedAbilitySave(actor,0,woodlandDc,failed,title,3);
            var rolls=new int[woodlandDice];
            int damage=0;
            for (int i=0;i<rolls.Length;i++) damage+=rolls[i]=Random.Range(1,sides+1);
            yield return PresentRoll(sides,rolls,title+" · "+woodlandDice+"d"+sides+" "+DamageTypes.Names[type]+" = "+damage);
            var reduced=new RayDamage();
            yield return ReduceRayDamage(true,damage,DamageTypes.Names[type],title,reduced);
            bool hit=failed.Contains(actor);
            ApplyMappedAreaDamage(actor,0,hit?reduced.Amount:reduced.Amount/2,type,title,hit);
            if(regal&&hit&&LaughterAlive(actor)){
                SetActorProne(actor);
                if(!map.IsContained(true)&&RegalActive)yield return ChooseRegalPush(actor);
            }
            RefreshBestialSpirit();
            ReconcileFallenRescue();
        }
        finally { outcomeDeferDepth--; CheckBattleOutcome(); }
    }

    IEnumerator ChooseRegalPush(int actor)
    {
        if(!map.MovementBody(actor,out var start,out int n))yield break;
        double dx=start.x-map.Player.x+(n-map.PlayerSpaces)*.5;
        double dy=start.y-map.Player.y+(n-map.PlayerSpaces)*.5;
        double length=System.Math.Sqrt(dx*dx+dy*dy);
        if(length==0)yield break;
        regalFeet=-1;regalPrompt=true;
        try{while(regalFeet<0&&regalPrompt)yield return null;}
        finally{regalPrompt=false;}
        int pushed=0;
        var last=start;
        for(int feet=1;feet<=regalFeet;feet++){
            var cell=new Vector2Int(start.x+Mathf.RoundToInt((float)(dx/length*feet/5)),start.y+Mathf.RoundToInt((float)(dy/length*feet/5)));
            int distance=BattleMap.FeetBetween(start,cell);
            if(cell==last||distance>regalFeet)continue;
            if(!map.ForceWindStep(actor,cell))break;
            last=cell;pushed=distance;
            if(PendingTerrainCount>0){
                bool outer=greaseResolving;greaseResolving=false;
                try{yield return DrainGreaseEntries();}finally{greaseResolving=outer;}
            }
            if(!LaughterAlive(actor)||!map.MovementBody(actor,out var actual,out _)||actual!=cell)break;
        }
        history.Insert(0,RegalTitle+" · "+TransitActorName(actor)+"倒地，推离"+pushed+"尺。");
    }
    void DrawRegalPush()
    {
        Surface(new Rect(440,240,720,350),paperTexture);
        GUILayout.BeginArea(new Rect(470,260,660,300));
        GUILayout.Label(TransitActorName(woodlandTarget)+"倒地 · 选择推离上限",heading);
        foreach(int feet in new[]{0,5,10})if(GUILayout.Button(feet==0?"不推离":"至多"+feet+"尺",button))regalFeet=feet;
        GUILayout.EndArea();
    }

    void DrawWoodlandPrompt()
    {
        Surface(new Rect(440,240,720,270),paperTexture);
        GUILayout.BeginArea(new Rect(470,265,660,220));
        GUILayout.Label(ChoiceAuraTitle+" · "+TransitActorName(woodlandTarget),heading);
        GUILayout.Label(RegalActive?"感知豁免 DC "+woodlandDc+"，失败受4d6心灵伤害、倒地并可推离。成功仅受半伤。":"感知豁免 DC "+woodlandDc+"，失败受到"+woodlandDice+"d8力场伤害，成功减半。",small);
        if (GUILayout.Button("要求豁免",button)) woodlandChoice=1;
        if (GUILayout.Button("本次放过",button)) woodlandChoice=2;
        GUILayout.EndArea();
    }

    bool WoodlandCanDisengage => WoodlandActive && terrainActor==0 && !rolling && !summonTurns.Active &&
        PlayerTurnAllowed && !haste.Disengaged && combat.BonusActionAvailable;

    void WoodlandDisengage()
    {
        if (!WoodlandCanDisengage || !combat.TryUseAftermathBonusAction()) return;
        haste.GrantDisengage();
        history.Insert(0,"林地卫士 · 使用附赠动作撤离，本回合移动不引发借机攻击。");
        panel="";
    }

    void DrawWoodlandArea(Rect board)
    {
        if (!(ChoiceAuraActive || panel=="spells" && (selectedSpellName=="Conjure Woodland Beings"||selectedSpellName=="Yolande's Regal Presence")) ||
            !map.OnScene(0) || map.IsContained(true)) return;
        for (int y=0;y<map.Size;y++) for (int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if (BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,1)<=10)
                Fill(CellRect(board,p),RegalActive?new Color(.9f,.6f,.2f,.25f):new Color(.23f,.85f,.52f,.23f));
        }
    }
}
