public sealed partial class TrainingGame
{
 sealed class TemporaryHpLease {public int Actor;public object Identity;public long Revision;}
 long ActorTemporaryHpRevision(int actor)=>actor==0?combat.PlayerTemporaryHpRevision:actor==-1?combat.MonsterTemporaryHpRevision:actor==BattleMap.RescueId?rescueCarrier.TemporaryHpRevision:FindSummon(actor)?.TemporaryHpRevision??-1;
 TemporaryHpLease CaptureTemporaryHp(int actor)=>new TemporaryHpLease{Actor=actor,Identity=FriendsIdentity(actor),Revision=ActorTemporaryHpRevision(actor)};
 bool ClearOwnedTemporaryHp(TemporaryHpLease lease){if(lease==null||lease.Identity==null||!object.ReferenceEquals(lease.Identity,FriendsIdentity(lease.Actor))||lease.Revision!=ActorTemporaryHpRevision(lease.Actor)||ActorTemporaryHp(lease.Actor)<=0)return false;ChooseActorTemporaryHp(lease.Actor,0,true);return true;}
}
