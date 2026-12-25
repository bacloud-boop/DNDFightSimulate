using System.Collections;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool CanSpeakService(PlanarService s)=>s!=null&&s.Actor!=0&&ActiveService(s.Actor)==s&&
        !combat.Aftermath&&!rolling&&!summonTurns.Active&&!reactionPending&&PlayerTurnAllowed&&combat.PlayerCanAct&&
        !Dominated(s.Actor)&&CanSpeakPassword(0,map.Player,map.PlayerSpaces)&&HearsOrder(s.Actor,s.Language);

    void GiveServiceOrder(PlanarService s,ServiceOrder order,Vector2Int destination=default,int victim=0)
    {
        if(!CanSpeakService(s))return;
        string text;
        switch(order){
            case ServiceOrder.Move:
                if(!map.CommandCanEnd(s.Actor,destination))return;
                s.Destination=destination;
                text="前往"+GridName(destination);
                break;
            case ServiceOrder.Attack:
                if(!MindVictimAllowed(s.Actor,victim)||s.Actor==-1&&!monsterActions.Enabled((int)MonsterActionKind.CustomAttack)||
                    ControlledSteed&&steed.Id==s.Actor)return;
                s.Victim=victim;s.VictimIdentity=FriendsIdentity(victim);
                text="攻击"+TransitActorName(victim)+"一次";
                break;
            case ServiceOrder.Defend:text="原地守卫";break;
            case ServiceOrder.Custom:
                text=s.Draft.Trim();
                if(text=="")return;
                break;
            default:return;
        }
        SpeakAloud(0);
        s.Text=text;s.Order=order;
        history.Insert(0,"异界誓缚 · 命令"+TransitActorName(s.Actor)+"「"+text+"」。");
    }
    void ReportService(PlanarService s)
    {
        s.Order=ServiceOrder.Report;
        s.Text=map.SameScene(0,s.Actor)?"返回施法者身边报告":"回誓缚地点等候";
    }
    void DrawServiceOrders()
    {
        foreach(var s in services.Values){
            if(ActiveService(s.Actor)!=s)continue;
            GUILayout.Label("异界誓缚 · "+TransitActorName(s.Actor)+" · 剩余"+(s.Until-worldRounds)+"轮",small);
            if(s.Actor==0||s.Actor==BattleMap.RescueId){GUILayout.Label("由玩家直接操作。",small);continue;}
            GUILayout.Label(s.Order==ServiceOrder.None?"尚未发令，维持原行动。":"现有指令 · "+s.Text,small);
            if(combat.Aftermath)continue;
            s.Language=GUILayout.SelectionGrid(s.Language,new[]{"不懂语言","语言不通","共同语言"},3,button);
            bool old=GUI.enabled;
            bool ready=CanSpeakService(s);
            if(!ready)GUILayout.Label("需要能够发声、听到并理解指令；支配期间暂停履行。",small);
            GUI.enabled=old&&ready;
            if(GUILayout.Button("下令原地守卫",button))GiveServiceOrder(s,ServiceOrder.Defend);
            GUILayout.BeginHorizontal();
            GUILayout.Label("列",small);s.Column=IntegerField(s.Column,false);
            GUILayout.Label("行",small);s.Row=IntegerField(s.Row,false);
            bool move=GUILayout.Button("前往指定格",button);
            GUILayout.EndHorizontal();
            if(move){
                if(int.TryParse(s.Column,out int x)&&int.TryParse(s.Row,out int y)&&x>0&&x<=map.Size&&y>0&&y<=map.Size&&
                    map.CommandCanEnd(s.Actor,new Vector2Int(x-1,y-1)))GiveServiceOrder(s,ServiceOrder.Move,new Vector2Int(x-1,y-1));
                else history.Insert(0,"异界誓缚 · 请输入合法的列与行。");
            }
            if(!(ControlledSteed&&steed.Id==s.Actor)&&(s.Actor!=-1||monsterActions.Enabled((int)MonsterActionKind.CustomAttack)))
                foreach(int t in BreathActors())
                    if(MindVictimAllowed(s.Actor,t)&&GUILayout.Button("攻击"+TransitActorName(t)+"一次",button))
                        GiveServiceOrder(s,ServiceOrder.Attack,victim:t);
            GUILayout.Label("自由指令与敌对目标的曲解由玩家裁定，等待期间自保。",small);
            s.Draft=GUILayout.TextField(s.Draft,160,fieldStyle);
            if(GUILayout.Button("发出自由指令",button))GiveServiceOrder(s,ServiceOrder.Custom);
            GUI.enabled=old&&!rolling;
            if(s.Order==ServiceOrder.Custom&&GUILayout.Button("记录任务已完成",button))ReportService(s);
            GUI.enabled=old;
        }
    }
    bool ServiceVictim(PlanarService s)=>ReferenceEquals(s.VictimIdentity,FriendsIdentity(s.Victim))&&MindVictimAllowed(s.Actor,s.Victim);
    IEnumerator FollowService(int actor,CommandResolution result)
    {
        var s=ActiveService(actor);
        if(s==null||s.Order==ServiceOrder.None||actor==0||actor==BattleMap.RescueId||combat.Aftermath||Dominated(actor))yield break;
        int previous=commandActor;
        bool busy=rolling;
        commandActor=actor;rolling=true;
        result.Consumed=true;
        try{
            bool report=s.Order==ServiceOrder.Report;
            bool attack=s.Order==ServiceOrder.Attack;
            if(report||attack||s.Order==ServiceOrder.Move){
                Vector2Int goal=s.Destination;
                int size=0,reach=0;
                bool same=map.SameScene(0,actor);
                bool canReach=true;
                if(report){
                    if(same){goal=map.Player;size=map.PlayerSpaces;reach=5;}
                    else{goal=s.Home;canReach=map.SceneOf(actor)==s.Scene;}
                }else if(attack){
                    canReach=ServiceVictim(s)&&CommandBody(s.Victim,out goal,out size);
                    if(canReach)reach=MindReach(actor);
                    else if(!ReferenceEquals(s.VictimIdentity,FriendsIdentity(s.Victim))||!LaughterAlive(s.Victim))ReportService(s);
                }
                if(canReach&&CommandCanMove(actor)){
                    CommandStand(actor);
                    var path=PlanMindMove(actor,goal,size,reach);
                    yield return WalkDirectedPath(actor,path,()=>ActiveService(actor)==s&&(!attack||ServiceVictim(s)));
                }
                if(ActiveService(actor)!=s||!CommandBody(actor,out var here,out int n))yield break;
                if(canReach&&attack&&ServiceVictim(s)&&CommandBody(s.Victim,out goal,out size)&&
                    BattleMap.BodyDistance(here,n,goal,size)<=reach){
                    var strike=new CommandResolution();
                    yield return DirectedStrike(actor,s.Victim,strike);
                    if(strike.Consumed){ReportService(s);yield break;}
                }else if(canReach&&report&&(same?BattleMap.BodyDistance(here,n,goal,size)<=5:here==goal)){
                    s.Order=ServiceOrder.Wait;
                    s.Text=same?"已向施法者报告，等候新指令":"已返回誓缚地点等候";
                    history.Insert(0,TransitActorName(actor)+" · "+s.Text+"。");
                }else if(s.Order==ServiceOrder.Move&&here==goal)ReportService(s);
            }
            if(actor==-1)combat.TryMonsterDodge();else FindSummon(actor)?.Dodge();
        }finally{
            ObserveForcedSharedStop(actor);
            commandActor=previous;rolling=busy;
        }
    }
}
