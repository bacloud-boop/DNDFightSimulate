using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string CompulsionTitle="强迫术";
    readonly HashSet<int> compulsionTargets=new HashSet<int>{-1};
    readonly Dictionary<int,CharmEffects.Entry> compelled=new Dictionary<int,CharmEffects.Entry>();
    readonly Dictionary<int,Vector2Int> compelledMoves=new Dictionary<int,Vector2Int>();
    static readonly string[] compassLabels={"左上","上","右上","左","右","左下","下","右下"};
    static readonly Vector2Int[] compassSteps={
        new Vector2Int(-1,-1),new Vector2Int(0,-1),new Vector2Int(1,-1),new Vector2Int(-1,0),
        new Vector2Int(1,0),new Vector2Int(-1,1),new Vector2Int(0,1),new Vector2Int(1,1)};
    int compassChoice=4;
    long compulsionDc;
    bool compulsionCasting;

    bool CompulsionTarget(int id)=>CharmCanSelect(id,"Compulsion")&&!WallAttackBlocked(0,id,spell:true);
    string CompulsionError()
    {
        if(compulsionTargets.Count==0)return "请至少选择一名目标。";
        foreach(int id in compulsionTargets)if(!CompulsionTarget(id))return "目标须在30尺内、可见且施法路径畅通。";
        return charms.CanAdd(worldRounds,compulsionTargets.Count,10)?"":"世界时间或魅惑记录超出范围。";
    }
    void DrawCompulsion()
    {
        GUILayout.Label("感知豁免失败则受到魅惑。施法后可在法术面板用附赠动作指定方向，所有受影响者将在各自下回合移动并再次豁免。",small);
        foreach(int actor in BreathActors()){
            bool selected=GUILayout.Toggle(compulsionTargets.Contains(actor),TransitActorName(actor)+
                (CompulsionTarget(actor)?"":"（不可选）"),label);
            if(selected)compulsionTargets.Add(actor);else compulsionTargets.Remove(actor);
        }
        compulsionTargets.RemoveWhere(id=>!map.OnScene(id)||!LaughterAlive(id));
    }
    IEnumerator CastCompulsion(int caster,List<int> targets)
    {
        compulsionCasting=true;
        compulsionDc=RouteSaveDc(caster);
        concentrationSpell=CompulsionTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+10;
        try{
            var failed=new HashSet<int>();
            foreach(int id in targets){
                if(!CompulsionTarget(id)||NewCharmImmune(id,0))continue;
                yield return RollMappedAbilitySave(id,0,compulsionDc,failed,CompulsionTitle,3,avoidsCharmed:true);
                if(concentrationSpell!=CompulsionTitle)yield break;
                if(!failed.Contains(id)||!LaughterAlive(id)||NewCharmImmune(id,0))continue;
                var entry=charms.Add(CompulsionTitle,0,id,worldRounds,10,false,false);
                if(entry!=null)compelled[id]=entry;
            }
            history.Insert(0,"强迫术 · "+compelled.Count+"名生物受到魅惑。");
        }finally{compulsionCasting=false;RefreshCompulsion();}
    }
    void EndCompulsion()
    {
        foreach(var entry in compelled.Values)EndCharm(entry,"强迫术结束");
        compelled.Clear();
        compelledMoves.Clear();
    }
    void RefreshCompulsion()
    {
        if(compulsionCasting||concentrationSpell!=CompulsionTitle)return;
        foreach(int id in new List<int>(compelled.Keys)){
            if(charms.Contains(compelled[id])&&LaughterAlive(id)&&worldRounds<compelled[id].Expires)continue;
            EndCharm(compelled[id],"目标死亡或效果结束");
            compelled.Remove(id);
            compelledMoves.Remove(id);
        }
        if(compelled.Count==0)EndConcentration("强迫术已无目标");
    }
    bool CanDirectCompulsion=>concentrationSpell==CompulsionTitle&&worldRounds<concentrationExpiresWorld&&
        !rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&combat.BonusActionAvailable&&
        (combat.Aftermath?combat.PlayerMovementReady:combat.PlayerCanAct);
    bool CompelledNow(int actor)=>concentrationSpell==CompulsionTitle&&compelled.TryGetValue(actor,out var entry)&&
        charms.Contains(entry)&&worldRounds<entry.Expires&&LaughterAlive(actor)&&!CharmConditionImmune(actor);
    bool CompulsionPending(int actor)=>compelledMoves.ContainsKey(actor)&&CompelledNow(actor);
    void DirectCompulsion(int index)
    {
        if(!CanDirectCompulsion||index<0||index>=compassSteps.Length)return;
        var targets=new List<int>();
        foreach(int actor in compelled.Keys)if(CompelledNow(actor))targets.Add(actor);
        if(targets.Count==0||!combat.TryUseAftermathBonusAction())return;
        foreach(int id in targets)compelledMoves[id]=compassSteps[index];
        history.Insert(0,"强迫术 · "+targets.Count+"名目标下回合向"+compassLabels[index]+"移动。");
    }
    void DrawCompulsionDirection()
    {
        GUILayout.Label("强迫术 · "+compelled.Count+"名目标 · 待移动 "+compelledMoves.Count+"名",small);
        bool old=GUI.enabled;
        GUI.enabled=old&&CanDirectCompulsion;
        compassChoice=GUILayout.SelectionGrid(compassChoice,compassLabels,4,button);
        if(GUILayout.Button("指定方向（附赠动作）",button))DirectCompulsion(compassChoice);
        GUI.enabled=old;
    }
    List<int> PlanCompulsion(int actor,Vector2Int direction)
    {
        if(!CommandBody(actor,out var from,out int n))return new List<int>();
        int width=map.Size;
        Vector2Int Cell(int index)=>new Vector2Int(index%width,index/width);
        // Maximize progress along the selected heading after minimizing hazards.
        // Prefer the least lateral drift among equally far destinations.
        int Forward(int index)=>(index%width-from.x)*direction.x+(index/width-from.y)*direction.y;
        int Progress(int index){
            int x=index%width-from.x,y=index/width-from.y;
            return Forward(index)*width*4-System.Math.Abs(x*direction.y-y*direction.x);
        }
        return FearRoute.Plan(width,from.y*width+from.x,CommandBudget(actor),
            (a,b)=>map.CommandStepCost(actor,Cell(a),Cell(b)),Progress,
            (a,b)=>FearRisk(actor,Cell(a),Cell(b),n),c=>map.CommandCanEnd(actor,Cell(c)),Forward);
    }
    IEnumerator WalkDirectedPath(int actor,List<int> steps,System.Func<bool> active,System.Action moved=null)
    {
        foreach(int step in steps){
            Vector2Int before,after;
            int n,m;
            if(!active()||!CommandCanMove(actor)||!CommandBody(actor,out before,out n))break;
            var cell=new Vector2Int(step%map.Size,step/map.Size);
            int cost=map.CommandStepCost(actor,before,cell);
            if(cost<1||cost==int.MaxValue||cost>CommandBudget(actor))break;
            bool prone=ActorProne(actor);
            if(actor==0||actor==-1)yield return ResolveMovement(actor==0,cell,false,true,false,true,cost,n);
            else if(actor==BattleMap.RescueId){
                map.WithCreatureTransitStep(actor,()=>map.WithMovementCost(cell,cost,()=>map.MoveRescue(cell,rescueCarrier.Move)));
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            }else yield return MoveSpiritWithReactions(FindSummon(actor),cell,true,cost);
            if(PendingDamageEffects)yield return DrainDamageEffects();
            if(!active()||!CommandBody(actor,out after,out m)||before==after)break;
            moved?.Invoke();
            if(actor==-1&&!prone&&ActorProne(actor))CommandStand(actor);
            if(after!=cell||m!=n||!prone&&ActorProne(actor))break;
        }
    }
    IEnumerator FollowCompulsion(int actor)
    {
        if(!compelledMoves.TryGetValue(actor,out var direction))yield break;
        compelledMoves.Remove(actor);
        if(!CompelledNow(actor)||!CommandCanMove(actor))yield break;
        bool busy=rolling,moved=false;
        int previousActor=commandActor;
        commandActor=actor;
        rolling=true;
        try{
            yield return WalkDirectedPath(actor,PlanCompulsion(actor,direction),()=>CompelledNow(actor),()=>moved=true);
            if(!moved||!CompelledNow(actor))yield break;
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(actor,0,compulsionDc,failed,"强迫术 · 移动后",3,avoidsCharmed:true);
            if(!failed.Contains(actor)&&compelled.TryGetValue(actor,out var current))EndCharm(current,"移动后通过感知豁免");
        }finally{
            ObserveForcedSharedStop(actor);
            commandActor=previousActor;
            rolling=busy;
            RefreshCompulsion();
        }
    }
}
