using System;
public sealed class PlayerAttributes
{
    public static readonly string[] Names = {"力量", "敏捷", "体质", "感知", "智力", "魅力"};
    public bool NativeToTraining=true;
    readonly int[] values = {10,10,10,10,10,10};
    internal bool AwakenedIntelligence { get; set; }
    public int this[int index] => index==4&&AwakenedIntelligence?10:values[index];
    public int StrengthModifier => (int)Math.Floor((values[0] - 10) / 2.0);
    public int DexterityModifier => (int)Math.Floor((values[1] - 10) / 2.0);
    public bool TryApply(string[] inputs)
    {
        if(inputs == null || inputs.Length != 6) return false;
        var parsed = new int[6];
        for(int i=0;i<6;i++)
            if(!int.TryParse(inputs[i], out parsed[i]) || parsed[i]<3 || parsed[i]>20) return false;
        Array.Copy(parsed, values, 6);
        return true;
    }
}
