using System.Collections;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string MinorTitle="咒唤微元素群";
    static readonly int[] MinorTypes={3,4,5,7};
    int minorSlot,minorVictim,minorChoice=-1;
    bool minorPrompt;
    bool MinorActive=>concentrationSpell==MinorTitle&&minorSlot>=4&&worldRounds<concentrationExpiresWorld;

    bool MinorRange(Vector2Int p,int size)=>BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,size)<=15
        && !WallBetween(map.Player,map.PlayerSpaces,p,size);
    bool MinorTerrain(int id,int x,int y)
    {
        if(PalmTerrain(id,x,y))return true;
        if(!MinorActive||id!=-1||!map.OnScene(0)||map.IsContained(true))return false;
        var cell=new Vector2Int(x,y);
        return !map.IsWater(cell)&&MinorRange(cell,1);
    }
    bool MinorCanHit(int id)
    {
        if(!MinorActive||!map.SameScene(0,id))return false;
        if(id==0)return true;
        if(map.IsContained(true))return id==-1;
        if(id==-1&&map.IsContained(false))return false;
        return map.SceneBody(id,out var p,out int n)&&MinorRange(p,n);
    }
    void CastMinor(int slot)
    {
        minorSlot=slot;
        concentrationSpell=MinorTitle;
        concentrationExpiresWorld=worldRounds+100;
        concentrationExpiresRound=int.MaxValue;
        history.Insert(0,MinorTitle+" · 15尺内命中额外"+(slot-2)+"d8，命中后选择类型。");
    }
    void DrawMinorPrompt()
    {
        Surface(new Rect(435,245,730,410),paperTexture);
        GUILayout.BeginArea(new Rect(475,275,650,350));
        GUILayout.Label(MinorTitle+" · 命中"+TransitActorName(minorVictim),heading);
        GUILayout.Label("选择本次攻击的额外伤害类型",small);
        foreach(int type in MinorTypes)
            if(GUILayout.Button(DamageTypes.Names[type],button))minorChoice=type;
        GUILayout.EndArea();
    }
    IEnumerator AddMinorDamage(int actor,bool critical,long[] packet)
    {
        if(!MinorCanHit(actor))yield break;
        minorVictim=actor;
        minorChoice=-1;
        minorPrompt=true;
        try {while(minorChoice<0&&MinorActive)yield return null;}
        finally {minorPrompt=false;}
        if(minorChoice<0||!MinorActive)yield break;
        int type=minorChoice,count=(minorSlot-2)*(critical?2:1),sum=0;
        var rolls=new int[count];
        for(int i=0;i<count;i++)sum+=rolls[i]=Random.Range(1,9);
        packet[type]+=sum;
        string message=MinorTitle+" · "+count+"d8 = "+sum+" "+DamageTypes.Names[type];
        history.Insert(0,message);
        yield return PresentRoll(8,rolls,message);
    }
    void DrawMinorAura(Rect board)
    {
        if(!MinorActive||!map.OnScene(0)||map.IsContained(true))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)
        {
            var p=new Vector2Int(x,y);
            if(MinorRange(p,1))Fill(CellRect(board,p),new Color(.26f,.75f,1,.14f));
        }
    }
}
