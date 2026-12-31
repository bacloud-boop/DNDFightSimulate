using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string HoundName="Mordenkainen’s Faithful Hound";
    const int HoundTrigger=34;
    sealed class WatchHound
    {
        public int Slot=4;
        public Vector2Int Cell;
        public string Password;
        public int Scene;
        public long Expires,Dc,Revision,CastTurn,LastBite=-1;
        public readonly HashSet<int> Speakers=new HashSet<int>(),Inside=new HashSet<int>();
    }
    readonly List<WatchHound> hounds=new List<WatchHound>();
    readonly HashSet<int> houndSpeakers=new HashSet<int>();
    string houndPassword="守望";
    string HoundError(Vector2Int p)
    {
        if(string.IsNullOrWhiteSpace(houndPassword))return "请指定口令。";
        if(worldRounds>long.MaxValue-FaithDuration)return "世界时间超出范围。";
        if(map.IsContained(true)||!map.CanPlaceSummon(p,1))return "请选择可见空位。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,1)>30)return "超出30尺。";
        return VisibilityAt(true,p,1)<2&&!WallBetween(map.Player,map.PlayerSpaces,p,1)?"":"目标格不可见或路径受阻。";
    }
    void DrawHoundCell()
    {
        GUILayout.Label("目标列、行（从1开始）",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
    }
    void DrawHoundChoices()
    {
        DrawHoundCell();
        GUILayout.Label("口令（仅免除吠叫，不改变敌我或啮咬目标）",small);
        houndPassword=GUILayout.TextField(houndPassword,32,fieldStyle);
        GUILayout.Label("勾选已在靠近前说过口令的生物",small);
        foreach(int id in BreathActors()){
            if(GUILayout.Toggle(houndSpeakers.Contains(id),TransitActorName(id),label))houndSpeakers.Add(id);
            else houndSpeakers.Remove(id);
        }
    }
    void CastHound(Vector2Int p,int caster,int slot=4)
    {
        if(HoundError(p)!="")return;
        var dog=new WatchHound{Slot=slot,Cell=p,Scene=map.Scene,Expires=worldRounds+FaithDuration,
            Password=houndPassword.Trim(),Dc=RouteSaveDc(caster),Revision=++wallRevision,CastTurn=terrainTurn};
        dog.Speakers.UnionWith(houndSpeakers);
        hounds.Add(dog);
        history.Insert(0,"魔邓肯忠犬 · 出现在第"+(p.x+1)+"列第"+(p.y+1)+"行，不占据移动空间。");
        ScanHound(dog);
    }
    bool HoundPresent(WatchHound dog)=>worldRounds<dog.Expires&&dog.Scene==map.Scene&&map.SceneOf(0)==dog.Scene&&
        BattleMap.BodyDistance(map.Player,map.PlayerSpaces,dog.Cell,1)<=300;
    bool LivingBodyOnScene(int actor)=>map.OnScene(actor)&&LaughterAlive(actor)&&
        (actor!=0&&actor!=-1||!map.IsContained(actor==0));
    void RefreshHounds()
    {
        if(hounds.Count==0)return;
        hounds.RemoveAll(d=>worldRounds>=d.Expires||map.SceneOf(0)!=d.Scene||
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,d.Cell,1)>300);
        foreach(var dog in hounds)if(HoundPresent(dog))ScanHound(dog);
    }
    void ScanHound(WatchHound dog)
    {
        foreach(int id in BreathActors()){
            if(LivingBodyOnScene(id)&&map.SceneBody(id,out var p,out int n))CheckHoundEntry(dog,id,p,n);
            else dog.Inside.Remove(id);
        }
    }
    void CheckHoundEntry(WatchHound dog,int actor,Vector2Int p,int n)
    {
        // Truesight ignores invisibility and darkness. The signal never reveals the intruder's cell.
        if(EnsnareSize(actor)<1||BattleMap.BodyDistance(dog.Cell,1,p,n)>30||
            WallSight(dog.Cell.x*5,dog.Cell.y*5,(p.x+(n-1)*.5)*5,(p.y+(n-1)*.5)*5)){
            dog.Inside.Remove(actor);
            return;
        }
        if(!dog.Inside.Add(actor)||dog.Speakers.Contains(actor))return;
        if(ActorDeafened(0)||silence.BlocksSound(dog.Cell.x,dog.Cell.y,map.Player.x+(map.PlayerSpaces-1)*.5,
            map.Player.y+(map.PlayerSpaces-1)*.5,worldRounds))return;
        history.Insert(0,"魔邓肯忠犬 #"+dog.Revision+"大声吠叫，有未报口令的生物进入30尺警戒范围。");
    }
    void ObserveHoundMovement(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(hounds.Count==0||!LivingBodyOnScene(id))return;
        foreach(var dog in hounds){
            if(!HoundPresent(dog))continue;
            if(!landing&&oldN>0&&from!=to)
                foreach(var p in BattleMap.MovementAnchors(from,to))CheckHoundEntry(dog,id,p,n);
            CheckHoundEntry(dog,id,to,n);
        }
    }
    bool HoundCanBite(WatchHound dog)=>HoundPresent(dog)&&LivingBodyOnScene(-1)&&
        BattleMap.BodyDistance(dog.Cell,1,map.Monster,map.MonsterSpaces)<=5&&
        !WallBetween(dog.Cell,1,map.Monster,map.MonsterSpaces);
    void HoundTurnStart(int actor)
    {
        if(actor!=0||hounds.Count==0)return;
        RefreshHounds();
        foreach(var dog in hounds){
            if(dog.LastBite==terrainTurn||dog.CastTurn==terrainTurn||!HoundCanBite(dog))continue;
            dog.LastBite=terrainTurn;
            startStatuses.Add(new StartStatus{Kind=HoundTrigger,Actor=-1,Revision=dog.Revision});
        }
    }
    IEnumerator ResolveHound(StartStatus entry)
    {
        var dog=hounds.Find(d=>d.Revision==entry.Revision);
        if(dog==null||!HoundCanBite(dog))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(-1,0,dog.Dc,failed,"魔邓肯忠犬",1,dog.Cell);
        if(!failed.Contains(-1))yield break;
        int total=0;
        var rolls=new int[4];
        for(int i=0;i<4;i++){rolls[i]=Random.Range(1,9);total+=rolls[i];}
        yield return PresentRoll(8,rolls,"魔邓肯忠犬 · 4d8力场 = "+total);
        var damage=new RayDamage();
        yield return ReduceRayDamage(true,total,"力场","魔邓肯忠犬",damage);
        ApplyMappedAreaDamage(-1,0,damage.Amount,6,"魔邓肯忠犬",true);
        CheckBattleOutcome();
    }
    bool CanMoveHound(WatchHound dog,Vector2Int p)=>HoundPresent(dog)&&dog.CastTurn!=terrainTurn&&
        terrainActor==0&&PlayerTurnAllowed&&!rolling&&!reactionPending&&!spellTargeting&&draggingToken<0&&!summonTurns.Active&&
        map.Inside(p,1)&&dog.Cell!=p&&BattleMap.BodyDistance(dog.Cell,1,p,1)<=30&&!WallBetween(dog.Cell,1,p,1)&&
        (combat.Aftermath?combat.AftermathMagicActionAvailable:combat.MagicActionAvailable);
    void MoveHound(WatchHound dog,Vector2Int p)
    {
        if(!CanMoveHound(dog,p)||!combat.TryUseAftermathMagicAction())return;
        foreach(var step in BattleMap.MovementAnchors(dog.Cell,p)){dog.Cell=step;ScanHound(dog);}
        dog.Cell=p;
        ScanHound(dog);
        history.Insert(0,"魔邓肯忠犬移动至第"+(p.x+1)+"列第"+(p.y+1)+"行。");
    }
    void DrawHoundControl()
    {
        if(hounds.Count==0)return;
        DrawHoundCell();
        foreach(var dog in hounds){
            if(!HoundPresent(dog))continue;
            bool old=GUI.enabled;
            GUI.enabled=old&&VisionPoint(out var p)&&CanMoveHound(dog,p);
            if(GUILayout.Button("移动忠犬 #"+dog.Revision+" · 魔法动作 · 剩余"+(dog.Expires-worldRounds)+"回合",button))
                MoveHound(dog,SelectedSpellPoint());
            GUI.enabled=old;
            GUILayout.Label("口令："+dog.Password+" · 当前位置 "+(dog.Cell.x+1)+"列 "+(dog.Cell.y+1)+"行",small);
        }
    }
    void DrawHounds(Rect board)
    {
        if(map.SceneOf(0)!=map.Scene)return;
        foreach(var dog in hounds)if(HoundPresent(dog))GUI.Label(CellRect(board,dog.Cell),"犬",small);
        if(panel!="spells"||selectedSpellName!=HoundName||!VisionPoint(out var center))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            int feet=BattleMap.BodyDistance(center,1,p,1);
            if(feet<=30)Fill(CellRect(board,p),new Color(.85f,.6f,.15f,feet<=5?.42f:.11f));
        }
    }
}
