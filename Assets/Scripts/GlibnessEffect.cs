using System.Collections.Generic;

public sealed class GlibnessEffect
{
    readonly Dictionary<int,long> until=new Dictionary<int,long>();
    public static bool ValidTime(long now)=>now>=0&&now<=long.MaxValue-600;
    public bool Apply(int actor,long now){if(!ValidTime(now))return false;until[actor]=now+600;return true;}
    public bool Active(int actor,long now){long end;return until.TryGetValue(actor,out end)&&now<end;}
    public bool CanReplace(int actor,int ability,long now)=>ability==5&&Active(actor,now);
    public int CheckDie(int actor,int ability,int original,bool replace,long now)=>replace&&CanReplace(actor,ability,now)?15:original;
    public bool MagicReportsTruthful(int actor,long now)=>Active(actor,now);
    public void Clear()=>until.Clear();
    public void End(int actor)=>until.Remove(actor);
}
