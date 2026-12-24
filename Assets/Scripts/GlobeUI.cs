using UnityEngine;

public sealed partial class TrainingGame
{
    bool storeGlobe;
    int freezeCorner;
    string orbX="1",orbY="1";
    static readonly string[] iceCorners={"左上","右上","左下","右下"};
    Vector2Int OrbAim()
    {
        int.TryParse(orbX,out int x);int.TryParse(orbY,out int y);
        return new Vector2Int(x-1,y-1);
    }
    void DrawCorner()
    {
        GUILayout.Label("冰面中心 · 选择命中格的一个角，覆盖6×6格内的水面。",small);
        freezeCorner=GUILayout.SelectionGrid(freezeCorner,iceCorners,2,button);
    }
    void DrawGlobeCast(bool fire)
    {
        if(!fire)storeGlobe=GUILayout.Toggle(storeGlobe,"暂存手中，稍后投出（占用一只手）",label);
        if(fire||!storeGlobe){
            GUILayout.Label("目标格 · 列 / 行",small);
            visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        }
        if(!fire)DrawCorner();
        if(!fire&&storeGlobe)return;
        var cell=SelectedSpellPoint();
        if(GlobeError(fire,cell,false)!="")return;
        var g=new SpellGlobe{Fire=fire,Scene=map.Scene,Inside=InsideActor(map,0)};
        GUILayout.Label("当前范围 · "+string.Join("、",GlobeTargets(g,cell).ConvertAll(id=>TransitActorName(id))),small);
    }
    void DrawGlobeControls(int actor)
    {
        if(globes.Count==0||rolling||reactionPending||spellTargeting||!GlobeReady(actor))return;
        bool fields=false,corner=false;
        foreach(var g in globes.ToArray()){
            if(g.Scene!=map.Scene)continue;
            string spot=g.Holder.HasValue?TransitActorName(g.Holder.Value)+"持有":
                "第"+(g.Cell.x+1)+"列第"+(g.Cell.y+1)+"行";
            GUILayout.Label(g.Title+" · "+spot+" · "+g.Dice+"d6 · "+(g.Until-worldRounds)+"轮",small);
            if(actor==0&&g.Fire&&GlobeWithinReach(g,-1)&&combat.Hp>0&&!combat.Aftermath&&
               GUILayout.Button("手动裁定 · 木桩被迫触碰光珠",button))
                StartCoroutine(ActOnGlobe(g,-1,GlobeAction.Touch,g.Cell,forced:true));
            if(!GlobeWithinReach(g,actor))continue;
            if(!fields){
                fields=true;
                GUILayout.Label("投掷或放下的目标列 / 行 · 消耗物件交互",small);
                orbX=IntegerField(orbX,false);orbY=IntegerField(orbY,false);
            }
            var aim=OrbAim();
            if(!g.Fire&&!corner){DrawCorner();corner=true;}
            void Offer(GlobeAction action,string caption,int ally=0)
            {
                var error=GlobeActionError(g,actor,action,aim,ally);
                bool old=GUI.enabled;
                GUI.enabled=old&&error=="";
                if(GUILayout.Button(new GUIContent(caption,error),button))
                    StartCoroutine(ActOnGlobe(g,actor,action,aim,freezeCorner,ally));
                GUI.enabled=old;
            }
            if(g.Fire){
                Offer(GlobeAction.Touch,"触碰光珠 · 成功后不投掷");
                Offer(GlobeAction.Throw,"触碰光珠 · 豁免成功后投掷（40尺）");
            }else if(!g.Holder.HasValue)Offer(GlobeAction.PickUp,"拿起冰封法球");
            else{
                if(map.Inside(aim,1)){
                    var impact=GlobeImpact(actor,aim,out _);
                    GUILayout.Label("预计命中 · "+(impact.x+1)+"列"+(impact.y+1)+"行，结冰"+
                        System.Linq.Enumerable.Count(IceCells(impact,freezeCorner))+"格",small);
                }
                Offer(GlobeAction.Throw,"手掷冰封法球（40尺）");
                if(SlingReady(actor))Offer(GlobeAction.Sling,"投石索发射（正常射程）");
                Offer(GlobeAction.SetDown,"轻放到目标格（5尺内）");
                foreach(int ally in BreathActors())if(CanPassGlobe(actor,ally))Offer(GlobeAction.Pass,"交给"+TransitActorName(ally),ally);
            }
        }
    }
    void DrawGlobeAreas(Rect board)
    {
        if(map.Scene==0)foreach(var sheet in iceSheets)if(sheet.Until>worldRounds)
            foreach(var cell in sheet.Cells)Fill(CellRect(board,cell),new Color(.65f,.94f,1f,.65f));
        foreach(var g in globes)if(g.Scene==map.Scene&&!g.Inside.HasValue){
            var rect=CellRect(board,g.Cell);
            Fill(rect,g.Fire?new Color(1,.36f,.04f,.7f):new Color(.36f,.84f,1,.66f));
            GUI.Label(rect,g.Fire?"珠":"冰",centered);
        }
        bool fire=panel=="spells"&&selectedSpellName==DelayedName;
        Vector2Int center;
        if(fire||panel=="spells"&&selectedSpellName==FreezingName&&!storeGlobe){
            if(map.IsContained(true)||!VisionPoint(out center))return;
        }else{
            int actor=panel=="spells"&&selectedSpellName==""?0:panel=="rescue"?BattleMap.RescueId:
                panel=="summons"&&summonTurns.Current!=null?summonTurns.Current.Id:-1;
            if(actor==-1||globes.Count==0||!GlobeReady(actor))return;
            var held=globes.Find(g=>g.Holder==actor&&!g.Inside.HasValue);
            var aim=OrbAim();
            if(held==null||GlobeActionError(held,actor,GlobeAction.Throw,aim)!="")return;
            center=GlobeImpact(actor,aim,out _);
        }
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            if(BattleMap.FeetBetween(p,center)<=(fire?20:60)&&!WallBetween(center,1,p,1))
                Fill(CellRect(board,p),fire?new Color(1,.32f,.12f,.22f):new Color(.21f,.56f,1f,.2f));
        }
        if(!fire)foreach(var cell in IceCells(center,freezeCorner))
            Fill(CellRect(board,cell),new Color(.58f,.95f,1,.55f));
    }
}
