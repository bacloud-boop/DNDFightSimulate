using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    bool thunderwaveTargeting,thunderwaveIncludeSelf;
    int thunderDirection,thunderAlignment=1,thunderCaster,thunderSlot;
    void BeginThunderwave(int caster,int slot){thunderCaster=caster;thunderSlot=slot;thunderwaveTargeting=true;spellTargeting=true;thunderwaveIncludeSelf=false;}
    Vector2Int ThunderAnchor()
    {
        var p=map.Player;int n=map.PlayerSpaces;
        return thunderDirection==0?new Vector2Int(p.x+n,p.y-thunderAlignment):thunderDirection==1?new Vector2Int(p.x-3,p.y-thunderAlignment):thunderDirection==2?new Vector2Int(p.x-thunderAlignment,p.y+n):new Vector2Int(p.x-thunderAlignment,p.y-3);
    }
    void DrawThunderwaveTargeting(Rect board)
    {
        var anchor=ThunderAnchor();for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if(x>=anchor.x&&x<anchor.x+3&&y>=anchor.y&&y<anchor.y+3)Fill(CellRect(board,new Vector2Int(x,y)),new Color(.7f,.6f,.1f,.4f));
        if(thunderwaveIncludeSelf)Fill(BodyRect(board,map.Player,map.PlayerSpaces),new Color(.9f,.4f,.1f,.4f));
        bool monster=combat.Hp>0&&BattleMap.Overlap(anchor,3,map.Monster,map.MonsterSpaces);
        Surface(new Rect(1010,110,225,580),paperTexture);GUILayout.BeginArea(new Rect(1025,125,195,545));
        GUILayout.Label("雷鸣波",heading);thunderDirection=GUILayout.SelectionGrid(thunderDirection,new[]{"向右","向左","向下","向上"},2,new GUIStyle(button){fontSize=16,fixedHeight=36});
        GUILayout.Label("沿源点所在面调整区域",small);thunderAlignment=GUILayout.SelectionGrid(thunderAlignment,new[]{"前端","居中","后端"},1,new GUIStyle(button){fontSize=16,fixedHeight=32});
        thunderwaveIncludeSelf=GUILayout.Toggle(thunderwaveIncludeSelf,"将源点自身纳入范围",label);
        GUILayout.Label("15尺立方（3×3格）\n目标："+(monster?"木桩":"无木桩")+(thunderwaveIncludeSelf?"、玩家":"")+"\n体质豁免；失败推离10尺。",small);
        bool previous=GUI.enabled;GUI.enabled=!rolling&&CharmSafeTargets(0,thunderwaveIncludeSelf?new[]{0,-1}:monster?new[]{-1}:new int[0])&&combat.MagicActionAvailable&&CanCastInCurrentForm&&ArmorSpellAllowed(WishCopy("Thunderwave")?WishName:"Thunderwave");
        if(GUILayout.Button("确认施法",button)){var origin=map.Player;int originSpaces=map.PlayerSpaces;int dc=8+classes.ProficiencyBonus+AcidSplash.Modifier(attributes[SpellAbilityIndex(thunderCaster)]);if(SpellVoiceAllowed(true,"Thunderwave")&&combat.TryUseMagicAction()){if(monster)NoteDuelSpellTarget(-1);PlayerCastWhileSubmerged(WishCopy("Thunderwave")?WishName:"Thunderwave");spellTargeting=false;thunderwaveTargeting=false;StartCoroutine(ResolveThunderwave(monster,thunderwaveIncludeSelf,dc,thunderSlot,origin,originSpaces));}}
        GUI.enabled=previous;if(GUILayout.Button("取消",button)){spellTargeting=false;thunderwaveTargeting=false;}
        GUILayout.EndArea();
    }
    IEnumerator ResolveThunderwave(bool monster,bool player,int dc,int slot,Vector2Int origin,int originSpaces){long token=senses.Token(true,worldRounds);yield return ResolveThunderwaveCore(monster,player,dc,slot,origin,originSpaces);if(PendingTerrainCount>0){rolling=true;yield return DrainGreaseEntries();rolling=false;}BreakOrdinaryInvisibility(true,"施法",token);}
    IEnumerator ResolveThunderwaveCore(bool monster,bool player,int dc,int slot,Vector2Int origin,int originSpaces)
    {
        bool copy=WishCopy("Thunderwave");wishCopy="";rolling=true;
        var interruption=new SpellInterruption();yield return TryInterruptSpell(true,copy?WishName:"Thunderwave",interruption,castLevel:copy?9:slot);
        if(interruption.Cancelled){rolling=false;yield break;}
        using(BeginSpellImpact(0,copy?9:slot,name:"Thunderwave")){monster=monster&&!ExcludedTarget(-1);player=player&&!ExcludedTarget(0);}
        if(monster&&SubclassActive(1,2,6)){
            var targetsForSculpt=new System.Collections.Generic.List<int>{-1};
            yield return SculptArea("Thunderwave",slot,targetsForSculpt);
            monster=targetsForSculpt.Count!=0;
        }
        rolling=true;bool[] targets={monster,player},failed=new bool[2];
        if(!monster&&!player){history.Insert(0,"雷鸣波：范围无生物，已消耗动作。声响可传至300尺，当前无听觉警戒系统。");rolling=false;yield break;}
        for(int i=0;i<2;i++)if(targets[i]){
            NoteFriendsSave(0);var d20=RollD20Test(i==1,advantage:PowerBenefits(i==1?0:-1),ability:2);int value=d20.Value,modifier=i==0?MonsterSavingThrowModifier(2):PlayerSavingThrowModifier(2);dice="雷鸣波 · "+(i==0?"木桩":"玩家")+"体质豁免";
            var adjustment=new SaveAdjustment();yield return ApplySaveAdjustments(i==1,false,adjustment);modifier+=adjustment.Value;
            yield return PresentRoll(20,d20.Dice,value+" + "+modifier+" / DC "+dc);failed[i]=value+modifier<dc;
        }
        int[] rolls=new int[slot+1];int amount=0;for(int i=0;i<rolls.Length;i++){rolls[i]=Random.Range(1,9);amount+=rolls[i];}
        dice="雷鸣波 · 共享雷鸣伤害骰";yield return PresentRoll(8,rolls,"合计 "+amount+"，成功豁免者减半向下取整");
        amount=SubclassSpellDamage("Thunderwave",thunderCaster,"雷鸣",amount);
        var rayDamage=new RayDamage();yield return ReduceRayDamage(true,amount,"雷鸣","雷鸣波共享伤害",rayDamage);amount=rayDamage.Amount;
        int playerDamage=0;
        for(int i=0;i<2;i++)if(targets[i]){
            int damage=AdjustCasterDamage(i==1,failed[i]?amount:PowerBenefits(i==1?0:-1)?0:amount/2,12);if(i==1)playerDamage=damage;
            if(i==0)combat.ApplyDamage(damage);else combat.ApplyPlayerDamage(damage,sourcePlayer:true);
            int pushed=i==0&&failed[i]?map.ForceMoveAway(false,origin,originSpaces,10):0;
            history.Insert(0,"雷鸣波对"+(i==0?"木桩":"玩家")+"："+(failed[i]?"豁免失败":"豁免成功")+"，"+damage+"雷鸣伤害，推离"+pushed+"尺。强制位移不消耗移动力、不触发借机、不追加碰撞伤害。");
        }
        if(player)yield return MaintainConcentration(playerDamage);
        dice="雷鸣波 · 结算完成";CheckBattleOutcome();rolling=false;
    }
}
