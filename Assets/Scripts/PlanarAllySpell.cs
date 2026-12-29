using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string AllyName="Planar Ally";
    // The choice of envoy and the terms are DM decisions, separate from control by Planar Binding.
    sealed class AllyOffer
    {
        public string Patron="",Requested="",Task="协助战斗",Payment="",Quantity="1";
        public int Template,TimeUnit,Language=2,Discount,Scene,HitCount,HitSides;
        public bool Accepted,Assist=true,Sign;
        public Vector2Int Cell;
        public int Count=>int.TryParse(Quantity,out int value)?value:0;
        public long Duration=>Count*(TimeUnit==0?10L:TimeUnit==1?600L:DayRounds);
        public long Fee=>Count*(TimeUnit==0?100L:TimeUnit==1?1000L:10000L)/(Discount==1?2:1);
        public string Price=>Payment.Trim()==""?Fee+"金币":Payment.Trim();
        public AllyOffer Copy()=>(AllyOffer)MemberwiseClone();
    }
    sealed class AllyContract
    {
        public AllyOffer Terms;
        public SummonedUnit Unit;
        public ISummonedSpiritRules Rules;
        public long Until,LastAttempt=-1;
        public bool Finished,Reported;
    }
    readonly Dictionary<int,AllyContract> alliesById=new Dictionary<int,AllyContract>();
    AllyOffer allyDraft=new AllyOffer();
    AllyContract AllyFor(SummonedUnit unit)=>unit!=null&&alliesById.TryGetValue(unit.Id,out var ally)&&
        ReferenceEquals(ally.Unit,unit)?ally:null;
    ISummonedSpiritRules SpiritRulesFor(SummonedUnit unit)=>(ISummonedSpiritRules)PhantomFor(unit)??AllyFor(unit)?.Rules??
        (unit==bestialSpirit.Unit?bestialSpirit.Rules:null);
    bool ContractAllowsOrder(SummonedUnit unit,SummonCommand command)
    {
        var ally=AllyFor(unit);
        if(ally==null)return true;
        if(ServiceEnded(unit.Id)||!ally.Terms.Assist&&command.Kind==SummonCommandKind.AssistCombat)return false;
        if(unit.Orders.Equals(command))return true;
        return HearsOrder(unit.Id,ally.Terms.Language);
    }
    void ClearPlanarAllies()
    {
        foreach(int id in alliesById.Keys)map.RemoveSummon(id);
        alliesById.Clear();allyDraft=new AllyOffer();
    }
    AllyOffer CaptureAlly()
    {
        var offer=allyDraft.Copy();
        offer.Scene=map.SceneOf(0);
        if(!VisionPoint(out offer.Cell))offer.Cell=new Vector2Int(-1,-1);
        var draft=SummonHitDiceDraft(AllyName);
        if(ValidHitDiceInput(draft.Count,draft.Face,out offer.HitCount))offer.HitSides=HitDicePool.Faces[draft.Face];
        return offer;
    }
    // Use fixed level-six profiles. Upcasting this spell does not upgrade the envoy.
    AllyContract CreateEnvoy(AllyOffer offer,int caster)
    {
        long dc=RouteSaveDc(caster);
        int hit=(int)(dc-8);
        var result=new AllyContract{Terms=offer};
        if(offer.Template<3){
            var model=offer.Template==2?SpiritProfile.Fiends[1]:SpiritProfile.Celestials[offer.Template];
            var stats=new SpiritProfile(model,6,hit,dc);
            result.Unit=stats.CreateUnit(nextSummonId);
            result.Rules=stats;
        }else{
            var stats=new ElementalSpiritRules((ElementalSpiritRules.Form)(offer.Template-3),6,hit);
            result.Unit=stats.CreateUnit(nextSummonId);
            result.Rules=stats;
        }
        return result;
    }
    string AllyError(AllyOffer offer,int caster,bool arriving=false)
    {
        if(!arriving&&minuteCast?.Name==AllyName)return "正在祈请异界盟友。";
        if(!map.Locked||map.IsContained(true)||offer.Scene!=map.Scene||map.SceneOf(0)!=offer.Scene)
            return "请在施法者所在位面的开放空间选择落点。";
        if(offer.Patron.Trim()=="")return "请写下施法者认识的异界存在。";
        if(offer.Template<0||offer.Template>=7||nextSummonId==int.MaxValue||offer.HitSides==0)return "使者资料或生命骰无效。";
        if(offer.Task.Trim()==""||offer.Count<1||offer.Duration>10L*DayRounds||offer.TimeUnit<0||offer.TimeUnit>2)
            return "请填写任务和正整数时长，最多10天。";
        if(worldRounds>long.MaxValue-offer.Duration-(arriving?0:100))return "世界时间超出范围。";
        var unit=CreateEnvoy(offer,caster).Unit;
        var p=offer.Cell;int n=unit.Spaces;
        if(!map.Inside(p,n)||BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>60||
            WallBetween(map.Player,map.PlayerSpaces,p,n))return "落点须在60尺内，施法路径须畅通。";
        if(map.PlaneLandingAllowed?.Invoke(p,n)==false)return "区域防护阻止异界使者抵达。";
        if(!map.CanAddSummon(unit,p))return "使者需要完整空位，且不能妨碍其他生物复原。";
        return "";
    }
    bool AllyUnderstands(AllyContract ally)
    {
        int id=ally.Unit.Id;
        var terms=ally.Terms;
        if(!terms.Sign&&(!CanSpeakPassword(0,map.Player,map.PlayerSpaces)||
            !CanSpeakPassword(id,new Vector2Int(ally.Unit.X,ally.Unit.Y),ally.Unit.Spaces)))return false;
        return UnderstandsSpeech(0,id,terms.Sign,terms.Language!=0,terms.Language==2)&&
            UnderstandsSpeech(id,0,terms.Sign,terms.Language!=0,terms.Language==2);
    }
    IEnumerator ReceiveEnvoy(AllyOffer offer,int caster)
    {
        string error=AllyError(offer,caster,true);
        if(error!=""){history.Insert(0,"异界誓盟未生效 · "+error);yield break;}
        var ally=CreateEnvoy(offer,caster);
        var unit=ally.Unit;
        ally.Until=worldRounds+offer.Duration;
        alliesById.Add(unit.Id,ally);
        if(!map.AddSummon(unit,offer.Cell)){
            alliesById.Remove(unit.Id);
            history.Insert(0,"异界誓盟 · 使者到达时落位失败。");yield break;
        }
        nextSummonId++;
        ActorHitDice(unit.Id)?.Configure(offer.HitCount,offer.HitSides);
        history.Insert(0,"异界誓盟 · "+offer.Patron+"派来"+unit.Name+" #"+unit.Id+
            (offer.Requested.Trim()==""?"。":"，原请求为「"+offer.Requested+"」。"));
        if(PendingTerrainCount>0)yield return DrainGreaseEntries();
        if(!unit.Alive){ReleaseEnvoy(ally);yield break;}
        bool understood=AllyUnderstands(ally);
        if(understood&&!offer.Sign)SpeakAloud(0);
        if(!understood||!offer.Accepted){
            history.Insert(0,understood?"使者未接受报酬与任务。":"双方无法沟通，未达成协议。");
            ally.Finished=ally.Reported=true;
            yield return ReturnEnvoy(ally);
            yield break;
        }
        unit.ReceiveVerbalOrders(offer.Assist?SummonCommand.AssistCombat:SummonCommand.Dodge,out _);
        history.Insert(0,"异界誓盟 · "+unit.Name+"接受「"+offer.Task+"」，约定报酬 "+offer.Price+
            "，服务至第"+ally.Until+"轮。");
        ObserveWaterBreathing();
    }
    void ReleaseEnvoy(AllyContract ally)
    {
        int id=ally.Unit.Id;
        if(!alliesById.Remove(id))return;
        history.Insert(0,"异界誓盟 · "+ally.Unit.Name+" #"+id+(ally.Unit.Alive?"已返回原位面。":"已倒下，协议终止。"));
        services.Remove(id);map.RemoveSummon(id);summonTurns.Reconcile();
    }
    IEnumerator ReturnEnvoy(AllyContract ally)
    {
        var unit=ally.Unit;
        int id=unit.Id;
        if(AllyFor(unit)!=ally)yield break;
        if(!unit.Alive||map.SceneOf(id)<0){ReleaseEnvoy(ally);yield break;}
        if(ally.LastAttempt==worldRounds||ActiveService(id)!=null)yield break;
        ally.LastAttempt=worldRounds;
        if(!ally.Reported){
            ally.Reported=true;
            history.Insert(0,"异界誓盟 · "+unit.Name+"「"+ally.Terms.Task+"」"+(ally.Finished?"已完成":"已到期")+
                (AllyUnderstands(ally)?"，使者向玩家报告。":"，无法向玩家报告。"));
        }
        ally.Finished=true;
        unit.ClearOrders();
        if(PlanarWard(id)||unit.Banished){yield break;}
        var blocked=new HashSet<int>();
        foreach(var wall in walls.ToArray()){
            if(!wall.Cage||wall.Scene!=map.SceneOf(id)||worldRounds>=wall.Expires||
                !wall.Encloses(new Vector2Int(unit.X,unit.Y),unit.Spaces))continue;
            yield return RollMappedAbilitySave(id,0,wall.Dc,blocked,"异界誓盟 · 离开力场监牢",5);
            if(blocked.Count!=0)yield break;
        }
        ReleaseEnvoy(ally);
    }
    IEnumerator RefreshPlanarAllies()
    {
        foreach(var ally in alliesById.Values.ToArray())
            if(!ally.Unit.Alive||ally.Finished||worldRounds>=ally.Until)yield return ReturnEnvoy(ally);
    }
    IEnumerator FinishAllyTask(AllyContract ally)
    {
        if(rolling||!PlayerTurnAllowed||summonTurns.Active||AllyFor(ally.Unit)!=ally||ally.Finished)yield break;
        rolling=true;panel="";ally.Finished=true;
        try{yield return ReturnEnvoy(ally);}
        finally{rolling=false;}
    }
}
