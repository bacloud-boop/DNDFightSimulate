using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    // Bounded snapshots for isolated direct attacks. Never roll back independent turns or resource payments.
    // A group preserves its own critical dice. Changing a critical hit into an
    // ordinary hit must remove the extra dice from EACH group, not from the end.
    readonly struct ReplayGroup
    {
        public readonly int Count,Sides,Type;
        public ReplayGroup(int count,int sides,int type){Count=count;Sides=sides;Type=type;}
    }
    sealed class AttackSnapshot
    {
        public long Time,Bonus;
        public int PlayerRound,Before,After,Armor,Hit,Fixed,FlatType,Threshold;
        public int[] Rolls;
        public long[] Scale;
        public ReplayGroup[] Groups;
        public bool VictimPlayer,Critical,AutoCritical;
        public string Label;
        public bool Hits(int face)=>face>=Threshold||face!=1&&face+Bonus>=Armor;
        public int Factor(int face)=>!Hits(face)?0:face>=Threshold||AutoCritical?2:1;
        public ReplayGroup Die(int index)
        {
            foreach(var group in Groups){
                index-=group.Count*Factor(Hit);
                if(index<0)return group;
            }
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        public int Damage(int face,int[] rolls)
        {
            if(!Hits(face))return 0;
            var values=new long[Scale.Length];values[FlatType]=Fixed;
            int pos=0;
            foreach(var group in Groups)
                for(int i=0;i<group.Count*Factor(face);i++)values[group.Type]+=rolls[pos++];
            long damage=0;
            for(int i=0;i<values.Length;i++){
                long n=Math.Max(0L,values[i]);
                // Response to 3 damage distinguishes immune, resistant, both, normal and vulnerable.
                damage+=Scale[i]==0?0:Scale[i]==1?n/2:Scale[i]==2?n/2*2:Scale[i]==3?n:n*2;
            }
            return (int)Math.Min(int.MaxValue,damage);
        }
    }
    readonly List<AttackSnapshot> wishRolls=new List<AttackSnapshot>();
    AttackSnapshot selectedReplay;
    int redoIndex=-1,redoMode;
    bool wishPrompt;
    int wishDecision;
    string wishPromptText;
    void CaptureWeaponAttack(Weapon weapon,int hit,long total,int armor,int before,int dealt,int flat,
        bool critical=false,int[] weaponDice=null,int[] favor=null,int[] marked=null,int[] slayer=null,int? weaponType=null)
    {
        if(RayWeakened(true)||sizeChange.Applies(true)||CrusaderMantleBenefits(0)||MinorCanHit(-1)||
            weapon.IsMelee&&MoonlightActive||combat.MonsterHelpless)return;
        int type=weaponType??DamageTypes.Index(weapon.DamageType);
        var groups=new List<ReplayGroup>();var rolls=new List<int>();
        if(weapon.DiceCount>0)groups.Add(new ReplayGroup(weapon.DiceCount,weapon.DiceSides,type));
        if(weaponDice!=null)rolls.AddRange(weaponDice);
        // Misses still need the eligible on-hit dice in case the D20 becomes a hit.
        if(favor!=null||weaponDice==null&&timedBuffs.DivineActive(worldRounds)){
            groups.Add(new ReplayGroup(1,4,DamageTypes.Index("光耀")));
            if(favor!=null)rolls.AddRange(favor);
        }
        if(marked!=null||weaponDice==null&&mark.Applies(false)){
            groups.Add(new ReplayGroup(1,6,mark.DamageType));
            if(marked!=null)rolls.AddRange(marked);
        }
        if(slayer!=null||weaponDice==null&&SlayerReady){
            groups.Add(new ReplayGroup(1,8,type));
            if(slayer!=null)rolls.AddRange(slayer);
        }
        RecordAttack(false,weapon.Name,hit,total,armor,before,dealt,rolls.ToArray(),groups.ToArray(),flat,type,critical,false);
    }
    void RecordAttack(bool player,string title,int hit,long total,int armor,int before,int dealt,int[] rolls,ReplayGroup[] groups,
        int flat,int type,bool critical,bool autoCritical)
    {
        int after=player?combat.PlayerHp:combat.Hp;
        if(rolls==null||type<0||type>=13||before<=0||after<=0||before-after!=dealt||
            (player?combat.PlayerTemporaryHp:combat.MonsterTemporaryHp)>0||player&&IsConcentrating||
            !player&&classes[0]>=13)return;
        var probe=new long[13];probe[type]=3;
        int count=0;
        foreach(var group in groups){
            if(group.Count<1||group.Count>32-count||group.Sides<2||group.Type<0||group.Type>=probe.Length)return;
            count+=group.Count;probe[group.Type]=3;
        }
        var entry=new AttackSnapshot{Time=worldRounds,PlayerRound=combat.PlayerRound,VictimPlayer=player,Label=title,Threshold=player?20:CriticalThreshold,
            Before=before,After=after,Armor=armor,Hit=hit,Bonus=total-hit,Fixed=flat,FlatType=type,Groups=groups,
            Rolls=(int[])rolls.Clone(),Critical=critical,AutoCritical=autoCritical,Scale=combat.ResolveTypedPacket(player,probe)};
        if((entry.Factor(hit)==2)!=critical||entry.Factor(hit)*count!=rolls.Length||entry.Damage(hit,rolls)!=dealt)return;
        wishRolls.RemoveAll(r=>worldRounds-r.Time>1||combat.PlayerRound-r.PlayerRound>1);
        var previous=wishRolls.FindLast(r=>r.VictimPlayer==player);
        if(previous!=null&&previous.After!=before)wishRolls.RemoveAll(r=>r.VictimPlayer==player);
        wishRolls.Add(entry);
    }
    void CaptureMonsterAttack(int hit,long total,int armor,int before,int dealt,MonsterDamage packet,bool critical,bool miss=false)
    {
        var groups=new List<ReplayGroup>();
        for(int i=0;i<MonsterDamage.Sides.Length;i++)
            if(packet.Counts[i]>0)groups.Add(new ReplayGroup(packet.Counts[i],MonsterDamage.Sides[i],packet.Types[i]));
        if(packet.ExtraCount>0)groups.Add(new ReplayGroup(packet.ExtraCount,packet.ExtraSides,packet.ExtraType));
        RecordAttack(true,"木桩攻击",hit,total,armor,before,dealt,miss?Array.Empty<int>():packet.LastRolls,groups.ToArray(),
            packet.Bonus,packet.Types[5],critical,false);
    }
    bool Replayable(AttackSnapshot r)
    {
        if(r==null||!wishRolls.Contains(r)||worldRounds<r.Time||worldRounds-r.Time>1||combat.PlayerRound-r.PlayerRound>1)return false;
        var last=wishRolls.FindLast(x=>x.VictimPlayer==r.VictimPlayer);
        return r.VictimPlayer?combat.PlayerHp==last.After&&combat.PlayerTemporaryHp==0&&!combat.PlayerDead&&r.Before<=combat.PlayerMaxHp:
            combat.Hp==last.After&&combat.MonsterTemporaryHp==0&&r.Before<=combat.MaxHp;
    }
    string WishReplayError()=>Replayable(selectedReplay)&&redoIndex>=-1&&redoIndex<selectedReplay.Rolls.Length?"":"请选择上一轮内可重演的独立攻击检定或伤害骰。";
    void DrawWishReplay()
    {
        GUILayout.Label("显示上一轮内可重演的普通攻击。选择一颗骰子，其他骰值不变。",small);
        foreach(var r in wishRolls)if(Replayable(r)){
            GUILayout.Label(r.Label+" · 第"+r.PlayerRound+"回合 · HP "+r.Before+" → "+r.After,small);
            if(GUILayout.Button((selectedReplay==r&&redoIndex<0?"✓ ":"")+"命中 d20 = "+r.Hit,button)){selectedReplay=r;redoIndex=-1;}
            for(int i=0;i<r.Rolls.Length;i++)
                if(GUILayout.Button((selectedReplay==r&&redoIndex==i?"✓ ":"")+DamageTypes.Names[r.Die(i).Type]+" d"+r.Die(i).Sides+" = "+r.Rolls[i],button)){selectedReplay=r;redoIndex=i;}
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
        int sides=redoIndex<0?20:r.Die(redoIndex).Sides,original=redoIndex<0?r.Hit:r.Rolls[redoIndex];
        int a=UnityEngine.Random.Range(1,sides+1),b=redoMode==0?a:UnityEngine.Random.Range(1,sides+1);
        int value=redoMode==1?Math.Max(a,b):Math.Min(a,b);
        yield return PresentRoll(sides,redoMode==0?new[]{a}:new[]{a,b},"祈愿术 · 原骰 "+original+"，新骰 "+value);
        wishPromptText=r.Label+" · d"+sides+"\n原骰 "+original+"，新骰 "+value+"。只重算相关伤害。";
        wishDecision=0;wishPrompt=true;
        try{while(wishDecision==0)yield return null;}finally{wishPrompt=false;}
        if(wishDecision==2&&Replayable(r)){
            int face=redoIndex<0?value:r.Hit;
            // Rebuild in the original roll order. Critical dice remain adjacent to their group.
            var rolls=new List<int>();
            int offset=0;
            foreach(var group in r.Groups){
                int old=group.Count*r.Factor(r.Hit),need=group.Count*r.Factor(face);
                for(int i=0;i<Math.Min(old,need);i++)
                    rolls.Add(offset+i==redoIndex?value:r.Rolls[offset+i]);
                offset+=old;
                if(need<=old)continue;
                var extra=new int[need-old];
                for(int i=0;i<extra.Length;i++)extra[i]=UnityEngine.Random.Range(1,group.Sides+1);
                rolls.AddRange(extra);
                yield return PresentRoll(group.Sides,extra,"重演新增的"+DamageTypes.Names[group.Type]+"伤害骰");
            }
            int damage=r.Damage(face,rolls.ToArray());
            var last=wishRolls.FindLast(x=>x.VictimPlayer==r.VictimPlayer);
            if(Replayable(r)){
                int later=r.After-last.After;
                if(combat.ReplayAttackHp(r.VictimPlayer,r.Before,last.After,(int)Math.Min(int.MaxValue,(long)damage+later))){
                    history.Insert(0,"祈愿术重演 · "+r.Label+"，命中骰 "+face+"，新伤害 "+damage+"，保留后续伤害 "+later+"。");
                    wishRolls.RemoveAll(x=>x.VictimPlayer==r.VictimPlayer);
                    CheckBattleOutcome();
                }
            }
        }else history.Insert(0,"祈愿术 · 保留原骰及结算。");
        selectedReplay=null;
    }
}
