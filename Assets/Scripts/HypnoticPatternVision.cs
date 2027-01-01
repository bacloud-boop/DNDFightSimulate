using UnityEngine;
public sealed partial class TrainingGame
{
 bool HypnoticVisible(int actor,Vector2Int origin,bool inside){Vector2Int b;int n;string name;if(!HealingHandsTarget(actor,out b,out n,out name))return false;if(Sequestered(actor)||actor==0&&combat.PlayerHp<=0||actor==BattleMap.RescueId&&rescueCarrier.Hp<=0||FindSummon(actor)?.SleepStage==2)return false;
  for(int y=0;y<6;y++)for(int x=0;x<6;x++){var point=origin+new Vector2Int(x,y);if(!map.Inside(point,1)||inside&&!BattleMap.Overlap(point,1,map.Monster,map.MonsterSpaces))continue;
   if(actor==0||actor==-1){if(VisibilityBetween(actor==0,b.x,b.y,n,point.x,point.y,1)<2)return true;continue;}
   var unit=FindSummon(actor);int blind=CurrentBeastBody(actor)?.blindsight??SpiritBlindsight(unit),range=BodyDarkvision(actor,actor==BattleMap.RescueId?rescueCarrier.Species.Darkvision:unit!=null&&(unit.IsPhantom||IsSteed(unit)||NativePlant(unit)!=null)?0:BestialSpiritRules.Darkvision,0);
   for(int j=0;j<n;j++)for(int i=0;i<n;i++){double ax=(b.x+i)*5,ay=(b.y+j)*5,bx=point.x*5,by=point.y*5,distance=VisionState.Distance(ax,ay,bx,by);bool sense=blind>0&&System.Math.Round(distance)<=blind;if(sense)return true;if(ActorBlinded(actor))continue;int quality=vision.Quality(ax,ay,bx,by,range,worldRounds,devilSight:HasDevilSight(unit));if(StinkingBlocksActor(actor,ax,ay,bx,by))quality=2;if(sleetStorm.Scene==0&&!WishImmune(actor,"Sleet Storm")&&sleetStorm.Blocks(ax,ay,bx,by,worldRounds))quality=2;if(hadar.Scene==0&&hadar.Blocks(ax,ay,bx,by,worldRounds))quality=2;if(quality<2)return true;}
  }return false;}
}
