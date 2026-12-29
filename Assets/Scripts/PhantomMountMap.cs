using UnityEngine;

// Player mounts use RidingMap. Other riders keep their natural size and borrow the
// mount footprint only while seated. No separate body is left at the old anchor.
public sealed partial class BattleMap
{
    public void SetSeatSpaces(int actor,int n)
    {
        if(actor==-1)monsterSeatSpaces=n;
        else if(actor==RescueId)rescueSeatSpaces=n;
        else if(actor>0){
            var unit=summons.Find(u=>u.Id==actor);
            if(unit!=null)unit.MountedSpaces=n;
        }
    }
    public bool PhantomSeat(int actor,SummonedUnit horse,bool commit)
    {
        if(!Locked||!horse.Alive||!OnScene(horse.Id)||!OnScene(actor))return false;
        if(actor==0)return commit?MountSummon(horse.Id):CanMountSummon(horse.Id);
        if(!SceneBody(actor,out var from,out int n))return false;
        var at=new Vector2Int(horse.X,horse.Y);
        if(BodyDistance(from,n,at,horse.Spaces)>5)return false;
        bool stay=false;
        try{
            PlacePlatformBody(actor,at);SetSeatSpaces(actor,horse.Spaces);
            if(!RecoverySafe(Player,Monster)||!PhantomExit(actor,horse,false))return false;
            stay=commit;
        }finally{if(!stay){SetSeatSpaces(actor,0);PlacePlatformBody(actor,from);}}
        if(commit){
            SyncWaterPositions();
            MovementObserved?.Invoke(actor,from,at,n,horse.Spaces,true);
        }
        return true;
    }
    public bool PhantomExit(int actor,SummonedUnit horse,bool commit)
    {
        if(actor==0)return RiderMountId==horse.Id&&(commit?DismountRider():FindDismount(RiderBodySpaces,out _));
        var origin=new Vector2Int(horse.X,horse.Y);
        SetSeatSpaces(actor,0);
        bool stay=false;
        try{
            if(!SceneBody(actor,out var from,out int n)||from!=origin)return false;
            int[] single={actor};
            bool Legal(int x,int y){
                var p=new Vector2Int(x,y);
                return !Overlap(origin,horse.Spaces,p,n)&&SlidePlatform(single,p-origin,false);
            }
            if(!DismountPlacement.FindNearest(Size,origin.x,origin.y,horse.Spaces,n,Legal,out int col,out int row))return false;
            if(!commit)return true;
            stay=SlidePlatform(single,new Vector2Int(col,row)-origin,true);
            return stay;
        }finally{if(!stay)SetSeatSpaces(actor,horse.Spaces);}
    }
}
