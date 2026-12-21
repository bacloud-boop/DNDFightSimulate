using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class DeathBurst
    {
        public int Source,Scene,Spaces,Slot;
        public long Dc;
        public Vector2Int Cell;
        public readonly List<int> Targets=new List<int>();
    }
    readonly Queue<DeathBurst> deathThroes=new Queue<DeathBurst>();
    SummonedUnit yugolothPending;
    Vector2Int yugolothCell;
    int yugolothDecision;
    void ClearFiendActions()
    {
        deathThroes.Clear();
        yugolothPending=null;
        yugolothDecision=0;
    }
    string FiendTrait(SpiritProfile rules)
    {
        if(rules.Kind==SpiritKind.Demon)return "死亡爆发 · 生命归零或法术结束时，10尺内生物受2d10＋"+rules.Slot+"火焰伤害，敏捷豁免成功减半。";
        if(rules.Kind==SpiritKind.Devil)return "魔鬼视野 · 黑暗视觉不受魔法黑暗阻挡。烈焰打击可选5尺近战或150尺远程。";
        return "爪击后无论命中与否，可立即传送至30尺内可见空位。";
    }
    void DrawFiendControl(SpiritProfile rules)
    {
        GUILayout.Label(FiendTrait(rules),small);
        if(rules.Kind==SpiritKind.Devil&&!summonActing)
            rules.FireRanged=GUILayout.SelectionGrid(rules.FireRanged?1:0,new[]{"近战 · 5尺","远程 · 150尺"},2,button)==1;
    }
    void QueueDeathThroes(SummonedUnit unit)
    {
        var rules=ProfileFor(unit);
        if(rules==null||rules.Kind!=SpiritKind.Demon||rules.ExplosionQueued)return;
        rules.ExplosionQueued=true;
        var burst=new DeathBurst{Source=unit.Id,Scene=map.SceneOf(unit.Id),Cell=new Vector2Int(unit.X,unit.Y),
            Spaces=unit.Spaces,Slot=rules.Slot,Dc=rules.Dc};
        if(burst.Scene<0)return;
        // Capture the footprint and occupants before dismissal or a replacement summon.
        int scene=map.Scene;
        try{
            map.ViewScene(burst.Scene);
            foreach(int id in BreathActors()){
                if(id==unit.Id||!LivingBodyOnScene(id)||!map.SceneBody(id,out var p,out int n))continue;
                if(BattleMap.BodyDistance(burst.Cell,burst.Spaces,p,n)<=10&&!WallBetween(burst.Cell,burst.Spaces,p,n))
                    burst.Targets.Add(id);
            }
        }finally{map.ViewScene(scene);}
        deathThroes.Enqueue(burst);
    }
    IEnumerator ResolveDeathThroes(DeathBurst burst)
    {
        int scene=map.Scene;
        bool fire=webAreaFire;
        outcomeDeferDepth++;
        try{
            map.ViewScene(burst.Scene);
            var failed=new HashSet<int>();
            foreach(int id in burst.Targets){
                if(!LivingBodyOnScene(id))continue;
                yield return RollMappedAbilitySave(id,burst.Source,burst.Dc,failed,"死亡爆发",1,
                    effectOrigin:burst.Cell,effectOriginSpaces:burst.Spaces,magical:false);
            }
            int[] diceValues={Random.Range(1,11),Random.Range(1,11)};
            int total=diceValues[0]+diceValues[1]+burst.Slot;
            yield return PresentRoll(10,diceValues,"死亡爆发 · 2d10＋"+burst.Slot+" = "+total+" 火焰");
            IgniteWebArea((x,y)=>BattleMap.BodyDistance(burst.Cell,burst.Spaces,new Vector2Int(x,y),1)<=10&&
                !WallBetween(burst.Cell,burst.Spaces,new Vector2Int(x,y),1));
            webAreaFire=true;
            int self=0;
            foreach(int id in burst.Targets){
                if(!LivingBodyOnScene(id))continue;
                bool fail=failed.Contains(id);
                int damage=ApplyMappedAreaDamage(id,burst.Source,fail?total:total/2,5,"死亡爆发",fail);
                if(id==0)self=damage;
            }
            webAreaFire=fire;
            yield return MaintainConcentration(self);
            ReconcileFallenRescue();
            RefreshUndeadFollowers();
            RefreshBestialSpirit();
        }finally{
            webAreaFire=fire;
            map.ViewScene(scene);
            outcomeDeferDepth--;
            CheckBattleOutcome();
        }
    }
    bool CanYugolothStep(SummonedUnit unit,Vector2Int cell)
    {
        return unit!=null&&unit.Alive&&ProfileFor(unit)?.Kind==SpiritKind.Yugoloth&&map.OnScene(unit.Id)&&
            !unit.Stunned&&!unit.ConditionIncapacitated&&unit.SleepStage==0&&!unit.FeignDeath&&
            cell!=new Vector2Int(unit.X,unit.Y)&&map.CanTeleportSummon(unit.Id,cell,30)&&
            SpiritSeesAt(unit,unit.Id,unit.X,unit.Y,cell.x,cell.y,unit.Spaces,pointTarget:true);
    }
    IEnumerator YugolothStep(SummonedUnit unit)
    {
        if(!unit.Alive||combat.Aftermath||combat.BattleFinished||!map.OnScene(unit.Id)||ProfileFor(unit)?.Kind!=SpiritKind.Yugoloth)yield break;
        yugolothDecision=-1;
        yugolothCell=new Vector2Int(unit.X,unit.Y);
        yugolothPending=unit;
        try{while(yugolothPending!=null&&yugolothDecision<0)yield return null;}
        finally{yugolothPending=null;}
        var cell=yugolothCell;
        if(yugolothDecision!=1||!CanYugolothStep(unit,cell))yield break;
        var blocked=new HashSet<int>();
        yield return CageEscape(unit.Id,cell,unit.Spaces,blocked);
        if(blocked.Count!=0||!CanYugolothStep(unit,cell)||!map.TeleportSummon(unit.Id,cell,30))yield break;
        history.Insert(0,"尤格罗斯魔传送至第"+(cell.x+1)+"列第"+(cell.y+1)+"行。");
        ObserveWaterBreathing();
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
    }
    void DrawYugolothStep()
    {
        var unit=yugolothPending;
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.85f));
        Surface(new Rect(300,90,1000,730),paperTexture);
        var board=new Rect(710,180,540,540);
        DrawMap(board,false);
        var e=Event.current;
        var pointer=BoardPointer();
        if(e.type==EventType.MouseDown&&e.button==0&&board.Contains(pointer)){
            float width=board.width/map.Size;
            yugolothCell=new Vector2Int((int)((pointer.x-board.x)/width),(int)((pointer.y-board.y)/width));
            e.Use();
        }
        bool valid=CanYugolothStep(unit,yugolothCell);
        if(map.Inside(yugolothCell,unit.Spaces))
            Fill(BodyRect(board,yugolothCell,unit.Spaces),valid?new Color(.2f,.8f,.3f,.45f):new Color(.9f,.2f,.2f,.45f));
        GUILayout.BeginArea(new Rect(340,230,330,460));
        GUILayout.Label("爪击后传送",heading);
        GUILayout.Label("点击地图选择2×2落点的左上格。须为30尺内可见空位。",small);
        GUILayout.Label(valid?"第"+(yugolothCell.x+1)+"列第"+(yugolothCell.y+1)+"行":"当前落点不可用",small);
        bool old=GUI.enabled;
        GUI.enabled=old&&valid;
        if(GUILayout.Button("传送",button))yugolothDecision=1;
        GUI.enabled=old;
        if(GUILayout.Button("留在原地",button))yugolothDecision=0;
        GUILayout.EndArea();
    }
}
