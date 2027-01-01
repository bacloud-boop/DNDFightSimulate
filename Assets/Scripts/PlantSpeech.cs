using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string PlantSpeechSpell="Speak with Plants";
    sealed class PlantAudience
    {
        public int Scene,Mode;
        public long Until;
        public readonly HashSet<Vector2Int> Area=new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> Vegetation=new HashSet<Vector2Int>();
    }
    readonly List<PlantAudience> audiences=new List<PlantAudience>();
    readonly HashSet<Vector2Int> barrenCells=new HashSet<Vector2Int>();
    // Record the last visit per occupied square, not every frame or movement preview.
    readonly Dictionary<(int scene,Vector2Int cell,int actor),(string name,long time)> plantVisits=
        new Dictionary<(int,Vector2Int,int),(string,long)>();
    int plantRequest;
    string plantWords="";
    void ResetPlantSpeech()
    {
        audiences.Clear();
        barrenCells.Clear();
        plantVisits.Clear();
        plantRequest=0;
        plantWords="";
    }
    void NotePlantVisit(int actor,Vector2Int cell,int size,int scene)
    {
        if(!map.Locked||scene<0||size<=0||!LaughterAlive(actor)||
            (actor==0||actor==-1)&&map.IsContained(actor==0))return;
        string name=TransitActorName(actor);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            var point=new Vector2Int(cell.x+x,cell.y+y);
            if(map.Inside(point,1))plantVisits[(scene,point,actor)]=(name,worldRounds);
        }
    }
    void RecordPlantTravel(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        int scene=map.SceneOf(actor);
        if(oldN>0&&!landing){
            NotePlantVisit(actor,from,oldN,scene);
            foreach(var p in BattleMap.MovementAnchors(from,to))NotePlantVisit(actor,p,n,scene);
        }else NotePlantVisit(actor,to,n,scene);
    }
    bool PlantReach(Vector2Int p)=>BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,1)<=30&&
        !WallBetween(map.Player,map.PlayerSpaces,p,1);
    bool ExistingPlantTerrain(int x,int y)=>entangle.FullFootprint(x,y,1,worldRounds)||spikeGrowth.Cell(x,y,worldRounds);
    bool PlantGround(Vector2Int p)=>!map.IsWater(p)||ExistingPlantTerrain(p.x,p.y);
    string PlantSpeechError()=>map.IsContained(true)?"体内无法与外界植物建立联系。":
        worldRounds>long.MaxValue-100?"世界时间超出范围。":"";
    PlantAudience PlanPlantSpeech()
    {
        var area=new PlantAudience{Scene=map.SceneOf(0),Mode=plantRequest};
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            if(!PlantReach(p))continue;
            area.Area.Add(p);
            if(PlantGround(p)&&!barrenCells.Contains(p))area.Vegetation.Add(p);
        }
        return area;
    }
    void StartPlantSpeech(PlantAudience area)
    {
        audiences.RemoveAll(a=>a.Until<=worldRounds);
        area.Until=worldRounds+100;
        audiences.Add(area);
        foreach(int actor in BreathActors())
            if(map.SceneBody(actor,out var cell,out int n))NotePlantVisit(actor,cell,n,area.Scene);
        history.Insert(0,"植物交谈 · 固定区域持续10分钟，包含"+area.Vegetation.Count+"格植物。");
    }
    bool InPlantAudience(int actor)
    {
        if(actor==0||RealType(actor)!=12||!map.SceneBody(actor,out var cell,out int size))return false;
        foreach(var a in audiences){
            if(a.Scene!=map.SceneOf(actor)||a.Until<=worldRounds)continue;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                if(a.Area.Contains(new Vector2Int(cell.x+x,cell.y+y)))return true;
        }
        return false;
    }
    bool PlantDifficulty(int x,int y,int actor)
    {
        var p=new Vector2Int(x,y);
        for(int i=audiences.Count-1;i>=0;i--){
            var a=audiences[i];
            if(a.Mode!=0&&a.Scene==map.Scene&&a.Until>worldRounds&&a.Vegetation.Contains(p))return a.Mode==2;
        }
        return entangle.FullFootprint(x,y,1,worldRounds)&&!WishImmune(actor,"Entangle")||
            spikeGrowth.Cell(x,y,worldRounds)&&!WishImmune(actor,"Spike Growth");
    }
    bool PlantsHear(PlantAudience area)
    {
        if(area.Scene!=map.SceneOf(0)||area.Until<=worldRounds||!HidingObserverAwake(0)||map.IsContained(true))return false;
        double x=map.Player.x+(map.PlayerSpaces-1)*.5,y=map.Player.y+(map.PlayerSpaces-1)*.5;
        foreach(var p in area.Vegetation)
            if(!silence.BlocksSound(x,y,p.x,p.y,worldRounds))return true;
        return false;
    }
    void AskPlants(PlantAudience area,bool command)
    {
        if(!PlantsHear(area)||command&&string.IsNullOrWhiteSpace(plantWords)||!command&&ActorDeafened(0))return;
        SpeakAloud(0);
        if(command){
            history.Insert(0,"植物交谈 · 枝叶指令「"+plantWords.Trim()+"」");
            plantWords="";
            return;
        }
        var seen=new Dictionary<int,(string name,long time)>();
        foreach(var pair in plantVisits){
            var key=pair.Key;
            if(key.scene!=area.Scene||key.actor==0||!area.Area.Contains(key.cell)||worldRounds-pair.Value.time>=14400)continue;
            if(!seen.TryGetValue(key.actor,out var old)||pair.Value.time>old.time)seen[key.actor]=pair.Value;
        }
        var report=new List<string>();
        foreach(var visit in seen.Values)report.Add(visit.name+"（"+(worldRounds-visit.time)+"轮前）");
        history.Insert(0,"植物交谈 · 过去一天经过区域的生物 · "+(report.Count==0?"无记录":string.Join("、",report))+
            (outdoors?" · 天气为"+weather.Label+"。":" · 室内。"));
    }
}
