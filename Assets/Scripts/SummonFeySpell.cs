using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mood=FeySpiritRules.Mood;

public sealed partial class TrainingGame
{
    Mood feyMood;
    int fumingActor;
    string feyColumn="2",feyRow="2",shadowColumn="3",shadowRow="2";
    sealed class FeyShadow
    {
        public int Source,Scene,Turns=2;
        public long Expires;
        public readonly List<Vector2Int> Cells=new List<Vector2Int>();
    }
    readonly List<FeyShadow> feyShadows=new List<FeyShadow>();

    FeySpiritRules FeyRules(int caster,int slot,Mood mood)=>new FeySpiritRules(mood,slot,
        classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]),RouteSaveDc(caster));
    string SummonFeyError(int caster,int slot,Mood mood,Vector2Int p)
    {
        if(!map.Locked||map.IsContained(true))return "请完成部署并离开吞咽者体内。";
        if((caster!=1&&caster!=2&&caster!=4&&caster!=11)||classes[caster]<1)return "需要法师、游侠、契术师或德鲁伊等级。";
        if(slot<3||slot>9)return "须使用3至9环法术位。";
        return CheckSpiritSite("Summon Fey",p,FeyRules(caster,slot,mood).CreateUnit(nextSummonId));
    }
    void CastSummonFey(int caster,int slot,Mood mood,Vector2Int p)
    {
        string error=SummonFeyError(caster,slot,mood,p);
        if(error!=""){history.Insert(0,"妖精召唤术 · "+error);return;}
        var rules=FeyRules(caster,slot,mood);
        PlaceSummonedSpirit(rules.CreateUnit(nextSummonId),rules,p,"Summon Fey","妖精召唤术",true);
    }
    void DrawSummonFeyChoices()
    {
        feyMood=(Mood)GUILayout.SelectionGrid((int)feyMood,FeySpiritRules.Names,3,button);
        int slot=Mathf.Clamp(directSlotLevel,3,9);
        GUILayout.Label("小型妖精 · HP "+(slot*10)+" · AC "+(12+slot)+" · 速度30尺 · 黑暗视觉60尺 · 魅惑免疫",small);
        GUILayout.Label("每动作"+(slot/2)+"次妖精刃，触及5尺，每次2d6＋"+(3+slot)+"力场。妖精步消耗附赠动作，传送至30尺内可见空格。",small);
        GUILayout.Label(feyMood==Mood.Fuming?"愤怒 · 本回合下一次攻击具有优势。":
            feyMood==Mood.Mirthful?"欢愉 · 10尺内可见目标感知豁免失败则被施法者和灵魄魅惑，受伤即解除。":
            "狡黠 · 在5尺内制造10尺立方魔法黑暗，至灵魄下个回合结束。",small);
        GUILayout.Label("召唤位置列、行（90尺内可见空格）",small);
        spiritColumn=IntegerField(spiritColumn,false);
        spiritRow=IntegerField(spiritRow,false);
        DrawSummonHitDiceChoices("Summon Fey");
    }

    bool UseFumingStrike(int id)
    {
        if(id!=fumingActor||id<=0)return false;
        fumingActor=0;
        return true;
    }
    void EndFeyStepTurn(int id)
    {
        if(id==fumingActor)fumingActor=0;
        feyShadows.RemoveAll(s=>worldRounds>=s.Expires||s.Source==id&&--s.Turns<=0);
    }
    bool FeyShadowBlocks(double ax,double ay,double bx,double by,long now)
    {
        foreach(var shadow in feyShadows){
            if(shadow.Scene!=map.Scene||now>=shadow.Expires)continue;
            foreach(var p in shadow.Cells){
                // Separating axes of a segment and an axis-aligned 5-foot square.
                double x=p.x*5,y=p.y*5,dx=bx-ax,dy=by-ay;
                if(System.Math.Abs(ax+bx-2*x)>5+System.Math.Abs(dx)||
                   System.Math.Abs(ay+by-2*y)>5+System.Math.Abs(dy))continue;
                if(System.Math.Abs((ax-x)*dy-(ay-y)*dx)<=2.5*(System.Math.Abs(dx)+System.Math.Abs(dy)))return true;
            }
        }
        return false;
    }
    void DrawFeyShadows(Rect board)
    {
        foreach(var s in feyShadows)if(s.Scene==map.Scene&&worldRounds<s.Expires)
            foreach(var p in s.Cells)Fill(CellRect(board,p),new Color(.15f,.03f,.22f,.8f));
    }
    bool FeyStepVisible(SummonedUnit unit,Vector2Int from,int target)=>target!=unit.Id&&
        SummonTarget(target,out var p,out int n,out _)&&BattleMap.BodyDistance(from,1,p,n)<=10&&
        SpiritSeesAt(unit,target,from.x,from.y,p.x,p.y,n)&&!WallBetween(from,1,p,n);
    string FeyStepError(SummonedUnit unit,Vector2Int dest,Vector2Int shadow,int target)
    {
        if(unit==null||unit!=bestialSpirit.Unit||!(bestialSpirit.Rules is FeySpiritRules rules)||!unit.Alive||
           CurrentBeastBody(unit.Id)!=null||!unit.ControllerReady||unit.ConditionIncapacitated||unit.Stunned||!unit.TurnActive||unit.Orders.Kind!=SummonCommandKind.AssistCombat||
           combat.Aftermath||!unit.BonusAvailable||summonActing)return "当前无法使用附赠动作。";
        if(dest==new Vector2Int(unit.X,unit.Y)||!map.CanTeleportSummon(unit.Id,dest,30)||
           !SpiritSeesAt(unit,unit.Id,unit.X,unit.Y,dest.x,dest.y,1,pointTarget:true))
            return "传送位置须为30尺内可见空格。";
        if(rules.Temper==Mood.Tricksy&&(!map.Inside(shadow,2)||BattleMap.BodyDistance(dest,1,shadow,2)>5||
            WallBetween(dest,1,shadow,2)))return "请指定距落点5尺内、路径畅通的2×2黑暗区域。";
        if(rules.Temper==Mood.Mirthful&&!FeyStepVisible(unit,dest,target)){
            foreach(int id in BreathActors())if(FeyStepVisible(unit,dest,id))return "请从目标列表选择距落点10尺内的可见生物。";
        }
        return "";
    }
    IEnumerator SpiritFeyStep(SummonedUnit unit,Vector2Int dest,Vector2Int shadow,int target)
    {
        string error=FeyStepError(unit,dest,shadow,target);
        if(error!=""){dice=error;yield break;}
        var rules=(FeySpiritRules)bestialSpirit.Rules;
        if(!unit.TryUseBonus())yield break;
        bool oldBusy=rolling;
        rolling=summonActing=true;
        try{
            var blocked=new HashSet<int>();
            yield return CageEscape(unit.Id,dest,1,blocked);
            if(blocked.Count!=0||!map.TeleportSummon(unit.Id,dest,30))yield break;
            history.Insert(0,unit.Name+"使用妖精步传送至第"+(dest.x+1)+"列第"+(dest.y+1)+"行。");
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            if(!unit.Alive||unit!=bestialSpirit.Unit)yield break;
            if(rules.Temper==Mood.Fuming){
                fumingActor=unit.Id;
                history.Insert(0,"妖精步 · 本回合下一次攻击具有优势。");
            }else if(rules.Temper==Mood.Tricksy){
                var area=new FeyShadow{Source=unit.Id,Scene=map.Scene,Expires=worldRounds+2};
                for(int y=0;y<2;y++)for(int x=0;x<2;x++){
                    var p=new Vector2Int(shadow.x+x,shadow.y+y);
                    if(!WallBetween(dest,1,p,1))area.Cells.Add(p);
                }
                feyShadows.Add(area);
                history.Insert(0,"妖精步 · 魔法黑暗持续至妖精灵魄的下个回合结束。");
            }else if(FeyStepVisible(unit,dest,target)){
                if(NewCharmImmune(target,unit.Id)){history.Insert(0,"妖精步 · 目标免疫魅惑。");yield break;}
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(target,unit.Id,rules.Dc,failed,"妖精步",3,avoidsCharmed:true);
                if(failed.Contains(target)&&charms.CanAdd(worldRounds,2,10)){
                    foreach(int source in new[]{unit.Id,0})
                        if(target!=source)charms.Add("妖精步",source,target,worldRounds,10,false,false);
                    history.Insert(0,"妖精步 · "+TransitActorName(target)+"受到魅惑，至多1分钟，受到伤害后解除。");
                }
            }
        }finally{rolling=oldBusy;summonActing=false;}
    }
    void DrawFeySpiritStep(SummonedUnit unit)
    {
        if(unit!=bestialSpirit.Unit||!(bestialSpirit.Rules is FeySpiritRules rules)||CurrentBeastBody(unit.Id)!=null)return;
        GUILayout.Label("妖精步 · 落点列、行（30尺内可见空位）",small);
        feyColumn=IntegerField(feyColumn,false);feyRow=IntegerField(feyRow,false);
        if(rules.Temper==Mood.Tricksy){
            GUILayout.Label("黑暗区域起始列、行（2×2格）",small);
            shadowColumn=IntegerField(shadowColumn,false);shadowRow=IntegerField(shadowRow,false);
        }
        if(rules.Temper==Mood.Mirthful)GUILayout.Label("使用上方所选目标，须在落点10尺内可见。",small);
        if(unit.Id==fumingActor)GUILayout.Label("下次攻击具有优势",small);
        int x,y,sx,sy;
        int.TryParse(feyColumn,out x);int.TryParse(feyRow,out y);
        int.TryParse(shadowColumn,out sx);int.TryParse(shadowRow,out sy);
        var dest=new Vector2Int(x-1,y-1);
        var shadow=new Vector2Int(sx-1,sy-1);
        string error=FeyStepError(unit,dest,shadow,summonTarget);
        bool old=GUI.enabled;GUI.enabled=old&&error=="";
        if(GUILayout.Button("妖精步 · 附赠动作",button))StartCoroutine(SpiritFeyStep(unit,dest,shadow,summonTarget));
        GUI.enabled=old;
        if(error!="")GUILayout.Label(error,small);
    }
}
