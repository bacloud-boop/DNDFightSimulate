using UnityEngine;

public sealed partial class TrainingGame
{
    int BeastIlluminationFrom(int actor,double x,double y)
    {
        var form=CurrentBeastBody(actor);var attack=form==null?null:BeastAttack.Find(form.name);
        if(attack==null||attack.BrightLight<=0||!map.OnScene(actor)||(actor==0||actor==-1)&&map.IsContained(actor==0))return 2;
        Vector2Int cell;int spaces;if(!map.SceneBody(actor,out cell,out spaces))return 2;
        if((actor==0||actor==-1)&&map.IsCarried(actor==0)&&map.RescuePosition.HasValue){cell=map.RescuePosition.Value;spaces=map.RescueSpaces;}
        double distance=VisionState.Distance((cell.x+(spaces-1)*.5)*5,(cell.y+(spaces-1)*.5)*5,x,y);
        return distance<=attack.BrightLight+.000001?0:distance<=attack.BrightLight*2+.000001?1:2;
    }
    int BeastIlluminationAt(double x,double y)
    {
        int light=System.Math.Min(BeastIlluminationFrom(0,x,y),System.Math.Min(BeastIlluminationFrom(-1,x,y),BeastIlluminationFrom(BattleMap.RescueId,x,y)));
        foreach(var unit in map.Summons)light=System.Math.Min(light,BeastIlluminationFrom(unit.Id,x,y));
        return light;
    }
}
