using UnityEngine;
using Form=ElementalSpiritRules.Form;

public sealed partial class TrainingGame
{
    Form elementalForm;
    ElementalSpiritRules ElementalRules(int caster,int slot,Form form)=>
        new ElementalSpiritRules(form,slot,classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]));
    string SummonElementalError(int caster,int slot,Form form,Vector2Int p)
    {
        if(!map.Locked||map.IsContained(true))return "须完成部署并能接触外部空间。";
        if(slot<4||slot>9)return "须使用4至9环法术位。";
        if((caster!=1&&caster!=2&&caster!=11)||classes[caster]<1)return "需要法师、游侠或德鲁伊等级。";
        return CheckSpiritSite("Summon Elemental",p,ElementalRules(caster,slot,form).CreateUnit(nextSummonId));
    }
    string CheckSpiritSite(string spell,Vector2Int p,SummonedUnit unit)
    {
        if(worldRounds<0||worldRounds>long.MaxValue-BestialSpiritSession.DurationRounds||nextSummonId==int.MaxValue)return "时间或召唤物编号超出范围。";
        if(!SummonHitDiceValid(spell))return "生命骰配置无效。";
        int range=spell=="Summon Dragon"?60:90;
        if(!map.Inside(p,unit.Spaces)||BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,unit.Spaces)>range||
            VisibilityAt(true,p,unit.Spaces)>=2||WallBetween(map.Player,map.PlayerSpaces,p,unit.Spaces))
            return "请选择"+range+"尺内可见且路径畅通的格子。";
        return map.CanAddReplacingSummon(unit,p,bestialSpirit.Unit?.Id??0)?"":"该格被占用或会阻碍形态复原。";
    }
    void CastSummonElemental(int caster,int slot,Form form,Vector2Int p)
    {
        string error=SummonElementalError(caster,slot,form,p);
        if(error!=""){history.Insert(0,"元素召唤术 · "+error);return;}
        var rules=ElementalRules(caster,slot,form);
        PlaceSummonedSpirit(rules.CreateUnit(nextSummonId),rules,p,"Summon Elemental","元素召唤术",true);
    }
    void DrawSummonElementalChoices()
    {
        elementalForm=(Form)GUILayout.SelectionGrid((int)elementalForm,ElementalSpiritRules.Names,4,button);
        var stats=new ElementalSpiritRules(elementalForm,System.Math.Min(9,System.Math.Max(4,directSlotLevel)),0);
        GUILayout.Label("中型元素 · HP "+stats.MaxHp+" · AC "+stats.Armor+" · 速度40尺 · 黑暗视觉60尺",small);
        GUILayout.Label("每动作"+stats.Attacks+"次猛击，触及5尺，采用法术命中加值。每次1d10＋"+stats.FixedDamage+DamageTypes.Names[stats.StrikeType]+"。",small);
        string defense=elementalForm==Form.Air?"闪电、雷鸣抗性，飞行暂缓":
            elementalForm==Form.Earth?"穿刺、挥砍抗性，掘地暂缓":elementalForm==Form.Fire?"火焰免疫":"强酸抗性，游泳40尺";
        GUILayout.Label(defense+"。免疫毒素伤害、力竭、麻痹、石化和中毒。平面地图暂不处理一寸缝隙。",small);
        GUILayout.Label("落位列、行（90尺内可见空格）",small);
        spiritColumn=IntegerField(spiritColumn,false);
        spiritRow=IntegerField(spiritRow,false);
        DrawSummonHitDiceChoices("Summon Elemental");
        GUILayout.Label("专注至多1小时。使用召唤物面板下达口头指令，玩家结束回合后手动控制。",small);
    }
}
