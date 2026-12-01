public sealed class AlterSelfEffect
{
 public const long Duration=600;
 public int Mode{get;private set;}=-1;public int Growth{get;private set;}public int Ability{get;private set;}public int BodyPounds{get;private set;}public string Appearance{get;private set;}="";
 public long Started{get;private set;}=-1;public long Expires{get;private set;}=-1;
 public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-Duration;
 public bool Active(long now)=>Mode>=0&&now>=Started&&now<Expires;
 public bool Aquatic(long now)=>Active(now)&&Mode==0;
 public bool Natural(long now)=>Active(now)&&Mode==2;
 public int? AppearanceWeight(bool beast,long now)=>Active(now)&&Mode==1&&!beast?(int?)BodyPounds:null;
 public static bool ValidChoice(int mode,int growth,int pounds)=>mode>=0&&mode<=2&&growth>=0&&growth<4&&(mode!=1||pounds>=1);
 public bool Begin(int mode,int growth,int pounds,string appearance,int ability,long now){if(!ValidTime(now)||ability<0||ability>5||!ValidChoice(mode,growth,pounds))return false;Mode=mode;Growth=growth;BodyPounds=pounds;Appearance=appearance??"";Ability=ability;Started=now;Expires=now+Duration;return true;}
 public bool CanChange(int mode,int growth,int pounds,long now)=>Active(now)&&ValidChoice(mode,growth,pounds)&&(mode!=Mode||mode==1);
 public bool Change(int mode,int growth,int pounds,string appearance,long now){if(!CanChange(mode,growth,pounds,now))return false;Mode=mode;Growth=growth;BodyPounds=pounds;Appearance=appearance??"";return true;}
 public static string GrowthName(int growth)=>growth==0?"利爪":growth==1?"尖牙":growth==2?"犄角":"蹄";
 public static string DamageType(int growth)=>growth==0?"挥砍":growth==3?"钝击":"穿刺";
 public void Clear(){Mode=-1;Started=Expires=-1;Appearance="";}
}
