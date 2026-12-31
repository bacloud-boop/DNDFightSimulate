using UnityEngine;
public sealed partial class TrainingGame
{
    readonly SilenceEffect silence=new SilenceEffect();
    bool checkHearing;
    void InitializeSilence(){combat.DamageImmunity=(player,type)=>type==12&&SilenceWhole(player);}
    bool SilenceWhole(bool player){var cell=player?map.Player:map.Monster;return silence.WholeInside(cell.x,cell.y,player?map.PlayerSpaces:map.MonsterSpaces,worldRounds);}
    bool SilenceCentre(bool player){var cell=player?map.Player:map.Monster;return HolyRite(player?0:-1,Consecration.Silence)||silence.CentreInside(cell.x,cell.y,player?map.PlayerSpaces:map.MonsterSpaces,worldRounds);}
    bool SpellVoiceAllowed(bool player,string name)
    {
        if(AntiActor(player?0:-1)||Befuddled(player?0:-1)||combat.ConditionIncapacitated(player))return false;
        if(!SilenceCentre(player)&&!InRadianceStorm(player?0:-1))return true;
        var spell=SpellInfo(name);return spell==null||System.Array.IndexOf(spell.components,"声音")<0;
    }
    bool SilenceHearMonster()=>SensorHears(-1)||!ActorDeafened(0)&&!silence.BlocksSound(map.Player.x+(map.PlayerSpaces-1)*.5,map.Player.y+(map.PlayerSpaces-1)*.5,map.Monster.x+(map.MonsterSpaces-1)*.5,map.Monster.y+(map.MonsterSpaces-1)*.5,worldRounds);
    string MockeryTargetError(DirectSpell spell,bool self)=>spell.Name=="Vicious Mockery"&&!self&&!PlayerSeesMonster&&!SilenceHearMonster()?"恶言相加需要看见或听见目标；当前目标不可见且无法听见。":"";
    bool SilenceHearCommand(SummonedUnit unit)=>!ActorDeafened(unit.Id)&&!silence.BlocksSound(map.Player.x+(map.PlayerSpaces-1)*.5,map.Player.y+(map.PlayerSpaces-1)*.5,unit.X+(unit.Spaces-1)*.5,unit.Y+(unit.Spaces-1)*.5,worldRounds);
    bool SilenceUnitImmune(SummonedUnit unit,string type)=>type=="雷鸣"&&silence.WholeInside(unit.X,unit.Y,unit.Spaces,worldRounds);
    void DrawSilenceChoices()
    {
        GUILayout.Label("固定20尺半径球状范围，选择中心列、行（1～"+map.Size+"），射程120尺。",small);
        visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);
        Vector2Int cell;if(VisionPoint(out cell))GUILayout.Label("距玩家 "+map.DistanceToCell(true,cell)+"尺。单位中心在范围内时禁止声音施法；完整占地在内时失聪且免疫雷鸣。",small);
    }
    string SilenceError()
    {
        Vector2Int cell;if(!VisionPoint(out cell))return "沉默术中心必须位于地图内。";
        if(map.DistanceToCell(true,cell)>120)return "沉默术中心超出120尺射程。";
        return worldRounds<0||worldRounds>long.MaxValue-100?"世界时间超出可记录范围。":"";
    }
    void ApplySilence()
    {
        Vector2Int cell;if(!VisionPoint(out cell))return;
        EndConcentration("开始沉默术专注");silence.Begin(cell.x,cell.y,worldRounds);
        concentrationSpell="沉默术";concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+100;
        history.Insert(0,"沉默术生效：固定20尺范围，专注至多10分钟。按单位中心禁止声音施法；完整占地在范围内时失聪并免疫雷鸣。区域内不能产生声音，声音不能穿过区域；旧召唤指令继续有效。");
    }
    void DrawSilenceMap(Rect board)
    {
        Vector2Int center=default(Vector2Int);bool preview=panel=="spells"&&selectedSpellName=="Silence"&&VisionPoint(out center);
        if(!preview&&!silence.Active(worldRounds))return;
        if(!preview)center=new Vector2Int(silence.X,silence.Y);
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if((x-center.x)*(x-center.x)+(y-center.y)*(y-center.y)<=16)Fill(CellRect(board,new Vector2Int(x,y)),new Color(.42f,.64f,.75f,.28f));
    }
    void DrawSilenceStatus(float x,bool player)
    {
        string text=ActorBlinded(player?0:-1)?"目盲":"";if(ActorDeafened(player?0:-1)||SilenceWhole(player))text+=(text==""?"":" · ")+"失聪";if(SilenceWhole(player))text+=" · 雷鸣免疫";else if(SilenceCentre(player))text+=(text==""?"":" · ")+"禁声";
        if(Laughing(player?0:-1))text+=(text==""?"":" · ")+"狂笑：倒地／失能／不能自行起身";
        string resistance=ResistanceStatus(player?0:-1);if(resistance!="")text+=(text==""?"":" · ")+resistance;
        if(MoonbeamShapeBlocked(player?0:-1))text+=(text==""?"":" · ")+"月华禁变形";
        if(Muddled(player?0:-1))text+=(text==""?"":" · ")+"突触静止（检定减1d6）";
        if(InRadianceStorm(player?0:-1))text+=" · 光辉风暴（禁声音施法）";
        var infection=LeadingInfection(player?0:-1);
        if(infection!=null)text+=(text==""?"":" · ")+"疫病中毒（"+PlayerAttributes.Names[infection.Ability]+"豁免劣势）";
        if(Nauseated(player?0:-1))text+=(text==""?"":" · ")+"臭云中毒（禁动作）";
        if(player&&fireShield.Current(worldRounds)!=null)text+=(text==""?"":" · ")+(fireShield.Current(worldRounds).Cold?"寒盾":"暖盾");
        if(player&&playerResurrectionCaster.Taxed)text+=(text==""?"":" · ")+"复生疲惫";
        if(ShiningOutlined(player?0:-1))text+=(text==""?"":" · ")+"闪耀斩显形";
        text+=(player?AlterStatus():"")+ForesightStatus(player?0:-1)+DuelStatus(player?0:-1)+SanctuaryStatus(player?0:-1)+EvilGoodStatus(player?0:-1)+HypnoticStatus(player?0:-1)+EnthrallStatus(player?0:-1)+CharmStatus(player?0:-1)+AppearanceStatus(player?0:-1)+GlibnessStatus(player?0:-1)+(player&&ShellActive?" · 生命之壳／10尺边界":"")+HidingStatus(player?0:-1)+HasteStatus(player?0:-1);
        if(CalmConditionImmune(player?0:-1))text+=(text==""?"":" · ")+"安定：免疫魅惑／恐慌";
        if(calmEmotions.HasIndifference(player?0:-1,worldRounds))text+=(text==""?"":" · ")+"安定：漠然";
        if(!player&&combat.MonsterDodgeActive)text+=(text==""?"":" · ")+"闪避";
        if(ActorFrightened(player?0:-1))text+=(text==""?"":" · ")+"恐慌";
        if(PassTraceBenefit(player?0:-1))text+=(text==""?"":" · ")+"无踪步";
        if(BeaconHope(player?0:-1))text+=(text==""?"":" · ")+"希望信标";
        if(player&&auraVitality.Active(worldRounds))text+=(text==""?"":" · ")+"活力灵光";
        if(MovementFreedom(player?0:-1))text+=(text==""?"":" · ")+"行动自如";
        if(waterWalk.Active(player?0:-1,worldRounds))text+=(text==""?"":" · ")+"水面行走";
        if(BondBonus(player?0:-1)>0)text+=(text==""?"":" · ")+"守护之链";
        if(AntiActor(player?0:-1))text+=" · 反魔法场";
        if(Befuddled(player?0:-1))text+=" · 摧心术／无法施法和使用魔法动作";
        if(player&&LifeAuraActive)text+=" · 生命灵光／死灵抗性／保护生命上限";
        if(KillerPenalty(player?0:-1))text+=" · 魅影杀手／攻击和属性检定劣势";
        if(HeatDisadvantage(player?0:-1))text+=(text==""?"":" · ")+"灼热劣势";
        if(poisonProtection.Active(player,worldRounds))text+=(text==""?"":" · ")+"抗毒";
        if(text!="")GUI.Label(new Rect(x+20,823,230,22),text,PlaqueText(player,14,TextAnchor.MiddleCenter));
    }
}
