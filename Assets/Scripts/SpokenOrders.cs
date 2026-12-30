using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string GeasName="Geas",SingleSuggestion="Suggestion",MassSuggestion="Mass Suggestion";
    const string GeasTitle="指使术",SuggestionTitle="暗示术";
    const long OrderDay=14400L;
    static readonly string[] orderLanguages={"不懂语言","其他语言","共同语言"};

    sealed class SpokenOrder
    {
        public int Actor;
        public object Identity;
        public string Text;
        public CharmEffects.Entry Charm;
        public long Dc;
    }
    sealed class OrderRequest
    {
        public string Text;
        public bool Fatal;
        public readonly List<int> Actors=new List<int>();
        public readonly Dictionary<int,int> Languages=new Dictionary<int,int>();
    }
    readonly List<SpokenOrder> spokenOrders=new List<SpokenOrder>();
    readonly Dictionary<int,int> orderLanguage=new Dictionary<int,int>();
    readonly HashSet<int> massListeners=new HashSet<int>();
    int orderListener=-1;
    string orderText="";
    bool orderAchievable,orderFatal;

    static bool IsOrder(string name)=>name==GeasName||name==SingleSuggestion||name==MassSuggestion;
    static long OrderDuration(string name,int slot,long now)
    {
        if(name==SingleSuggestion)return 4800;
        if(name==GeasName)return slot==9?long.MaxValue-now:OrderDay*(slot>=7?365:30);
        return OrderDay*(slot==9?366:slot==8?30:slot==7?10:1);
    }
    bool CanAddress(string name,int id)
    {
        if(!SanctuaryLegal(0,id,name==SingleSuggestion?30:60,sight:true,includeRescue:true,harmful:name==GeasName)
            ||WallAttackBlocked(0,id,spell:true))return false;
        // Starting concentration would dismiss these creatures before the order can resolve.
        return name==MassSuggestion||!(bestialSpirit.Active&&bestialSpirit.Unit.Id==id)&&
            !(id>0&&Animated(FindSummon(id))!=null);
    }
    int ListenerLanguage(int id)=>orderLanguage.TryGetValue(id,out int value)?value:2;
    bool HearsOrder(int id,int language)=>id==0?!ActorDeafened(0):
        UnderstandsSpeech(0,id,false,language!=0,language==2);
    OrderRequest CaptureOrder(string name)
    {
        var request=new OrderRequest{Text=orderText.Trim(),Fatal=name==GeasName&&orderFatal};
        if(name==MassSuggestion)request.Actors.AddRange(massListeners);
        else request.Actors.Add(orderListener);
        foreach(int actor in request.Actors)request.Languages[actor]=ListenerLanguage(actor);
        return request;
    }
    string OrderError(string name,int slot)
    {
        bool geas=name==GeasName;
        if(geas&&minuteCast?.Name==GeasName)return "指使术施法中，请继续或取消。";
        var request=CaptureOrder(name);
        if(request.Actors.Count<1||request.Actors.Count>12)return "请选择1至12名目标。";
        if(request.Text=="")return "请填写口头指令。";
        if(!geas&&(SendingWords(request.Text)>25||!orderAchievable))return "暗示限25词，并须确认可行且无明显伤害。";
        foreach(int id in request.Actors){
            if(!CanAddress(name,id))return "请选择射程内可见且施法路径畅通的生物。";
            if(!geas&&!HearsOrder(id,request.Languages[id]))return TransitActorName(id)+"无法听懂暗示。";
        }
        if(worldRounds>long.MaxValue-11)return "世界时间超出范围。";
        long start=worldRounds+(geas?10:0);
        return charms.CanAdd(start,request.Actors.Count,OrderDuration(name,slot,start))?"":"世界时间或魅惑记录超出范围。";
    }
    void DrawOrder(string name)
    {
        bool mass=name==MassSuggestion,geas=name==GeasName;
        if(mass)GUILayout.Label("共同暗示 · 已选"+massListeners.Count+"/12",small);
        foreach(int id in BreathActors()){
            bool chosen=mass?massListeners.Contains(id):id==orderListener;
            bool old=GUI.enabled;
            GUI.enabled=old&&(chosen||CanAddress(name,id)&&(!mass||massListeners.Count<12));
            if(GUILayout.Button((chosen?"✓ ":"")+TransitActorName(id),button)){
                if(!mass)orderListener=id;
                else if(chosen)massListeners.Remove(id);else massListeners.Add(id);
            }
            GUI.enabled=old;
            if(!chosen||id==0)continue;
            int language=GUILayout.SelectionGrid(ListenerLanguage(id),orderLanguages,3,button);
            orderLanguage[id]=language;
            GUILayout.Label(HearsOrder(id,language)?"能听懂指令":geas?"无法理解，自动豁免成功":"无法听懂暗示",small);
        }
        GUILayout.Label(geas?"命令或禁止事项":"建议行动 · "+SendingWords(orderText)+"/25词（每个汉字计1词）",small);
        string text=GUILayout.TextField(orderText,fieldStyle);
        if(text!=orderText){orderText=text;orderAchievable=orderFatal=false;}
        if(geas)orderFatal=GUILayout.Toggle(orderFatal,"指令将使目标必死，施法完成即结束",label);
        else orderAchievable=GUILayout.Toggle(orderAchievable,"听来可行，且不会明显伤害目标或其盟友",label);
        GUILayout.Label("自由指令由玩家裁定。请在法术面板记录直接违令或完成暗示。",small);
    }
    void RememberOrder(int id,string title,string text,long dc,long duration)
    {
        var charm=charms.Add(title,0,id,worldRounds,duration,false,false);
        if(charm==null)return;
        spokenOrders.Add(new SpokenOrder{Actor=id,Identity=FriendsIdentity(id),Text=text,Charm=charm,Dc=dc});
        history.Insert(0,title+" · "+TransitActorName(id)+"受到魅惑，指令为「"+text+"」。");
    }
    IEnumerator CastSuggestion(string name,OrderRequest request,int caster,int slot)
    {
        bool single=name==SingleSuggestion;
        long dc=RouteSaveDc(caster),duration=OrderDuration(name,slot,worldRounds);
        string title=single?SuggestionTitle:"群体暗示术";
        foreach(int id in request.Actors){
            if(ExcludedTarget(id)||!CanAddress(name,id)||!HearsOrder(id,request.Languages[id])||NewCharmImmune(id,0)){
                history.Insert(0,TransitActorName(id)+"不受"+title+"影响。");continue;
            }
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(id,0,dc,failed,title,3,avoidsCharmed:true);
            if(!failed.Contains(id)||!LaughterAlive(id)||NewCharmImmune(id,0))continue;
            if(single){
                if(!PlayerCanSustainCast||IsConcentrating)yield break;
                concentrationSpell=title;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+duration;
            }
            RememberOrder(id,title,request.Text,dc,duration);
        }
    }
    // Only the strongest active instance of the same named spell governs each target.
    bool OrderActive(SpokenOrder order)
    {
        if(!charms.Contains(order.Charm)||worldRounds>=order.Charm.Expires||CharmConditionImmune(order.Actor)||
            !ReferenceEquals(FriendsIdentity(order.Actor),order.Identity)||!LaughterAlive(order.Actor))return false;
        return !spokenOrders.Exists(other=>other.Actor==order.Actor&&other.Charm.Spell==order.Charm.Spell&&
            other.Charm.Expires>worldRounds&&(other.Dc>order.Dc||other.Dc==order.Dc&&other.Charm.Id>order.Charm.Id));
    }
    partial void OnOrderEnded(CharmEffects.Entry entry)
    {
        if(narration?.Charm==entry)EndConcentration("篡改记忆的魅惑结束");
        if(spokenOrders.RemoveAll(o=>o.Charm==entry)>0&&entry.Spell==SuggestionTitle&&concentrationSpell==SuggestionTitle)
            EndConcentration("暗示术目标已解除魅惑");
    }
    void ReleaseSuggestion()
    {
        if(concentrationSpell!=SuggestionTitle)return;
        var order=spokenOrders.Find(o=>o.Charm.Spell==SuggestionTitle);
        if(order==null)return;
        spokenOrders.Remove(order);
        EndCharm(order.Charm,"不再维持专注");
    }
    void DrawSpokenOrders()
    {
        if(spokenOrders.Count==0)return;
        foreach(var order in spokenOrders.ToArray()){
            var charm=order.Charm;
            bool active=OrderActive(order),geas=charm.Spell==GeasTitle;
            string time=charm.Expires==long.MaxValue?"直至解除":"剩余"+Math.Max(0,charm.Expires-worldRounds)*6+"秒";
            GUILayout.Label(charm.Spell+" · "+TransitActorName(order.Actor)+" · "+time+(active?"":" · 暂不生效")+"「"+order.Text+"」",small);
            bool old=GUI.enabled;
            GUI.enabled=old&&active&&!rolling&&!reactionPending&&!summonActing;
            if(geas){
                bool ready=GeasDamageReady(order);
                GUI.enabled&=ready;
                if(GUILayout.Button(ready?"判定直接违令 · 5d10心灵":"24小时内已结算违令伤害",button))StartCoroutine(ViolateGeas(order));
            }else if(GUILayout.Button("该目标已完成暗示",button))EndCharm(charm,"完成暗示");
            GUI.enabled=old;
        }
    }
    void ResetOrders()
    {
        narration=null;alteredMemories.Clear();memoryTarget=-1;memoryEvent=memoryDescription="";
        spokenOrders.Clear();geasDamage.Clear();orderLanguage.Clear();massListeners.Clear();
        orderListener=-1;orderText="";orderAchievable=orderFatal=false;curseTarget=0;
    }
}
