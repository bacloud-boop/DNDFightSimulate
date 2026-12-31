using System;
using System.Collections.Generic;

// Control is separate from a creature's existence: expiry never destroys it.
// Orders use 0 = none, 1 = assist combat, 2 = Dodge, matching the follower UI.
public sealed class AnimateDeadControl
{
    public enum Creation { None, Ghoul, Ghast, Wight, Mummy }
    // Create Undead and Animate Dead are separate sources, even if an
    // individual creature is later replaced by a different shape.
    public static int CreateUndeadLimit(Creation kind,int slot)
    {
        if(slot<6||slot>9)return 0;
        switch(kind){
            case Creation.Ghoul:return slot-3;
            case Creation.Ghast:case Creation.Wight:return slot>=8?slot-6:0;
            case Creation.Mummy:return slot==9?2:0;
            default:return 0;
        }
    }
    public int CommandRange(int actor)
    {
        var entry=Find(actor);
        if(entry==null||entry.Destroyed||entry.Permanent)return 0;
        return entry.Kind==Creation.None&&entry.Parent==0?60:120;
    }
    public bool CreateUndead(IEnumerable<int> actors,Creation kind,int slot,long now,bool night)
    {
        if(!night||!ValidTime(now)||!Selection(actors,CreateUndeadLimit(kind,slot),out var ids))return false;
        foreach(int id in ids)if(entries.ContainsKey(id))return false;
        foreach(int id in ids)entries.Add(id,new Entry(id,now+DayRounds){Kind=kind});
        return true;
    }
    public static bool Compatible(Creation a,Creation b)=>a==b||
        (a==Creation.Ghast||a==Creation.Wight)&&(b==Creation.Ghast||b==Creation.Wight);
    public bool RenewCreated(IEnumerable<int> actors,Creation kind,int slot,long now,bool night,Func<int,bool> inRange)
    {
        if(!night||!ValidTime(now)||inRange==null||!Selection(actors,CreateUndeadLimit(kind,slot),out var ids))return false;
        foreach(int id in ids)if(!Controlled(id,now)||!Compatible(Find(id).Kind,kind)||!inRange(id))return false;
        foreach(int id in ids)Find(id).ControlExpires=now+DayRounds;
        return true;
    }
    public const long DayRounds=14400;
    public sealed class Entry
    {
        public int Actor {get;}
        public Creation Kind {get;internal set;}
        public int Parent {get;internal set;}
        public bool Destroyed {get;internal set;}public bool Permanent {get;internal set;}
        public long ControlExpires {get;internal set;}
        internal int Order;
        internal Entry(int actor,long until){Actor=actor;ControlExpires=until;}
    }
    readonly Dictionary<int,Entry> entries=new Dictionary<int,Entry>();
    public Entry Find(int actor){Entry value;return entries.TryGetValue(actor,out value)?value:null;}
    public static int CreationLimit(int slot)=>slot>=3&&slot<=9?1+2*(slot-3):0;
    public static int RenewalLimit(int slot)=>slot>=3&&slot<=9?4+2*(slot-3):0;
    public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-DayRounds;
    public bool BindZombie(int actor,int wight,long now)
    {
        var parent=Find(wight);
        if(parent==null||parent.Destroyed||parent.Kind!=Creation.Wight||now<0||actor<1||entries.ContainsKey(actor))return false;
        int count=0;foreach(var e in entries.Values)if(e.Parent==wight&&!e.Destroyed)count++;
        if(count>=12)return false;
        entries.Add(actor,new Entry(actor,long.MaxValue){Parent=wight});
        return true;
    }
    public bool Controlled(int actor,long now)
    {
        var entry=Find(actor);return entry!=null&&!entry.Destroyed&&now>=0&&(entry.Parent>0?Controlled(entry.Parent,now):entry.Permanent||now<entry.ControlExpires);
    }
    public bool Neutral(int actor,long now){var entry=Find(actor);return entry!=null&&!entry.Destroyed&&!Controlled(actor,now);}
    public int OrderFor(int actor,long now)=>Controlled(actor,now)?Find(actor).Order:0;
    static bool Selection(IEnumerable<int> actors,int limit,out List<int> chosen)
    {
        chosen=new List<int>();if(actors==null||limit<1)return false;
        var seen=new HashSet<int>();foreach(int actor in actors){if(actor<1||!seen.Add(actor)||chosen.Count>=limit)return false;chosen.Add(actor);}
        return chosen.Count>0;
    }
    // Registration happens only after actual corpse conversion has committed.
    public bool Register(IEnumerable<int> actors,int slot,long now)
    {
        List<int> chosen;if(!ValidTime(now)||!Selection(actors,CreationLimit(slot),out chosen))return false;
        foreach(int actor in chosen)if(entries.ContainsKey(actor))return false;
        foreach(int actor in chosen)entries.Add(actor,new Entry(actor,now+DayRounds));return true;
    }
    // Project rule: recasting may regain an expired, neutral creature as well
    // as renew a currently controlled creature. Neither operation heals it.
    public bool RegisterPermanent(int actor,long now){if(actor<1||now<0||entries.ContainsKey(actor))return false;entries.Add(actor,new Entry(actor,long.MaxValue){Permanent=true});return true;}
    public bool Reassert(IEnumerable<int> actors,int slot,long now,Func<int,bool> withinTenFeet)
    {
        List<int> chosen;if(!ValidTime(now)||withinTenFeet==null||!Selection(actors,RenewalLimit(slot),out chosen))return false;
        foreach(int actor in chosen){var entry=Find(actor);if(entry==null||entry.Permanent||entry.Parent>0||entry.Kind!=Creation.None||entry.Destroyed||!withinTenFeet(actor))return false;}
        foreach(int actor in chosen){var entry=Find(actor);if(!Controlled(actor,now))entry.Order=0;entry.ControlExpires=now+DayRounds;}return true;
    }
    // One mental Bonus Action gives the same order to the whole chosen group.
    // The caller validates the caster's consciousness and other action locks.
    public bool Command(IEnumerable<int> actors,int order,long now,Func<int,bool> inCommandRange,Func<bool> payBonusAction)
    {
        List<int> chosen;if(order<1||order>2||inCommandRange==null||payBonusAction==null||!Selection(actors,int.MaxValue,out chosen))return false;
        bool? created=null;
        foreach(int actor in chosen){
            if(!Controlled(actor,now)||Find(actor).Permanent||!inCommandRange(actor))return false;
            bool fromCreation=Find(actor).Kind!=Creation.None||Find(actor).Parent>0;
            if(created.HasValue&&created.Value!=fromCreation)return false;
            created=fromCreation;
        }
        if(!payBonusAction())return false;
        foreach(int actor in chosen)Find(actor).Order=order;return true;
    }
    public List<int> Refresh(long now)
    {
        var lost=new List<int>();foreach(var entry in entries.Values)if(!entry.Destroyed&&!Controlled(entry.Actor,now)&&entry.Order!=0){entry.Order=0;lost.Add(entry.Actor);}return lost;
    }
    public bool Destroy(int actor){var entry=Find(actor);if(entry==null||entry.Destroyed)return false;entry.Destroyed=true;entry.Order=0;return true;}
    public void Clear()=>entries.Clear();
}

public sealed class AnimateDeadCasting
{
    public int PaidRound {get;private set;}
    public int Actions {get;private set;}=1;
    public long Finish {get;}
    long lastWorld;
    readonly int required;
    public AnimateDeadCasting(int round,long world,int actions=10)
    {
        if(actions<1||round<1||world<0||world>long.MaxValue-actions)throw new ArgumentOutOfRangeException();
        PaidRound=round;lastWorld=world;required=actions;Finish=world+required;
    }
    public bool CanContinue(int round,long world)=>Actions<required&&round==(long)PaidRound+1&&world>=lastWorld&&world<Finish;
    public bool Continue(int round,long world){if(!CanContinue(round,world))return false;PaidRound=round;if(world>lastWorld)Actions++;lastWorld=world;return true;}
    public bool EndTurn(int round)=>round==PaidRound;
    public bool Ready(long world)=>world>=Finish&&Actions==required;
}
