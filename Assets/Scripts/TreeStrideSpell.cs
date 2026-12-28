using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class BattleMap
{
    public bool TreeStepAllowed=>Locked&&OnScene(0)&&!Riding&&!ActorRestrained(true)&&!IsContained(true)&&!IsCarried(true);
    public bool PayTreeStep(bool tactical)
    {
        if(!TreeStepAllowed||MovementBudget(tactical)<5)return false;
        if(!tactical)return SpendPlayerMovement(5);
        TacticalMovementRemaining-=5;
        return true;
    }
    public bool ExitLivingTree(Vector2Int cell)
    {
        if(!TreeStepAllowed||!TeleportPlayer(cell,int.MaxValue))return false;
        SyncWaterPositions();
        return true;
    }
}

public sealed partial class TrainingGame
{
    const string TreeTitle="树跃术";
    long lastTreeTurn=-1;
    bool treeChoosing,treeFreeExit;
    Vector2Int? treeLanding;
    Vector2 treeScroll;
    readonly List<LivingTree> treeSensed=new List<LivingTree>();
    readonly HashSet<Vector2Int> treeLandings=new HashSet<Vector2Int>();
    void ResetTreeStride()
    {
        lastTreeTurn=-1;ClearTreeSelection();
    }
    void ClearTreeSelection()
    {
        treeChoosing=false;treeLanding=null;treeSensed.Clear();treeLandings.Clear();
    }
    bool TreeStrideActive=>concentrationSpell==TreeTitle&&worldRounds<concentrationExpiresWorld;
    void BeginTreeStride()
    {
        concentrationSpell=TreeTitle;concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+10;
        history.Insert(0,"树跃术生效 · 每个自己的回合一次，在法术详情选择入口。");
    }
    string TreeEntryError()
    {
        if(!TreeStrideActive)return "请先施放树跃术。";
        if(rolling||reactionPending||spellTargeting||draggingToken>=0||!PlayerTurnAllowed||terrainActor!=0||
            summonTurns.Active||!combat.PlayerMovementReady||!map.TreeStepAllowed||playerCorpseLoad.Dragging)
            return "请在自己的回合解除移动限制、下马并停止拖行。";
        if(lastTreeTurn==terrainTurn)return "本回合已使用树跃。";
        if(map.MovementBudget(tacticalMovement)<5)return "当前移动池至少需要5尺。";
        return "";
    }
    bool EntryTree(LivingTree tree)=>tree.Size>=EffectiveCreatureSize(true)&&
        BattleMap.BodyDistance(map.Player,map.PlayerSpaces,tree.Cell,tree.Spaces)<=5&&
        map.PhysicalTouchClear(0,tree.Cell,tree.Spaces)&&!WallBetween(map.Player,map.PlayerSpaces,tree.Cell,tree.Spaces);
    bool TreeExit(LivingTree tree,Vector2Int cell)
    {
        int n=map.PlayerSpaces;
        return BattleMap.BodyDistance(cell,n,tree.Cell,tree.Spaces)<=5&&
            !WallBetween(tree.Cell,tree.Spaces,cell,n)&&map.CanTeleportPlayer(cell,int.MaxValue);
    }
    void CollectTreeExits(LivingTree entry)
    {
        treeSensed.Clear();treeLandings.Clear();
        int n=map.PlayerSpaces;
        foreach(var tree in LivingTrees())
        {
            if(tree.Kind!=entry.Kind||BattleMap.BodyDistance(entry.Cell,entry.Spaces,tree.Cell,tree.Spaces)>500)continue;
            treeSensed.Add(tree);
            if(tree.Size<EffectiveCreatureSize(true)||treeFreeExit&&tree.Cell!=entry.Cell)continue;
            for(int y=Math.Max(0,tree.Cell.y-n);y<=Math.Min(map.Size-n,tree.Cell.y+tree.Spaces);y++)
                for(int x=Math.Max(0,tree.Cell.x-n);x<=Math.Min(map.Size-n,tree.Cell.x+tree.Spaces);x++)
                {
                    var cell=new Vector2Int(x,y);
                    if(TreeExit(tree,cell))treeLandings.Add(cell);
                }
        }
        // The player can always emerge back where they entered, even inside a teleport ward.
        treeLandings.Add(map.Player);
    }
    IEnumerator UseTreeStride(LivingTree selected)
    {
        if(TreeEntryError()!="")yield break;
        var entry=LivingTrees().FirstOrDefault(t=>t.Cell==selected.Cell&&t.Kind==selected.Kind&&EntryTree(t));
        bool tactical=tacticalMovement;
        if(entry==null||!map.PayTreeStep(tactical))yield break;
        lastTreeTurn=terrainTurn;combat.MarkBattleStarted();
        rolling=true;panel="";
        try
        {
            bool exitPool=map.MovementBudget(tactical)>=5?tactical:!tactical;
            treeFreeExit=map.MovementBudget(exitPool)<5;
            CollectTreeExits(entry);
            treeLanding=null;treeChoosing=true;treeScroll=Vector2.zero;
            while(treeChoosing&&!treeLanding.HasValue)yield return null;
            treeChoosing=false;
            if(!treeLanding.HasValue||!TreeStrideActive)yield break;
            var dest=treeLanding.Value;
            if(!treeFreeExit&&!map.PayTreeStep(exitPool))yield break;
            if(dest!=map.Player)
            {
                var blocked=new HashSet<int>();
                yield return CageEscape(0,dest,map.PlayerSpaces,blocked);
                if(blocked.Count!=0||!map.ExitLivingTree(dest))yield break;
            }
            history.Insert(0,"树跃术 · "+entry.Kind+"，现身于列 "+(dest.x+1)+" 行 "+(dest.y+1)+"，消耗"+(treeFreeExit?5:10)+"尺移动。");
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        }
        finally{ClearTreeSelection();rolling=false;}
    }
    void DrawTreeStride()
    {
        DrawSelfSpell("部署时可在陆地标记活树。进入树木后选择出口，进出各用5尺移动。传送不引发借机攻击。");
        if(!TreeStrideActive)return;
        GUILayout.Label("专注剩余 "+(concentrationExpiresWorld-worldRounds)+" 轮 · 当前使用"+(tacticalMovement?"战术转进":"普通移动"),small);
        string error=TreeEntryError();
        if(error!=""){GUILayout.Label(error,small);return;}
        var entries=LivingTrees().Where(EntryTree).ToList();
        if(entries.Count==0)GUILayout.Label("5尺内没有可触及且不小于自身的活树。",small);
        foreach(var tree in entries)
            if(GUILayout.Button("进入 "+tree.Label+" · 5尺",button)){StartCoroutine(UseTreeStride(tree));return;}
    }
    void DrawTreeLanding()
    {
        Surface(new Rect(355,115,890,680),paperTexture);
        GUILayout.BeginArea(new Rect(380,145,325,600));
        GUILayout.Label("树跃术 · 选择出口",heading);
        GUILayout.Label(treeFreeExit?"移动不足5尺，仅能在入口树旁出现。":"点选青色格子现身，另用5尺移动。",small);
        if(GUILayout.Button("从入口回到原位",button))treeLanding=map.Player;
        treeScroll=GUILayout.BeginScrollView(treeScroll);
        foreach(var tree in treeSensed)
            GUILayout.Label(tree.Label+(tree.Size<EffectiveCreatureSize(true)?" · 太小":""),small);
        GUILayout.EndScrollView();GUILayout.EndArea();
        var board=new Rect(735,200,465,465);
        DrawMap(board,false);
        foreach(var tree in treeSensed)Fill(BodyRect(board,tree.Cell,tree.Spaces),new Color(.2f,.7f,.15f,.45f));
        foreach(var p in treeLandings)Fill(CellRect(board,p),new Color(.05f,.92f,.9f,.55f));
        var e=Event.current;
        if(e.type!=EventType.MouseDown||e.button!=0)return;
        var pointer=BoardPointer();
        foreach(var p in treeLandings)if(CellRect(board,p).Contains(pointer)){treeLanding=p;e.Use();break;}
    }
}
