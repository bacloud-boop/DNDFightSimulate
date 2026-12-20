using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string RadianceStormName="Jallarzi's Storm of Radiance",StormTitle="贾拉兹光辉风暴";
    const int StormSaveKind=33;
    sealed class RadianceStorm
    {
        public Vector2Int Cell;
        public long Revision,Dc;
        public int Scene,Dice;
        public readonly Dictionary<int,long> Saves=new Dictionary<int,long>();
    }
    RadianceStorm radianceStorm;
    bool StormActive=>radianceStorm!=null&&concentrationSpell==StormTitle&&worldRounds<concentrationExpiresWorld;
    bool StormCovers(Vector2Int p,int n)=>StormActive&&radianceStorm.Scene==map.Scene&&
        BattleMap.BodyDistance(radianceStorm.Cell,1,p,n)<=10&&!WallBetween(radianceStorm.Cell,1,p,n);
    bool StormPresent(int actor)=>StormActive&&map.OnScene(actor)&&LaughterAlive(actor)&&
        ((actor!=0&&actor!=-1)||!map.IsContained(actor==0));
    bool InRadianceStorm(int actor)=>StormPresent(actor)&&map.SceneBody(actor,out var p,out int n)&&StormCovers(p,n);
    bool MaySaveStorm(int actor)=>StormPresent(actor)&&(!radianceStorm.Saves.TryGetValue(actor,out long turn)||turn!=terrainTurn);
    bool StormEndAvailable(int actor)=>MaySaveStorm(actor)&&InRadianceStorm(actor);
    void QueueStorm(int actor)
    {
        if(!MaySaveStorm(actor)||startStatuses.Exists(s=>s.Kind==StormSaveKind&&s.Actor==actor))return;
        startStatuses.Add(new StartStatus{Actor=actor,Revision=radianceStorm.Revision,Kind=StormSaveKind});
    }
    void ObserveStorm(int actor,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(!MaySaveStorm(actor))return;
        bool inside=oldN>0&&StormCovers(from,oldN);
        if(landing||from==to){if(!inside&&StormCovers(to,n))QueueStorm(actor);return;}
        foreach(var p in BattleMap.MovementAnchors(from,to)){
            bool now=StormCovers(p,n);
            if(!inside&&now){QueueStorm(actor);break;}
            inside=now;
        }
    }
    string StormError()
    {
        string error=MindAreaError(120,10);
        return error!=""?error:VisibilityAt(true,SelectedSpellPoint(),1)<2?"":"必须能看见风暴中心。";
    }
    void EndRadianceStorm()
    {
        radianceStorm=null;
        startStatuses.RemoveAll(s=>s.Kind==StormSaveKind);
    }
    IEnumerator CastStorm(Vector2Int center,int caster,int slot)
    {
        concentrationSpell=StormTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+10;
        radianceStorm=new RadianceStorm{Cell=center,Scene=map.Scene,Dice=slot-3,Dc=RouteSaveDc(caster),Revision=spellCastSequence};
        yield return StormDamage(SphereActors(0,center,10));
    }
    IEnumerator ResolveStorm(StartStatus entry)
    {
        if(!MaySaveStorm(entry.Actor)||entry.Revision!=radianceStorm.Revision)yield break;
        yield return StormDamage(new List<int>{entry.Actor});
    }
    IEnumerator StormDamage(List<int> actors)
    {
        var active=radianceStorm;
        actors.RemoveAll(actor=>!MaySaveStorm(actor));
        if(actors.Count==0)yield break;
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try{
            foreach(int id in actors){
                active.Saves[id]=terrainTurn;
                yield return RollMappedAbilitySave(id,0,active.Dc,failed,StormTitle,2,active.Cell);
            }
            var packet=new long[13];
            foreach(int type in new[]{11,12}){
                var rolls=new int[active.Dice];
                for(int i=0;i<rolls.Length;i++)packet[type]+=rolls[i]=Random.Range(1,11);
                yield return PresentRoll(10,rolls,StormTitle+" · "+active.Dice+"d10 "+DamageTypes.Names[type]+" "+packet[type]);
            }
            var reduced=new RayDamage();
            yield return ReduceRayPacket(true,packet,true,StormTitle,reduced);
            int self=0;
            foreach(int id in actors){
                bool saved=!failed.Contains(id);
                int amount=ApplyMappedDamagePacket(id,0,IceStormRules.AfterSave(reduced.Raw,saved));
                if(id==0)self=amount;
                history.Insert(0,StormTitle+" · "+TransitActorName(id)+(saved?"体质豁免成功，分别减半":"体质豁免失败")+"，受到"+amount+"点伤害。");
            }
            yield return MaintainConcentration(self);
            RefreshBestialSpirit();RefreshUndeadFollowers();ReconcileFallenRescue();RefreshHiding();
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
    void DrawRadianceStorm(Rect board)
    {
        bool preview=panel=="spells"&&selectedSpellName==RadianceStormName;
        if(!StormActive&&!preview)return;
        var center=SelectedSpellPoint();
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);
            if(StormCovers(cell,1)||preview&&map.Inside(center,1)&&BattleMap.BodyDistance(center,1,cell,1)<=10&&!WallBetween(center,1,cell,1))
                Fill(CellRect(board,cell),new Color(1,.9f,.47f,.34f));
        }
    }
}
