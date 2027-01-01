using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    readonly HidingState hiding=new HidingState();
    bool refreshingHiding;
    bool HideInvisible(int actor)=>hiding.Hidden(actor)&&!FaerieOutlined(actor)&&!starryWisp.Suppresses(actor,worldRounds)&&!ShiningOutlined(actor);
    bool IntrinsicInvisible(int actor)=>!AntiActor(actor)&&(Sequestered(actor)||(actor==0||actor==-1)&&senses.Invisible(actor==0,worldRounds))&&!FaerieOutlined(actor)&&!starryWisp.Suppresses(actor,worldRounds)&&!ShiningOutlined(actor);
    bool ActorInvisible(int actor)=>IntrinsicInvisible(actor)||HideInvisible(actor);
    bool HidingAllies(int a,int b)=>a==b||a!=-1&&b!=-1&&!NeutralUnit(a)&&!NeutralUnit(b);
    bool LocationKnown(int viewer,int target)=>hiding.Known(target,HidingAllies(viewer,target),viewer==0&&(target==0||target==-1)&&!MindBlank(target)&&mindSpike.Tracks(target==0,worldRounds)&&map.SameScene(viewer,target));
    bool MonsterLocatedEnemy(int target)=>!OrbBarrier(-1,target)&&map.SameScene(-1,target)&&!MemoryFixated(-1)&&MonsterHostileTo(target)&&LocationKnown(-1,target);
    int? hidingMover;
    Vector2Int hidingStep;
    void ObserveHidingMovement(int actor,Vector2Int from,Vector2Int to,int oldSpaces,int spaces,bool landing)
    {
        if(!hiding.Any||!map.Locked)return;
        if(landing){RefreshHiding();return;}
        // Resolve each intermediate anchor without changing the real map or movement budget.
        hidingMover=actor;
        try{
            foreach(var point in BattleMap.MovementAnchors(from,to)){
                hidingStep=point;
                RefreshHiding();
                if(!hiding.Any)break;
            }
        }finally{hidingMover=null;}
        RefreshHiding();
    }
    bool HidingBody(int actor,out Vector2Int cell,out int n)
    {
        bool present=map.SceneBody(actor,out cell,out n);
        if(hidingMover==actor)cell=hidingStep;
        if(actor==0)n=map.PlayerSpaces; // mounted rider
        return present && map.SceneOf(actor)>=0 && LaughterAlive(actor);
    }
    IEnumerable<int> PossibleObservers(int target)
    {
        if(target!=-1){yield return -1;yield break;}
        yield return 0;
        if(map.RescuePosition.HasValue)yield return BattleMap.RescueId;
        foreach(var unit in map.Summons)if(unit.Alive)yield return unit.Id;
    }
    bool HidingObserverAwake(int actor)=>Sequestered(actor)?false:actor==0?combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerFeignDeath:actor==-1?combat.Hp>0&&!combat.MonsterFeignDeath&&combat.MonsterSleepStage<2:actor==BattleMap.RescueId?rescueCarrier.Conscious:FindSummon(actor)?.Alive==true&&FindSummon(actor).SleepStage<2&&!FindSummon(actor).FeignDeath;
    List<int> HidingObservers(int target)
    {
        var ids=new List<int>();foreach(int viewer in PossibleObservers(target))if(viewer!=target&&!HidingAllies(viewer,target)&&!NeutralUnit(viewer)&&map.SameScene(viewer,target)&&HidingObserverAwake(viewer)){Vector2Int p;int n;if(HidingBody(viewer,out p,out n))ids.Add(viewer);}return ids;
    }
    int HidingRawVisibility(int viewer,int target)
    {
        if(MemoryFixated(viewer)||Sequestered(viewer))return 2;
        Vector2Int from,to;int a,b;if(!map.SameScene(viewer,target)||!HidingBody(viewer,out from,out a)||!HidingBody(target,out to,out b))return 2;
        if(viewer==0||viewer==-1)return VisibilityBetween(viewer==0,from.x,from.y,a,to.x,to.y,b,IntrinsicInvisible(target));
        if(viewer==BattleMap.RescueId){
            int blind=BodyBlindsight(viewer),range=BodyDarkvision(viewer,rescueCarrier.Species.Darkvision,0);
            double distance=BattleMap.BodyDistance(from,a,to,b);if(blind>0&&distance<=blind)return 0;
            if(ActorOtherBlinded(viewer)||IntrinsicInvisible(target))return 2;
            for(int y=0;y<a;y++)for(int x=0;x<a;x++)for(int ty=0;ty<b;ty++)for(int tx=0;tx<b;tx++){
                double ax=(from.x+x)*5,ay=(from.y+y)*5,bx=(to.x+tx)*5,by=(to.y+ty)*5;
                bool blocked=hadar.Scene==map.SceneOf(viewer)&&hadar.Blocks(ax,ay,bx,by,worldRounds)||sleetStorm.Scene==map.SceneOf(viewer)&&!WishImmune(viewer,"Sleet Storm")&&sleetStorm.Blocks(ax,ay,bx,by,worldRounds)||StinkingBlocksActor(viewer,ax,ay,bx,by);
                if(!blocked&&!WallSight(ax,ay,bx,by)&&!ImageBlocksSight(viewer,ax,ay,bx,by)&&(map.SceneOf(viewer)>0?0:vision.Quality(ax,ay,bx,by,range,worldRounds,blind,false))<2)return 0;
            }return 2;
        }
        var unit=FindSummon(viewer);return unit!=null&&SpiritSeesAt(unit,target,from.x,from.y,to.x,to.y,b,ignoreHiding:true)?0:2;
    }
    bool HidingCanHear(int viewer,int target)
    {
        if(target!=0&&MemoryFixated(viewer))return false;
        if(viewer==0&&SensorHears(target))return true;
        Vector2Int from,to;int a,b;if(!map.SameScene(viewer,target)||ActorDeafened(viewer)||!HidingObserverAwake(viewer)||!HidingBody(viewer,out from,out a)||!HidingBody(target,out to,out b))return false;
        return !silence.BlocksSound(from.x+(a-1)*.5,from.y+(a-1)*.5,to.x+(b-1)*.5,to.y+(b-1)*.5,worldRounds);
    }
    bool HidingSenseAvailable(int viewer,int target)=>HidingRawVisibility(viewer,target)<2||HidingCanHear(viewer,target);
    bool HeavyForHiding(int actor)
    {
        Vector2Int p;int n;if(!HidingBody(actor,out p,out n)||(actor==0||actor==-1)&&map.IsContained(actor==0))return false;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int px=p.x+x,py=p.y+y,scene=map.SceneOf(actor);
            bool obscured=scene==0&&(vision.Light(px*5,py*5,worldRounds)==2||vision.FogAt(px*5,py*5,worldRounds));
            obscured|=sleetStorm.Scene==scene&&sleetStorm.Cell(px,py,worldRounds)||hadar.Scene==scene&&hadar.DarkCell(px,py,worldRounds)||stinkingCloud.Scene==scene&&!ActorDiving(actor)&&stinkingCloud.Cell(px,py,worldRounds);
            if(!obscured)return false;
        }return true;
    }
    string HideError(int actor)
    {
        if(!LaughterAlive(actor)||!HidingObserverAwake(actor))return "当前不能执行躲藏。";
        if(!HeavyForHiding(actor))return "当前没有可用的重度遮蔽；地图尚无四分之三或完全掩护。";
        foreach(int observer in HidingObservers(actor))if(HidingRawVisibility(observer,actor)<2)return "仍在敌人的视线或有效特殊感官内，不能躲藏。";
        return "";
    }
    void RevealHiding(int actor,string reason)
    {
        if(hiding.End(actor))history.Insert(0,TransitActorName(actor)+"的躲藏结束："+reason+"；独立的隐形法术保留。");
    }
    void CompleteHide(int actor,bool success,long total)
    {
        string error=HideError(actor);if(!success||error!=""){history.Insert(0,TransitActorName(actor)+"躲藏失败"+(error!=""?"："+error:"（未达到DC15）")+"。");return;}
        hiding.Begin(actor,total);history.Insert(0,TransitActorName(actor)+"成功躲藏；发现难度为本次隐匿总值 "+total+"。");RefreshHiding();
    }
    bool HidePerceptionAdvantage(int actor,int target)=>Foresight(actor)||(actor==0||actor==-1)&&checkBuff.Advantage(actor==0,3,worldRounds)||actor==0&&!MindBlank(-1)&&mark.Active&&!mark.Hex&&!mark.TargetPlayer&&target==-1;
    bool HidePerceptionDisadvantage(int actor)=>HeavyRain(actor)||CursedAbility(actor,3)||HeatDisadvantage(actor)||MentalDisadvantage(actor)||((actor==0||actor==-1)&&(ResurrectionD20Disadvantage(actor==0)||(actor==0?combat.PlayerPoisoned:combat.MonsterPoisoned)||mark.CheckDisadvantage(actor==0,3)))||actor==BattleMap.RescueId&&rescueCarrier.RevivalPenalty<0||FindSummon(actor)?.Poisoned?.Invoke()==true;
    void RefreshHiding()
    {
        if(!hiding.Any||refreshingHiding||!map.Locked)return;refreshingHiding=true;
        try{foreach(int actor in hiding.Actors()){
            if(!HidingBody(actor,out _,out _)){hiding.End(actor);continue;}
            foreach(int viewer in HidingObservers(actor)){
                if(HidingRawVisibility(viewer,actor)<2){RevealHiding(actor,"进入敌人可正常看见的位置");break;}
                long passive=PassivePerception(viewer,HidePerceptionAdvantage(viewer,actor),HidePerceptionDisadvantage(viewer));
                if(hiding.Find(actor,passive,HidingCanHear(viewer,actor))){history.Insert(0,TransitActorName(viewer)+"以被动察觉 "+passive+" 发现 "+TransitActorName(actor)+"，无需动作。");break;}
            }
        }}finally{refreshingHiding=false;}
    }
    string HidingStatus(int actor)=>hiding.Hidden(actor)?" · 躲藏／发现DC "+hiding.Dc(actor):"";
    void HiddenVoice(int actor,string spell)
    {
        var info=SpellInfo(spell);if(info?.components!=null&&Array.IndexOf(info.components,"声音")>=0){RevealHiding(actor,"声音施法");CueSpeech(actor);}
    }
    IEnumerator SearchForHidden(int actor,Func<bool> pay)
    {
        if(actor==0){yield return PlayerSearchHidden(pay);yield break;}
        RefreshHiding();var targets=new List<int>();foreach(int id in hiding.Actors())if(!HidingAllies(actor,id)&&map.SameScene(actor,id)&&HidingSenseAvailable(actor,id))targets.Add(id);
        if(!HidingObserverAwake(actor)||!pay())yield break;
        if(targets.Count==0){history.Insert(0,TransitActorName(actor)+"消耗动作搜寻，未发现目标。");yield break;}
        bool busy=rolling;rolling=true;
        try{
            // The check is one survey of the surroundings, compared separately
            // with each concealed creature that can actually be perceived.
            bool advantage=Foresight(actor)||(actor==0||actor==-1)&&checkBuff.Advantage(actor==0,3,worldRounds),disadvantage=HidePerceptionDisadvantage(actor);
            int first=UnityEngine.Random.Range(1,21),second=advantage!=disadvantage?UnityEngine.Random.Range(1,21):0;
            int die=SkillCheckRules.SelectDie(first,second,advantage,disadvantage);
            long modifier=PerceptionBaseBonus(actor)+enthrall.CheckPenalty(actor,3,12,worldRounds);
            if((actor==0||actor==-1)&&checkBuff.Guided(actor==0,12,worldRounds)){int value=UnityEngine.Random.Range(1,5);yield return PresentRoll(4,new[]{value},"指引术：搜寻 +"+value);modifier+=value;}
            int staticDie=StaticPenalty(actor);
            if(staticDie>0){modifier-=staticDie;yield return ShowStaticPenalty(actor,staticDie);}
            dice=TransitActorName(actor)+"搜寻 · 感知（察觉）";yield return PresentRoll(20,second==0?new[]{first}:new[]{first,second},"采用 "+die+" + "+modifier+" = "+(die+modifier));
            foreach(int id in targets)if(hiding.Find(id,(long)die+modifier,HidingSenseAvailable(actor,id)))history.Insert(0,TransitActorName(actor)+"消耗动作搜寻，发现 "+TransitActorName(id)+"。");
            RefreshHiding();
        }finally{rolling=busy;}
    }
    void CompleteSearch(int actor,long total)
    {
        int found=0;foreach(int id in hiding.Actors())if(!HidingAllies(actor,id)&&map.SameScene(actor,id)&&hiding.Find(id,total,HidingSenseAvailable(actor,id))){found++;history.Insert(0,TransitActorName(actor)+"搜寻发现 "+TransitActorName(id)+"。");}
        if(found==0)history.Insert(0,TransitActorName(actor)+"搜寻未发现隐藏目标。");RefreshHiding();
    }
    IEnumerator PlayerSearchHidden(Func<bool> pay)
    {
        RefreshHiding();long dc=long.MaxValue;foreach(int id in hiding.Actors())if(!HidingAllies(0,id)&&map.SameScene(0,id)&&HidingSenseAvailable(0,id))dc=Math.Min(dc,hiding.Dc(id));
        if(dc==long.MaxValue){if(pay())history.Insert(0,"玩家消耗动作搜寻，未发现目标或没有有效感官。");yield break;}
        yield return RollSkillCheck(dc,searchingCheck:true,payment:pay);
    }
    IEnumerator MonsterSearchHidden()
    {
        RefreshHiding();var targets=new List<int>();foreach(int id in hiding.Actors())if(id!=-1&&MonsterHostileTo(id)&&map.SameScene(-1,id))targets.Add(id);
        if(targets.Count==0)yield break;
        if(!targets.Exists(id=>HidingSenseAvailable(-1,id))){if(combat.TryUseMonsterAction())history.Insert(0,"木桩原地搜寻，但没有能感知目标的有效感官，本次搜寻失败。");yield break;}
        yield return SearchForHidden(-1,combat.TryUseMonsterAction);
    }
    bool HasHiddenMonsterEnemy(){foreach(int id in hiding.Actors())if(id!=-1&&MonsterHostileTo(id)&&map.SameScene(-1,id))return true;return false;}
    void DrawPlayerHidingControls()
    {
        GUILayout.Label("躲藏与搜寻",heading);string error=HideError(0);bool old=GUI.enabled;
        GUI.enabled=old&&!rolling&&PlayerTurnAllowed&&(SkillProfileReady||PlayerFormReplacesStatistics)&&(combat.Aftermath?combat.AftermathActionAvailable:combat.ActionAvailable)&&error=="";
        if(GUILayout.Button("躲藏（1动作，敏捷／隐匿DC15）",button)){panel="";StartCoroutine(RollSkillCheck(15,hidingCheck:true));}
        GUI.enabled=old&&!rolling&&PlayerTurnAllowed&&(SkillProfileReady||PlayerFormReplacesStatistics)&&(combat.Aftermath?combat.AftermathActionAvailable:combat.ActionAvailable);
        if(GUILayout.Button("搜寻（1动作，感知／察觉）",button)){panel="";StartCoroutine(SearchForHidden(0,combat.TryUseObjectAction));}
        GUI.enabled=old&&!rolling&&hiding.Hidden(0);if(GUILayout.Button("主动显露位置（免费）",button))RevealHiding(0,"主动显露");GUI.enabled=old;
        GUILayout.Label(error!=""?error:"躲藏需要重度遮蔽且不在敌人视线内；成功后总值为发现DC。离开遮蔽暴露，被动察觉达标可自动发现。",small);
    }
}
