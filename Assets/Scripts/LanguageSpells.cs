using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string TonguesSpell="Tongues",AnimalSpeechSpell="Speak with Animals";
    readonly Dictionary<int,(object Identity,long Until)> tongues=new Dictionary<int,(object,long)>();
    long animalSpeechUntil;
    int tonguesTarget,listener=-1,dialogueMode,animalSkill,animalAttitude;
    bool playerSpeaking=true,sharedLanguage,otherLanguage=true;
    string dialogueText="",influenceDc="";
    static readonly int[] influenceSkills={9,14,15,16,17};
    static readonly string[] influenceLabels={"驯兽","欺瞒","威吓","表演","游说"};
    static readonly string[] influenceAttitudes={"中立","友好","敌对"};
    sealed class BeastSighting
    {
        public int Observer,Subject,Scene;
        public object Animal,Creature;
        public Vector2Int Cell;
        public string Name;
        public long Time;
    }
    readonly List<BeastSighting> sightings=new List<BeastSighting>();
    bool SpeaksToAnimals=>worldRounds<animalSpeechUntil;
    bool TonguesActive(int actor)=>tongues.TryGetValue(actor,out var effect)&&effect.Until>worldRounds&&
        ReferenceEquals(effect.Identity,FriendsIdentity(actor));
    bool TonguesTarget(int id)=>ContactAlive(id)&&map.SameScene(0,id)&&!ConcealedFromSensor(id)&&
        HealingHandsCanTouch(0,id)&&!WallAttackBlocked(0,id,spell:true);
    string LanguageError(bool animal)
    {
        if(worldRounds>long.MaxValue-(animal?100:600))return "世界时间超出范围。";
        if(animal)return ConcealedFromSensor(0)?"玩家受到预言防护。":"";
        return TonguesTarget(tonguesTarget)?"":"请选择可触及且未受预言防护的生物。";
    }
    void DrawLanguageChoice(bool animal)
    {
        if(animal){GUILayout.Label("在法术面板中与能听见彼此的野兽交谈，查阅目击记录或发起影响检定。",small);return;}
        foreach(int id in Correspondents()){
            bool old=GUI.enabled;
            GUI.enabled=old&&TonguesTarget(id);
            if(GUILayout.Button((id==tonguesTarget?"✓ ":"")+TransitActorName(id),button))tonguesTarget=id;
            GUI.enabled=old;
        }
    }
    void CastLanguage(bool animal,int id,int slot=0)
    {
        dispelLevels[(animal?AnimalSpeechSpell:TonguesSpell,animal?0:id)]=System.Math.Max(animal?1:3,slot);
        if(animal)animalSpeechUntil=worldRounds+100;
        else tongues[id]=(FriendsIdentity(id),worldRounds+600);
        history.Insert(0,animal?"动物交谈生效，可与野兽口头交流10分钟。":TransitActorName(id)+"获得巧言术，持续1小时。");
    }
    void ResetLanguage()
    {
        ResetPlantSpeech();
        tongues.Clear();sightings.Clear();animalSpeechUntil=0;tonguesTarget=0;listener=-1;
        dialogueMode=animalSkill=animalAttitude=0;playerSpeaking=otherLanguage=true;
        sharedLanguage=false;dialogueText=influenceDc="";
    }
    bool CanPerceiveSpeech(int from,int to,bool sign)
    {
        if(Discordant(from)||Discordant(to))return false;
        if(from==to||!ContactAlive(from)||!ContactAlive(to)||!map.SameScene(from,to)||
            !HidingObserverAwake(from)||!HidingObserverAwake(to))return false;
        if(!sign)return !ActorDeafened(to)&&HidingCanHear(to,from);
        return LocationKnown(to,from)&&HidingRawVisibility(to,from)<2;
    }
    bool UnderstandsSpeech(int from,int to,bool sign,bool knowsLanguage,bool shared)
    {
        if(!CanPerceiveSpeech(from,to,sign))return false;
        if((HolyRite(from,Consecration.Tongues)||HolyRite(to,Consecration.Tongues))&&SacredAt(from)==SacredAt(to))return true;
        if(!sign&&SharesAwakenedLanguage(from,to))return true;
        if(from==0&&InPlantAudience(to)||to==0&&InPlantAudience(from))return true;
        if(!sign&&SpeaksToAnimals&&(from==0&&CharmBeast(to)||to==0&&CharmBeast(from)))return true;
        // The caster speaks at least one language. The other participant's
        // language ability is entered for this exchange.
        return (from==0||knowsLanguage)&&(shared&&knowsLanguage||TonguesActive(to)||
            TonguesActive(from)&&(to==0||knowsLanguage));
    }
    void SpeakAloud(int actor)
    {
        if(actor==0)PlayerVoiceWhileSubmerged("开口交谈");else WhisperBreath(actor);
        RevealHiding(actor,"开口交谈");CueSpeech(actor);
    }
    void Say(int from,int to,bool sign)
    {
        if(string.IsNullOrWhiteSpace(dialogueText)||!UnderstandsSpeech(from,to,sign,otherLanguage,sharedLanguage))return;
        if(!sign)SpeakAloud(from);
        history.Insert(0,TransitActorName(from)+" → "+TransitActorName(to)+(sign?" · 手语":" · 口语")+"「"+dialogueText.Trim()+"」");
        dialogueText="";
    }
    void ObserveBeasts()
    {
        sightings.RemoveAll(s=>worldRounds-s.Time>=14400||!ReferenceEquals(s.Animal,FriendsIdentity(s.Observer)));
        foreach(int id in Correspondents()){
            if(id==0||RealType(id)!=1||!map.OnScene(id)||!HidingObserverAwake(id))continue;
            foreach(int subject in Correspondents()){
                if(subject==id||!map.SameScene(id,subject)||!LocationKnown(id,subject)||
                    !HidingBody(subject,out var p,out _)||HidingRawVisibility(id,subject)>=2)continue;
                var identity=FriendsIdentity(subject);
                var seen=sightings.Find(s=>s.Observer==id&&s.Subject==subject&&ReferenceEquals(s.Creature,identity));
                if(seen==null){
                    seen=new BeastSighting{Observer=id,Subject=subject,Creature=identity,Animal=FriendsIdentity(id)};
                    sightings.Add(seen);
                }
                seen.Cell=p;seen.Time=worldRounds;seen.Scene=map.SceneOf(subject);seen.Name=TransitActorName(subject);
            }
        }
    }
    bool AnimalConversation(int actor)=>actor!=0&&ContactAlive(actor)&&(SpeaksToAnimals&&CharmBeast(actor)||Awakened(actor)!=null)&&
        CanPerceiveSpeech(0,actor,false)&&CanPerceiveSpeech(actor,0,false);
    void AskAnimal(int id)
    {
        if(!AnimalConversation(id)||!CharmBeast(id)||!SpeaksToAnimals)return;
        SpeakAloud(0);SpeakAloud(id);
        ObserveBeasts();
        var answers=new List<string>();
        foreach(var seen in sightings)
            if(seen.Observer==id&&seen.Subject!=0&&worldRounds-seen.Time<14400)
                answers.Add(seen.Name+" · "+(seen.Scene==map.Scene?"此处":"其他位面")+" ("+(seen.Cell.x+1)+","+
                    (seen.Cell.y+1)+") · "+(worldRounds-seen.Time)+"轮前");
        history.Insert(0,TransitActorName(id)+"过去一天的目击记录 · "+(answers.Count==0?"未记录其他生物":string.Join("、",answers)));
    }
    int DefaultAnimalDc(int id)=>System.Math.Max(15,id==-1?EffectiveMonsterAbility(4):
        id==BattleMap.RescueId?rescueCarrier.EffectiveAbility(4):SummonAbility(FindSummon(id),4));
    IEnumerator InfluenceAnimal(int id,int skill,int attitude,int dc)
    {
        if(!AnimalConversation(id)||!combat.ActionAvailable||!PlayerTurnAllowed||System.Array.IndexOf(influenceSkills,skill)<0)yield break;
        SpeakAloud(0);
        yield return RollSkillCheck(dc,forcedSkill:skill,socialActor:id,attitude:attitude,
            resolved:success=>history.Insert(0,TransitActorName(id)+" · 影响检定"+(success?"成功":"失败")));
    }
    void DrawLanguages()
    {
        DrawPlantDialogue();
        DrawAwakenedContacts();
        bool any=awakenings.Count!=0||SpeaksToAnimals||audiences.Exists(a=>a.Scene==map.SceneOf(0)&&worldRounds<a.Until);
        foreach(int id in Correspondents())if(TonguesActive(id)){
            GUILayout.Label(TransitActorName(id)+" · 巧言术剩余 "+(tongues[id].Until-worldRounds)+" 轮",small);any=true;
        }
        if(!any)return;
        if(SpeaksToAnimals)GUILayout.Label("动物交谈剩余 "+(animalSpeechUntil-worldRounds)+" 轮",small);
        foreach(int actor in Correspondents()){
            if(actor==0||!map.SameScene(0,actor))continue;
            if(GUILayout.Button((listener==actor?"✓ ":"")+"交谈 · "+TransitActorName(actor),button)&&listener!=actor){
                listener=actor;influenceDc="";otherLanguage=!CharmBeast(actor);sharedLanguage=false;
                animalAttitude=Awakened(actor)?.Attitude??(CalmAllies(0,actor)||CharmFriendly(actor,0)?1:actor==-1&&!CalmIndifferent(-1,0)?2:0);
            }
        }
        if(!ContactAlive(listener)||!map.SameScene(0,listener))return;
        bool old=GUI.enabled;
        bool ready=old&&!rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed;
        playerSpeaking=GUILayout.Toggle(playerSpeaking,"由玩家发言（取消则由对方发言）",label);
        dialogueMode=GUILayout.SelectionGrid(dialogueMode,new[]{"口语","手语"},2,button);
        otherLanguage=GUILayout.Toggle(otherLanguage,"对方掌握至少一种语言",label);
        if(otherLanguage)sharedLanguage=GUILayout.Toggle(sharedLanguage,"双方有共同语言",label);
        int from=playerSpeaking?0:listener,to=playerSpeaking?listener:0;
        bool sign=dialogueMode==1,understood=UnderstandsSpeech(from,to,sign,otherLanguage,sharedLanguage);
        GUILayout.Label(!CanPerceiveSpeech(from,to,sign)?"对方无法感知":understood?"可理解":"语言不通",small);
        dialogueText=GUILayout.TextField(dialogueText,200,fieldStyle);
        GUI.enabled=ready&&understood&&!string.IsNullOrWhiteSpace(dialogueText);
        if(GUILayout.Button("交流",button))Say(from,to,sign);
        GUI.enabled=old;
        if(!AnimalConversation(listener))return;
        GUI.enabled=ready;
        if(CharmBeast(listener)&&SpeaksToAnimals&&GUILayout.Button("询问过去一天的目击情况",button))AskAnimal(listener);
        GUI.enabled=old;
        animalSkill=GUILayout.SelectionGrid(animalSkill,influenceLabels,3,button);
        animalAttitude=GUILayout.SelectionGrid(animalAttitude,influenceAttitudes,3,button);
        int dc=DefaultAnimalDc(listener);
        GUILayout.Label("影响检定 · DC留空采用 "+dc,small);
        influenceDc=IntegerField(influenceDc,true);
        bool valid=influenceDc==""||int.TryParse(influenceDc,out dc);
        GUI.enabled=ready&&valid&&combat.ActionAvailable;
        if(GUILayout.Button(Awakened(listener)!=null?"影响启蒙生物（动作）":"影响野兽（动作）",button)){
            panel="";StartCoroutine(InfluenceAnimal(listener,influenceSkills[animalSkill],animalAttitude,dc));
        }
        GUI.enabled=old;
    }
}
