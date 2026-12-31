using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string WhisperSpell="Message",SendingSpell="Sending",MindLinkSpell="Telepathy",GroupLinkSpell="Rary’s Telepathic Bond";
    sealed class Correspondent
    {
        public int Id;
        public object Identity;
    }
    sealed class CommunicationPlan
    {
        public string Name,Text,Reply;
        public bool Block;
        public readonly List<Correspondent> Members=new List<Correspondent>();
    }
    sealed class MindChannel
    {
        public bool Pair;
        public int Slot;
        public long Until;
        public List<Correspondent> Members;
        public int From,To=1,Mode;
        public string Draft="";
    }
    readonly List<MindChannel> channels=new List<MindChannel>();
    readonly Dictionary<int,(object Identity,long Until)> sendingBlocks=new Dictionary<int,(object,long)>();
    readonly HashSet<int> bondGroup=new HashSet<int>{0};
    int contactTarget=-1;
    bool consentLink,metContact,blockSending;
    string messageText="",replyText="";

    IEnumerable<int> Correspondents()
    {
        yield return 0;
        if(ContactAlive(-1))yield return -1;
        if(ContactAlive(BattleMap.RescueId))yield return BattleMap.RescueId;
        foreach(var unit in map.Summons)if(ContactAlive(unit.Id))yield return unit.Id;
    }
    bool ContactAlive(int id)=>map.SceneOf(id)>=0&&map.BodyPresent(id)&&
        (id!=BattleMap.RescueId||map.RescuePosition.HasValue)&&LaughterAlive(id);
    bool SameContact(Correspondent who)=>ContactAlive(who.Id)&&ReferenceEquals(who.Identity,FriendsIdentity(who.Id));
    bool FamiliarContact(int actor)=>actor==0||actor==-1&&knownMonster||
        observations.Exists(t=>!t.Item&&t.Id==actor&&ReferenceEquals(t.Identity,FriendsIdentity(actor)));
    bool LocalContact(int actor,int range)
    {
        if(!map.SameScene(0,actor)||!map.SceneBody(actor,out var cell,out int n)||
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,cell,n)>range)return false;
        if(map.IsContained(true)&&actor!=0&&actor!=-1||actor==-1&&map.IsContained(false)&&!map.IsContained(true))return false;
        return actor==0||!WallAttackBlocked(0,actor,spell:true);
    }
    bool WhisperPath(int actor)
    {
        if(!map.SameScene(0,actor)||!map.SceneBody(actor,out var p,out int n)||
            BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>120)return false;
        if(!LocationKnown(0,actor)||silence.BlocksSound(map.Player.x+(map.PlayerSpaces-1)*.5,
            map.Player.y+(map.PlayerSpaces-1)*.5,p.x+(n-1)*.5,p.y+(n-1)*.5,worldRounds))return false;
        if(!WallBetween(map.Player,map.PlayerSpaces,p,n))return true;
        if(!FamiliarContact(actor))return false;
        // A thin stone panel may carry a familiar creature's whisper. Force barriers
        // still block spell paths. The board has no lead sheets or wooden walls.
        var a=P.Center(map.Player,map.PlayerSpaces);var b=P.Center(p,n);
        return !walls.Exists(w=>LiveWall(w)&&w.Cross(a,b)&&
            (w.Prism&&w.Layer<=5||w.Solid&&!w.Bars&&(w.Name!="Wall of Stone"||w.Half*10>=1)));
    }
    static int SendingWords(string text)
    {
        int count=0;
        bool word=false;
        foreach(char c in text){
            if(c>='\u3400'&&c<='\u9fff'){count++;word=false;}
            else if(char.IsLetterOrDigit(c)){if(!word)count++;word=true;}
            else if(c!='\''&&c!='’')word=false;
        }
        return count;
    }
    string CommunicationError(string name)
    {
        if(Discordant(0))return "徽记术的纷争使你无法传递消息。";
        if(name==GroupLinkSpell){
            if(bondGroup.Count<1||bondGroup.Count>8)return "请选择1至8名自愿且能用至少一种语言交流的生物。";
            foreach(int id in bondGroup)if(!ContactAlive(id)||!LocalContact(id,30)||ConcealedFromSensor(id))
                return "联结成员必须在30尺内、路径畅通且未受预言防护。";
            return worldRounds>long.MaxValue-600?"世界时间超出范围。":"";
        }
        if(contactTarget==0||!ContactAlive(contactTarget))return "请选择存活的其他生物。";
        if(name==MindLinkSpell){
            if(!map.SameScene(0,contactTarget))return "目标须与玩家同位面。";
            if(ConcealedFromSensor(contactTarget))return "目标受预言防护。";
            if(!consentLink||!FamiliarContact(contactTarget))return "需要自愿的熟悉目标。";
            return worldRounds>long.MaxValue-14400?"世界时间超出范围。":"";
        }
        if(string.IsNullOrWhiteSpace(messageText))return "请填写讯息。";
        if(name==WhisperSpell)return WhisperPath(contactTarget)?"":"目标须在120尺内且位置已知，不能被沉默或屏障阻断。";
        if(!metContact&&!FamiliarContact(contactTarget))return "请确认曾见过目标，或由见过目标的人向你描述过它。";
        if(ConcealedFromSensor(contactTarget))return "目标受预言防护。";
        if(SendingWords(messageText)>25||SendingWords(replyText)>25)return "短讯与回复各限25词。";
        return blockSending&&worldRounds>long.MaxValue-4800?"世界时间超出范围。":"";
    }
    CommunicationPlan CaptureCommunication(string name)
    {
        var plan=new CommunicationPlan{Name=name,Text=messageText.Trim(),Reply=replyText.Trim(),Block=blockSending};
        foreach(int actor in Correspondents())
            if(name==GroupLinkSpell?bondGroup.Contains(actor):actor==contactTarget||name==MindLinkSpell&&actor==0)
                plan.Members.Add(new Correspondent{Id=actor,Identity=FriendsIdentity(actor)});
        return plan;
    }
    bool SendingBlocked(int id)=>sendingBlocks.TryGetValue(id,out var block)&&block.Until>worldRounds&&
        ReferenceEquals(block.Identity,FriendsIdentity(id));
    IEnumerator CastCommunication(CommunicationPlan plan,int slot=0)
    {
        if(plan.Members.Count==0)yield break;
        if(plan.Name==GroupLinkSpell||plan.Name==MindLinkSpell){
            bool pair=plan.Name==MindLinkSpell;
            if(plan.Members.Exists(m=>!SameContact(m)||!map.SameScene(0,m.Id)))yield break;
            foreach(var channel in channels)
                if(channel.Pair==pair&&channel.Members.Count==plan.Members.Count&&channel.Members.TrueForAll(
                    old=>plan.Members.Exists(m=>m.Id==old.Id&&ReferenceEquals(m.Identity,old.Identity)))){
                    channel.Slot=System.Math.Max(pair?8:5,slot);channel.Until=worldRounds+(pair?14400:600);
                    history.Insert(0,"心灵联结持续时间已刷新。");yield break;
                }
            channels.Add(new MindChannel{Slot=System.Math.Max(pair?8:5,slot),Pair=pair,Members=plan.Members,Until=worldRounds+(pair?14400:600)});
            history.Insert(0,(pair?"心灵感应":"拉瑞心灵联结")+" · "+plan.Members.Count+"名成员，可在法术面板交流。");
            yield break;
        }
        var person=plan.Members[0];
        if(!SameContact(person))yield break;
        int actor=person.Id;
        string who=TransitActorName(actor);
        if(plan.Name==WhisperSpell){
            if(!WhisperPath(actor))yield break;
            PlayerVoiceWhileSubmerged("传讯耳语");
            if(ActorDeafened(actor)){history.Insert(0,"传讯术 · "+who+"失聪，未听见耳语。");yield break;}
            history.Insert(0,"传讯术 · 仅"+who+"听见「"+plan.Text+"」");
            if(plan.Reply!=""&&HidingObserverAwake(actor)){
                WhisperBreath(actor);
                history.Insert(0,ActorDeafened(0)?"玩家失聪，听不见耳语回复。":who+"私下回复「"+plan.Reply+"」");
            }
            yield break;
        }
        if(SendingBlocked(actor)){history.Insert(0,"短讯术 · "+who+"已屏蔽来讯，本次施法失败。");yield break;}
        if(!map.SameScene(0,actor)){
            int die=Random.Range(1,21);
            yield return PresentRoll(20,new[]{die},"跨位面短讯 · "+(die==1?"未送达":"送达"));
            if(die==1){history.Insert(0,"短讯术未能跨位面送达。");yield break;}
        }
        history.Insert(0,"短讯术 · "+who+"收到心灵讯息「"+plan.Text+"」");
        if(!HidingObserverAwake(actor))yield break;
        if(plan.Reply!="")history.Insert(0,who+"立即回复「"+plan.Reply+"」");
        if(plan.Block)sendingBlocks[actor]=(person.Identity,worldRounds+4800);
    }
    void WhisperBreath(int actor)
    {
        if(actor==BattleMap.RescueId){
            if(map.RescueAquatic.Submerged&&!RescueCanBreathe)
                rescueCarrier.Breathing.Observe(false,worldRounds,rescueCarrier.EffectiveAbility(2),true,BodyHoldBreathRounds(actor));
            return;
        }
        var unit=FindSummon(actor);
        var state=actor==-1?monsterBreathing:unit.Breathing;
        if((actor==-1?map.MonsterAquatic:unit.Aquatic).Submerged&&!state.CanBreathe)
            state.Observe(false,worldRounds,actor==-1?EffectiveMonsterAbility(2):SummonAbility(unit,2),true,BodyHoldBreathRounds(actor));
    }
    void RefreshChannels()
    {
        for(int i=channels.Count-1;i>=0;i--){
            var link=channels[i];
            if(link.Until<=worldRounds||link.Pair&&(link.Members.Exists(m=>!SameContact(m))||
                !map.SameScene(link.Members[0].Id,link.Members[1].Id))){
                channels.RemoveAt(i);continue;
            }
            if(!link.Pair&&link.Members.RemoveAll(m=>!SameContact(m))>0){
                if(link.Members.Count==0)channels.RemoveAt(i);
                link.From=0;link.To=1;link.Draft="";
            }
        }
    }
    bool CanTransmit(MindChannel link)
    {
        if(!channels.Contains(link)||link.Until<=worldRounds||link.From==link.To||
            link.From<0||link.To<0||link.From>=link.Members.Count||link.To>=link.Members.Count||
            string.IsNullOrWhiteSpace(link.Draft))return false;
        var a=link.Members[link.From];var b=link.Members[link.To];
        if(Discordant(a.Id)||Discordant(b.Id))return false;
        return SameContact(a)&&SameContact(b)&&map.SameScene(a.Id,b.Id)&&HidingObserverAwake(a.Id);
    }
    void Transmit(MindChannel link)
    {
        if(!CanTransmit(link))return;
        string from=TransitActorName(link.Members[link.From].Id),to=TransitActorName(link.Members[link.To].Id);
        history.Insert(0,from+" → "+to+" · "+mentalModes[link.Pair?link.Mode:0]+"「"+link.Draft.Trim()+"」");
        link.Draft="";
    }
    void ResetCommunication()
    {
        channels.Clear();sendingBlocks.Clear();bondGroup.Clear();bondGroup.Add(0);
        contactTarget=-1;consentLink=metContact=blockSending=false;messageText=replyText="";
    }
}
