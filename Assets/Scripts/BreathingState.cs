using System;

// Six-second world rounds. Only exhaustion caused by suffocation is tracked here.
public sealed class BreathingState
{
    public bool CanBreathe {get;private set;}=true;
    public long BreathEndsAt {get;private set;}
    public long BreathStartedAt {get;private set;}=-1;
    public int SuffocationExhaustion {get;private set;}
    bool fatal,holdEnded;
    public bool ExhaustionImmune {get;set;}
    public bool Fatal=>(fatal||SuffocationExhaustion>=6)&&!ExhaustionImmune;
    long lastTurn=-1;
    public int D20Penalty=>ExhaustionImmune?0:-2*SuffocationExhaustion;
    public int SpeedPenalty=>ExhaustionImmune?0:5*SuffocationExhaustion;
    public static int HoldRounds(int constitution)
    {
        if(constitution<1||constitution>30)throw new ArgumentOutOfRangeException(nameof(constitution));
        int modifier=(int)Math.Floor((constitution-10)/2.0);
        return Math.Max(5,(1+modifier)*10);
    }
    public void Observe(bool canBreathe,long now,int constitution,bool choking=false,int? fixedHoldRounds=null)
    {
        if(now<0)throw new ArgumentOutOfRangeException(nameof(now));
        int duration=HoldRounds(constitution);
        if(fixedHoldRounds.HasValue){if(fixedHoldRounds.Value<1)throw new ArgumentOutOfRangeException(nameof(fixedHoldRounds));duration=fixedHoldRounds.Value;}
        if(canBreathe){CanBreathe=true;SuffocationExhaustion=0;BreathEndsAt=0;BreathStartedAt=-1;holdEnded=false;return;}
        if(CanBreathe){BreathStartedAt=now;holdEnded=false;}
        else if(now>=BreathEndsAt||SuffocationExhaustion>0)holdEnded=true;
        // A new body changes the total limit, never the start of this breath. Expired/choked breath cannot restart.
        if(!holdEnded)BreathEndsAt=BreathStartedAt>long.MaxValue-duration?long.MaxValue:BreathStartedAt+duration;
        CanBreathe=false;if(choking){holdEnded=true;BreathEndsAt=Math.Min(BreathEndsAt,now);}
        if(now>=BreathEndsAt)holdEnded=true;
    }
    public bool EndTurn(long sequence,long now,Func<bool> preventFatalIncrease=null)
    {
        if(sequence<0||now<0)throw new ArgumentOutOfRangeException();
        if(sequence<=lastTurn||Fatal)return false;lastTurn=sequence;
        if(CanBreathe||now<BreathEndsAt)return false;
        holdEnded=true;if(ExhaustionImmune)return false;
        // The ward negates only the increment that would reach six, without healing
        // or undoing the five existing levels of suffocation exhaustion.
        if(SuffocationExhaustion==5&&preventFatalIncrease!=null&&preventFatalIncrease())return false;
        SuffocationExhaustion=Math.Min(6,SuffocationExhaustion+1);if(SuffocationExhaustion==6)fatal=true;
        return true;
    }
    public bool ReduceExhaustion()
    {
        if(Fatal||SuffocationExhaustion==0)return false;
        SuffocationExhaustion--;
        // Removing a level cannot start a fresh breath underwater.
        return true;
    }
    public void Reset(){CanBreathe=true;BreathEndsAt=0;BreathStartedAt=-1;SuffocationExhaustion=0;fatal=holdEnded=false;lastTurn=-1;}
    public bool ReconcileRevival(bool canBreathe)
    {
        if(canBreathe){Reset();return true;}
        if(ExhaustionImmune){fatal=false;return true;}
        return !Fatal&&SuffocationExhaustion<6;
    }
}
