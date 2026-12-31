using System;
public sealed class SizeChangeEffect
{
    public bool Present {get;private set;}
    public bool Player {get;private set;}
    public int Delta {get;private set;}
    public bool FromPotion {get;private set;}
    public long Expires {get;private set;}
    public static int ChangedSize(int size,int delta)=>size>=0&&size<=5&&(delta==1||delta==-1)&&size+delta>=0&&size+delta<=5?size+delta:-1;
    public static bool AllFormsLegal(System.Collections.Generic.IEnumerable<int> sizes,int delta){if(sizes==null||delta<-1||delta>1)return false;bool any=false;foreach(int size in sizes){any=true;if(size<0||size>5||size+delta<0||size+delta>5)return false;}return any;}
    public void Begin(bool player,int delta,long now,bool potion=false){int duration=potion?100:10;if((delta!=1&&delta!=-1)||now<0||now>long.MaxValue-duration)throw new ArgumentOutOfRangeException();Present=true;Player=player;Delta=delta;Expires=now+duration;FromPotion=potion;}
    public bool Applies(bool player)=>Present&&Player==player;
    public void Clear(){Present=false;FromPotion=false;Delta=0;}
}
