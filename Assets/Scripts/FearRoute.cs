using System;
using System.Collections.Generic;
// Keep every nondominated (risk, movement) label. A safer but longer path must
// not discard the shorter path that alone fits the remaining movement budget.
public static class FearRoute
{
 sealed class Label {public int Cell,Spent,Risk;public Label Previous;public bool Closed,Discarded;}
 public static List<int> Plan(int width,int start,int budget,Func<int,int,int> stepCost,Func<int,int> distance,Func<int,int,int> risk,Func<int,bool> canEnd,Func<int,int> forward=null)
 {
  // A sidestep may be needed around an obstacle even when the final destination
  // should be as close to the chosen heading as possible.
  forward=forward??distance;
  var path=new List<int>();if(width<1||width>1000||start<0||start>=(long)width*width||budget<1)return path;
  var at=new List<Label>[width*width];var pending=new List<Label>();var first=new Label{Cell=start};at[start]=new List<Label>{first};pending.Add(first);Label best=null;int initial=distance(start);
  while(true){
   Label current=null;foreach(var label in pending)if(!label.Closed&&!label.Discarded&&(current==null||label.Risk<current.Risk||label.Risk==current.Risk&&label.Spent<current.Spent))current=label;
   if(current==null)break;current.Closed=true;int d=distance(current.Cell);
   if(d>initial&&(canEnd==null||canEnd(current.Cell))&&(best==null||current.Risk<best.Risk||current.Risk==best.Risk&&(d>distance(best.Cell)||d==distance(best.Cell)&&current.Spent<best.Spent)))best=current;
   for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
    if(x==0&&y==0)continue;int nx=current.Cell%width+x,ny=current.Cell/width+y;if(nx<0||ny<0||nx>=width||ny>=width)continue;int next=ny*width+nx;
    if(forward(next)<forward(current.Cell))continue;int cost=stepCost(current.Cell,next);if(cost<1||cost==int.MaxValue||(long)current.Spent+cost>budget)continue;
    int danger=Math.Max(0,risk(current.Cell,next));long totalRisk=(long)current.Risk+danger;if(totalRisk>int.MaxValue)continue;
    var candidate=new Label{Cell=next,Spent=current.Spent+cost,Risk=(int)totalRisk,Previous=current};if(at[next]==null)at[next]=new List<Label>();bool dominated=false;
    foreach(var old in at[next])if(!old.Discarded&&old.Spent<=candidate.Spent&&old.Risk<=candidate.Risk){dominated=true;break;}if(dominated)continue;
    foreach(var old in at[next])if(!old.Discarded&&candidate.Spent<=old.Spent&&candidate.Risk<=old.Risk)old.Discarded=true;
    at[next].Add(candidate);pending.Add(candidate);
   }
  }
  while(best!=null&&best!=first){path.Add(best.Cell);best=best.Previous;}path.Reverse();return path;
 }
}
