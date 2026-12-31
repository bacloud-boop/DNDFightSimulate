using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string PotSpell="Tasha's Bubbling Cauldron";
    enum Elixir {Healing,Greater,Water,Resistance,Strength,Growth,Friendship,Poison}
    static readonly string[] brewNames={"治疗","强效治疗","水下呼吸","抗性","丘陵巨人力量","成长","动物友谊","毒药"};
    sealed class Cauldron
    {
        public SpellGlobe Position;
        public Elixir Kind;
        public int Left,Slot;
        public long End;
    }
    sealed class Vial
    {
        public readonly SpellGlobe Position=new SpellGlobe();
        public Elixir Kind;
        public int Number;
    }
    sealed class PotionEffects
    {
        public long Water,Strength,Poison;
        public readonly long[] Resistance=new long[13];
    }
    Cauldron cauldron;
    readonly List<Vial> bottles=new List<Vial>();
    readonly Dictionary<int,PotionEffects> drinks=new Dictionary<int,PotionEffects>();
    readonly HashSet<int> potionAnimals=new HashSet<int>();
    readonly GridInput potInput=new GridInput();
    Elixir brewKind;
    int vialSerial;
    void ResetPotions()
    {
        cauldron=null;bottles.Clear();drinks.Clear();potionAnimals.Clear();vialSerial=0;
    }
    bool PotPresent=>cauldron!=null&&worldRounds<cauldron.End&&cauldron.Left>0;
    bool PotOnMap=>PotPresent&&cauldron.Position.Scene==map.Scene&&!AntiCell(map.Scene,cauldron.Position.Cell,1);
    bool PotionWater(int id)=>drinks.TryGetValue(id,out var buff)&&worldRounds<buff.Water&&!AntiActor(id);
    bool PotionResistance(int id,int type)=>type>=0&&type<13&&drinks.TryGetValue(id,out var buff)&&worldRounds<buff.Resistance[type]&&!AntiActor(id);
    bool PotionPoison(int id)=>drinks.TryGetValue(id,out var buff)&&worldRounds<buff.Poison;
    int DrinkerAbility(int id,int ability,int score)=>ability==0&&score<21&&drinks.TryGetValue(id,out var buff)&&
        buff.Strength>worldRounds&&!AntiActor(id)?21:score;
    void DrawPot()
    {
        brewKind=(Elixir)GUILayout.SelectionGrid((int)brewKind,brewNames,2,button);
        DrawGridInput(potInput,"相邻空地");
        GUILayout.Label("每次选择一种。自己或盟友可在5尺内用附赠动作取一瓶，需空手。已取出的药瓶可保留至饮用或再次施放本法术。",small);
        if(brewKind==Elixir.Resistance)GUILayout.Label("饮用时投1d10决定抗性类型。",small);
        if(brewKind==Elixir.Growth)GUILayout.Label("成长药水当前支持玩家与木桩，须有合法落位且场上没有其他变巨／缩小效果。",small);
    }
    Cauldron PickPot()=>new Cauldron{Kind=brewKind,Position=new SpellGlobe{Cell=potInput.Cell,Scene=map.SceneOf(0)}};
    string PotError(Cauldron c)
    {
        var cell=c.Position.Cell;
        if(c.Position.Scene!=map.SceneOf(0)||!InSpellPath(cell,1,5,false)||map.IsWater(cell)&&!FrozenCell(cell)||
            WallAt(cell,1)||!map.CanPlaceSummon(cell,1))return "请选择5尺内可放置坩埚的空地。";
        return worldRounds>long.MaxValue-100?"超出训练场时钟。":"";
    }
    void Brew(Cauldron c,int caster,int slot)
    {
        if(PotError(c)!="")return;
        bottles.Clear();potionAnimals.Clear();cauldron=c;
        c.End=worldRounds+100;c.Slot=slot;
        c.Left=Math.Max(1,AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)]));
        history.Insert(0,"塔莎泡泡坩埚 · "+brewNames[(int)c.Kind]+" · 共"+c.Left+"瓶。");
    }
    bool PayPotionBonus(int id)
    {
        if(rolling||reactionPending||!GlobeReady(id))return false;
        if(id==0)return combat.TryUseAftermathBonusAction();
        if(id==BattleMap.RescueId)return RescueTurnAllowed&&rescueCarrier.TryUseBonusAction();
        var unit=FindSummon(id);
        return unit!=null&&summonTurns.Current==unit&&unit.TryUseBonus();
    }
    bool FillVial(int id)
    {
        if(!PotOnMap||!HidingAllies(0,id)||!GlobeWithinReach(cauldron.Position,id)||
            !CanTakeGlobe(id)||!PayPotionBonus(id))return false;
        var vial=new Vial{Kind=cauldron.Kind,Number=++vialSerial};
        CarryGlobe(vial.Position,id);bottles.Add(vial);
        history.Insert(0,TransitActorName(id)+"取走一瓶"+brewNames[(int)vial.Kind]+"药水。");
        if(--cauldron.Left==0)cauldron=null;
        return true;
    }
    bool MoveVial(Vial vial,int actor,int? recipient)
    {
        if(rolling||!bottles.Contains(vial)||!GlobeReady(actor))return false;
        var p=vial.Position;
        if(!GlobeWithinReach(p,actor))return false;
        if(p.Holder.HasValue){
            if(recipient.HasValue&&!CanPassGlobe(actor,recipient.Value))return false;
        }else if(recipient!=actor||!CanTakeGlobe(actor)||
            !p.Inside.HasValue&&WeaponFallsInWater(p.Cell,1)&&!ActorDiving(actor))return false;
        if(!SpendGlobeInteraction(actor))return false;
        if(recipient.HasValue)CarryGlobe(p,recipient.Value);
        else {CarryGlobe(p,actor);SetDownGlobe(p,p.Cell);}
        return true;
    }
    void RefreshVials()
    {
        if(!PotPresent)cauldron=null;
        if(sizeChange.FromPotion&&worldRounds>=sizeChange.Expires)EndSizeChange();
        foreach(var vial in bottles){
            var p=vial.Position;
            if(p.Holder.HasValue){
                int id=p.Holder.Value;
                bool same=ReferenceEquals(p.Body,FriendsIdentity(id));
                if(same)CarryGlobe(p,id);
                if(!same||!LaughterAlive(id)||!HidingObserverAwake(id)||CurrentBeastBody(id)!=null)
                    SetDownGlobe(p,p.Cell);
            }
            if(!p.Holder.HasValue&&p.Inside.HasValue){
                int host=p.Inside.Value;
                if(GlobeBody(host,out var cell,out int n)){p.Cell=cell;p.Scene=map.SceneOf(host);}
                if(!map.IsContained(host==-1))p.Inside=null;
            }
        }
    }
    bool PotionAnimal(int id,int actor)
    {
        return CharmBeast(id)&&LaughterAlive(id)&&map.SameScene(actor,id)&&
            GlobeBody(id,out var p,out int n)&&GlobeBody(actor,out var from,out int size)&&
            BattleMap.BodyDistance(from,size,p,n)<=30&&!WallAttackBlocked(actor,id)&&
            (actor==0?CharmCanSelect(id,"Animal Friendship"):actor==BattleMap.RescueId?LocationKnown(actor,id):FindSummon(actor) is SummonedUnit u&&SpiritSees(u,id,p,n));
    }
    bool GrowthAnchor(int id,out Vector2Int anchor)
    {
        anchor=default;
        if(id!=0&&id!=-1||sizeChange.Present||sizeRestorePending||!SizeChangeRecoveryLegal(id==0,1))return false;
        int original=BaseCreatureSize(id==0);
        return original<5&&FindSizePlacement(id==0,CreatureProfile.SpacesForSize(original+1),SizeRecovery(id==0,original,1),out anchor);
    }
    bool CanDose(int actor,int target,Vial vial)
    {
        if(!bottles.Contains(vial)||vial.Position.Holder!=actor||!GlobeReady(actor)||!LaughterAlive(target)||
            !map.SameScene(actor,target)||AntiActor(actor)||AntiActor(target)||worldRounds>long.MaxValue-14400||
            actor!=target&&(!HealingHandsCanTouch(actor,target)||!ShellTouchAllowed(actor,target)||WallAttackBlocked(actor,target)))return false;
        if(vial.Kind==Elixir.Growth)return GrowthAnchor(target,out _);
        if(vial.Kind!=Elixir.Friendship)return true;
        if(actor!=target||potionAnimals.Count<1||potionAnimals.Count>3)return false;
        foreach(int id in potionAnimals)if(!PotionAnimal(id,target))return false;
        return true;
    }
    IEnumerator DrinkPotion(Vial vial,int actor,int target)
    {
        if(!CanDose(actor,target,vial)||!PayPotionBonus(actor))yield break;
        bottles.Remove(vial);rolling=true;
        try{
            if(!drinks.TryGetValue(target,out var buff))drinks.Add(target,buff=new PotionEffects());
            string title=TransitActorName(target)+" · "+brewNames[(int)vial.Kind]+"药水";
            switch(vial.Kind){
                case Elixir.Healing:case Elixir.Greater:case Elixir.Poison:
                    bool poison=vial.Kind==Elixir.Poison;
                    int count=vial.Kind==Elixir.Healing?2:4,sides=poison?6:4,sum=poison?0:count;
                    int[] rolls=new int[count];
                    for(int i=0;i<count;i++){rolls[i]=UnityEngine.Random.Range(1,sides+1);sum+=rolls[i];}
                    yield return PresentRoll(sides,rolls,title+" · "+sum);
                    if(!poison){
                        int amount=HealRegenerationTarget(target,RollHealingAmount(target,sum,count*5));
                        history.Insert(0,title+" · 恢复"+amount+" HP。");
                    }else{
                        ApplyMappedAreaDamage(target,actor,sum,9,title,creatureSource:false,spellDamage:false);
                        if(LaughterAlive(target)&&!ResistsPoison(target)){
                            var failed=new HashSet<int>();
                            yield return RollMappedAbilitySave(target,actor,13,failed,title,2,avoidsPoisoned:true,magical:false);
                            if(failed.Contains(target))buff.Poison=worldRounds+600;
                        }
                        CheckBattleOutcome();
                    }
                    break;
                case Elixir.Water:buff.Water=worldRounds+14400;ObserveWaterBreathing();history.Insert(0,title+" · 持续24小时。");break;
                case Elixir.Resistance:
                    int die=UnityEngine.Random.Range(1,11);
                    buff.Resistance[die+2]=worldRounds+600;
                    yield return PresentRoll(10,new[]{die},title+" · "+DamageTypes.Names[die+2]+"抗性1小时");
                    history.Insert(0,title+" · "+DamageTypes.Names[die+2]+"抗性1小时。");break;
                case Elixir.Strength:
                    if(TransformationAbility(target,0)<21){
                        buff.Strength=worldRounds+600;history.Insert(0,title+" · 力量21，持续1小时。");
                    }else history.Insert(0,title+" · 力量已经达到21。");
                    break;
                case Elixir.Growth:
                    if(GrowthAnchor(target,out var anchor))yield return ResolveSizeChange(target==0,0,1,true,anchor,true);
                    break;
                case Elixir.Friendship:
                    var animals=new List<int>(potionAnimals);potionAnimals.Clear();
                    foreach(int id in animals){
                        if(!PotionAnimal(id,target)||NewCharmImmune(id,target))continue;
                        var failures=new HashSet<int>();
                        yield return RollMappedAbilitySave(id,target,13,failures,"化兽为友",3,avoidsCharmed:true);
                        if(failures.Contains(id)){
                            var effect=charms.Add("化兽为友",target,id,worldRounds,14400,false,false);
                            if(effect!=null)effect.Slot=3;
                        }
                    }
                    break;
            }
            SyncTimedBuffs();
        }finally{rolling=false;}
    }

    void DrawBottles(int id)
    {
        if(!PotPresent&&bottles.Count==0&&!drinks.ContainsKey(id))return;
        if(drinks.TryGetValue(id,out var status)){
            if(PotionWater(id))GUILayout.Label("水下呼吸药水 · 剩余"+(status.Water-worldRounds)+"轮",small);
            if(status.Strength>worldRounds)GUILayout.Label("丘陵巨人力量 · 剩余"+(status.Strength-worldRounds)+"轮",small);
            for(int i=3;i<=12;i++)if(PotionResistance(id,i))GUILayout.Label(DamageTypes.Names[i]+"抗性药水 · 剩余"+(status.Resistance[i]-worldRounds)+"轮",small);
        }
        if(PotOnMap){
            GUILayout.Label("坩埚 · "+brewNames[(int)cauldron.Kind]+" · "+cauldron.Left+"瓶 · 剩余"+(cauldron.End-worldRounds)+"轮",small);
            if(GlobeWithinReach(cauldron.Position,id)&&GUILayout.Button("取一瓶 · 附赠动作",button)&&!FillVial(id))
                history.Insert(0,"取药需要盟友在自己的回合内有空手与附赠动作。");
        }
        if(!GlobeReady(id))return;
        foreach(var vial in bottles.ToArray()){
            var pos=vial.Position;
            if(!GlobeWithinReach(pos,id))continue;
            string name=brewNames[(int)vial.Kind]+"药水 #"+vial.Number;
            if(!pos.Holder.HasValue){
                if(GUILayout.Button("拾取"+name+" · 物件交互",button)&&!MoveVial(vial,id,id))
                    history.Insert(0,"需要空手与物件交互，水下药瓶须潜水拾取。");
                continue;
            }
            GUILayout.Label(name,small);
            if(vial.Kind==Elixir.Friendship){
                GUILayout.Label("选择1至3只30尺内可见野兽 · 感知DC 13",small);
                foreach(int animal in BreathActors())if(PotionAnimal(animal,id)){
                    if(GUILayout.Toggle(potionAnimals.Contains(animal),TransitActorName(animal),label))potionAnimals.Add(animal);
                    else potionAnimals.Remove(animal);
                }
                if(GUILayout.Button("清空药水目标",button))potionAnimals.Clear();
            }
            bool old=GUI.enabled;
            foreach(int target in BreathActors()){
                if(target!=id&&!HealingHandsCanTouch(id,target))continue;
                GUI.enabled=old&&!rolling&&CanDose(id,target,vial);
                if(GUILayout.Button((target==id?"饮用":"喂给"+TransitActorName(target))+" · 附赠动作",button)){
                    StartCoroutine(DrinkPotion(vial,id,target));GUI.enabled=old;return;
                }
                GUI.enabled=old;
                if(CanPassGlobe(id,target)&&GUILayout.Button("转交"+TransitActorName(target)+" · 物件交互",button)){
                    MoveVial(vial,id,target);return;
                }
            }
            if(GUILayout.Button("放下药瓶 · 物件交互",button))MoveVial(vial,id,null);
        }
    }
    void DrawPotMap(Rect board)
    {
        if(PotOnMap)GUI.Label(CellRect(board,cauldron.Position.Cell),"锅",centered);
        foreach(var v in bottles)if(!v.Position.Holder.HasValue&&!v.Position.Inside.HasValue&&v.Position.Scene==map.Scene)
            GUI.Label(CellRect(board,v.Position.Cell),"药",centered);
    }
}
