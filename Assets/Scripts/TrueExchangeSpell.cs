using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    enum ExchangeKind {Creature,ToItem,FromItem}
    sealed class Exchange
    {
        public ExchangeKind Kind;
        public EquipmentObjectRecord Item;
        public GroundWeaponState Ground;
        public BeastRecord Body;
        public SummonedUnit Unit;
        public int Actor,Size,Ounces;
        public ObjectMaterial Material;
        public string Name;
        public long Until;
        public bool Permanent;
        public int? Enemy;
        public SpellGlobe Position=new SpellGlobe();
    }
    readonly List<Exchange> exchanges=new List<Exchange>();
    Exchange focusedExchange;
    int exchangeSize,exchangeMaterial,exchangeItem;
    string exchangeName="木雕",exchangeWeight="16";
    bool ReturningObject(int id)=>exchanges.Exists(e=>e.Kind==ExchangeKind.ToItem&&e.Actor==id);
    BeastRecord ExchangeBody(int actor)=>ExchangeUnit(actor)?.Body;
    Exchange ExchangeUnit(int id)=>exchanges.Find(e=>e.Unit!=null&&e.Unit.Id==id);
    bool UncontrolledForm(int id)=>ExchangeUnit(id)?.Permanent==true;
    bool HeldMorph(int actor)=>exchanges.Exists(e=>e.Kind==ExchangeKind.ToItem&&e.Position.Holder==actor);
    bool ValidExchangeItem(EquipmentObjectRecord item,out EquipmentPose pose)
    {
        pose=null;
        if(item==null||item.Destroyed||item.AnimatedActor.HasValue||item.PermanentMagic||item.Covered||
           !EquipmentObjectPose(item,out pose)||pose.Carrier.HasValue||pose.Scene!=map.SceneOf(0)||!ItemVisible(item,pose)||
           !InSpellPath(new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5)),1,30))return false;
        var ground=LooseGround(item);
        return ground!=null&&ground.Dropped&&!ground.Unavailable&&!ground.ContainedBy.HasValue;
    }
    void DrawExchangeTarget()
    {
        var d=greaterDraft;
        int mode=GUILayout.SelectionGrid((int)d.Kind,new[]{"生物变生物","生物变物件","物件变生物"},1,button);
        if(mode!=(int)d.Kind){d.Kind=(ExchangeKind)mode;d.Cell=null;}
        if(d.Kind==ExchangeKind.FromItem){
            SyncEquipmentObjects();
            GUILayout.Label("30尺内可见的非魔法落地物件",small);
            foreach(var item in equipmentObjects.Objects)
                if(ValidExchangeItem(item,out _)&&GUILayout.Button((item.Id==exchangeItem?"✓ ":"")+item.Name+" #"+item.Id+" · "+CreatureProfile.SizeNames[item.Size],button)){
                    exchangeItem=item.Id;d.Cell=null;
                }
            return;
        }
        bool self=GUILayout.SelectionGrid(d.Player?0:1,new[]{"玩家","木桩"},2,button)==0;
        if(self!=d.Player){d.Player=self;d.Cell=null;d.Willing=false;}
        d.Willing=GUILayout.Toggle(d.Willing,"目标自愿变形，放弃感知豁免",label);
        if(d.Kind!=ExchangeKind.ToItem)return;
        GUILayout.Label("物件名称 · 重量（整数盎司）",label);
        exchangeName=GUILayout.TextField(exchangeName,32,fieldStyle);exchangeWeight=IntegerField(exchangeWeight,false);
        exchangeSize=GUILayout.SelectionGrid(exchangeSize,CreatureProfile.SizeNames,3,button);
        exchangeMaterial=GUILayout.SelectionGrid(exchangeMaterial,new[]{"布料","水晶","木材","石材","铁","秘银","精金"},3,button);
    }
    void CaptureExchange(GreaterChoice p)
    {
        if(p.Retain){p.Kind=ExchangeKind.Creature;return;}
        if(p.Kind==ExchangeKind.Creature)return;
        var e=new Exchange{Kind=p.Kind,Actor=p.Player?0:-1,Material=(ObjectMaterial)exchangeMaterial,
            Size=exchangeSize,Name=exchangeName.Trim(),Item=equipmentObjects.Find(exchangeItem)};
        int.TryParse(exchangeWeight,out e.Ounces);p.Exchange=e;
    }
    SummonedUnit MakeExchangeUnit(BeastRecord f)
    {
        bool water=Array.IndexOf(f.actionNames??Array.Empty<string>(),"Water Breathing")>=0;
        bool both=Array.IndexOf(f.actionNames??Array.Empty<string>(),"Amphibious")>=0;
        return new SummonedUnit(nextSummonId,"完全变形 · "+BeastAttack.Find(f.name).Chinese,f.hp,f.armor,f.walk,
            BeastSizeIndex(f),1,f.swim,!water||both,water||both){CreatureType=GreaterBodyType(f.name),ChallengeEighths=(int)(f.challenge*8)};
    }
    bool ExchangeAnchor(GreaterChoice p,out Vector2Int origin)
    {
        origin=default;
        if(!ValidExchangeItem(p.Exchange.Item,out var pose))return false;
        origin=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));return true;
    }
    string ExchangeError(GreaterChoice p)
    {
        var e=p.Exchange;
        if(e.Kind==ExchangeKind.ToItem){
            if(e.Name==""||e.Ounces<1||e.Size<0||e.Size>EnsnareSize(e.Actor))return "请填写物件名称和正整数盎司，体型不能超过目标。";
            if(!PrisonReach(e.Actor)||!TransportFree(e.Actor)||Confined(e.Actor)||PlatformOf(e.Actor)!=null||ReturningObject(e.Actor))
                return "请选择30尺内可见且能单独落位的生物。";
            return "";
        }
        if(nextSummonId>=int.MaxValue||!ExchangeAnchor(p,out var origin))return "请选择30尺内可见的未被携带的非魔法物件。";
        var body=FindBeast(p.Name);
        if(body==null||body.fly>0||body.challenge>9||BeastAttack.Find(p.Name)==null||BeastSizeIndex(body)>e.Item.Size)
            return "形态CR不得超过9，体型不能大于原物件。";
        if(!p.Cell.HasValue||!BattleMap.Overlap(origin,1,p.Cell.Value,BeastSpaces(body))||!map.CanAddSummon(MakeExchangeUnit(body),p.Cell.Value))
            return "选择与原物件位置重叠的合法空位。";
        return "";
    }
    IEnumerator ApplyExchange(GreaterChoice p,int caster)
    {
        var e=p.Exchange;
        if(e.Kind==ExchangeKind.ToItem){
            if(ExcludedTarget(e.Actor))yield break;
            if(!p.Willing){
                var failed=new HashSet<int>();
                yield return RollMappedAbilitySave(e.Actor,0,RouteSaveDc(caster),failed,TrueTitle,3);
                if(!failed.Contains(e.Actor)||ExchangeError(p)!="")yield break;
            }
            if(!map.SceneBody(e.Actor,out e.Position.Cell,out _))yield break;
            e.Position.Scene=map.SceneOf(e.Actor);
            if(!map.SetActorScene(e.Actor,nextDemiplane++))yield break;
            if(e.Actor==0)combat.ObjectBody=true;else combat.ObjectMonster=true;
            e.Item=equipmentObjects.CreateProduct(EquipmentObjectKind.Generic,e.Name,0,e.Size,e.Ounces,new ObjectIntegrity(e.Size,e.Material));
        }else{
            e.Body=FindBeast(p.Name);e.Unit=MakeExchangeUnit(e.Body);e.Actor=e.Unit.Id;
            e.Ground=LooseGround(e.Item);
            var at=p.Cell.Value;
            e.Unit.Aquatic.TrySetSubmerged(e.Ground.Submerged,map.WaterCells(at,e.Unit.Spaces),e.Unit.Spaces*e.Unit.Spaces);
            if(!map.AddSummon(e.Unit,at))yield break;
            nextSummonId++;e.Ground.Unavailable=true;e.Item.AnimatedActor=e.Actor;
            e.Unit.SourceDamageReceived+=(source,amount)=>{
                if(e.Permanent&&source.HasValue&&source.Value!=e.Actor&&amount>0)e.Enemy=source;
            };
            e.Unit.DamageApplied+=packet=>{if(!e.Unit.Alive)RestoreExchange(e);};
        }
        e.Until=worldRounds+600;
        exchanges.Add(e);focusedExchange=e;
        concentrationSpell=TrueTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=e.Until;
        history.Insert(0,e.Kind==ExchangeKind.ToItem?"完全变形术 · "+TransitActorName(e.Actor)+"成为"+e.Name+"，可搬运或破坏。":
            "完全变形术 · "+e.Item.Name+"变为"+e.Unit.Name+"，可在召唤面板下达指令。");
    }
    void ReleaseExchangeGrip(Exchange e)
    {
        var g=e.Position;if(!g.Holder.HasValue)return;
        var weight=CurrentBodyWeight(g.Holder.Value);
        if(weight!=null)weight.SetStoredGear(Math.Max(0,weight.StoredGearOunces-e.Ounces));
        SetDownGlobe(g,g.Cell);
    }
    void RestoreExchange(Exchange e)
    {
        if(e==null||!exchanges.Contains(e))return;
        int spill=0;
        if(e.Kind==ExchangeKind.ToItem){
            var g=e.Position;ReleaseExchangeGrip(e);
            if(!map.RestoreSceneBody(e.Actor,g.Scene,g.Cell,out bool shared))return;
            if(e.Actor==0)combat.ObjectBody=false;else combat.ObjectMonster=false;
            map.RestoreSceneWater(e.Actor,WeaponFallsInWater(g.Cell,1));
            if(shared)ObserveForcedSharedStop(e.Actor);
            e.Item.Place=EquipmentObjectPlace.Unavailable;
            if(e.Item.Destroyed)spill=(int)Math.Min(int.MaxValue,e.Item.Integrity.LastOverflow);
        }else{
            int scene=map.SceneOf(e.Actor);var cell=new Vector2Int(e.Unit.X,e.Unit.Y);
            e.Item.AnimatedActor=null;e.Ground.Reset();
            e.Ground.Drop(cell.x,cell.y,e.Unit.Spaces,e.Unit.Aquatic.Submerged||WeaponFallsInWater(cell,e.Unit.Spaces));
            e.Ground.Scene=scene;e.Ground.Unavailable=false;
            map.RemoveSummon(e.Actor);summonTurns.Reconcile();
        }
        exchanges.Remove(e);
        if(focusedExchange==e){
            focusedExchange=null;
            if(concentrationSpell==TrueTitle){concentrationSpell="";concentrationExpiresWorld=-1;dispelFocus=null;}
        }
        if(spill>0){
            if(e.Actor==0)combat.ApplyPlayerDamage(spill);else combat.ApplyDamage(spill);
        }
        if(e.Actor==0)map.ViewActorScene(0);
        history.Insert(0,"完全变形术 · "+e.Item.Name+"对应的原形恢复。"+(spill>0?"原形承受溢出伤害 "+spill+"。":""));
    }
    void TickExchanges()
    {
        if(exchanges.Count==0)return;
        foreach(var e in new List<Exchange>(exchanges)){
            if(e.Kind==ExchangeKind.ToItem){
                var g=e.Position;
                if(g.Holder.HasValue){
                    int id=g.Holder.Value;
                    if(!LaughterAlive(id)||!HidingObserverAwake(id)||CurrentBeastBody(id)!=null)ReleaseExchangeGrip(e);
                    else CarryGlobe(g,id);
                }
            }
            if(e.Item.Destroyed||e.Item.Place==EquipmentObjectPlace.Unavailable||e.Unit!=null&&!e.Unit.Alive){RestoreExchange(e);continue;}
            if(e.Permanent)continue;
            if(focusedExchange!=e||concentrationSpell!=TrueTitle){RestoreExchange(e);continue;}
            if(worldRounds<e.Until||combat.PlayerHp==0||combat.PlayerDead||combat.ConditionIncapacitated(true))continue;
            e.Permanent=true;focusedExchange=null;e.Unit?.ClearOrders();dispelFocus=null;
            concentrationSpell="";concentrationExpiresWorld=-1;
            history.Insert(0,"完全变形术 · 已专注满一小时，持续至解除。"+(e.Unit!=null?"新生物脱离控制，遭到伤害会自卫。":""));
        }
    }
    void ResetExchanges()
    {
        foreach(var e in exchanges){
            ReleaseExchangeGrip(e);
            if(e.Unit!=null){e.Item.AnimatedActor=null;e.Ground.Unavailable=false;}
            else e.Item.Place=EquipmentObjectPlace.Unavailable;
        }
        combat.ObjectBody=combat.ObjectMonster=false;
        exchanges.Clear();focusedExchange=null;
    }
    bool TakeExchange(Exchange e,int id)
    {
        var g=e.Position;var w=CurrentBodyWeight(id);
        if(w==null||!GlobeReady(id)||!GlobeWithinReach(g,id)||ReturningObject(id))return false;
        if(g.Holder==id){
            if(!SpendGlobeInteraction(id))return false;
            ReleaseExchangeGrip(e);return true;
        }
        if(g.Holder.HasValue||!CanTakeGlobe(id)||WeaponFallsInWater(g.Cell,1)&&!ActorDiving(id)||
            !CarryingRules.CanCarryOunces(TransformationAbility(id,0),EnsnareSize(id),w.GearOunces,e.Ounces)||
            !SpendGlobeInteraction(id))return false;
        w.SetStoredGear(w.StoredGearOunces+e.Ounces);CarryGlobe(g,id);return true;
    }
    void DrawExchanges(int actor)
    {
        foreach(var e in exchanges)if(e.Kind==ExchangeKind.ToItem&&e.Position.Scene==map.Scene){
            GUILayout.Label(e.Name+" · HP "+e.Item.Integrity.Hp+" · "+WeightUnits.Format(e.Ounces),small);
            if(GlobeWithinReach(e.Position,actor)&&GUILayout.Button(e.Position.Holder==actor?"放下变形物件":"拾起变形物件",button)&&!TakeExchange(e,actor))
                history.Insert(0,"请检查空手、负重、潜水状态和物件交互资源。");
        }
    }
    IEnumerator DefendExchange(SummonedUnit u)
    {
        var e=ExchangeUnit(u.Id);
        if(!e.Enemy.HasValue||!SummonTarget(e.Enemy.Value,out var target,out int width,out _)||!map.SameScene(u.Id,e.Enemy.Value)){
            u.Dodge();yield break;
        }
        int id=e.Enemy.Value;
        int reach=BeastAttack.Find(e.Body.name).Reach;
        for(int step=0;step<20&&u.Alive;step++){
            var from=new Vector2Int(u.X,u.Y);int best=BattleMap.BodyDistance(from,u.Spaces,target,width);var dest=from;
            if(best<=reach){yield return ResolveSpiritAttack(u,id);yield break;}
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var at=from+new Vector2Int(x,y);int d=BattleMap.BodyDistance(at,u.Spaces,target,width);
                if(d<best&&map.CanMoveSummon(u.Id,at)){dest=at;best=d;}
            }
            if(dest==from)break;
            yield return MoveSpiritWithReactions(u,dest);
            if(u.X==from.x&&u.Y==from.y)break;
        }
        if(u.Alive)u.Dodge();
    }
}
