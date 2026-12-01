using System.Collections.Generic;
public sealed class FriendsCastHistory
{
 sealed class Cast {public object Identity;public long Time;}
 readonly Dictionary<int,Cast> casts=new Dictionary<int,Cast>();
 public bool Recent(int actor,object identity,long now){Cast cast;return identity!=null&&casts.TryGetValue(actor,out cast)&&object.ReferenceEquals(identity,cast.Identity)&&now>=cast.Time&&now-cast.Time<14400;}
 public bool Record(int actor,object identity,long now){if(identity==null||now<0)return false;casts[actor]=new Cast{Identity=identity,Time=now};return true;}
 public void Clear()=>casts.Clear();
}
