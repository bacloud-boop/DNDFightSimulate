using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class SunburstBlindness
    {
        public long Id, Dc, End;
        public int Target, Source;
        public object Identity;
    }
    readonly List<SunburstBlindness> sunburstBlindness = new List<SunburstBlindness>();
    long sunburstSequence;
    bool SunburstActive(SunburstBlindness e, int actor) => e.Target==actor && worldRounds<e.End &&
        ReferenceEquals(e.Identity,FriendsIdentity(actor)) && LaughterAlive(actor);
    bool SunburstBlind(int actor) => sunburstBlindness.Exists(e=>SunburstActive(e,actor));
    int ClearSunburstBlindness(int actor,long now) => sunburstBlindness.RemoveAll(e=>e.Target==actor && now<e.End);
    void QueueSunburstSaves(int actor)
    {
        foreach(var effect in sunburstBlindness)
            if(SunburstActive(effect,actor))
                startStatuses.Add(new StartStatus{Actor=actor,Kind=15,Revision=effect.Id,Group=effect.Dc});
    }
    IEnumerator RepeatSunburstSave(long id)
    {
        var effect=sunburstBlindness.Find(e=>e.Id==id);
        if(effect==null||!SunburstActive(effect,effect.Target))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(effect.Target,effect.Source,effect.Dc,failed,"阳炎爆 #"+id,2);
        if(!failed.Contains(effect.Target)){
            sunburstBlindness.Remove(effect);
            history.Insert(0,TransitActorName(effect.Target)+"通过体质豁免，解除阳炎爆 #"+id+"造成的目盲。");
        }
    }
    List<int> SunburstTargets(int source,Vector2Int center)
    {
        var targets=new List<int>();
        bool inside=map.IsContained(source==0);
        foreach(int actor in BreathActors()){
            if(!map.SameScene(source,actor)||!HealingHandsTarget(actor,out var cell,out var spaces,out _))continue;
            if(inside){if(actor==0||actor==-1)targets.Add(actor);continue;}
            if((actor==0||actor==-1)&&map.IsContained(actor==0))continue;
            if(BattleMap.BodyDistance(center,1,cell,spaces)<=60)targets.Add(actor);
        }
        return targets;
    }
    string SunburstError()
    {
        if(!VisionPoint(out var center))return "请选择地图内的中心格。";
        if(map.DistanceToCell(true,center)>150)return "阳炎爆中心超出150尺。";
        if(map.IsContained(true)&&!BattleMap.Overlap(center,1,map.Player,map.MonsterSpaces))return "被吞咽时只能选择体内中心。";
        return worldRounds>long.MaxValue-10?"世界时间超出范围。":"";
    }
    void DrawSunburstChoices()
    {
        GUILayout.Label("中心列／行 · 150尺内一点，半径60尺，影响所有生物。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        if(VisionPoint(out var p))GUILayout.Label("覆盖："+string.Join("、",SunburstTargets(0,p).Select(TransitActorName)),small);
        GUILayout.Label("体质豁免失败受到12d6光耀并目盲，每回合末可重新豁免。成功只受半伤。只驱散重叠区域的魔法黑暗。",small);
    }
    void DispelSunburstDarkness(int source,Vector2Int center)
    {
        if(map.IsContained(source==0))return;
        double x=center.x*5,y=center.y*5;
        int scene=map.SceneOf(source);
        if(scene==0 && vision.HasDarkness(worldRounds)){
            vision.DispelDarkness(x,y,60,worldRounds);
            if(!vision.HasDarkness(worldRounds)&&concentrationSpell=="黑暗术")EndConcentration("阳炎爆驱散全部黑暗");
        }
        if(hadar.Scene==scene && hadar.DispelDarkness(x,y,worldRounds))
            history.Insert(0,"阳炎爆驱散交叠区域的黑暗。哈达之欲仍造成困难地形和伤害。");
    }
    IEnumerator ResolveSunburst(bool player,int caster,Vector2Int center)
    {
        int source=player?0:-1;
        long dc=player?8L+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]):MonsterSpellDc;
        var targets=SunburstTargets(source,center);
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try{
            foreach(int actor in targets)yield return RollMappedAbilitySave(actor,source,dc,failed,"阳炎爆",2,center);
            var diceRolls=new int[12];
            for(int i=0;i<diceRolls.Length;i++)diceRolls[i]=Random.Range(1,7);
            int sum=diceRolls.Sum();
            dice="阳炎爆 · 共享光耀伤害";
            yield return PresentRoll(6,diceRolls,"12d6 = "+sum);
            var reduced=new RayDamage();
            yield return ReduceRayDamage(player,sum,"光耀","阳炎爆",reduced);
            DispelSunburstDarkness(source,center);
            sunburstBlindness.RemoveAll(e=>!SunburstActive(e,e.Target));
            int self=0;
            foreach(int actor in targets){
                bool blind=failed.Contains(actor);
                var packet=new long[13];packet[11]=blind?reduced.Amount:reduced.Amount/2;
                int amount=ApplyMappedDamagePacket(actor,source,packet);
                if(actor==0)self=amount;
                if(blind && LaughterAlive(actor))
                    sunburstBlindness.Add(new SunburstBlindness{Id=++sunburstSequence,Target=actor,Source=source,
                        Identity=FriendsIdentity(actor),Dc=dc,End=worldRounds+10});
                history.Insert(0,"阳炎爆 · "+TransitActorName(actor)+(blind?"豁免失败":"豁免成功，伤害减半")+"，受到"+amount+"点光耀伤害"+(blind&&LaughterAlive(actor)?"并目盲":"")+"。");
            }
            yield return MaintainConcentration(self);
            RefreshUndeadFollowers();RefreshBestialSpirit();ReconcileFallenRescue();RefreshHiding();
            dice="阳炎爆 · "+targets.Count+"名目标已结算";
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
