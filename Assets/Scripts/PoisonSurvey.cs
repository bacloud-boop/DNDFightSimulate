using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    bool Venomous(int actor)
    {
        var beast=CurrentBeastBody(actor);
        if(beast==null)return actor==-1&&monsterVenomous;
        var attack=BeastAttack.Find(beast.name);
        return attack!=null&&(attack.ExtraCount>0||attack.DamageType=="毒素");
    }
    bool SurveyRange(Vector2Int p,int n)
    {
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>30)return false;
        var source=P.Center(map.Player,map.PlayerSpaces);
        var destination=P.Center(p,n);
        return !walls.Exists(w=>LiveWall(w)&&w.Solid&&!w.Bars&&w.Name=="Forcecage"&&w.Cross(source,destination));
    }
    string PoisonReport()
    {
        var lines=new List<string>();
        foreach(int id in BreathActors()){
            if(ConcealedFromSensor(id)||!map.SceneBody(id,out var p,out int n)||!SurveyRange(p,n))continue;
            string name=TransitActorName(id)+"（"+GridName(p)+"）";
            if(Venomous(id))lines.Add(name+" · 有毒或能注毒的"+CreatureProfile.TypeNames[MagicalType(id)]);
            if(infections.Exists(x=>x.Actor==id&&InfectionPresent(x)))lines.Add(name+" · 魔法疫病「疫病术」");
            if(Nauseated(id))lines.Add(name+" · 臭云中毒");
            else if((id==0||id==-1)&&(id==0?combat.PlayerPoisoned:combat.MonsterPoisoned)&&LeadingInfection(id)==null)
                lines.Add(name+" · 中毒");
        }
        if(stinkingCloud.Scene==map.Scene&&stinkingCloud.Active(worldRounds)){
            for(int x=0;x<map.Size;x++)for(int y=0;y<map.Size;y++){
                var p=new Vector2Int(x,y);
                if(stinkingCloud.Cell(x,y,worldRounds)&&SurveyRange(p,1)&&!WardAt(p)){
                    lines.Add("臭云术毒气 · "+GridName(p));return string.Join("，",lines);
                }
            }
        }
        return lines.Count==0?"未发现毒性或魔法疫病。":string.Join("，",lines);
    }
}
