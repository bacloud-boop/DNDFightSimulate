using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly HashSet<int> weirdTargets=new HashSet<int>();
    List<int> WeirdCovered(Vector2Int center)
    {
        var ids=SphereActors(0,center,30);
        ids.RemoveAll(actor=>bestialSpirit.Active&&actor==bestialSpirit.Unit.Id ||
            actor>0&&Animated(FindSummon(actor))!=null);
        return ids;
    }
    string WeirdError()
    {
        if(!VisionPoint(out var center)||map.DistanceToCell(true,center)>120)return "请选择120尺内的地图中心格。";
        if(map.IsContained(true)&&!BattleMap.Overlap(center,1,map.Player,map.MonsterSpaces))return "被吞咽时只能选择体内中心。";
        if(worldRounds>long.MaxValue-10)return "世界时间超出范围。";
        if(weirdTargets.Count==0)return "请至少选择一名受术者。";
        var eligible=WeirdCovered(center);
        foreach(int actor in weirdTargets)if(!eligible.Contains(actor))return "有目标不在范围内或会在切换专注时消失。";
        return CharmSafeTargets(0,weirdTargets)?"":CharmTargetError;
    }
    void DrawWeirdChoices()
    {
        GUILayout.Label("中心列／行 · 120尺内一点，选择半径30尺内的生物。",small);
        visionColumn=IntegerField(visionColumn,false);
        visionRow=IntegerField(visionRow,false);
        if(VisionPoint(out var center)){
            var covered=WeirdCovered(center);
            weirdTargets.RemoveWhere(id=>!covered.Contains(id));
            foreach(int id in covered){
                if(GUILayout.Toggle(weirdTargets.Contains(id),TransitActorName(id),label))weirdTargets.Add(id);
                else weirdTargets.Remove(id);
            }
        }
        GUILayout.Label("感知豁免失败受到10d10心灵伤害并恐慌，成功只受半伤。恐慌者不能主动靠近施法者，看见施法者时攻击和属性检定具有劣势。回合末再次豁免，失败受到5d10心灵伤害，成功仅解除自身效果。",small);
    }
    IEnumerator CastWeird(Vector2Int center,List<int> chosen,int caster)
    {
        var actors=WeirdCovered(center);
        actors.RemoveAll(id=>!chosen.Contains(id));
        if(actors.Count!=chosen.Count||!CharmSafeTargets(0,actors))yield break;
        yield return BeginNightmare(actors,caster,9,true);
    }
}
