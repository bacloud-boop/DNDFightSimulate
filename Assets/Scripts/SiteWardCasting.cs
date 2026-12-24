using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ScreenRule=SiteWard.Screen;

public sealed partial class TrainingGame
{
    const string CircleName="Magic Circle",SanctumName="Mordenkainen’s Private Sanctum";
    readonly List<SiteWard> siteWards=new List<SiteWard>();
    readonly Dictionary<(int Scene,Vector2Int Anchor,int Side),(long Day,int Days)> sanctumDays=
        new Dictionary<(int,Vector2Int,int),(long,int)>();
    readonly static int[] circleTypes={2,5,6,7,13};
    readonly static string[] screenTitles={"隔绝声音","遮挡视线","阻挡预言感官","保护区域内预言目标","阻止内外传送","阻止位面旅行"};
    int circleMask;
    bool circleReversed;
    string sanctumWidth="4";
    ScreenRule sanctumScreens;
    void ResetSiteWards()
    {
        siteWards.Clear();sanctumDays.Clear();circleMask=0;circleReversed=false;
        sanctumWidth="4";sanctumScreens=0;
    }
    static string WardTitle(SiteWard w)=>w.Circle?"防护法阵":"魔邓肯私人密室";
    SiteWard CaptureSiteWard(bool circle)
    {
        int.TryParse(sanctumWidth,out int width);
        return new SiteWard{Scene=map.SceneOf(0),Anchor=SelectedSpellPoint(),Types=circle?circleMask:0,
            Reverse=circle&&circleReversed,Side=circle?0:Math.Max(1,width),Screens=circle?0:sanctumScreens};
    }
    string SiteWardError(SiteWard w,int slot)
    {
        if(worldRounds>long.MaxValue-DayRounds-101)return "世界时间超出范围。";
        if(map.SceneOf(0)!=w.Scene||!map.OnScene(0)||map.IsContained(true)||!map.Inside(w.Anchor,1))
            return "请在当前场景中选择地图格。";
        if(map.DistanceToCell(true,w.Anchor)>(w.Circle?10:120)||WallBetween(map.Player,map.PlayerSpaces,w.Anchor,1))
            return "起点超出施法距离或施法路径被阻挡。";
        if(w.Circle){
            if(w.Types==0)return "请至少选择一种生物类型。";
            if(map.IsWater(w.Anchor)&&!FrozenCell(w.Anchor))return "法阵中心需要坚实地面。";
            if(VisibilityAt(true,w.Anchor,1)>=2)return "必须看见法阵中心。";
        }else{
            if(w.Screens==0)return "请至少选择一种防护。";
            if(w.Side>20*(slot-3))return "边长超过当前环阶的上限。";
        }
        if(minuteCast?.Name==(w.Circle?CircleName:SanctumName))return "正在持续施放此法术。";
        return "";
    }
    string DraftWardError(bool circle,int slot)
    {
        if(!VisionPoint(out _))return "请输入有效的列与行。";
        if(!circle&&(!int.TryParse(sanctumWidth,out int width)||width<1))return "边长须为正整数格。";
        return SiteWardError(CaptureSiteWard(circle),slot);
    }
    void DrawWardChoices(bool circle)
    {
        DrawSurveyPoint(circle?"法阵中心（10尺内可见地面）":"密室左上格（120尺内）");
        if(circle){
            foreach(int type in circleTypes){
                int flag=1<<type;
                if(GUILayout.Toggle((circleMask&flag)!=0,CreatureProfile.TypeNames[type],label))circleMask|=flag;
                else circleMask&=~flag;
            }
            circleReversed=GUILayout.Toggle(circleReversed,"反向防护，限制离开并保护外侧",label);
            GUILayout.Label("半径10尺，持续"+(directSlotLevel-2)+"小时。",small);
        }else{
            GUILayout.Label("边长 1～"+(20*(directSlotLevel-3))+" 格，每格5尺。只显示地图内的部分。",small);
            sanctumWidth=IntegerField(sanctumWidth,false);
            for(int i=0;i<screenTitles.Length;i++){
                var flag=(ScreenRule)(1<<i);
                if(GUILayout.Toggle((sanctumScreens&flag)!=0,screenTitles[i],label))sanctumScreens|=flag;
                else sanctumScreens&=~flag;
            }
        }
        string error=DraftWardError(circle,directSlotLevel);
        if(error!="")GUILayout.Label(error,small);
    }
    void BeginSiteWard(SiteWard ward,int caster,int slot)
    {
        ward.Slot=slot;ward.Dc=RouteSaveDc(caster);
        StartMinuteCasting(ward.Circle?CircleName:SanctumName,()=>FinishSiteWard(ward)," · "+GridName(ward.Anchor),ward.Circle?1:10);
    }
    IEnumerator FinishSiteWard(SiteWard w)
    {
        string error=SiteWardError(w,w.Slot);
        if(error!=""){history.Insert(0,WardTitle(w)+"未能生效，"+error);yield break;}
        siteWards.RemoveAll(x=>x.Until<=worldRounds);
        string duration;
        if(w.Circle){
            w.Until=worldRounds+(w.Slot-2)*600;
            duration=(w.Slot-2)+"小时";
        }else{
            var key=(w.Scene,w.Anchor,w.Side);
            long day=worldRounds/DayRounds;
            int days=1;
            if(sanctumDays.TryGetValue(key,out var prev))
                days=day==prev.Day?prev.Days:day==prev.Day+1?Math.Min(365,prev.Days+1):1;
            sanctumDays[key]=(day,days);
            w.Until=days==365?long.MaxValue:worldRounds+DayRounds;
            duration=days==365?"直至解除":"24小时 · 连续"+days+"/365天";
            siteWards.RemoveAll(x=>!x.Circle&&x.Scene==w.Scene&&x.Anchor==w.Anchor&&x.Side==w.Side&&
                x.Screens==w.Screens&&x.Until<=w.Until);
        }
        siteWards.Add(w);
        history.Insert(0,WardTitle(w)+" · "+GridName(w.Anchor)+" · "+duration+"。");
        yield break;
    }
    void DrawWardMap(Rect board)
    {
        void Mark(SiteWard w,bool preview)
        {
            var color=w.Circle?(w.Reverse?new Color(.93f,.42f,.28f):new Color(.9f,.72f,.24f)):new Color(.46f,.55f,.97f);
            for(int y=Math.Max(0,w.Anchor.y-2);y<Math.Min(map.Size,w.Anchor.y+(w.Circle?3:w.Side));y++)
            for(int x=Math.Max(0,w.Anchor.x-2);x<Math.Min(map.Size,w.Anchor.x+(w.Circle?3:w.Side));x++){
                var p=new Vector2Int(x,y);
                if(!w.Covers(p))continue;
                var r=CellRect(board,p);
                if(preview)Fill(r,new Color(color.r,color.g,color.b,.21f));
                if(!w.Covers(p+Vector2Int.left))Fill(new Rect(r.x,r.y,2,r.height),color);
                if(!w.Covers(p+Vector2Int.up))Fill(new Rect(r.x,r.yMax-2,r.width,2),color);
                if(!w.Covers(p+Vector2Int.right))Fill(new Rect(r.xMax-2,r.y,2,r.height),color);
                if(!w.Covers(p+Vector2Int.down))Fill(new Rect(r.x,r.y,r.width,2),color);
            }
        }
        foreach(var w in siteWards)if(w.Active(map.Scene,worldRounds))Mark(w,false);
        if(panel!="spells"||!VisionPoint(out _))return;
        if(selectedSpellName==CircleName||selectedSpellName==SanctumName)Mark(CaptureSiteWard(selectedSpellName==CircleName),true);
    }
    void DrawWardReport()
    {
        foreach(var w in siteWards){
            if(!w.Active(map.Scene,worldRounds))continue;
            var list=new List<string>();
            if(w.Circle){
                foreach(int t in circleTypes)if(w.Affects(t))list.Add(CreatureProfile.TypeNames[t]);
            }else for(int i=0;i<screenTitles.Length;i++)if(w.Has((ScreenRule)(1<<i)))list.Add(screenTitles[i]);
            GUILayout.Label(WardTitle(w)+(w.Reverse?"（反向）":"")+" · "+GridName(w.Anchor)+" · "+
                (w.Until==long.MaxValue?"直至解除":(w.Until-worldRounds)+"轮")+" · "+string.Join("、",list),small);
        }
    }
}
