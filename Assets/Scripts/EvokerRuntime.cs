using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    bool PotentCantrip=>SubclassActive(1,2);
    bool useAffinity=true,useEmpowerment=true;
    int lastRayBonus=-1;
    bool EvocationSchool(string name)
    {
        string school=SpellInfo(name)?.school;
        return school=="Evocation"||school=="塑能";
    }
    int SubclassSpellDamage(string name,int caster,string damageType,int raw)
    {
        bool multi=name=="Scorching Ray Beam";
        if(multi&&lastRayBonus==spellCastSequence)return raw;
        if(multi)name="Scorching Ray";
        int affinity=0,empowerment=0;
        if(useAffinity&&SubclassActive(3,2,6)&&DamageTypes.Index(damageType)==SubclassRules.DragonTypes[dragonElement])
            affinity=Math.Max(0,AcidSplash.Modifier(EffectivePlayerAbility(5)));
        if(useEmpowerment&&caster==1&&SubclassActive(1,2,10)&&EvocationSchool(name))
            empowerment=Math.Max(0,AcidSplash.Modifier(EffectivePlayerAbility(4)));
        if(affinity+empowerment==0)return raw;
        if(multi)lastRayBonus=spellCastSequence;
        history.Insert(0,"本次法术伤害"+(affinity>0?" · 元素亲和 +"+affinity:"")+
            (empowerment>0?" · 强效塑能 +"+empowerment:"")+"，合计 "+(raw+affinity+empowerment)+"。");
        return raw+affinity+empowerment;
    }

    sealed class SculptChoice
    {
        public readonly List<int> Options=new List<int>();
        public readonly HashSet<int> Protected=new HashSet<int>();
        public int Limit;
        public bool Done;
        public bool Select(int id)
        {
            if(Done||!Options.Contains(id))return false;
            if(Protected.Remove(id))return true;
            return Protected.Count<Limit&&Protected.Add(id);
        }
    }
    SculptChoice sculpt;
    Vector2 sculptScroll;
    IEnumerator SculptArea(string name,int level,List<int> affected)
    {
        if(!SubclassActive(1,2,6)||!EvocationSchool(name))yield break;
        var choice=new SculptChoice{Limit=1+level};
        foreach(int id in affected)
            if(id!=0&&!choice.Options.Contains(id)&&WishSees(id)&&!ExcludedTarget(id))choice.Options.Add(id);
        if(choice.Options.Count==0)yield break;
        sculpt=choice;sculptScroll=Vector2.zero;
        try{while(!choice.Done)yield return null;}
        finally{sculpt=null;}
        foreach(int id in choice.Protected){
            affected.RemoveAll(n=>n==id);
            history.Insert(0,"法术塑形 · "+TransitActorName(id)+"自动通过豁免，不受本次范围伤害。");
        }
    }
    IEnumerator SculptBurst(string name,int level,bool[] targets,List<SummonedUnit> units)
    {
        if(!SubclassActive(1,2,6))yield break;
        var ids=new List<int>();
        if(targets[0])ids.Add(-1);
        foreach(var u in units)ids.Add(u.Id);
        yield return SculptArea(name,level,ids);
        targets[0]=ids.Contains(-1);
        units.RemoveAll(u=>!ids.Contains(u.Id));
    }
    void DrawSculptChoice()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.85f));Surface(new Rect(475,135,650,620),paperTexture);
        GUILayout.BeginArea(new Rect(508,172,584,540));
        GUILayout.Label("塑能师 · 法术塑形",heading);
        GUILayout.Label("保护范围内可见的其他生物。已选 "+sculpt.Protected.Count+" / "+sculpt.Limit+"，可不选。",label);
        sculptScroll=GUILayout.BeginScrollView(sculptScroll,GUILayout.Height(330));
        foreach(int id in sculpt.Options){
            bool selected=sculpt.Protected.Contains(id);
            if(GUILayout.Button((selected?"✓ ":"")+TransitActorName(id),button))sculpt.Select(id);
        }
        GUILayout.EndScrollView();
        if(GUILayout.Button("确认并结算法术",button))sculpt.Done=true;
        GUILayout.EndArea();
    }
}
