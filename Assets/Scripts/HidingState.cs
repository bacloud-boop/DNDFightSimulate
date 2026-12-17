using System.Collections.Generic;

// Hiding is a separate source of Invisible. Discovering this source never
// removes magical invisibility, and knowing a location does not grant sight.
public sealed class HidingState
{
    readonly Dictionary<int,long> checks=new Dictionary<int,long>();
    public bool Hidden(int actor)=>checks.ContainsKey(actor);
    public long Dc(int actor){long dc;return checks.TryGetValue(actor,out dc)?dc:0;}
    public bool Any=>checks.Count!=0;
    public int[] Actors(){if(!Any)return System.Array.Empty<int>();var result=new int[checks.Count];checks.Keys.CopyTo(result,0);return result;}
    public bool Begin(int actor,long total){if(total<15)return false;checks[actor]=total;return true;}
    public bool Known(int actor,bool allied=false,bool tracking=false)=>!Hidden(actor)||allied||tracking;
    public bool Find(int actor,long perception,bool available)=>available&&Hidden(actor)&&perception>=Dc(actor)&&End(actor);
    public bool End(int actor)=>checks.Remove(actor);
    public void Clear()=>checks.Clear();
}
