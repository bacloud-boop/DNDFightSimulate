using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Creation=AnimateDeadControl.Creation;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const int StenchKind=107,RotKind=108;
    readonly Dictionary<(int,int),long> stenchImmune=new Dictionary<(int,int),long>();
    readonly Dictionary<(int,int),long> glareImmune=new Dictionary<(int,int),long>();
    readonly Dictionary<int,(object body,long next)> mummyRot=new Dictionary<int,(object,long)>();
    readonly Dictionary<int,(int wight,long time,object body)> risingZombies=new Dictionary<int,(int,long,object)>();
    void ClearRaisedEffects()
    {
        stenchImmune.Clear();glareImmune.Clear();mummyRot.Clear();risingZombies.Clear();
        combat.RotCursed=p=>MummyCursed(p?0:-1);
    }
    bool WightSunPenalty(int id)=>undeadControl.Find(id)?.Kind==Creation.Wight&&CurrentBeastBody(id)==null&&SunOn(id);
    bool MummyCursed(int id)=>mummyRot.TryGetValue(id,out var curse)&&ReferenceEquals(curse.body,FriendsIdentity(id));
    bool IsWightBow(UndeadFollower f)=>f.Equipped==null&&f.Rules?.Kind==Creation.Wight&&f.Strike==1;
    int RaisedStrikeBonus(UndeadFollower f)=>f.Rules.Kind==Creation.Ghoul||f.Rules.Kind==Creation.Wight?2:3;
    int RaisedStrikeType(UndeadFollower f,bool claw,bool bow)=>f.Rules.Kind==Creation.Mummy?0:
        f.Rules.Kind==Creation.Wight?(bow?1:2):claw?2:1;
    string RaisedStrikeName(UndeadFollower f,bool claw,bool bow)=>f.Rules.Kind==Creation.Mummy?"腐烂之拳":
        f.Rules.Kind==Creation.Wight?(bow?"死灵弓":"死灵剑"):claw?"爪击":"啃咬";
    void DrawRaisedActions(UndeadFollower f)
    {
        var u=f.Unit;var kind=f.Rules.Kind;
        if(kind==Creation.None)return;
        if(f.Equipped!=null){GUILayout.Label("先收起手持武器即可使用固有攻击。",small);return;}
        bool old=GUI.enabled;
        GUI.enabled=old&&u.TurnActive&&!summonActing&&!u.ConditionIncapacitated;
        if(kind==Creation.Ghast||kind==Creation.Ghoul)
            f.Strike=GUILayout.SelectionGrid(f.Strike,new[]{"啃咬","爪击 · 麻痹"},2,button);
        if(kind==Creation.Wight){
            f.Strike=GUILayout.SelectionGrid(f.Strike,new[]{"死灵剑","死灵弓 · 150/600尺"},2,button);
            GUI.enabled&=f.LastDrain!=terrainTurn;
            if(GUILayout.Button("吸取生命 · 替代一次攻击",button))StartCoroutine(RaisedSpecial(f,summonTarget,false));
        }
        if(kind==Creation.Mummy){
            GUI.enabled&=u.CanUseMultiattackExtra;
            if(GUILayout.Button("恐怖凝视 · 60尺",button))StartCoroutine(RaisedSpecial(f,summonTarget,true));
        }
        GUI.enabled=old;
    }
    IEnumerator RollRaisedStrike(UndeadFollower f,bool claw,bool bow,bool critical,long[] packet)
    {
        var k=f.Rules.Kind;int mult=critical?2:1;
        int faces=k==Creation.Mummy?10:k==Creation.Ghoul?(claw?4:6):claw&&!bow?6:8;
        int diceCount=k==Creation.Ghast&&claw?2:1;
        var rolls=new int[mult*diceCount];
        for(int i=0;i<rolls.Length;i++)rolls[i]=Random.Range(1,faces+1);
        int type=RaisedStrikeType(f,claw,bow);
        packet[type]=rolls.Sum()+RaisedStrikeBonus(f);
        yield return PresentRoll(faces,rolls,DamageTypes.Names[type]+" · "+packet[type]);
        if(claw&&!bow)yield break;
        int extra=k==Creation.Ghast?2:k==Creation.Mummy?3:1;
        faces=k==Creation.Ghoul||k==Creation.Mummy?6:8;
        rolls=new int[extra*mult];
        for(int i=0;i<rolls.Length;i++)rolls[i]=Random.Range(1,faces+1);
        packet[8]=rolls.Sum();
        yield return PresentRoll(faces,rolls,"死灵 · "+packet[8]);
    }
    IEnumerator RaisedHit(UndeadFollower f,int id,bool claw)
    {
        if(f.Rules.Kind==Creation.Mummy){
            if(PowerWordTargetHp(id)==0){
                if(id==0||id==-1||id==BattleMap.RescueId)DustBody(id,new List<EquipmentObjectRecord>());
                yield break;
            }
            if(!MummyCursed(id))mummyRot[id]=(FriendsIdentity(id),worldRounds+14400);
            combat.SpiritHealingBlocked=SpiritHealingBlocked;
            if(FindSummon(id) is SummonedUnit victim)victim.SpiritHealingBlocked=SpiritHealingBlocked;
            history.Insert(0,TransitActorName(id)+"感染木乃伊腐病，无法恢复HP。");yield break;
        }
        if(!claw||!LaughterAlive(id)||MagicalType(id)==13||
            f.Rules.Kind==Creation.Ghoul&&(id==0||id==-1||id==BattleMap.RescueId)&&ActorSpecies(id).Kind==Species2024.Elf)yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,f.Unit.Id,10,failed,"爪击 · 麻痹",2,magical:false);
        if(failed.Contains(id)&&!MovementFreedom(id))turnConditions.Add(id,id,2,worldRounds,terrainActor==id);
    }
    void QueueStench(int id)
    {
        if(!LaughterAlive(id)||ResistsPoison(id)||!map.SceneBody(id,out var pos,out int n))return;
        foreach(var f in undeadFollowers.Values){
            var u=f.Unit;
            if(!u.Alive||u.Id==id||f.Rules.Kind!=Creation.Ghast||CurrentBeastBody(u.Id)!=null||!map.SameScene(id,u.Id)||
                stenchImmune.TryGetValue((u.Id,id),out long until)&&until>worldRounds)continue;
            var origin=new Vector2Int(u.X,u.Y);
            if(BattleMap.BodyDistance(pos,n,origin,u.Spaces)<=5&&!WallBetween(pos,n,origin,u.Spaces))
                startStatuses.Add(new StartStatus{Actor=id,Kind=StenchKind,Revision=u.Id});
        }
    }
    IEnumerator SaveStench(int id,int source)
    {
        if(FindSummon(source)==null||!LaughterAlive(id))yield break;
        var failed=new HashSet<int>();
        yield return RollMappedAbilitySave(id,source,10,failed,"妖鬼恶臭",2,avoidsPoisoned:true,magical:false);
        if(failed.Contains(id))turnConditions.AddUntilStart(id,id,3,worldRounds);
        else stenchImmune[(source,id)]=worldRounds+14400;
    }
    IEnumerator RaisedSpecial(UndeadFollower f,int id,bool glare)
    {
        var u=f.Unit;
        if(summonActing||!u.TurnActive||!u.ControllerReady||id==u.Id||!map.SameScene(u.Id,id)||!LaughterAlive(id)||
            CharmBlocksHarm(u.Id,id)||!map.SceneBody(id,out var at,out int n))yield break;
        var pos=new Vector2Int(u.X,u.Y);
        if(WallBetween(pos,u.Spaces,at,n)||BattleMap.BodyDistance(pos,u.Spaces,at,n)>(glare?60:5))yield break;
        if(glare){
            if(!SpiritSees(u,id,at,n)||glareImmune.TryGetValue((u.Id,id),out var until)&&until>worldRounds||!u.UseMultiattackExtra())yield break;
        }else{
            if(f.LastDrain==terrainTurn||!u.Attack())yield break;
            f.LastDrain=terrainTurn;
        }
        summonActing=true;
        try{
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(id,u.Id,glare?11:13,failed,glare?"恐怖凝视":"吸取生命",glare?3:2,avoidsFrightened:glare);
            if(glare){
                if(!failed.Contains(id))glareImmune[(u.Id,id)]=worldRounds+14400;
                else if(!FearConditionImmune(id)&&turnConditions.Add(u.Id,id,TurnBoundConditions.GhostFear,worldRounds))ghostFears[id]=u.Id;
                yield break;
            }
            if(!failed.Contains(id))yield break;
            int die=Random.Range(1,9);yield return PresentRoll(8,new[]{die},"吸取生命 · "+(die+2));
            bool humanoid=RealType(id)==9;
            int dealt=ApplyMappedAreaDamage(id,u.Id,die+2,8,"吸取生命",spellDamage:false);
            LowerRaisedMax(id,dealt);
            if(id==0)yield return MaintainConcentration(dealt);
            CheckBattleOutcome();
            if(humanoid&&!LaughterAlive(id))risingZombies[id]=(u.Id,worldRounds+14400,FriendsIdentity(id));
        }finally{summonActing=false;}
    }
    void LowerRaisedMax(int id,int amount)
    {
        if(id==0||id==-1){
            bool self=id==0;
            if(combat.MaxHpProtected?.Invoke(self)==true)return;
            if(amount>=(self?combat.PlayerMaxHp:combat.MaxHp)){if(self)combat.KillPlayer();else combat.KillMonster();}
            combat.ReduceMaxHp(self,amount);
        }else if(FindSummon(id) is SummonedUnit u)u.DrainMaximum(amount);
    }
    void RefreshRaisedEffects()
    {
        foreach(var pair in mummyRot.ToArray()){
            int id=pair.Key;
            if(!MummyCursed(id)){mummyRot.Remove(id);continue;}
            if(worldRounds>=pair.Value.next&&!startStatuses.Exists(e=>e.Kind==RotKind&&e.Actor==id))
                startStatuses.Add(new StartStatus{Actor=id,Kind=RotKind});
        }
        foreach(var pair in risingZombies.ToArray()){
            int id=pair.Key,wight=pair.Value.wight;
            if(LaughterAlive(id)||!map.BodyPresent(id)||!ReferenceEquals(FriendsIdentity(id),pair.Value.body)||
                FindSummon(wight)==null){risingZombies.Remove(id);continue;}
            if(worldRounds<pair.Value.time)continue;
            risingZombies.Remove(id);
            if(undeadFollowers.Keys.Count(key=>undeadControl.Find(key)?.Parent==wight&&FindSummon(key)!=null)>=12)continue;
            CreateAnimatedFollower(id,false,3,false,wight:wight);
        }
    }
    IEnumerator ResolveRot(int id)
    {
        while(MummyCursed(id)&&worldRounds>=mummyRot[id].next){
            var old=mummyRot[id];
            mummyRot[id]=(old.body,old.next+14400);
            int[] rolls={Random.Range(1,7),Random.Range(1,7),Random.Range(1,7)};
            yield return PresentRoll(6,rolls,"木乃伊腐病 · HP上限降低"+rolls.Sum());
            LowerRaisedMax(id,rolls.Sum());
            CheckBattleOutcome();
        }
    }
}
