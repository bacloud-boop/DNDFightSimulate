using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    // Bounded snapshots for isolated direct attacks. Never roll back independent turns or resource payments.
    sealed class AttackSnapshot
    {
        public long Time,Bonus;
        public int PlayerRound,Before,After,Armor,Hit,Fixed,Type,Sides,Count,Scale;
        public int[] Rolls;
        public bool VictimPlayer,Critical,AutoCritical;
        public string Label;
        public bool Hits(int face)=>face==20||face!=1&&face+Bonus>=Armor;
        public int Damage(int face,int[] rolls)
        {
            if(!Hits(face))return 0;
            long sum=Fixed;foreach(int n in rolls)sum+=n;
            sum=Math.Max(0L,sum);
            // Resolve the original resistance or vulnerability, even if it has since expired.
            return (int)Math.Min(int.MaxValue,Scale==0?0:Scale==1?sum/2:Scale==2?sum:Scale==3?sum/2*2:sum*2);
        }
    }
    readonly List<AttackSnapshot> wishRolls=new List<AttackSnapshot>();
    AttackSnapshot selectedReplay;
    int redoIndex=-1,redoMode;
    bool wishPrompt;
    int wishDecision;
    string wishPromptText;
    void CaptureAttack(bool player,string title,int hit,long total,int armor,int before,int dealt,int[] rolls,int count,int sides,
        int flat,int type,bool critical,bool autoCritical)
    {
        int after=player?combat.PlayerHp:combat.Hp;
        if(count<0||count>32||count>0&&sides<2||type<0||type>=13||before<=0||after<=0||before-after!=dealt||
            (player?combat.PlayerTemporaryHp:combat.MonsterTemporaryHp)>0||player&&IsConcentrating||
            !player&&classes[0]>=13||rolls.Length>0&&rolls.Length!=count*(critical?2:1))return;
        var probe=new long[13];probe[type]=3;
        long sample=combat.ResolveTypedPacket(player,probe)[type];
        var entry=new AttackSnapshot{Time=worldRounds,PlayerRound=combat.PlayerRound,VictimPlayer=player,Label=title,
            Before=before,After=after,Armor=armor,Hit=hit,Bonus=total-hit,Fixed=flat,Type=type,Sides=sides,
            Rolls=(int[])rolls.Clone(),Count=count,Critical=critical,AutoCritical=autoCritical,
            Scale=sample==0?0:sample==1?1:sample==2?3:sample==3?2:4};
        if(entry.Hits(hit)&&count>0&&rolls.Length==0||entry.Damage(hit,rolls)!=dealt)return;
        wishRolls.RemoveAll(r=>r.VictimPlayer==player||worldRounds-r.Time>1);
        wishRolls.Add(entry);
    }
    void CaptureMonsterAttack(int hit,long total,int armor,int before,int dealt,MonsterDamage packet,List<int[]> rolls,bool critical)
    {
        if(packet.ExtraCount>0)return;
        int index=-1;
        for(int i=0;i<5;i++)if(packet.Counts[i]>0){if(index>=0)return;index=i;}
        int type=index>=0?packet.Types[index]:packet.Types[5];
        if(packet.Bonus!=0&&packet.Types[5]!=type)return;
        CaptureAttack(true,"木桩攻击",hit,total,armor,before,dealt,rolls.Count==0?Array.Empty<int>():rolls[0],
            index<0?0:packet.Counts[index],index<0?0:MonsterDamage.Sides[index],packet.Bonus,type,critical,false);
    }
    bool Replayable(AttackSnapshot r)
    {
        if(r==null||!wishRolls.Contains(r)||worldRounds<r.Time||worldRounds-r.Time>1||combat.PlayerRound-r.PlayerRound>1)return false;
        return r.VictimPlayer?combat.PlayerHp==r.After&&combat.PlayerTemporaryHp==0&&!combat.PlayerDead:combat.Hp==r.After&&combat.MonsterTemporaryHp==0;
    }
    string WishReplayError()=>Replayable(selectedReplay)&&redoIndex>=-1&&redoIndex<selectedReplay.Rolls.Length?"":"请选择上一轮内可重演的独立攻击检定或伤害骰。";
    void DrawWishReplay()
    {
        GUILayout.Label("显示双方最近一次能安全重演的普通攻击。选择一颗骰子，其他骰值不变。",small);
        foreach(var r in wishRolls)if(Replayable(r)){
            GUILayout.Label(r.Label+" · HP "+r.Before+" → "+r.After,small);
            if(GUILayout.Button((selectedReplay==r&&redoIndex<0?"✓ ":"")+"命中 d20 = "+r.Hit,button)){selectedReplay=r;redoIndex=-1;}
            for(int i=0;i<r.Rolls.Length;i++)
                if(GUILayout.Button((selectedReplay==r&&redoIndex==i?"✓ ":"")+"伤害 d"+r.Sides+" = "+r.Rolls[i],button)){selectedReplay=r;redoIndex=i;}
        }
        redoMode=GUILayout.SelectionGrid(redoMode,new[]{"普通","优势","劣势"},3,button);
    }
    void DrawWishDecision()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.93f));Surface(new Rect(460,245,680,390),paperTexture);
        GUI.Label(new Rect(495,282,610,55),"祈愿术 · 重掷",heading);
        GUI.Label(new Rect(495,354,610,105),wishPromptText,label);
        if(GUI.Button(new Rect(495,526,280,60),"保留原骰",button))wishDecision=1;
        if(GUI.Button(new Rect(821,526,280,60),"采用新骰",button))wishDecision=2;
    }
    IEnumerator ReplayWish()
    {
        var r=selectedReplay;if(WishReplayError()!="")yield break;
        int sides=redoIndex<0?20:r.Sides,original=redoIndex<0?r.Hit:r.Rolls[redoIndex];
        int a=UnityEngine.Random.Range(1,sides+1),b=redoMode==0?a:UnityEngine.Random.Range(1,sides+1);
        int value=redoMode==1?Math.Max(a,b):Math.Min(a,b);
        yield return PresentRoll(sides,redoMode==0?new[]{a}:new[]{a,b},"祈愿术 · 原骰 "+original+"，新骰 "+value);
        wishPromptText=r.Label+" · d"+sides+"\n原骰 "+original+"，新骰 "+value+"。只重算相关伤害。";
        wishDecision=0;wishPrompt=true;
        try{while(wishDecision==0)yield return null;}finally{wishPrompt=false;}
        if(wishDecision==2&&Replayable(r)){
            int face=redoIndex<0?value:r.Hit;
            int[] rolls=(int[])r.Rolls.Clone();
            if(redoIndex>=0)rolls[redoIndex]=value;
            int need=r.Hits(face)?r.Count*(face==20||r.AutoCritical?2:1):0;
            int old=rolls.Length;
            Array.Resize(ref rolls,need);
            if(need>old){
                var extra=new int[need-old];
                for(int i=old;i<need;i++)extra[i-old]=rolls[i]=UnityEngine.Random.Range(1,r.Sides+1);
                yield return PresentRoll(r.Sides,extra,"重演产生的新增伤害骰");
            }
            int damage=r.Damage(face,rolls);
            if(combat.ReplayAttackHp(r.VictimPlayer,r.Before,r.After,damage)){
                history.Insert(0,"祈愿术重演 · "+r.Label+"，命中骰 "+face+"，新伤害 "+damage+"。");
                CheckBattleOutcome();
            }
        }else history.Insert(0,"祈愿术 · 保留原骰及结算。");
        wishRolls.Remove(r);selectedReplay=null;
    }
}
