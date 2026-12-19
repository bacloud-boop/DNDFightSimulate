using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    static readonly string[] PrismCounter={"单次25寒冷","强风","单次60力场","穿墙术","单次25火焰","昼明术明亮光照","解除魔法"};
    static bool PrismThreshold(int layer,long[] damage)
        =>layer==0&&damage[4]>=25||layer==2&&damage[6]>=60||layer==4&&damage[5]>=25;
    void BreakLayer(WallGeometry wall,int layer)
    {
        if(!LiveWall(wall)||!wall.Prism||wall.Layer!=layer)return;
        wall.Layer++;
        history.Insert(0,"虹光法墙 · "+PrismNames[layer]+"层已破除。");
        if(wall.Layer==7)vision.ClearLightGroup(PrismLight(wall));
        else CheckPrismElements(wall);
    }
    void CheckPrismElements(WallGeometry w)
    {
        if(!w.Prism||!LiveWall(w))return;
        if(w.Layer==5&&w.Scene==0&&vision.Zones.Exists(z=>z.Sunlight&&z.LightGroup==0&&z.End>worldRounds&&
            w.Edges.Any(e=>e.Distance(new P(z.X/5+.5,z.Y/5+.5))<=12+w.Half)))BreakLayer(w,5);
        if(w.Layer!=1)return;
        if(walls.Exists(wind=>wind.Name=="Wind Wall"&&LiveWall(wind)&&wind.Edges.Any(e=>w.Cross(e.A,e.B,wind.Half))))
        {BreakLayer(w,1);return;}
        if(!gustWind.Active(worldRounds)||map.IsContained(true)||map.SceneOf(0)!=w.Scene)return;
        var line=CurrentGust();
        foreach(var edge in w.Edges)
        {
            int steps=(int)Math.Ceiling(edge.Length*10);
            for(int k=0;k<=steps;k++)
            {
                var q=P.Lerp(edge.A,edge.B,(double)k/steps);
                if(GustWindEffect.OverlapsCloud(line,q.X,q.Y,w.Half)){BreakLayer(w,1);return;}
            }
        }
    }
    void CheckAllPrismElements(){foreach(var w in walls)CheckPrismElements(w);}
    IEnumerator PrismReach(int actor,int target)
    {
        if(!map.MovementBody(actor,out var a,out int m)||!map.MovementBody(target,out var b,out int n))yield break;
        foreach(var w in walls.ToArray())
        {
            if(!w.Prism||!LiveWall(w)||w.Protected.Contains(actor)||!w.Cross(P.Center(a,m),P.Center(b,n)))continue;
            yield return ResolvePrism(new StartStatus{Kind=PrismPass,Actor=actor,Revision=w.Revision});
            if(!LaughterAlive(actor))yield break;
        }
    }

    // These two spells can counter specific layers even without a general scenery or dispel editor.
    int prismSlot=9,prismToolCaster=-1;
    void DrawPrismCounters()
    {
        foreach(var w in walls)
        {
            if(!w.Prism||!LiveWall(w))continue;
            GUILayout.Label("虹光法墙 #"+w.Revision+" · "+PrismNames[w.Layer]+"层 · "+PrismCounter[w.Layer],small);
            if(w.Layer!=3&&w.Layer!=6)continue;
            string name=w.Layer==3?"Passwall":"Dispel Magic";
            var casters=EligibleCasters(SpellInfo(name)).ToArray();
            if(casters.Length==0)continue;
            int index=Array.IndexOf(casters,prismToolCaster);
            if(index<0)index=0;
            if(casters.Length>1)index=GUILayout.SelectionGrid(index,casters.Select(i=>i==SpeciesSpellRules.Caster?"种族":EnglishClassNames[i]).ToArray(),2,button);
            prismToolCaster=casters[index];
            if(w.Layer==6)prismSlot=3+GUILayout.SelectionGrid(prismSlot-3,new[]{"3环","4环","5环","6环","7环","8环","9环"},4,button);
            if(GUILayout.Button("对当前层施放"+SpellInfo(name).chineseName,button)&&!rolling)
            {StartCoroutine(PrismCounterSpell(w,name,prismToolCaster,w.Layer==3?5:prismSlot));return;}
        }
    }
    IEnumerator PrismCounterSpell(WallGeometry wall,string name,int caster,int slot)
    {
        var start=P.Center(map.Player,map.PlayerSpaces);
        double limit=name=="Passwall"?6:24;
        bool path=false;
        foreach(var edge in wall.Edges)
        {
            var q=P.Lerp(edge.A,edge.B,Math.Max(0,Math.Min(1,edge.Along(start)/edge.Length)));
            if(start.Distance(q)>limit||walls.Any(other=>other!=wall&&LiveWall(other)&&(other.Solid&&!other.Bars||other.Prism&&other.Layer<=5)&&other.Cross(start,q)))continue;
            var front=P.Lerp(q,start,Math.Min(1,.06/Math.Max(.001,start.Distance(q))));
            if(name=="Passwall"&&VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,front.X-.5,front.Y-.5,1)>=2)continue;
            path=true;break;
        }
        if(!path||map.IsContained(true)||!PlayerTurnAllowed||!combat.PlayerCanAct||!playerResurrectionCaster.CanCast||
            !CanCastInCurrentForm||Befuddled(0)||!SpellVoiceAllowed(true,name)||!ArmorSpellAllowed(name)||!combat.TryUseMagicAction())
        {dice="无法施法，请检查射程、视线、法术成分和动作。";yield break;}
        rolling=true;panel="";int layer=wall.Layer;
        try
        {
            spellCastSequence++;ConsumeSpeciesSpell(name,caster);PlayerCastWhileSubmerged(name);
            var stop=new SpellInterruption();yield return TryInterruptSpell(true,name,stop,Slowed(0));
            if(stop.Cancelled)yield break;
            BreakOrdinaryInvisibility(true,"施法");
            if(name=="Dispel Magic"&&slot<9)
            {
                int ability=SpellAbilityIndex(caster);
                var check=RollD20Test(true,Foresight(0),MentalDisadvantage(true)||combat.PlayerPoisoned||FearDisadvantage(true),ability);
                int result=check.Value+AcidSplash.Modifier(attributes[ability])+PlayerAquaticD20Penalty;
                int staticDie=StaticPenalty(0);
                if(staticDie>0){result-=staticDie;yield return ShowStaticPenalty(0,staticDie);}
                yield return PresentRoll(20,check.Dice,"解除魔法 · 施法属性检定 "+result+" / DC 19");
                if(result<19)yield break;
            }
            BreakLayer(wall,layer);
        }
        finally{rolling=false;}
    }
}
