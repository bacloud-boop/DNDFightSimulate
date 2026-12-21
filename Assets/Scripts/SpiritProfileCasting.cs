using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class SpiritChoice
    {
        public readonly string Name,Title;
        public readonly int Level;
        public readonly int[] Casters;
        public readonly SpiritProfile.Template[] Forms;
        public readonly string[] Labels;
        public int Index;
        public SpiritChoice(string name,string title,int level,SpiritProfile.Template[] forms,params int[] casters)
        {
            Name=name;Title=title;Level=level;Forms=forms;Casters=casters;
            Labels=System.Array.ConvertAll(forms,f=>f.Name);
        }
    }
    readonly SpiritChoice DragonChoice=new SpiritChoice("Summon Dragon","龙类召唤术",5,SpiritProfile.Dragons,1);
    int sharedDragonIndex=2,spiritBreathIndex=2,dragonWard=-1;
    bool DragonWardActive(int type)=>type==dragonWard&&concentrationSpell==DragonChoice.Title&&worldRounds<concentrationExpiresWorld;
    readonly SpiritChoice ConstructChoice=new SpiritChoice("Summon Construct","构装召唤术",4,SpiritProfile.Constructs,1);
    readonly SpiritChoice AberrantChoice=new SpiritChoice("Summon Aberration","异怪召唤术",4,SpiritProfile.Aberrations,1,4);
    readonly SpiritChoice CelestialChoice=new SpiritChoice("Summon Celestial","天界召唤术",5,SpiritProfile.Celestials,6,9);
    SpiritProfile ProfileFor(SummonedUnit unit)=>unit!=null&&unit==bestialSpirit.Unit&&CurrentBeastBody(unit.Id)==null?
        bestialSpirit.Rules as SpiritProfile:null;
    SpiritProfile DraconicProfile(int actor)
    {
        var rules=ProfileFor(bestialSpirit.Unit);
        return rules!=null&&rules.Dragon&&bestialSpirit.Unit.Id==actor?rules:null;
    }
    bool CanSpiritOpportunity(SummonedUnit unit)=>!stoneSluggish.Contains(unit.Id)&&ProfileFor(unit)?.Ranged!=true;
    int SpiritAttackRange(SummonedUnit unit)=>ProfileFor(unit)?.Range??5;
    (SpiritProfile.Template form,Vector2Int cell) ProfileSelection(SpiritChoice choice)
    {
        SpiritCell(out var p);
        return (choice.Forms[choice.Index],p);
    }
    string ProfileError(SpiritChoice choice,int caster,int slot)
    {
        if(!map.Locked||map.IsContained(true))return "请先完成部署并离开吞咽者体内。";
        if(System.Array.IndexOf(choice.Casters,caster)<0||classes[caster]<1)return "当前职业无法施放该召唤法术。";
        if(slot<choice.Level||slot>9)return "施法环阶无效。";
        if(!SpiritCell(out var p))return "请填写地图内的列和行。";
        var profile=new SpiritProfile(choice.Forms[choice.Index],slot,0,0);
        return CheckSpiritSite(choice.Name,p,profile.CreateUnit(nextSummonId));
    }
    void CastProfile(SpiritProfile.Template form,Vector2Int p,int caster,int slot,int breathType=5,int sharedType=5)
    {
        int hit=classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]);
        var rules=new SpiritProfile(form,slot,hit,RouteSaveDc(caster),breathType,sharedType);
        var choice=rules.Dragon?DragonChoice:rules.Construct?ConstructChoice:rules.Celestial?CelestialChoice:AberrantChoice;
        var unit=rules.CreateUnit(nextSummonId);
        string error=CheckSpiritSite(choice.Name,p,unit);
        if(error!=""){history.Insert(0,choice.Title+" · "+error);return;}
        if(!PlaceSummonedSpirit(unit,rules,p,choice.Name,choice.Title,true))return;
        if(rules.Dragon){
            dragonWard=rules.SharedType;
            history.Insert(0,"共享抗性 · 玩家获得"+DamageTypes.Names[dragonWard]+"抗性，直至法术结束。龙息为"+DamageTypes.Names[rules.BreathType]+"。");
        }
        if(rules.Kind==SpiritKind.Clay)unit.SourceDamageReceived+=(source,amount)=>QueueClay(unit,source,amount);
    }
    void DrawSpiritProfile(SpiritChoice choice)
    {
        if(choice.Forms.Length>1)choice.Index=GUILayout.SelectionGrid(choice.Index,choice.Labels,choice.Labels.Length,button);
        var rules=new SpiritProfile(choice.Forms[choice.Index],Mathf.Clamp(directSlotLevel,choice.Level,9),0,0);
        GUILayout.Label((rules.Dragon?"大型龙类 · 2×2格 · 游泳30尺 · 盲视30尺 · 免疫魅惑、恐慌和中毒":rules.Construct?"中型构装 · 毒素抗性 · 免疫魅惑、力竭、恐慌、麻痹和中毒":rules.Celestial?"大型天界 · 2×2格 · 光耀抗性 · 免疫魅惑和恐慌":"中型异怪 · 免疫心灵伤害")+
            "\nHP "+rules.Hp+" · AC "+rules.Armor+" · 速度30尺 · 黑暗视觉60尺",small);
        GUILayout.Label(rules.StrikeName+" · "+rules.Range+"尺 · 每动作"+(rules.Slot/2)+"次 · "+
            rules.StrikeDice+"d"+rules.StrikeSides+"＋"+rules.FixedDamage+DamageTypes.Names[rules.StrikeType],small);
        if(rules.Dragon){
            var types=System.Array.ConvertAll(DragonBreathTypes,t=>DamageTypes.Names[t]);
            GUILayout.Label("灵魄具有以下五种抗性。选择其中一种与玩家共享",small);
            sharedDragonIndex=GUILayout.SelectionGrid(sharedDragonIndex,types,5,button);
            GUILayout.Label("选择吐息类型 · 每次多重攻击另含一次30尺锥形吐息，2d6，敏捷豁免成功减半",small);
            spiritBreathIndex=GUILayout.SelectionGrid(spiritBreathIndex,types,5,button);
        }
        if(rules.Kind==SpiritKind.Clay)GUILayout.Label("受生物伤害后可用反应猛击对方，或向其移动至多一半速度，不引发借机攻击。",small);
        if(rules.Kind==SpiritKind.Stone)GUILayout.Label("10尺内可见生物回合开始时可令其进行感知豁免，失败则速度减半且不能借机攻击，至其下回合开始。",small);
        if(rules.Kind==SpiritKind.Metal)GUILayout.Label("近战命中灵魄的攻击者受到1d10火焰伤害。",small);
        if(rules.Celestial)GUILayout.Label("治疗之触 · 每日一次，消耗动作，接触另一生物使其恢复2d8＋"+rules.Slot+"生命。",small);
        if(rules.Kind==SpiritKind.Defender)GUILayout.Label("命中后可给予自身或目标10尺内的可见生物1d10临时生命。",small);
        if(rules.Kind==SpiritKind.Slaad)GUILayout.Label("回合开始时再生5HP。爪击命中后阻断治疗至灵魄下回合开始。",small);
        if(rules.Kind==SpiritKind.MindFlayer)GUILayout.Label("未失能时于回合开始释放低语灵光。5尺内除施法者外的生物感知豁免失败受2d6心灵伤害。",small);
        GUILayout.Label("落位列、行（"+(rules.Dragon?60:90)+"尺内可见空位）",small);
        spiritColumn=IntegerField(spiritColumn,false);spiritRow=IntegerField(spiritRow,false);
        DrawSummonHitDiceChoices(choice.Name);
    }
    void DrawSpiritProfilePreview(Rect board)
    {
        if(panel!="spells"||!SpiritCell(out var p))return;
        var choice=selectedSpellName==DragonChoice.Name?DragonChoice:selectedSpellName==ConstructChoice.Name?ConstructChoice:selectedSpellName==CelestialChoice.Name?CelestialChoice:selectedSpellName==AberrantChoice.Name?AberrantChoice:null;
        if(choice==null)return;
        bool valid=ProfileError(choice,directCastingClass,directSlotLevel)=="";
        Fill(BodyRect(board,p,choice==DragonChoice||choice==CelestialChoice?2:1),valid?new Color(.2f,.8f,.3f,.4f):new Color(.9f,.2f,.2f,.4f));
    }
}
