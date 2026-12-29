using UnityEngine;

public sealed partial class TrainingGame
{
    string phantomAppearance="雾白骏马";
    int phantomRider;
    PhantomPlan CapturePhantom()=>new PhantomPlan{
        Cell=SelectedSpellPoint(),Rider=phantomRider,Appearance=string.IsNullOrWhiteSpace(phantomAppearance)?"骏马":phantomAppearance.Trim()};
    void DrawPhantomChoices()
    {
        DrawSurveyPoint("魅影驹 · 30尺内地面，指定2×2左上格");
        GUILayout.Label("外观 · 随驹附带鞍具、嚼子与缰绳",small);
        phantomAppearance=GUILayout.TextField(phantomAppearance,24);
        GUILayout.Label("指定唯一骑手，须在坐骑5尺内上马",small);
        void Choice(int id){
            if(PhantomCandidate(id)&&GUILayout.Button((phantomRider==id?"✓ ":"")+TransportName(id),button))phantomRider=id;
        }
        Choice(0);Choice(-1);Choice(BattleMap.RescueId);
        foreach(var unit in map.SceneSummons)Choice(unit.Id);
    }
    void DrawPhantomOrders(int actor)
    {
        foreach(var p in phantoms){
            var h=p.Horse;
            if(!map.OnScene(h.Id))continue;
            bool monster=p.Rider==-1&&actor==0;
            if(!monster&&actor!=p.Rider)continue;
            bool old=GUI.enabled;
            GUILayout.Label(h.Name+" · "+TransportName(p.Rider)+(p.Seated?" 骑乘":" 专属"),heading);
            GUILayout.Label((h.PhantomFading?"消散中 · 仅可下马":p.Seated?"共享坐骑占地":"原地闪避")+" · 剩余"+(p.Until-worldRounds)+"回合",small);
            if(h.PhantomFading&&!p.Seated||monster&&combat.Aftermath)continue;
            if(!p.Seated){
                DrawTransportWeight(p.Rider);
                long mass=TransportMass(p.Rider);
                GUILayout.Label("骑手总重 "+(mass<0?"待填":WeightUnits.Format(mass))+" / "+
                    WeightUnits.Format(CarryingRules.CapacityOunces(SummonAbility(h,0),h.Size)),small);
            }
            bool ready=old&&!summonActing&&!reactionPending&&!greaseResolving&&
                (actor==0?ForceControlReady:actor==BattleMap.RescueId?RescueTurnAllowed&&rescueCarrier.Conscious:
                summonTurns.Current?.Id==actor&&summonTurns.Current.TurnActive&&!summonTurns.Current.ConditionIncapacitated);
            string action=(p.Seated?"下马":"上马")+" · "+Mathf.Max(1,PhantomRiderSpeed(p.Rider)/2)+"尺";
            if(monster){
                GUI.enabled=ready;
                if(GUILayout.Button((p.MonsterOrder?"取消预约 · ":"木桩下回合 · ")+action,button))p.MonsterOrder=!p.MonsterOrder;
            }else{
                GUI.enabled=ready&&CanSeatPhantom(p,actor);
                if(GUILayout.Button(action,button)&&!TogglePhantom(p,actor))history.Insert(0,"骑手移动力不足。");
                if(p.Seated&&h.Alive){
                    if(ready)PreparePhantomTurn(p);
                    GUI.enabled=ready&&h.ActionAvailable;
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("疾走",button))h.Dash();
                    if(GUILayout.Button("撤离",button))h.Disengage();
                    if(GUILayout.Button("闪避",button))h.Dodge();
                    GUILayout.EndHorizontal();
                    GUI.enabled=ready&&h.MovementRemaining>0;
                    GUILayout.Label("坐骑剩余"+h.MovementRemaining+"尺 · 目的地左上格列／行",small);
                    GUILayout.BeginHorizontal();
                    p.Column=IntegerField(p.Column,false);p.Row=IntegerField(p.Row,false);
                    GUILayout.EndHorizontal();
                    if(GUILayout.Button("骑行",button)&&int.TryParse(p.Column,out int x)&&int.TryParse(p.Row,out int y)&&x>0&&y>0)
                        StartCoroutine(RidePhantom(p,new Vector2Int(x-1,y-1)));
                }
            }
            GUI.enabled=old;
        }
    }
}
