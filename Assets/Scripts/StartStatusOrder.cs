using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    sealed class StartStatus {public MagicGlyph Glyph;public ContingentSpell Trigger;public int Actor,Kind;public long Revision,Group;public Vector2Int Origin;public int Spaces;}
    readonly List<StartStatus> startStatuses=new List<StartStatus>();
    bool startStatusOrderPending,startStatusFirst;int startStatusChoice;Vector2 startStatusScroll;
    int OtherTerrainCount=>packEntries.Count+greaseEntries.Count+spikeEntries.Count+webEntries.Count+daggerEntries.Count+heroismEntries.Count+auraStarts.Count;
    void QueueSearingStart(int actor){if(searingSmite.ClaimStart(actor,terrainTurn,worldRounds))startStatuses.Add(new StartStatus{Actor=actor,Kind=1});}
    IEnumerator ChooseStartStatusOrder()
    {
        startStatusFirst=true;startStatusChoice=0;
        if(startStatuses.Count+ (OtherTerrainCount>0?1:0)<=1)yield break;
        startStatusChoice=-1;startStatusOrderPending=true;
        try{while(startStatusChoice<0)yield return null;startStatusFirst=startStatusChoice<startStatuses.Count||OtherTerrainCount==0;}
        finally{startStatusOrderPending=false;}
    }
    void DrawStartStatusOrder()
    {
        Surface(new Rect(440,150,720,600),paperTexture);GUILayout.BeginArea(new Rect(470,180,660,540));
        GUILayout.Label("持续效果 · 选择结算顺序",heading);startStatusScroll=GUILayout.BeginScrollView(startStatusScroll);
        for(int i=0;i<startStatuses.Count;i++)if(GUILayout.Button(TransitActorName(startStatuses[i].Actor)+(startStatuses[i].Kind==NimbusStartKind?" · 神圣光轮":startStatuses[i].Kind==FortEvent?" · 铜墙铁壁":startStatuses[i].Kind==RotKind?" · 木乃伊腐病":startStatuses[i].Kind==StenchKind?" · 妖鬼恶臭":startStatuses[i].Kind==GlyphEvent?" · "+startStatuses[i].Glyph.EffectName+"刻纹 "+GridName(startStatuses[i].Glyph.Cell):startStatuses[i].Kind==ContingencyEvent?" · 触发术":startStatuses[i].Kind==PolaritySave?" · 嫌恶术／关怀术感知豁免":startStatuses[i].Kind==ForbidTrigger?" · 禁制术 #"+startStatuses[i].Revision:startStatuses[i].Kind==CurseStartKind?" · 降咒闪避豁免":startStatuses[i].Kind==ConfusionSaveKind?" · 困惑术回合末感知豁免":startStatuses[i].Kind==CrownSaveKind?" · 疯狂冠冕回合末感知豁免":startStatuses[i].Kind==SpiritStartKind?" · 灵魄回合开始特性":startStatuses[i].Kind==HoundTrigger?" · 魔邓肯忠犬 #"+startStatuses[i].Revision:startStatuses[i].Kind==StormSaveKind?" · 光辉风暴体质豁免":startStatuses[i].Kind==StaticSaveKind?" · 突触静止 #"+startStatuses[i].Revision+" 智力 DC"+startStatuses[i].Group:startStatuses[i].Kind==TruthSaveKind?" · 诚实之域 #"+startStatuses[i].Revision:startStatuses[i].Kind==ContagionTrigger?" · 疫病术 #"+startStatuses[i].Revision+(startStatuses[i].Group==1?" 解毒":" 回合末"):startStatuses[i].Kind==CelestialTrigger?" · 咒唤圣光":startStatuses[i].Kind==ElementTrigger?" · 咒唤元素":startStatuses[i].Kind==FaithTrigger?" · 信仰守卫 #"+startStatuses[i].Revision:startStatuses[i].Kind>=PrismGlare&&startStatuses[i].Kind<=PrismViolet?" · 虹光 "+(startStatuses[i].Kind==PrismPass?"穿越":startStatuses[i].Kind==PrismGlare?"炫光":startStatuses[i].Kind==PrismIndigo?"靛层":"紫层"):startStatuses[i].Kind==WallTrigger?" · 墙面伤害":startStatuses[i].Kind==WoodlandKind?" · 光环目标选择":startStatuses[i].Kind==CloudDriftKind?" · 云团移动10尺":startStatuses[i].Kind==SurfaceSaveKind?(SurfaceSaveLabel):startStatuses[i].Kind==SlowSaveKind?" · 缓慢术回合末感知豁免":startStatuses[i].Kind==LifeAuraHealKind?" · 生命灵光恢复1HP":startStatuses[i].Kind==KillerSaveKind?(startStatuses[i].Group==1?" · 怪影杀手回合末感知豁免":" · 魅影杀手回合末感知豁免"):startStatuses[i].Kind==15?" · 阳炎爆 #"+startStatuses[i].Revision+" 体质豁免 DC"+startStatuses[i].Group:startStatuses[i].Kind==14?" · 律令震慑体质豁免":startStatuses[i].Kind==13?" · 艾伐黑触手力量豁免与伤害":startStatuses[i].Kind==12?" · 恐惧术回合末感知豁免":startStatuses[i].Kind==10?" · 哈达之欲回合开始寒冷":startStatuses[i].Kind==11?" · 哈达之欲回合结束强酸":startStatuses[i].Kind==9?" · 捕获打击回合开始穿刺":startStatuses[i].Kind==8?" · 警戒箭阵敏捷豁免与箭矢":startStatuses[i].Kind==7?" · 塔莎狂笑术回合末感知豁免":startStatuses[i].Kind==6?" · 月华之光体质豁免与光耀":startStatuses[i].Kind==5?" · 造风术力量豁免与推离":startStatuses[i].Kind==4?" · 臭云术体质豁免":startStatuses[i].Kind==3?" · 灵体卫士感知豁免与伤害":startStatuses[i].Kind==2?" · 雪雨暴敏捷豁免":startStatuses[i].Kind==0?" · 再生术恢复1HP":" · 炽焰斩火焰与豁免"),button))startStatusChoice=i;
        if(OtherTerrainCount>0&&GUILayout.Button("先结算其他治疗／地形效果",button))startStatusChoice=startStatuses.Count;
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    IEnumerator ResolveStartStatus()
    {
        if(startStatuses.Count==0)yield break;int index=startStatusChoice>=0&&startStatusChoice<startStatuses.Count?startStatusChoice:0;
        var entry=startStatuses[index];startStatuses.RemoveAt(index);
        if(entry.Kind==NimbusStartKind){ResolveNimbus(entry.Revision);yield break;}
        if(entry.Kind==FortEvent){yield return ResolveFort(entry);yield break;}
        if(entry.Kind==ContingencyEvent){
            if(entry.Trigger==contingency&&contingency!=null){
                standingTrigger=null;
                yield return ContingentSpell.Fire(ref contingency,worldRounds);
            }
            yield break;
        }
        if(entry.Kind==RotKind){yield return ResolveRot(entry.Actor);yield break;}
        if(entry.Kind==StenchKind){yield return SaveStench(entry.Actor,(int)entry.Revision);yield break;}
        if(entry.Kind==GlyphEvent){
            var g=entry.Glyph;
            if(!glyphs.Contains(g)||!g.Active(worldRounds)||g.Scene!=map.Scene)yield break;
            if(g.Armed)yield return ActivateGlyph(g,entry.Actor);
            else if(g.IsSymbol)yield return ResolveGlyph(g,new[]{entry.Actor});
            yield break;
        }
        if(entry.Kind==PolaritySave){yield return ResolveInfluence(entry);yield break;}
        if(entry.Kind==ForbidTrigger){yield return ResolveForbid(entry);yield break;}
        if(entry.Kind==CurseStartKind){yield return ResolveCurseTurn(entry);yield break;}
        if(entry.Kind==SpiritStartKind){yield return ResolveSpiritStart(entry);yield break;}
        if(entry.Kind==HoundTrigger){yield return ResolveHound(entry);yield break;}
        if(entry.Kind==StormSaveKind){yield return ResolveStorm(entry);yield break;}
        if(entry.Kind==StaticSaveKind){yield return RepeatStatic(entry);yield break;}
        if(entry.Kind==TruthSaveKind){yield return ResolveTruth(entry);yield break;}
        if(entry.Kind==ContagionTrigger){yield return RepeatInfection(entry);yield break;}
        if(entry.Kind==CelestialTrigger){yield return ResolvePillar(entry);yield break;}
        if(entry.Kind==ElementTrigger){yield return ResolveElement(entry);yield break;}
        if(entry.Kind==FaithTrigger){yield return ResolveGuard(entry);yield break;}
        if(entry.Kind>=PrismGlare&&entry.Kind<=PrismViolet){yield return ResolvePrism(entry);yield break;}
        if(entry.Kind==WallTrigger){yield return ResolveWallTrigger(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==WoodlandKind){yield return ResolveWoodland(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==CloudDriftKind){yield return DriftCloud(entry.Revision);yield break;}
        if(entry.Kind==SurfaceSaveKind){yield return ResolveSurfaceSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==SlowSaveKind){yield return RepeatSlowSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==LifeAuraHealKind){HealLifeAuraAlly(entry.Actor);yield break;}
        if(entry.Kind==KillerSaveKind){yield return RepeatKillerSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==15){yield return RepeatSunburstSave(entry.Revision);yield break;}
        if(entry.Kind==14){yield return RepeatPowerStunSave(entry.Revision);yield break;}
        if(entry.Kind==13){yield return ResolveTentaclesEntry(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==ConfusionSaveKind){yield return RepeatConfusionSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==CrownSaveKind){yield return RepeatCrownSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==12){yield return RepeatFearSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==10||entry.Kind==11){yield return ResolveHadar(entry.Actor,entry.Revision,entry.Kind==10);yield break;}
        if(entry.Kind==9){yield return ResolveEnsnaringStart(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==8){yield return ResolveCordonShot(entry.Group);yield break;}
        if(entry.Kind==7){yield return RepeatLaughterSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==6){yield return ResolveMoonbeamSave(entry.Actor,entry.Revision,entry.Group);yield break;}
        if(entry.Kind==5){yield return ResolveGustSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==4){yield return ResolveStinkingSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==3){yield return ResolveGuardianSave(entry.Actor,entry.Revision,entry.Origin,entry.Spaces);yield break;}
        if(entry.Kind==2){yield return ResolveSleetSave(entry.Actor,entry.Revision);yield break;}
        if(entry.Kind==1){yield return ResolveSearingStart(entry.Actor);yield break;}
        if(!regeneration.Active(entry.Actor,worldRounds))yield break;
        int actual=HealRegenerationTarget(entry.Actor,1);if(entry.Actor==0)ApplySteedLifeBond(actual,7);
        if(actual>0)history.Insert(0,"再生术："+TransitActorName(entry.Actor)+"回合开始恢复1HP。");
    }
}
