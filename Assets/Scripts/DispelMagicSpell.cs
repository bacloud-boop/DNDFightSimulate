using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string DispelName="Dispel Magic";
    sealed class Dispelling
    {
        public bool NinthOnly;
        public int? Actor;
        public EquipmentObjectRecord Item;
        public string Key,Label;
        public Vector2Int Point;
        public int Spaces=1,Scene;
        public Func<bool> Present;
        public int Level;
        public Action Remove;
    }
    sealed class FocusOrigin
    {
        public DirectSpell Spell;
        public int Level,Scene;
        public readonly HashSet<int> Bodies=new HashSet<int>();
        public Vector2Int Point;
        public bool MovesWithCaster;
        public int Item;
    }
    FocusOrigin dispelFocus;
    readonly Dictionary<(string,int),int> dispelLevels=new Dictionary<(string,int),int>();
    int dispelTab,dispelActor=-1;
    string dispelKey="";
    EquipmentObjectRecord dispelItem;
    void ResetDispel()
    {
        dispelLevels.Clear();dispelFocus=null;dispelTab=0;dispelActor=-1;dispelItem=null;dispelKey="";
    }
    int AppliedLevel(string name,int id)
    {
        if(dispelLevels.TryGetValue((name,id),out int level))return level;
        return DirectSpell.Find(name)?.Level??0;
    }
    // Record only the slot. Existence and removal are always queried on the
    // live effect owner, so a consumed ward cannot reappear in the UI.
    void RememberDispelLevel(DirectSpell spell,bool self,int slot)
    {
        if(spell.Level==0||spell.Name==DispelName)return;
        void Remember(int id){if(spellExclusion==null||!spellExclusion.Protected.Contains(id))dispelLevels[(spell.Name,id)]=slot;}
        switch(spell.Name){
            case "Water Walk":foreach(int id in waterWalkTargets)Remember(id);break;
            case "Water Breathing":
                if(waterBreathingPlayer)Remember(0);
                if(waterBreathingMonster)Remember(-1);
                foreach(int id in selectedWaterBreathingSummons)Remember(id);break;
            case "Freedom of Movement":foreach(int id in freedomTargets)Remember(id);break;
            case "Jump":case "Longstrider":Remember(self?0:-1);if(directBothTargets)Remember(self?-1:0);break;
            case "Mage Armor":case "Death Ward":case "Protection from Poison":Remember(self?0:-1);break;
            case "Warding Bond":Remember(bondTarget);Remember(0);break;
            case "Feign Death":Remember(feignTarget);break;
            case "Regenerate":Remember(regenerateTarget);break;
            case "True Seeing":case "Darkvision":case "Barkskin":Remember(self?0:-1);break;
            case "Magic Weapon":Remember(PlayerWeaponObject(selectedWeapon));break;
            case "Sanctuary":Remember(sanctuaryTarget);break;
            case "Mind Blank":Remember(mindTarget);break;
            case "Magic Mouth":case "Mirror Image":case "Armor of Agathys":case "Fire Shield":
            case "Divine Favor":case "See Invisibility":case BlinkName:case MeldName:case HutName:Remember(0);break;
        }
    }
    void RecordNewFocus(DirectSpell spell,bool self,int slot)
    {
        if(!IsConcentrating||minuteCast!=null||concentrationSpell.Contains("施法中")||spell.Name==DispelName)return;
        var f=new FocusOrigin{Spell=spell,Level=spell.Level==0?0:slot,Scene=map.SceneOf(0),Point=map.Player};
        if(spell.Range>0&&VisionPoint(out var p))f.Point=p;
        switch(spell.Name){
            case "Heat Metal":f.Item=heatObject;break;
            case "Elemental Weapon":f.Item=elementalObject;break;
            case "Bless":case "Bane":case "Invisibility":case "Enhance Ability":
                f.Bodies.Add(self?0:-1);if(directBothTargets)f.Bodies.Add(self?-1:0);break;
            case "Haste":f.Bodies.Add(hasteTarget);break;
            case "Slow":foreach(int id in slowedActors.Keys)f.Bodies.Add(id);break;
            case BestowName:if(focusedCurse!=null)f.Bodies.Add(focusedCurse.Actor);break;
            case "Heroism":foreach(int id in heroismTargets)f.Bodies.Add(id);break;
            case "Hold Person":case "Hold Monster":case "Hex":case "Hunter's Mark":
            case "Guidance":case "Resistance":case "Protection from Energy":case "Shield of Faith":
            case "Ray of Enfeeblement":case "Enlarge/Reduce":case "Greater Invisibility":case "Stoneskin":
            case "Mind Spike":case "Faerie Fire":case "Polymorph":case "Witch Bolt":
                if(spell.Name!="Faerie Fire")f.Bodies.Add(self?0:-1);
                break;
            case InvulnerabilityName:if(fixedGlobe!=null)f.Point=fixedGlobe.Origin;break;
            default:
                if(spell.Range==0){f.MovesWithCaster=true;f.Bodies.Add(0);}
                else if(spell.Range==5)f.Bodies.Add(DirectTouchTarget(spell.Name,self));
                break;
        }
        dispelFocus=f;
    }
    Dispelling CurrentDispelTarget()
    {
        if(dispelTab==2)return FieldDispels().Find(e=>e.Key==dispelKey);
        if(dispelTab==1)return dispelItem==null?null:new Dispelling{Item=dispelItem,Label=dispelItem.Name};
        return new Dispelling{Actor=dispelActor,Label=TransitActorName(dispelActor)};
    }
    bool DispelPosition(Dispelling target,out Vector2Int point,out int spaces)
    {
        point=default(Vector2Int);spaces=1;
        if(target==null||target.Present?.Invoke()==false)return false;
        if(target.Actor.HasValue){
            int id=target.Actor.Value;
            if(!map.SameScene(0,id)||!LaughterAlive(id)||id!=0&&!LocationKnown(0,id))return false;
            return map.MovementBody(id,out point,out spaces);
        }
        if(target.Item!=null){
            if(target.Item.Destroyed||!EquipmentObjectPose(target.Item,out var pose)||pose.Melded||pose.Hidden||
                pose.Scene!=map.SceneOf(0)||pose.InternalContainer.HasValue)return false;
            point=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));
            return true;
        }
        point=target.Point;spaces=target.Spaces;return target.Scene==map.SceneOf(0);
    }
    string DispelError(Dispelling target)
    {
        if(!DispelPosition(target,out var p,out int n))return "请选择当前场景内的生物、装备或持续法术。";
        if(target.NinthOnly&&directSlotLevel<9)return "解除禁锢术必须使用九环解除魔法。";
        if(target.Actor==0)return "";
        return InSpellPath(p,n,120,false)?"":"目标必须在120尺内且施法路径畅通。";
    }
    void DrawDispelChoices()
    {
        dispelTab=GUILayout.SelectionGrid(dispelTab,new[]{"生物","装备","魔法效应"},3,button);
        if(dispelTab==0){
            foreach(int id in BreathActors()){
                if(id!=0&&!LocationKnown(0,id))continue;
                if(GUILayout.Button((dispelActor==id?"✓ ":"")+TransitActorName(id),button))dispelActor=id;
            }
        }else if(dispelTab==1){
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects){
                if(item.Destroyed||!EquipmentObjectPose(item,out var p)||p.Scene!=map.Scene||p.Hidden||p.Melded)continue;
                if(GUILayout.Button((dispelItem==item?"✓ ":"")+item.Name+" · "+p.Location,button))dispelItem=item;
            }
        }else{
            var list=FieldDispels();
            if(list.Count==0)GUILayout.Label("没有可单独指定的持续法术。",small);
            foreach(var entry in list)if(GUILayout.Button((dispelKey==entry.Key?"✓ ":"")+entry.Label+
                " · "+entry.Level+"环 · "+(entry.Point.x+1)+"列"+(entry.Point.y+1)+"行",button))dispelKey=entry.Key;
        }
        GUILayout.Label("对生物或装备逐项解除。仅选择魔法效应时只解除该次施法。永久魔法装备自身属性不受影响。",small);
    }
    sealed class DispelCheck {public bool Passed;}
    IEnumerator CheckDispel(int caster,int slot,int level,string title,DispelCheck result)
    {
        result.Passed=level<=slot;
        if(result.Passed)return null;
        return RollDispel(caster,level,title,result);
    }
    IEnumerator RollDispel(int caster,int level,string title,DispelCheck result)
    {
        int a=SpellAbilityIndex(caster);
        bool high=Foresight(0)||checkBuff.Advantage(true,a,worldRounds)||SizeStrengthAdvantage(true,a);
        bool low=MentalDisadvantage(true)||combat.PlayerPoisoned||FearDisadvantage(true)||CursedAbility(0,a)||
            HeatDisadvantage(0)||ResurrectionD20Disadvantage(true)||SizeStrengthDisadvantage(true,a)||
            RayStrengthDisadvantage(true,a)||ArmorD20Disadvantage(true,a)||mark.CheckDisadvantage(true,a);
        var check=RollD20Test(true,high,low,a);
        var replacement=new GlibnessCheck();
        yield return ChooseGlibnessCheck(a,check.Value,replacement);
        int modifier=AcidSplash.Modifier(attributes[a])+PlayerAquaticD20Penalty;
        int penalty=StaticPenalty(0);
        if(penalty>0)yield return ShowStaticPenalty(0,penalty);
        int total=replacement.Die+modifier-penalty,dc=10+level;
        result.Passed=total>=dc;
        dice="解除魔法 · "+title+" · "+PlayerAttributes.Names[a]+"检定";
        string detail=replacement.Die+" + ("+modifier+")"+(penalty>0?" − "+penalty:"")+" = "+total+" / DC "+dc+(result.Passed?" · 成功":" · 失败");
        yield return PresentRoll(20,check.Dice,detail);
        history.Insert(0,"解除魔法 · "+title+" · "+detail);
    }
    IEnumerator CastDispel(Dispelling target,int caster,int slot)
    {
        if(DispelError(target)!=""){history.Insert(0,"解除魔法的目标已失效。");yield break;}
        var list=new List<Dispelling>();
        if(target.Actor.HasValue){
            int id=target.Actor.Value;
            if(ExcludedTarget(id))yield break;
            ObserveStoppedTarget(0,id);
            BodyDispels(id,list);
        }else if(target.Item!=null){
            if(ExcludedObject(target.Item.Id))yield break;
            ObserveStoppedObject(target.Item);
            ItemDispels(target.Item,list);
        }else{
            if(target.Key!="focus:Globe of Invulnerability"&&ExcludedCell(target.Point))yield break;
            list.Add(target);
        }
        if(list.Count==0){history.Insert(0,"解除魔法 · "+target.Label+"没有可解除的持续法术。");yield break;}
        int count=0;
        foreach(var e in list){
            if(e.NinthOnly&&slot!=9||e.Present?.Invoke()==false)continue;
            var r=new DispelCheck();
            yield return CheckDispel(caster,slot,e.Level,e.Label,r);
            if(!r.Passed||e.Present?.Invoke()==false)continue;
            e.Remove();count++;
            history.Insert(0,"解除魔法 · "+e.Label+"（"+e.Level+"环）"+(e.Level<=slot?"自动解除":"检定通过，已解除")+"。");
        }
        if(endedAnimalShapeCasts.Count>0)yield return RestoreEndedAnimalShapes();
        RefreshAidEffects();RefreshConcentration();RefreshContinualFlames();RefreshLightSpell();
        ObserveWaterBreathing();SyncTimedBuffs();CheckBattleOutcome();
        dice="解除魔法 · "+target.Label+" · 已解除"+count+"项";
    }
}
