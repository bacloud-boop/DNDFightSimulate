using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    string ObjectAura(EquipmentObjectRecord item)
    {
        var sign=Signature(item.Id,true);
        if(Sequestered(item)||sign?.ProtectedUntil>worldRounds)return "";
        if(sign!=null&&sign.HasAura(worldRounds))return sign.Appearance==0?"":AuraSchools[sign.Appearance];
        var schools=new List<string>();
        if(MarkedForRecall(item))schools.Add("咒法");
        if(performances.Exists(e=>e.Object==item&&(e.Repeat||e.Ends==0||worldRounds<e.Ends)))schools.Add("幻术");
        if(continualFlame.Effective(item.Id)!=null||objectLight.Active(worldRounds)&&objectLight.ObjectId==item.Id)
            schools.Add("塑能");
        if(activeWonders.Exists(w=>w.Item==item&&LiveWonder(w))||EnchantedWeaponAttack(item.Id)>0||heatMetal.Active(worldRounds)&&heatMetal.ObjectId==item.Id||
            item.Owner==0&&item.Kind==EquipmentObjectKind.Weapon&&shillelagh.Applies(item.InventoryKey,worldRounds))
            schools.Add("变化");
        if(schools.Count==0&&item.PermanentMagic)return "魔法物品";
        return string.Join("、",schools);
    }
    string BodyAura(int actor)
    {
        if(ConcealedFromSensor(actor))return "";
        var schools=new HashSet<string>();
        if(Signature(actor)?.HasAura(worldRounds)==true||IntrinsicInvisible(actor)||BelievesPhantasm(actor)||VisibleLook(actor)!=null)schools.Add("幻术");
        if(TonguesActive(actor)||actor==0&&(SpeaksToAnimals||ThoughtsActive)||Foresight(actor)||channels.Exists(c=>c.Until>worldRounds&&c.Members.Exists(m=>m.Id==actor&&SameContact(m))))schools.Add("预言");
        if(MovementFreedom(actor))schools.Add("防护");
        if(Muddled(actor)||Befuddled(actor)||CharmedBy(actor,0))schools.Add("附魔");
        if(GazeAura(actor)||LeadingCurse(actor)!=null||infections.Exists(x=>x.Actor==actor&&InfectionPresent(x))||Feigning(actor))schools.Add("死灵");
        if(actor==0&&activeWonders.Exists(w=>w.Option.OnCaster&&LiveWonder(w))||regeneration.Active(actor,worldRounds)||Petrified(actor)||FormReplacesStatistics(actor)||
            FindSummon(actor)?.WaterBreathingExpires>worldRounds)schools.Add("变化");
        if(actor==0||actor==-1){
            bool player=actor==0;
            if(deathWard.Active(player,worldRounds)||poisonProtection.Active(player,worldRounds)||
                mageArmor.BaseArmor(player,10,worldRounds)>0||aidEffects.ActiveBonus(player,worldRounds)>0||
                player&&agathys.Retaliation(worldRounds,combat.PlayerTemporaryHp,true)>0)schools.Add("防护");
            if(WaterBreathingActive(player)||jumpEffect.Active(player,worldRounds)||vision.SpellRange(player,worldRounds)>0||
                timedBuffs.ArmorFloor(player,worldRounds)>0||timedBuffs.SpeedBonus(player,worldRounds)>0)schools.Add("变化");
            if(senses.TrueSight(player,worldRounds))schools.Add("预言");
            if(player&&timedBuffs.DivineActive(worldRounds))schools.Add("塑能");
        }
        return string.Join("、",schools);
    }
    bool ReadAuras(List<string> details)
    {
        bool any=false;
        foreach(int actor in BreathActors()){
            if(!map.SceneBody(actor,out var p,out int n)||!SurveyRange(p,n))continue;
            string aura=BodyAura(actor);
            if(aura=="")continue;
            any=true;
            if(details==null)return true;
            if(actor==0?CanSeeOwnBody():actor==-1?PlayerSeesMonster:VisibilityAt(true,p,n)<2)
                details.Add(TransitActorName(actor)+" · "+aura);
        }
        foreach(var item in equipmentObjects.Objects){
            if(item.Destroyed||!EquipmentObjectPose(item,out var pose)||pose.Scene!=map.Scene||ItemDistance(pose)>30)continue;
            var cell=new Vector2Int(Mathf.RoundToInt((float)pose.X/5),Mathf.RoundToInt((float)pose.Y/5));
            if(!SurveyRange(cell,1))continue;
            string aura=ObjectAura(item);
            if(aura=="")continue;
            any=true;
            if(details==null)return true;
            if(ItemVisible(item,pose))details.Add(item.Name+" #"+item.Id+" · "+aura);
        }
        foreach(var g in globes){
            if(g.Scene!=map.Scene||g.Until<=worldRounds||!SurveyRange(g.Cell,1))continue;
            any=true;
            if(details==null)return true;
            if(g.Inside==InsideActor(map,0)&&VisibilityAt(true,g.Cell,1)<2)details.Add(g.Title+" · 塑能");
        }
        foreach(var area in prohibitions){
            if(!area.Here(map.Scene,worldRounds))continue;
            foreach(var cell in area.Cells)if(SurveyRange(cell,1)){any=true;break;}
        }
        foreach(var a in audiences){
            if(a.Scene!=map.Scene||a.Until<=worldRounds)continue;
            foreach(var cell in a.Vegetation)if(SurveyRange(cell,1)){any=true;break;}
        }
        foreach(var w in activeWonders){
            if(w.Item!=null||w.Option.OnCaster||!LiveWonder(w)||w.Scene!=map.Scene||!SurveyRange(w.Cell,1))continue;
            any=true;
            if(details==null)return true;
        }
        foreach(var image in projections){
            if(image.Scene!=map.Scene||image.Expires<=worldRounds||!SurveyRange(image.Cell,image.Size))continue;
            any=true;
            if(details==null)return true;
            if(!image.SoundOnly&&VisibilityAt(true,image.Cell,image.Size)<2)details.Add(image.Title+ImagePosition(image)+" · 幻术");
        }
        var origin=P.Center(map.Player,map.PlayerSpaces);
        if(walls.Exists(w=>LiveWall(w)&&!w.Permanent&&w.Edges.Exists(e=>e.Distance(origin)<=6+w.Half)))any=true;
        if(map.Scene==0&&vision.Zones.Exists(z=>z.End>worldRounds&&VisionState.Distance(z.X,z.Y,(origin.X-.5)*5,(origin.Y-.5)*5)<=30+z.Radius))any=true;
        return any;
    }
    void InspectAuras()
    {
        if(rolling||!PlayerTurnAllowed||concentrationSpell!="侦测魔法"||worldRounds>=concentrationExpiresWorld)return;
        var visible=new List<string>();
        if(!ReadAuras(visible)||!(combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction()))return;
        history.Insert(0,"侦测魔法 · "+(visible.Count==0?"没有可见的带魔法生物或物件。":string.Join("，",visible)));
    }
}
