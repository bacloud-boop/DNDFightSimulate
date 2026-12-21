using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly Queue<(int Unit,int Source)> clayReactions=new Queue<(int,int)>();
    readonly HashSet<int> stoneSluggish=new HashSet<int>();
    readonly List<string> constructOptions=new List<string>();
    string constructTitle;
    bool constructPending;
    int constructChoice;
    void ClearConstructActions()
    {
        clayReactions.Clear();
        stoneSluggish.Clear();
        constructPending=false;
        constructChoice=-1;
    }
    IEnumerator ChooseConstruct(string title)
    {
        constructTitle=title;
        constructChoice=-1;
        constructPending=true;
        try{while(constructPending&&constructChoice<0)yield return null;}
        finally{constructPending=false;}
    }
    void DrawConstructPrompt()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.8f));
        Surface(new Rect(420,120,760,660),paperTexture);
        GUILayout.BeginArea(new Rect(450,150,700,600));
        GUILayout.Label(constructTitle,heading);
        for(int i=0;i<constructOptions.Count;i++)
            if(GUILayout.Button(constructOptions[i],button))constructChoice=i;
        GUILayout.EndArea();
    }
    bool StoneCanTarget(SummonedUnit unit,int actor)
    {
        return ProfileFor(unit)?.Kind==SpiritKind.Stone&&unit.Alive&&unit.Id!=actor&&map.OnScene(unit.Id)&&
            LivingBodyOnScene(actor)&&map.SceneBody(actor,out var p,out int n)&&
            BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,p,n)<=10&&
            SpiritSees(unit,actor,p,n)&&!WallAttackBlocked(unit.Id,actor,spell:true);
    }
    void StoneTurnStart(int actor)
    {
        if(stoneSluggish.Remove(actor))SyncTimedBuffs();
        var unit=bestialSpirit.Unit;
        if(StoneCanTarget(unit,actor))startStatuses.Add(new StartStatus{
            Kind=SpiritStartKind,Actor=actor,Revision=terrainTurn,Group=unit.Id});
    }
    IEnumerator ResolveStone(StartStatus entry)
    {
        var unit=FindSummon((int)entry.Group);
        int actor=entry.Actor;
        if(entry.Revision!=terrainTurn||!StoneCanTarget(unit,actor))yield break;
        constructOptions.Clear();
        constructOptions.Add("施加迟缓 · 感知豁免 DC "+ProfileFor(unit).Dc);
        constructOptions.Add("跳过");
        yield return ChooseConstruct("石质灵魄 · "+TransitActorName(actor)+"的回合开始");
        if(constructChoice!=0||!StoneCanTarget(unit,actor))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(actor,unit.Id,ProfileFor(unit).Dc,failed,"石质迟缓",3);
        if(!failed.Contains(actor))yield break;
        stoneSluggish.Add(actor);
        if(actor==0||actor==-1)combat.BlockOpportunity(actor==0);
        SyncTimedBuffs();
        history.Insert(0,TransitActorName(actor)+"受到石质迟缓，至其下回合开始不能借机攻击。"+
            (MovementFreedom(actor)?"行动自如防止减速。":"速度减半。"));
    }

    IEnumerator MeleeContact(int attacker,int target)
    {
        yield return HolyMeleeHit(attacker,target);
        yield return HeatedBody(attacker,target);
    }
    IEnumerator HeatedBody(int attacker,int target)
    {
        if(ProfileFor(FindSummon(target))?.Kind!=SpiritKind.Metal)yield break;
        int roll=Random.Range(1,11);
        yield return PresentRoll(10,new[]{roll},"炽热躯体 · 1d10 = "+roll+" 火焰");
        int actual=ApplyMappedAreaDamage(attacker,target,roll,5,"炽热躯体");
        if(attacker==0)yield return MaintainConcentration(actual);
    }

    bool ClayReady(SummonedUnit unit,int source)
    {
        return ProfileFor(unit)?.Kind==SpiritKind.Clay&&unit.Id!=source&&unit.Alive&&unit.ControllerReady&&
            unit.ReactionAvailable&&!unit.FeignDeath&&unit.SleepStage==0&&!unit.Stunned&&!combat.Aftermath&&
            !combat.BattleFinished&&map.OnScene(unit.Id)&&map.SameScene(unit.Id,source)&&LocationKnown(unit.Id,source)&&
            SummonTarget(source,out _,out _,out _);
    }
    void QueueClay(SummonedUnit unit,int? source,int amount)
    {
        if(amount>0&&source.HasValue&&ClayReady(unit,source.Value))clayReactions.Enqueue((unit.Id,source.Value));
    }
    IEnumerator ResolveClay((int Unit,int Source) hit)
    {
        var unit=FindSummon(hit.Unit);
        if(!ClayReady(unit,hit.Source))yield break;
        int spent=0;
        var steps=new List<(Vector2Int Cell,int Cost)>();
        while(unit.Alive&&ProfileFor(unit)?.Kind==SpiritKind.Clay&&map.OnScene(unit.Id)&&
            SummonTarget(hit.Source,out var target,out int n,out string name)){
            int remaining=unit.EffectiveSpeed/2-spent;
            var from=new Vector2Int(unit.X,unit.Y);
            int before=BattleMap.BodyDistance(from,unit.Spaces,target,n);
            bool slam=spent==0&&before<=5&&!CharmBlocksHarm(unit.Id,hit.Source)&&ShellAttackAllowed(unit.Id,hit.Source,5);
            constructOptions.Clear();
            steps.Clear();
            if(slam)constructOptions.Add("猛击"+name);
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
                var cell=new Vector2Int(from.x+x,from.y+y);
                if(!map.CanReactionStep(unit.Id,cell))continue;
                int cost=map.CommandStepCost(unit.Id,from,cell);
                int distance=BattleMap.BodyDistance(cell,unit.Spaces,target,n);
                if(cost<=0||cost>remaining||distance>=before)continue;
                steps.Add((cell,cost));
                constructOptions.Add("移至第"+(cell.x+1)+"列第"+(cell.y+1)+"行 · 花费"+cost+"尺 · 距目标"+distance+"尺");
            }
            if(constructOptions.Count==0)yield break;
            constructOptions.Add(spent==0?"保留反应":"结束移动");
            yield return ChooseConstruct("黏土灵魄 · "+name+"造成伤害 · 可移动"+Mathf.Max(0,remaining)+"尺");
            if(constructChoice<0||constructChoice>=constructOptions.Count-1)yield break;
            if(spent==0&&!unit.UseReaction())yield break;
            if(slam&&constructChoice==0){yield return ResolveSpiritAttack(unit,hit.Source,true);yield break;}
            var step=steps[constructChoice-(slam?1:0)];
            if(!map.MoveReactionStep(unit.Id,step.Cell))yield break;
            spent+=step.Cost;
            ObserveWaterBreathing();
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        }
    }
}
