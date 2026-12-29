using System;
using System.Collections.Generic;

public sealed partial class TrainingGame
{
    // Resolve on completion. A minute-long casting replaces the player's previous concentration.
    // Use the actual effect owners, not a list of previous casts or their predicted expiration.
    void CollectBodySpells(int id,ISet<string> names)
    {
        long now=worldRounds;
        var body=FriendsIdentity(id);
        if(body==null)return;
        foreach(var entry in charms.Entries)
            if(entry.Target==id&&now>=entry.Started&&now<entry.Expires&&entry.Spell!="妖精步")names.Add(entry.Spell);
        foreach(var effect in appearances)
            if(effect.Look.Actor==id&&effect.Expires>now&&ReferenceEquals(effect.Body,body))names.Add(effect.Spell);
        foreach(var link in channels)
            if(link.Until>now&&link.Members.Exists(m=>m.Id==id&&SameContact(m)))names.Add(link.Pair?"心灵感应":"拉瑞心灵联结");
        if(ActiveService(id)!=null)names.Add("异界誓缚");
        if(TonguesActive(id))names.Add("巧言术");
        if(Foresight(id))names.Add("预见术");
        if(Signature(id)?.HasAura(now)==true)names.Add("涅斯图魔法灵光");
        if(MovementFreedom(id))names.Add("行动自如");
        if(Muddled(id))names.Add("突触静止");
        if(Befuddled(id))names.Add("摧心术");
        if(LeadingCurse(id)!=null)names.Add("降咒");
        if(infections.Exists(x=>x.Actor==id&&InfectionPresent(x)))names.Add("疫病术");
        if(Feigning(id))names.Add("假死术");
        if(regeneration.Active(id,now))names.Add("再生术");
        if(waterWalk.Active(id,now))names.Add("水上行走");
        if(FindSummon(id)?.WaterBreathingExpires>now)names.Add("水下呼吸");
        if(wardingBond.Protects(id,now)||id==0&&wardingBond.Active(now))names.Add("守护之链");
        if(sanctuaryEffects.Active(id,now)!=null)names.Add("庇护术");
        if(glibness.Active(id,now))names.Add("花言巧语");
        if(wrathfulSmite.Active(id,now))names.Add("激愤斩");
        if(searingSmite.Strongest(id,now)!=null)names.Add("炽焰斩");
        if(starryWisp.Suppresses(id,now))names.Add("点点星芒");
        if(commandEffect.Next(id)!=null)names.Add("命令术");
        if(TruthRequired(id))names.Add("诚实之域");
        if(FleshPetrified(id))names.Add("石化术");
        if(PrismBlind(id)||petrified.Contains(id))names.Add("虹光法墙");
        if(UnderSiteProtection(id))names.Add("魔邓肯私人密室");
        if(id!=0&&id!=-1)return;
        bool player=id==0;
        if(deathWard.Active(player,now))names.Add("防死结界");
        if(poisonProtection.Active(player,now))names.Add("防护毒素");
        if(mageArmor.BaseArmor(player,10,now)>0)names.Add("法师护甲");
        if(aidEffects.ActiveBonus(player,now)>0)names.Add("援助术");
        if(WaterBreathingActive(player))names.Add("水下呼吸");
        if(jumpEffect.Active(player,now))names.Add("跳跃术");
        if(vision.SpellRange(player,now)>0)names.Add("黑暗视觉");
        if(timedBuffs.ArmorFloor(player,now)>0)names.Add("树肤术");
        if(timedBuffs.SpeedBonus(player,now)>0)names.Add("大步奔行");
        if(senses.TrueSight(player,now))names.Add("真知术");
        if(senses.SeesInvisible(player,now))names.Add("识破隐形");
        if(sensory.Current(player,now)!=null)names.Add("目盲术/耳聋术");
        if(blindingSmite.Current(player,now)!=null)names.Add("致盲斩");
        if(combat.HasGuidingLight(player))names.Add("光导箭");
        if(combat.HasMindSliver(player))names.Add("心灵之楔");
        if(!player)return;
        if(SpeaksToAnimals)names.Add("动物交谈");
        if(timedBuffs.DivineActive(now))names.Add("神恩");
        if(agathys.Retaliation(now,combat.PlayerTemporaryHp,true)>0)names.Add("黯冰狱铠");
        if(fireShield.Current(now)!=null)names.Add("火焰护盾");
        if(combat.ShieldActive)names.Add("护盾术");
        if(mirrorImage.Count(now)>0)names.Add("镜影术");
        if(produceFlame.Active(now))names.Add("燃火术");
        foreach(var w in activeWonders)if(w.Option.OnCaster&&LiveWonder(w))names.Add(DirectSpell.Find(w.Spell).Chinese);
        foreach(var session in oracleSessions)if(now<session.Until)names.Add(session.Title);
    }
    bool UnderSiteProtection(int id)
    {
        if(siteWards.Count==0||!map.SceneBody(id,out var p,out int n))return false;
        foreach(var w in siteWards)
            if(!w.Circle&&w.Active(map.SceneOf(id),worldRounds)&&w.Covers(p,id==0?map.PlayerSpaces:n))return true;
        return false;
    }

    string IdentifyEquipment(EquipmentObjectRecord item,ISet<string> names)
    {
        int id=item.Id;
        var uses=new List<string>();
        if(MarkedForRecall(item))names.Add(InstantTitle);
        if(item.PermanentMagic)uses.Add("永久魔法装备，按该装备的通常方式使用");
        if(Signature(id,true)?.HasAura(worldRounds)==true)names.Add("涅斯图魔法灵光");
        if(performances.Exists(e=>e.Object==item&&(e.Repeat||e.Ends==0||worldRounds<e.Ends))){
            names.Add("魔嘴术");uses.Add("满足预设条件时复述留言");
        }
        if(continualFlame.Effective(id)!=null)names.Add("不灭明焰");
        if(objectLight.Active(worldRounds)&&objectLight.ObjectId==id)names.Add("光亮术");
        if(names.Contains("不灭明焰")||names.Contains("光亮术"))
            uses.Add(item.Covered?"目前被遮盖，揭开即可照明":"可用不透明物遮住光源");
        int bonus=timedBuffs.MagicObjectBonus(id,worldRounds);
        if(bonus>0){names.Add("魔化武器");uses.Add("使用此武器时命中和伤害各+"+bonus);}
        if(elementalWeapon.AttackBonus(id,worldRounds)>0)names.Add("元素武器");
        if(heatMetal.Active(worldRounds)&&heatMetal.ObjectId==id)names.Add("灼热金属");
        if(item.Owner==0&&item.Kind==EquipmentObjectKind.Weapon&&shillelagh.Applies(item.InventoryKey,worldRounds)){
            names.Add("橡棍术");uses.Add("放手时附魔结束");
        }
        foreach(var w in activeWonders)if(w.Item==item&&LiveWonder(w)){
            names.Add(DirectSpell.Find(w.Spell).Chinese);uses.Add(w.Option.Title);
        }
        if(!item.PermanentMagic&&names.Count==0)return "普通装备。";
        uses.Add("当前装备资料无同调要求或充能记录");
        return string.Join("。",uses)+"。";
    }
}
