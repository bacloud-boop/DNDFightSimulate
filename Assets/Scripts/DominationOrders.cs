using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    enum MindOrder { Defend,Move,Attack,Recover }
    MindOrder dominationOrder;
    int mindVictim;
    Vector2Int mindDestination;
    string mindColumn="1",mindRow="1";

    bool CanSendOrder(int actor)=>Dominated(actor)&&map.SameScene(0,actor)&&!combat.Aftermath&&
        !rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&combat.PlayerCanAct;
    bool MindVictimAllowed(int actor,int target)=>target!=0&&target!=actor&&target!=BattleMap.RescueId&&
        map.SameScene(actor,target)&&SummonTarget(target,out _,out _,out _)&&!CharmBlocksHarm(actor,target)&&
        (actor!=-1||!MonsterAvoidsTarget(target));
    string OrderText(){
        switch(dominationOrder){
            case MindOrder.Move:return "前往 ("+(mindDestination.x+1)+", "+(mindDestination.y+1)+")";
            case MindOrder.Attack:return "攻击 "+TransitActorName(mindVictim);
            case MindOrder.Recover:return "拾回木桩武器";
            default:return "自保闪避";
        }
    }
    void SendOrder(MindOrder order,int target=0,Vector2Int cell=default)
    {
        int actor=domination?.Target??0;
        if(!CanSendOrder(actor)||actor==0||actor==BattleMap.RescueId)return;
        if(order==MindOrder.Move&&!map.CommandCanEnd(actor,cell))return;
        if(order==MindOrder.Attack&&!MindVictimAllowed(actor,target))return;
        if(order==MindOrder.Recover&&(actor!=-1||!monsterGroundWeapon.Dropped||MonsterInBeastForm))return;
        dominationOrder=order;
        mindDestination=cell;
        mindVictim=target;
        history.Insert(0,"心灵指令 · "+TransitActorName(actor)+" · "+OrderText());
    }
    void DrawDominationOrders()
    {
        int actor=domination.Target;
        GUILayout.Label(domination.Spell+" · "+TransitActorName(actor)+" · 剩余 "+(domination.Expires-worldRounds)+" 轮",small);
        if(actor==0||actor==BattleMap.RescueId){GUILayout.Label("此角色由玩家直接操作。",small);return;}
        if(combat.Aftermath){GUILayout.Label("恢复战斗后可下达指令。",small);return;}
        GUILayout.Label("当前指令 · "+OrderText()+"。完成后自保，玩家回合可免费改令。",small);
        bool old=GUI.enabled;
        GUI.enabled=old&&CanSendOrder(actor);
        if(GUILayout.Button("自保闪避",button))SendOrder(MindOrder.Defend);
        GUILayout.BeginHorizontal();
        GUILayout.Label("列",small);mindColumn=IntegerField(mindColumn,false);
        GUILayout.Label("行",small);mindRow=IntegerField(mindRow,false);
        bool move=GUILayout.Button("前往指定格",button);
        GUILayout.EndHorizontal();
        if(move){
            if(int.TryParse(mindColumn,out int col)&&int.TryParse(mindRow,out int row)&&
                col>=1&&row>=1&&col<=map.Size&&row<=map.Size&&map.CommandCanEnd(actor,new Vector2Int(col-1,row-1)))
                SendOrder(MindOrder.Move,cell:new Vector2Int(col-1,row-1));
            else history.Insert(0,"心灵指令 · 请选择地图内可停留的位置，列和行从1开始。");
        }
        if(actor==-1&&monsterGroundWeapon.Dropped&&!MonsterInBeastForm&&GUILayout.Button("拾回木桩武器",button))
            SendOrder(MindOrder.Recover);
        if(!(ControlledSteed&&actor==steed.Id)&&(actor!=-1||monsterActions.Enabled((int)MonsterActionKind.CustomAttack)))
            foreach(int target in BreathActors())
                if(MindVictimAllowed(actor,target)&&GUILayout.Button("攻击 "+TransitActorName(target),button))
                    SendOrder(MindOrder.Attack,target);
        GUI.enabled=old;
    }
    bool CanOrderReaction(int actor)=>!Dominated(actor)||map.SameScene(0,actor)&&
        combat.PlayerCanAct&&combat.PlayerReactionAvailable&&!combat.PlayerReactionsBlocked;
    bool SpendOrderReaction(int actor)=>!Dominated(actor)||CanOrderReaction(actor)&&combat.TryUseReaction(true);

    List<int> PlanMindMove(int actor,Vector2Int goal,int goalSize,int range)
    {
        if(!CommandBody(actor,out var start,out int size))return new List<int>();
        int width=map.Size;
        Vector2Int Cell(int index)=>new Vector2Int(index%width,index/width);
        int Gap(int index){
            var cell=Cell(index);
            int d=goalSize==0?BattleMap.BodyDistance(cell,1,goal,1):BattleMap.BodyDistance(cell,size,goal,goalSize);
            return 5+System.Math.Max(0,d-range);
        }
        return CommandRoute.Plan(width,start.y*width+start.x,CommandBudget(actor),false,
            (a,b)=>map.CommandStepCost(actor,Cell(a),Cell(b)),Gap,c=>map.CommandCanEnd(actor,Cell(c)));
    }
    int MindReach(int actor)
    {
        if(actor==-1)return MonsterAttackReach;
        var unit=FindSummon(actor);
        return SummonNaturalAttack(unit)?.Reach??(Undead(unit)!=null?UndeadReach(Undead(unit)):SpiritAttackRange(unit));
    }
    IEnumerator FollowDomination(int actor,CommandResolution result)
    {
        if(actor==0||actor==BattleMap.RescueId||combat.Aftermath||!Dominated(actor))yield break;
        var entry=domination;
        bool busy=rolling;
        int previous=commandActor;
        commandActor=actor;
        rolling=true;
        try{
            if(dominationOrder==MindOrder.Recover){
                if(monsterGroundWeapon.Dropped)yield return RecoverMonsterWeapon();
                if(entry==domination&&!monsterGroundWeapon.Dropped)dominationOrder=MindOrder.Defend;
            }else if(dominationOrder==MindOrder.Move||dominationOrder==MindOrder.Attack){
                bool attack=dominationOrder==MindOrder.Attack;
                Vector2Int goal=mindDestination,here;
                int size=0,n;
                if(attack&&(!MindVictimAllowed(actor,mindVictim)||!CommandBody(mindVictim,out goal,out size)))
                    dominationOrder=MindOrder.Defend;
                else{
                    if(CommandCanMove(actor)){
                        CommandStand(actor);
                        var path=PlanMindMove(actor,goal,size,attack?MindReach(actor):0);
                        yield return WalkDirectedPath(actor,path,()=>entry==domination&&Dominated(actor)&&
                            (!attack||MindVictimAllowed(actor,mindVictim)));
                    }
                    if(entry!=domination||!Dominated(actor)||!CommandBody(actor,out here,out n))yield break;
                    if(!attack&&here==goal)dominationOrder=MindOrder.Defend;
                    if(attack){
                        if(!MindVictimAllowed(actor,mindVictim)||!CommandBody(mindVictim,out goal,out size))
                            dominationOrder=MindOrder.Defend;
                        else if(BattleMap.BodyDistance(here,n,goal,size)<=MindReach(actor)){
                            if(actor==-1){
                                if(monsterActions.Enabled((int)MonsterActionKind.CustomAttack)&&MonsterCanCastAttack&&
                                    MonsterShellAttackAllowed(mindVictim)&&combat.TryUseMonsterAction()){
                                    result.Consumed=true;
                                    yield return ResolveMonsterSpiritAttack(FindSummon(mindVictim));
                                }
                            }else{
                                yield return ResolveSpiritAttack(FindSummon(actor),mindVictim);
                                result.Consumed=FindSummon(actor)?.ActionAvailable!=true;
                            }
                            if(result.Consumed&&entry==domination)dominationOrder=MindOrder.Defend;
                        }
                    }
                }
            }
            if(entry!=domination||!Dominated(actor))yield break;
            result.Consumed=true;
            if(actor==-1?combat.TryMonsterDodge():FindSummon(actor)?.Dodge()==true)
                history.Insert(0,entry.Spell+" · "+TransitActorName(actor)+"自保闪避。");
        }finally{
            ObserveForcedSharedStop(actor);
            commandActor=previous;
            rolling=busy;
        }
    }
}
