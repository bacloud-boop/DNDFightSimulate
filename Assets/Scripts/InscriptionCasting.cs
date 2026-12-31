using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string ContingencyName="Contingency",RuneName="Glyph of Warding",SymbolName="Symbol";
    const int GlyphEvent=105,ContingencyEvent=106;
    static readonly string[] contingencyEvents={"受到伤害","HP降至指定数值或更低","倒地","中毒","失能","潜水","手动确认"};
    static readonly string[] runeKinds={"爆裂刻纹","法术刻纹"};
    static readonly string[] symbolKinds={"死亡","纷争","恐惧","痛苦","睡眠","震慑"};
    static readonly int[] runeElements={3,4,5,7,12};
    static readonly string[] storedBeneficial={"Cure Wounds","Aid","Mage Armor","Longstrider","Darkvision",
        "Death Ward","Protection from Poison","Water Breathing","Water Walk","Freedom of Movement","True Seeing","Barkskin","Jump"};
    static readonly string[] storedPersonal={"Mirror Image","See Invisibility","Invisibility","Greater Invisibility","Haste","Blur","Blade Ward","Bless"};
    static readonly string[] storedBursts={"Fireball","Shatter","Circle of Death"};
    int runeChoice,symbolChoice,runeElement,contingentTrigger,glyphFilter,glyphDistance,storageSlot=1,storageCaster=-1;
    string customContingency="",contingentHp="5",glyphPassword="",storeName="";
    bool useWall;
    sealed class InscriptionPlan
    {
        public int Slot,Caster,Scene,Event,Threshold,Filter,Range,Element;
        public string Name,Condition,Password;
        public Vector2Int Cell;
        public WallGeometry Wall;
        public WallGeometry.Panel Panel;
        public StoredMagic Stored;
        public MagicGlyph.Effect Effect;
        public bool OnWall;
        public bool Personal=>Name==ContingencyName;
    }
    readonly Dictionary<MagicGlyph,InscriptionPlan> inscriptions=new Dictionary<MagicGlyph,InscriptionPlan>();
    InscriptionPlan standingTrigger;
    bool previousTrigger;
    int glyphId;
    readonly Dictionary<MagicGlyph,HashSet<int>> glyphPasses=new Dictionary<MagicGlyph,HashSet<int>>();
    readonly Dictionary<MagicGlyph,string> passDrafts=new Dictionary<MagicGlyph,string>();
    bool Discordant(int actor)=>SymbolAffects(actor,MagicGlyph.Effect.Discord);
    void RegisterStoredMagic(SpellRouteTable routes)
    {
        foreach(string name in new[]{ContingencyName,RuneName,SymbolName})
            routes.Instant(name,()=>DrawInscription(name),q=>InscriptionError(Inscription(name,q.Caster,q.Slot)),
                q=>BeginInscription(Inscription(name,q.Caster,q.Slot)),aftermath:true,startFocus:true);
    }
    WallGeometry GlyphWall(Vector2Int cell,out WallGeometry.Panel panel)
    {
        var center=WallGeometry.Point.Center(cell,1);
        foreach(var wall in walls){
            if(!LiveWall(wall)||!wall.Solid||wall.Cage||wall.Name=="Wall of Force")continue;
            foreach(var edge in wall.Edges)
                if(!edge.Panel.Broken&&edge.Distance(center)<=.72){panel=edge.Panel;return wall;}
        }
        panel=null;return null;
    }
    StoredMagic CaptureStorage(bool personal,int slot)
    {
        var metadata=SpellInfo(storeName);
        if(metadata==null||!EligibleCasters(metadata).Contains(storageCaster))return null;
        int level=metadata.level==0?0:storageSlot;
        if(level<metadata.level||level>(personal?5:slot))return null;
        bool area=storedBursts.Contains(storeName);
        if(!storedBeneficial.Contains(storeName)&&!(personal?storedPersonal.Contains(storeName):area||storeName=="Summon Beast"))return null;
        string name=storeName;int caster=storageCaster;
        var stored=new StoredMagic(metadata,level,caster,personal?StoredMagic.Aim.Self:area?StoredMagic.Aim.Area:StoredMagic.Aim.Creature,
            actor=>ReleaseStoredSpell(actor,name,caster,level,personal,metadata.concentration));
        return (personal?stored.FitsContingency:stored.FitsGlyph(slot))?stored:null;
    }
    InscriptionPlan Inscription(string name,int caster,int slot)
    {
        var p=new InscriptionPlan{Name=name,Caster=caster,Slot=slot,Scene=map.SceneOf(0),Event=contingentTrigger,
            Condition=customContingency.Trim(),Password=glyphPassword.Trim(),Filter=glyphFilter-1,Range=glyphDistance*5,
            Effect=name==SymbolName?(MagicGlyph.Effect)(symbolChoice+2):(MagicGlyph.Effect)runeChoice,
            Element=runeElements[runeElement]};
        if(p.Personal){
            if(!int.TryParse(contingentHp,out p.Threshold))p.Threshold=-1;
            if(p.Event!=6)p.Condition=contingencyEvents[p.Event]+(p.Event==1?" · "+p.Threshold:"");
        }else{
            if(!VisionPoint(out p.Cell))p.Cell=new Vector2Int(-1,-1);
            p.OnWall=useWall;if(useWall)p.Wall=GlyphWall(p.Cell,out p.Panel);
        }
        if(p.Personal||p.Effect==MagicGlyph.Effect.Stored)p.Stored=CaptureStorage(p.Personal,slot);
        return p;
    }
    string InscriptionError(InscriptionPlan p)
    {
        if(p.Personal){
            if(p.Event==1&&p.Threshold<0||p.Condition=="")return "请填写有效触发条件。";
            if(worldRounds>long.MaxValue-ContingentSpell.Duration)return "时间超出范围。";
        }else{
            if(p.Scene!=map.SceneOf(0)||!InSpellPath(p.Cell,1,5,false))return "请选择可触及的5尺内表面。";
            if(p.Wall==null?(p.OnWall||map.IsWater(p.Cell)):(!LiveWall(p.Wall)||p.Panel.Broken||!walls.Contains(p.Wall)))
                return "需要陆地或所选格相邻的完好实体墙面。";
        }
        if((p.Personal||p.Effect==MagicGlyph.Effect.Stored)&&p.Stored==null)return "请选择符合环阶、目标和职业要求的储存法术。";
        return "";
    }
    void DrawInscription(string name)
    {
        bool personal=name==ContingencyName;
        if(personal){
            contingentTrigger=GUILayout.SelectionGrid(contingentTrigger,contingencyEvents,2,button);
            if(contingentTrigger==1)contingentHp=IntegerField(contingentHp,false);
            if(contingentTrigger==6)customContingency=GUILayout.TextField(customContingency,100);
        }else{
            GUILayout.Label("触及格的列、行 · 设置刻纹",small);
            visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
            useWall=GUILayout.SelectionGrid(useWall?1:0,new[]{"陆地","相邻实体墙面"},2,button)==1;
            if(name==SymbolName)symbolChoice=GUILayout.SelectionGrid(symbolChoice,symbolKinds,3,button);
            else{
                runeChoice=GUILayout.SelectionGrid(runeChoice,runeKinds,2,button);
                if(runeChoice==0)runeElement=GUILayout.SelectionGrid(runeElement,runeElements.Select(i=>DamageTypes.Names[i]).ToArray(),3,button);
            }
            GUILayout.Label("触发距离 · 0尺表示踏入该格",small);
            glyphDistance=GUILayout.SelectionGrid(glyphDistance,new[]{"0尺","5尺","10尺","15尺","20尺","25尺","30尺"},4,button);
            glyphFilter=GUILayout.SelectionGrid(glyphFilter,new[]{"全部生物"}.Concat(CreatureProfile.TypeNames).ToArray(),3,button);
            GUILayout.Label("可选口令 · 提前说出，仅免除本次触发",small);
            glyphPassword=GUILayout.TextField(glyphPassword,40);
        }
        if(!personal&&(name==SymbolName||runeChoice==0))return;
        int cap=personal?5:directSlotLevel;
        GUILayout.Label("可储存的法术 · 按施法职业选择",small);
        foreach(string key in storedBeneficial.Concat(personal?storedPersonal:storedBursts.Concat(new[]{"Summon Beast"}))){
            var m=SpellInfo(key);
            if(m==null||m.level>cap||personal&&m.castingTime.Replace(" ","").TrimStart('1')!="动作")continue;
            foreach(int caster in EligibleCasters(m)){
                if(GUILayout.Button((storeName==key&&storageCaster==caster?"✓ ":"")+m.chineseName+" · "+(caster<0?"种族":PlayerClasses.Names[caster]),button)){
                    storeName=key;storageCaster=caster;storageSlot=m.level;
                }
            }
        }
        var info=SpellInfo(storeName);
        if(info!=null&&info.level>0&&info.level<=cap){
            storageSlot=Mathf.Clamp(storageSlot,info.level,cap);
            storageSlot=info.level+GUILayout.SelectionGrid(storageSlot-info.level,
                Enumerable.Range(info.level,cap-info.level+1).Select(n=>n+"环").ToArray(),4,button);
        }
    }
    void BeginInscription(InscriptionPlan p)
    {
        if(p.Personal)contingency=null;
        StartMinuteCasting(p.Name,()=>FinishInscription(p),"",p.Personal?10:p.Name==RuneName?60:1,()=>InscriptionError(p));
    }
    IEnumerator FinishInscription(InscriptionPlan p)
    {
        if(InscriptionError(p)!="")yield break;
        if(p.Personal){
            contingency=new ContingentSpell(p.Slot,worldRounds,p.Condition,p.Stored);
            standingTrigger=p;previousTrigger=TriggerState(p);
            history.Insert(0,"触发术已就绪 · "+p.Condition);
        }else{
            var glyph=new MagicGlyph(p.Effect,p.Slot,RouteSaveDc(p.Caster),p.Scene,p.Cell,worldRounds,p.Element,p.Stored);
            glyphs.Add(glyph);inscriptions[glyph]=p;
            glyphPasses[glyph]=new HashSet<int>();
            history.Insert(0,(glyph.IsSymbol?"徽记术":"守卫刻纹")+" · "+glyph.EffectName+"已设于"+GridName(p.Cell));
        }
    }
    bool TriggerState(InscriptionPlan p)
    {
        switch(p.Event){
            case 1:return combat.PlayerHp<=p.Threshold;
            case 2:return combat.PlayerProne;
            case 3:return combat.PlayerPoisoned;
            case 4:return combat.ConditionIncapacitated(true)||combat.PlayerParalyzed;
            case 5:return map.PlayerAquatic.Submerged;
            default:return false;
        }
    }
    void ObserveContingency(bool damaged=false,bool manual=false)
    {
        var p=standingTrigger;
        if(p==null||contingency==null)return;
        if(worldRounds>=contingency.Until){standingTrigger=null;contingency=null;return;}
        bool next=TriggerState(p);
        if(p.Event==0&&damaged||p.Event==6&&manual||next&&!previousTrigger){
            if(!startStatuses.Exists(s=>s.Trigger==contingency))
                startStatuses.Add(new StartStatus{Actor=0,Kind=ContingencyEvent,Trigger=contingency});
        }
        previousTrigger=next;
    }
}
