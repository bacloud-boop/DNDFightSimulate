using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string JarName="Magic Jar";
    sealed class SoulVessel
    {
        public EquipmentObjectRecord Item;
        public SpellGlobe Position=new SpellGlobe();
        public int Slot;
        public long Dc;
        public int? Host;
        public object HostIdentity;
        public int Moved,Dash,Round=-1;
        public readonly Dictionary<int,long> Rejected=new Dictionary<int,long>();
    }
    SoulVessel soulJar;
    bool resolvingSoul;
    int jarChoice=-1;
    Vector2 jarScroll;
    bool OccupiedSoul(int id)=>soulJar!=null&&soulJar.Host==id;
    bool SoulInside(int id)=>soulJar?.Position.Holder==id;
    bool JarTurn=>soulJar!=null&&!rolling&&!reactionPending&&!summonTurns.Active&&PlayerTurnAllowed&&!resolvingSoul;
    bool SoulHostAlive(SoulVessel j)=>j.Host.HasValue&&BanishLiving(j.Host.Value)&&
        ReferenceEquals(FriendsIdentity(j.Host.Value),j.HostIdentity);
    string JarError()
    {
        if(soulJar!=null||combat.PlayerDead||combat.PlayerHp<=0||PlayerInBeastForm||!map.OnScene(0)||
            map.IsContained(true)||map.Riding||map.IsCarried(true)||PlatformOf(0)!=null)
            return "魔魂壶需要独立、存活且未变形的身体。";
        return "";
    }
    IEnumerator BeginSoul(int caster,int slot)
    {
        string error=JarError();
        if(error!=""){history.Insert(0,error);yield break;}
        var j=new SoulVessel{Dc=RouteSaveDc(caster),Slot=slot};
        j.Item=equipmentObjects.CreateProduct(EquipmentObjectKind.Generic,"魔魂壶容器",0,0,16,new ObjectIntegrity(0,ObjectMaterial.Crystal));
        j.Position.Cell=map.Player;j.Position.Scene=map.SceneOf(0);
        soulJar=j;combat.SoulAway=true;
        history.Insert(0,"魔魂壶 · 灵魂进入所在格的水晶容器，本体留在原处。");
    }
    void ResetSoul()
    {
        soulJar=null;combat.SoulAway=combat.SoulHasMonster=false;resolvingSoul=false;
    }
    bool VesselNear(SoulVessel j,int actor,int range=100)
    {
        return j.Position.Scene==map.SceneOf(actor)&&map.SceneBody(actor,out var p,out int n)&&
            BattleMap.BodyDistance(j.Position.Cell,1,p,n)<=range;
    }
    bool SoulReachBody(SoulVessel j)
    {
        if(combat.PlayerDead)return false;
        if(!j.Host.HasValue)return VesselNear(j,0);
        return map.SameScene(j.Host.Value,0)&&map.SceneBody(j.Host.Value,out var a,out int n)&&
            BattleMap.BodyDistance(a,n,map.Player,map.PlayerSpaces)<=100;
    }
    void KillSoulHost(int id)
    {
        if(id==-1)combat.KillMonster();
        else if(id==BattleMap.RescueId)rescueCarrier.Kill();
        else FindSummon(id)?.Dismiss();
    }
    void BreakJar(bool soulLost=false)
    {
        var j=soulJar;if(j==null)return;
        bool playerSafe=!soulLost&&SoulReachBody(j);
        bool loseHost=SoulHostAlive(j)&&!VesselNear(j,j.Host.Value);
        soulJar=null;combat.SoulAway=combat.SoulHasMonster=false;
        j.Item.Place=EquipmentObjectPlace.Unavailable;j.Item.Integrity.Disintegrate(0);
        if(loseHost)KillSoulHost(j.Host.Value);
        if(!playerSafe)combat.KillPlayer();
        history.Insert(0,"魔魂壶结束 · "+(playerSafe?"灵魂回到本体。":"灵魂未能返回，玩家死亡。")+(loseHost?"宿主灵魂超出100尺，宿主死亡。":""));
        CheckBattleOutcome();
    }
    bool PossessionGuard(int id)
    {
        if(WishImmune(id,JarName)||evilGoodProtection.Active(id,worldRounds)||HolyShield(id,0))return true;
        if(!map.SceneBody(id,out var p,out int n))return true;
        foreach(var w in siteWards)if(w.Circle&&w.Active(map.SceneOf(id),worldRounds)&&w.Protected(p,n))return true;
        return false;
    }
    string SoulClaimError(int id)
    {
        var j=soulJar;
        if(j==null||j.Host.HasValue||id==0||!BanishLiving(id)||MagicalType(id)!=9||
            !VesselNear(j,id)||!map.SceneBody(id,out var at,out int n)||Confined(id)||!TransportFree(id))
            return "请选择容器100尺内的独立类人生物。";
        if(j.Rejected.TryGetValue(id,out var until)&&until>worldRounds)return "该生物抵抗附身后24小时内不能重试。";
        if(PossessionGuard(id))return "该目标受到防护，无法附身。";
        var c=j.Position.Cell;
        if(AntiCell(j.Position.Scene,c,1)||AntiActor(id)||WallBetween(c,1,at,n)||
            VisibilityBetween(true,c.x,c.y,1,at.x,at.y,n,remote:false,perceivedScene:j.Position.Scene)>=2||
            id==-1&&InvisibleWithFaerie(false)&&!senses.TrueSight(true,worldRounds))return "容器无法看见或触及目标。";
        return "";
    }
    IEnumerator Possess(int id)
    {
        var j=soulJar;
        if(!JarTurn||SoulClaimError(id)!=""||!combat.SpendSoulAction(true))yield break;
        rolling=true;
        try{
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(id,0,j.Dc,failed,"魔魂壶 · 抵抗附身",5);
            if(j!=soulJar)yield break;
            if(!failed.Contains(id)){
                j.Rejected[id]=worldRounds+14400;history.Insert(0,"附身失败，24小时内不能再次尝试该目标。");yield break;
            }
            if(!BanishLiving(id))yield break;
            combat.SoulHasMonster=id==-1;j.Host=id;j.HostIdentity=FriendsIdentity(id);
            j.Moved=j.Dash=0;j.Round=combat.PlayerRound;
            history.Insert(0,"玩家附身"+TransitActorName(id)+"，宿主灵魂被困在容器中。");
        }finally{rolling=false;}
    }
    bool RecallSoul()
    {
        var j=soulJar;
        if(!JarTurn||j.Host.HasValue&&!VesselNear(j,j.Host.Value)||!j.Host.HasValue&&!SoulReachBody(j)||
            !combat.SpendSoulAction(true))return false;
        if(j.Host.HasValue){combat.SoulHasMonster=false;j.Host=null;j.HostIdentity=null;history.Insert(0,"玩家灵魂返回容器，宿主恢复控制。");}
        else BreakJar();
        return true;
    }
    IEnumerator ResolveHostDeath(SoulVessel j)
    {
        if(j!=soulJar||!j.Host.HasValue||resolvingSoul)yield break;
        resolvingSoul=true;bool prior=rolling;rolling=true;
        try{
            int id=j.Host.Value;
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(0,0,j.Dc,failed,"魔魂壶 · 宿主死亡",5);
            if(soulJar!=j)yield break;
            combat.SoulHasMonster=false;j.Host=null;j.HostIdentity=null;
            if(failed.Contains(0)||!VesselNear(j,id))BreakJar(true);
            else history.Insert(0,"宿主死亡，玩家通过魅力豁免返回容器。");
        }finally{resolvingSoul=false;rolling=prior;}
    }
    void RefreshSoul()
    {
        var j=soulJar;if(j==null||resolvingSoul)return;
        var g=j.Position;
        if(g.Holder.HasValue){
            int id=g.Holder.Value;
            bool same=ReferenceEquals(g.Body,FriendsIdentity(id));
            if(same)CarryGlobe(g,id);
            if(!same||!HidingObserverAwake(id)||!LaughterAlive(id)||CurrentBeastBody(id)!=null)
                SetDownGlobe(g,g.Cell);
        }
        if(j.Item.Destroyed||j.Item.Place==EquipmentObjectPlace.Unavailable){BreakJar();return;}
        if(j.Host.HasValue&&!SoulHostAlive(j)){if(!rolling)StartCoroutine(ResolveHostDeath(j));return;}
        if(j.Host.HasValue&&HolyShield(j.Host.Value,0)){
            combat.SoulHasMonster=false;j.Host=null;j.HostIdentity=null;history.Insert(0,"圣居阻止附身，灵魂返回容器。");
        }
        if(j.Round!=combat.PlayerRound){j.Round=combat.PlayerRound;j.Moved=j.Dash=0;}
    }
    bool JarActorReady(int id)=>OccupiedSoul(id)?HostReady(id):GlobeReady(id);
    bool CanGraspJar(int actor)=>actor==-1&&OccupiedSoul(actor)?HeldGlobes(actor)==0&&CurrentBeastBody(actor)==null:CanTakeGlobe(actor);
    void HandleSoulJar(int actor,int? target)
    {
        if(soulJar==null||actor==0||rolling||!JarActorReady(actor))return;
        var g=soulJar.Position;
        if(!GlobeWithinReach(g,actor))return;
        if(!g.Holder.HasValue&&(target!=actor||!CanGraspJar(actor)||WeaponFallsInWater(g.Cell,1)&&!ActorDiving(actor)))return;
        if(g.Holder.HasValue&&target.HasValue&&!CanPassGlobe(actor,target.Value))return;
        if(!(OccupiedSoul(actor)?weaponGrip.TryInteract(combat.PlayerRound,worldRounds,()=>combat.SpendSoulAction(false)):SpendGlobeInteraction(actor)))return;
        if(target.HasValue)CarryGlobe(g,target.Value);else SetDownGlobe(g,g.Cell);
    }
    int HostSpeed(int id)=>id==-1?combat.MonsterSpeed:id==BattleMap.RescueId?rescueCarrier.EffectiveSpeed:FindSummon(id)?.EffectiveSpeed??0;
    bool HostReady(int id)=>JarTurn&&OccupiedSoul(id)&&SoulHostAlive(soulJar)&&!ActorStunned(id)&&
        HidingObserverAwake(id)&&!Nauseated(id)&&(id==-1?combat.MonsterCanAct:
            id==BattleMap.RescueId?rescueCarrier.Conscious:FindSummon(id)?.ConditionIncapacitated==false);
    int HostSteps(int id)=>Math.Max(0,HostSpeed(id)+soulJar.Dash-soulJar.Moved);
    IEnumerator HostStep(int id,Vector2Int dest)
    {
        if(!HostReady(id)||!map.MovementBody(id,out var at,out int n)||MagicalRestraint(id)||BattleMap.FeetBetween(at,dest)>7||
            !map.Inside(dest,n)||!map.VoluntaryMovementAllowed(id,dest)||map.OrdinaryStepAllowed?.Invoke(id,dest)==false)yield break;
        int cost=id==-1?map.MonsterMovementCost(dest):id==BattleMap.RescueId?map.RescueMovementCost(dest):
            map.WaterMovementCost(at,dest,n,FindSummon(id).SwimSpeed,FindSummon(id).Prone,id);
        if(cost>HostSteps(id)||!map.ForceWindStep(id,dest))yield break;
        soulJar.Moved+=cost;
        rolling=true;
        try{if(PendingTerrainCount>0)yield return DrainGreaseEntries();}finally{rolling=false;}
    }
    bool HostTarget(int id,int target)=>id!=target&&LaughterAlive(target)&&map.SameScene(id,target)&&
        map.MovementBody(id,out var a,out int n)&&map.MovementBody(target,out var b,out int m)&&
        BattleMap.BodyDistance(a,n,b,m)<=5&&!WallAttackBlocked(id,target)&&!CharmBlocksHarm(id,target);
    IEnumerator HostPunch(int id,int target)
    {
        if(!HostReady(id)||!HostTarget(id,target)||!combat.SpendSoulAction(false))yield break;
        rolling=true;
        try{
            int modifier=AcidSplash.Modifier(TransformationAbility(id,0));
            int armor=target==0?combat.PlayerArmorClass:target==-1?combat.MonsterArmorClass:
                target==BattleMap.RescueId?10+AcidSplash.Modifier(rescueCarrier.Dexterity):FindSummon(target).Armor;
            int die=UnityEngine.Random.Range(1,21),result=die+modifier+classes.ProficiencyBonus;
            yield return PresentRoll(20,new[]{die},"附身 · 徒手命中 "+result+" / AC "+armor);
            if(die!=1&&(die==20||result>=armor))
                ApplyMappedAreaDamage(target,id,Math.Max(0,1+modifier),0,"附身徒手攻击",spellDamage:false);
            else history.Insert(0,"附身徒手攻击未命中。");
            CheckBattleOutcome();
        }finally{rolling=false;}
    }
    void DrawJarInteraction(int actor)
    {
        var j=soulJar;
        if(j==null||!JarActorReady(actor)||!GlobeWithinReach(j.Position,actor))return;
        if(j.Position.Holder.HasValue){
            if(GUILayout.Button("放下魔魂壶 · 物件交互",button))HandleSoulJar(actor,null);
            foreach(int id in BreathActors())if(id!=0&&CanPassGlobe(actor,id)&&GUILayout.Button("转交魔魂壶给"+TransitActorName(id),button))
                HandleSoulJar(actor,id);
        }else if(GUILayout.Button("拾取魔魂壶 · 物件交互",button))HandleSoulJar(actor,actor);
    }
    void DrawSoulPanel()
    {
        var j=soulJar;if(j==null){panel="";return;}
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));jarScroll=GUILayout.BeginScrollView(jarScroll);
        var c=j.Position.Cell;
        GUILayout.Label("魔魂壶 · "+(c.x+1)+"列"+(c.y+1)+"行 · HP "+j.Item.Integrity.Hp,heading);
        GUILayout.Label("本体 HP "+combat.PlayerHp+" · 玩家剩余动作 "+combat.ActionsRemaining,small);
        bool old=GUI.enabled;
        if(!j.Host.HasValue){
            GUILayout.Label("灵魂在容器内 · 选择100尺内可见的类人生物",small);
            foreach(int id in BreathActors())if(id!=0&&MagicalType(id)==9&&GUILayout.Button((id==jarChoice?"✓ ":"")+TransitActorName(id),button))jarChoice=id;
            string error=SoulClaimError(jarChoice);
            if(error!="")GUILayout.Label(error,small);
            GUI.enabled=old&&JarTurn&&error=="";
            if(GUILayout.Button("尝试附身 · 动作",button))StartCoroutine(Possess(jarChoice));
        }else if(SoulHostAlive(j)){
            int id=j.Host.Value;GUI.enabled=old&&HostReady(id);
            int hp=id==-1?combat.Hp:id==BattleMap.RescueId?rescueCarrier.Hp:FindSummon(id).Hp;
            GUILayout.Label("宿主 "+TransitActorName(id)+" · HP "+hp+" · 可移动 "+HostSteps(id)+"尺",label);
            GUILayout.Label("力量 "+TransformationAbility(id,0)+" · 敏捷 "+TransformationAbility(id,1)+" · 体质 "+TransformationAbility(id,2),small);
            if(map.MovementBody(id,out var p,out _)){
                int step=GUILayout.SelectionGrid(-1,new[]{"↖","↑","↗","←","·","→","↙","↓","↘"},3,button);
                if(step>=0&&step!=4)StartCoroutine(HostStep(id,p+new Vector2Int(step%3-1,step/3-1)));
            }
            DrawJarInteraction(id);
            if(GUILayout.Button("疾走 · 动作",button)&&combat.SpendSoulAction(false))j.Dash+=HostSpeed(id);
            foreach(int target in BreathActors())if(HostTarget(id,target)&&GUILayout.Button("徒手攻击"+TransitActorName(target)+" · 动作",button))
                StartCoroutine(HostPunch(id,target));
        }
        GUI.enabled=old&&JarTurn;
        if(GUILayout.Button(j.Host.HasValue?"返回容器 · 魔法动作":"返回本体并结束法术 · 动作",button)&&!RecallSoul())
            history.Insert(0,"需要可用动作且返回目的地在100尺内。");
        GUI.enabled=old;GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
