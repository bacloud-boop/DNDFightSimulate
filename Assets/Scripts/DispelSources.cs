using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class TrainingGame
{
    Dispelling Removal(string name,int id,Action end,int? slot=null)
    {
        return new Dispelling{Label=DirectSpell.Find(name)?.Chinese??name,Level=slot??AppliedLevel(name,id),Remove=end};
    }
    void SignatureDispels(int id,bool item,List<Dispelling> list)
    {
        var s=Signature(id,item);
        if(s==null)return;
        if(s.HasAura(worldRounds))list.Add(Removal(MaskSpell,id,()=>{s.AuraUntil=0;s.Permanent=false;s.Streak=0;s.Day=-2;},s.AuraSlot));
        if(s.ProtectedUntil>worldRounds)list.Add(Removal("Nondetection",id,()=>s.ProtectedUntil=0,s.ProtectionSlot));
    }
    void RemoveBodyFocus(FocusOrigin f,int actor)
    {
        if(f!=dispelFocus)return;
        bool player=actor==0;
        switch(f.Spell.Name){
            case "Bless":
                if(player)combat.PlayerBlessed=false;else combat.MonsterBlessed=false;
                if(combat.PlayerBlessed||combat.MonsterBlessed){f.Bodies.Remove(actor);return;}
                break;
            case "Bane":
                if(player)combat.PlayerBaned=false;else combat.MonsterBaned=false;
                if(combat.PlayerBaned||combat.MonsterBaned){f.Bodies.Remove(actor);return;}
                break;
            case "Heroism":
                if(!heroism.EndTarget(actor)){f.Bodies.Remove(actor);return;}
                break;
            case "Slow":
                slowedActors.Remove(actor);
                startStatuses.RemoveAll(x=>x.Actor==actor&&x.Kind==SlowSaveKind);
                if(slowedActors.Count!=0){f.Bodies.Remove(actor);return;}
                break;
            case "Invisibility":
                senses.BreakNormal(player,worldRounds,senses.Token(player,worldRounds));
                if(senses.AnyNormal(worldRounds)){f.Bodies.Remove(actor);return;}
                break;
            case "Hold Person":case "Hold Monster":
                if(player)combat.PlayerParalyzed=false;else combat.MonsterParalyzed=false;
                if(combat.PlayerParalysisEffect||combat.MonsterParalysisEffect){f.Bodies.Remove(actor);return;}
                break;
        }
        EndConcentration("解除魔法");
    }
    bool FocusAffects(FocusOrigin f,int id)
    {
        if(f==null||!IsConcentrating)return false;
        switch(f.Spell.Name){
            case "Bless":return id==0?combat.PlayerBlessed:id==-1&&combat.MonsterBlessed;
            case "Bane":return id==0?combat.PlayerBaned:id==-1&&combat.MonsterBaned;
            case "Haste":return haste.Active(id);
            case "Slow":return Slowed(id);
            case "Heroism":return HeroismImmune(id);
            case "Invisibility":case "Greater Invisibility":return id<=0&&id>=-1&&senses.Invisible(id==0,worldRounds);
            case "Hold Person":case "Hold Monster":return id==0?combat.PlayerParalysisEffect:id==-1&&combat.MonsterParalysisEffect;
            default:return f.Bodies.Contains(id);
        }
    }
    void BodyDispels(int id,List<Dispelling> list)
    {
        foreach(var e in exchanges)if(e.Unit!=null&&e.Actor==id)list.Add(Removal(TrueFormName,id,()=>RestoreExchange(e),9));
        if(polymorph.Permanent&&(polymorph.TargetPlayer?0:-1)==id)list.Add(Removal(TrueFormName,id,EndPolymorph,9));
        if(soulJar!=null&&(id==0||OccupiedSoul(id)))list.Add(Removal(JarName,id,()=>BreakJar(),soulJar.Slot));
        bool player=id==0;
        long now=worldRounds;
        void Add(string name,Action end,int? slot=null)=>list.Add(Removal(name,id,end,slot));
        var f=dispelFocus;
        if(animalShapesLifetime!=null)foreach(var cast in animalShapesLifetime.Casts){
            if(cast.Session.Find(id,FriendsIdentity(id),worldRounds)!=null)
                Add(AnimalShapesName,()=>endedAnimalShapeCasts.EnqueueTarget(animalShapesLifetime.Disconnect(cast,id,worldRounds)),cast.Slot);
        }
        if(snow?.Unit.Id==id){var copy=snow;Add(SnowName,()=>RemoveSnow(copy),copy.Slot);}
        if(FocusAffects(f,id))Add(f.Spell.Name,()=>RemoveBodyFocus(f,id),f.Level);
        foreach(var charm in charms.Entries.ToArray()){
            if(charm.Target!=id||charm.Expires<=now||charm.Spell=="妖精步"||charm.Spell==SympathyTitle)continue;
            var def=Array.Find(DirectSpell.Available,s=>s.Chinese==charm.Spell);
            if(def!=null&&(f?.Spell!=def||!FocusAffects(f,id)))Add(def.Name,()=>EndCharm(charm,"解除魔法"),charm.Slot>0?charm.Slot:def.Level);
        }
        foreach(var e in influences.ToArray()){
            if(e.Item==null&&e.Anchor==id)Add(PolarityName,()=>RemoveInfluence(e),e.Level);
            else if(Influenced(e,id))Add(PolarityName,()=>ClearInfluence(e.Targets[id],"解除魔法"),e.Level);
        }
        SignatureDispels(id,false,list);
        foreach(var curse in bestowEffects.ToArray()){
            if(curse.Actor!=id||!BestowPresent(curse)||curse==focusedCurse&&f?.Spell.Name==BestowName)continue;
            Add(BestowName,()=>{
                if(curse==focusedCurse)EndConcentration("解除魔法");
                else bestowEffects.Remove(curse);
            },curse.Slot);
        }
        foreach(var infection in infections.ToArray())
            if(infection.Actor==id&&InfectionPresent(infection))
                Add("Contagion",()=>infections.Remove(infection),infection.Slot);
        foreach(var look in appearances.ToArray())
            if(look.Look.Actor==id&&look.Expires>now&&ReferenceEquals(look.Body,FriendsIdentity(id)))
                Add(look.Spell=="易容术"?"Disguise Self":"Seeming",()=>appearances.Remove(look),look.Slot);
        if(TonguesActive(id))Add(TonguesSpell,()=>tongues.Remove(id));
        var pending=contingency;
        if(player&&pending!=null&&pending.Until>now)Add("Contingency",()=>{if(contingency==pending)contingency=null;},pending.Slot);
        if(player&&SpeaksToAnimals)Add(AnimalSpeechSpell,()=>animalSpeechUntil=0);
        foreach(var link in channels.ToArray()){
            if(link.Until<=now||!link.Members.Exists(m=>m.Id==id&&SameContact(m)))continue;
            Add(link.Pair?MindLinkSpell:GroupLinkSpell,()=>{
                link.Members.RemoveAll(m=>m.Id==id);
                if(link.Pair||link.Members.Count<2)channels.Remove(link);
                else {link.From=0;link.To=1;}
            },link.Slot);
        }
        if(Feigning(id))Add("Feign Death",()=>feignDeath.End(id));
        if(Foresight(id))Add("Foresight",foresight.Clear);
        if(MindBlank(id))Add("Mind Blank",()=>mindWards.Remove(id));
        if(MovementFreedom(id))Add("Freedom of Movement",()=>freedomMovement.End(id));
        if(regeneration.Active(id,now))Add("Regenerate",()=>regeneration.End(id));
        if(waterWalk.Active(id,now))Add("Water Walk",()=>waterWalk.End(id));
        if(glibness.Active(id,now))Add("Glibness",()=>glibness.End(id));
        if(wardingBond.Protects(id,now)||player&&wardingBond.Active(now))Add("Warding Bond",wardingBond.Clear);
        foreach(var e in sanctuaryEffects.Existing(id,now))Add("Sanctuary",()=>sanctuaryEffects.EndEntry(e),e.Slot);
        foreach(var e in searingSmite.Pending(id,now))Add("Searing Smite",()=>searingSmite.End(e.Id),e.Dice);
        foreach(var e in wrathfulSmite.Pending(id,now))Add("Wrathful Smite",()=>wrathfulSmite.End(e.Id));
        var unit=FindSummon(id);
        if(unit!=null&&unit.WaterBreathingExpires>now)Add("Water Breathing",()=>unit.WaterBreathingExpires=0);
        if(!player&&id!=-1)return;
        if(mageArmor.BaseArmor(player,10,now)>0)Add("Mage Armor",()=>mageArmor.End(player));
        if(poisonProtection.Active(player,now))Add("Protection from Poison",()=>poisonProtection.End(player));
        if(deathWard.Active(player,now))Add("Death Ward",()=>deathWard.Consume(player,now));
        if(WaterBreathingActive(player))Add("Water Breathing",()=>waterBreathingExpires[player?0:1]=0);
        if(jumpEffect.Active(player,now))Add("Jump",()=>jumpEffect.End(player));
        if(vision.SpellRange(player,now)>0)Add("Darkvision",()=>vision.EndDarkvision(player));
        if(senses.TrueSight(player,now))Add("True Seeing",()=>senses.EndTrueSeeing(player));
        if(timedBuffs.SpeedBonus(player,now)>0)Add("Longstrider",()=>timedBuffs.EndStride(player));
        if(timedBuffs.ArmorFloor(player,now)>0)Add("Barkskin",()=>timedBuffs.EndBark(player));
        foreach(var e in sensory.Pending(player,now))Add("Blindness/Deafness",()=>sensory.End(e.Id),e.Slot);
        foreach(var e in aidEffects.Active(player,now))Add("Aid",()=>aidEffects.Remove(player,e),e.Slot);
        if(!player)return;
        if(mirrorImage.Count(now)>0)Add("Mirror Image",mirrorImage.Clear);
        if(combat.ShieldActive)Add("Shield",combat.EndShield,1);
        if(agathys.Retaliation(now,combat.PlayerTemporaryHp,true)>0)Add("Armor of Agathys",agathys.Clear);
        if(fireShield.Current(now)!=null)Add("Fire Shield",ClearFireShield);
        if(produceFlame.Active(now))Add("Produce Flame",EndProduceFlame);
        if(timedBuffs.DivineActive(now))Add("Divine Favor",timedBuffs.EndDivine);
        if(senses.SeesInvisible(player,now))Add("See Invisibility",senses.EndSeeInvisible);
        if(blinkUntil>now)Add(BlinkName,()=>blinkUntil=0);
        if(StoneInside)Add(MeldName,()=>LeaveStone(false));
    }
    void ItemDispels(EquipmentObjectRecord item,List<Dispelling> list)
    {
        int id=item.Id;
        foreach(var e in exchanges)if(e.Unit==null&&e.Item==item)list.Add(Removal(TrueFormName,id,()=>RestoreExchange(e),9));
        if(soulJar!=null&&soulJar.Item==item)list.Add(Removal(JarName,id,()=>BreakJar(),soulJar.Slot));
        foreach(var p in shadowProducts)if(p.Item==item)list.Add(Removal("Creation",id,()=>DismissProduct(p),p.Slot));
        SignatureDispels(id,true,list);
        var f=dispelFocus;
        if(f!=null&&f.Item==id&&IsConcentrating)
            list.Add(Removal(f.Spell.Name,id,()=>EndConcentration("解除魔法"),f.Level));
        foreach(var e in influences.ToArray())if(e.Item==item)
            list.Add(Removal(PolarityName,id,()=>RemoveInfluence(e),e.Level));
        if(objectLight.Active(worldRounds)&&objectLight.ObjectId==id)
            list.Add(Removal("Light",id,()=>EndLightSpell("解除魔法")));
        foreach(var flame in continualFlame.All)if(flame.ObjectId==id)
            list.Add(Removal("Continual Flame",id,()=>{continualFlame.Remove(flame.Group);vision.ClearLightGroup(-flame.Group);},flame.Slot));
        if(timedBuffs.MagicObjectBonus(id,worldRounds)>0)
            list.Add(Removal("Magic Weapon",id,()=>timedBuffs.EndWeapon(id),timedBuffs.MagicSlot));
        if(item.Owner==0&&item.Kind==EquipmentObjectKind.Weapon&&shillelagh.Applies(item.InventoryKey,worldRounds))
            list.Add(Removal("Shillelagh",id,shillelagh.Clear));
        foreach(var cue in performances.ToArray())if(cue.Object==item)
            list.Add(Removal(MouthName,id,()=>performances.Remove(cue),cue.Slot));
    }
    void RemoveInfluence(Influence e)
    {
        foreach(var s in e.Targets.Values)ClearInfluence(s,"解除魔法");
        influences.Remove(e);
        startStatuses.RemoveAll(s=>s.Kind==PolaritySave&&s.Revision==e.Serial);
    }
    Vector2Int FocusLocation(FocusOrigin f)
    {
        if(f.MovesWithCaster)return map.Player;
        if(focusedImage!=null)return focusedImage.Cell;
        if(focusWall!=null){
            var origin=WallGeometry.Point.Center(map.Player,map.PlayerSpaces);
            var panel=focusWall.Panels.Where(p=>!p.Broken).OrderBy(p=>p.Mid.Distance(origin)).FirstOrDefault();
            if(panel!=null){
                var p=panel.Mid;
                return new Vector2Int(Mathf.Clamp((int)Math.Floor(p.X),0,map.Size-1),Mathf.Clamp((int)Math.Floor(p.Y),0,map.Size-1));
            }
        }
        switch(f.Spell.Name){
            case "Cloud of Daggers":return new Vector2Int(cloudDaggers.X,cloudDaggers.Y);
            case "Moonbeam":return new Vector2Int(moonbeam.X,moonbeam.Y);
            case "Flaming Sphere":return new Vector2Int(flamingSphere.X,flamingSphere.Y);
            case "Stinking Cloud":return new Vector2Int(stinkingCloud.X,stinkingCloud.Y);
            case "Sleet Storm":return new Vector2Int(sleetStorm.X,sleetStorm.Y);
            case "Cloudkill":case "Incendiary Cloud":case "Insect Plague":
                if(SurfaceActive)return new Vector2Int((int)Math.Round(surfaceHazard.X),(int)Math.Round(surfaceHazard.Y));
                break;
        }
        return f.Point;
    }
    List<Dispelling> FieldDispels()
    {
        var list=new List<Dispelling>();
        void Add(string key,string name,int level,Vector2Int at,Action end,Func<bool> exists)
        {
            var e=Removal(name,0,end,level);e.Key=key;e.Point=at;e.Scene=map.Scene;e.Present=exists;
            list.Add(e);
        }
        foreach(var s in sacredSites)if(s.Scene==map.Scene)
            Add("hallow:"+s.Serial,HallowName,s.Slot,s.Center,()=>sacredSites.Remove(s),()=>sacredSites.Contains(s));
        foreach(var prison in prisons.Values){
            bool gem=prison.Mode==PrisonKind.Gem;
            int scene=gem?prison.Gem.Scene:prison.HomeScene;
            if(scene!=map.Scene)continue;
            var point=gem?prison.Gem.Cell:prison.Home;
            if(!prison.Separate&&map.SceneBody(prison.Target,out var at,out _))point=at;
            Add("prison:"+prison.Serial,PrisonName,9,point,()=>ReleasePrison(prison),()=>prisons.TryGetValue(prison.Target,out var active)&&active==prison);
            list[list.Count-1].Label+=" · "+cellNames[(int)prison.Mode]+" #"+prison.Serial;
            list[list.Count-1].NinthOnly=true;
        }
        if(map.Scene==0)foreach(var fort in forts)for(int i=0;i<4;i++)if(fort.Part(i,worldRounds)){
            int part=i;
            var cell=fort.Cells.Keys.OrderBy(p=>map.DistanceToCell(true,p)).First();
            Add("fort:"+fort.Id+":"+part,FortName,fort.Slot,cell,()=>RemovePart(fort,part),()=>forts.Contains(fort)&&fort.Part(part,worldRounds));
            list[list.Count-1].Label+=" · "+(part==3?fortMagicNames[(int)fort.Magic]:fortParts[part]);
        }
        foreach(var image in mirages)if(image.Scene==map.Scene&&worldRounds<image.End)
            Add("mirage:"+image.Serial,MirageName,image.Slot,image.At,()=>mirages.Remove(image),()=>mirages.Contains(image)&&worldRounds<image.End);
        if(PotOnMap){
            var pot=cauldron;
            Add("cauldron",PotSpell,pot.Slot,pot.Position.Cell,()=>{if(cauldron==pot)cauldron=null;},()=>cauldron==pot&&PotOnMap);
        }
        var f=dispelFocus;
        if(f!=null&&IsConcentrating&&f.Scene==map.Scene&&f.Spell.Name!="Wall of Force"&&
            f.Spell.Name!="Forcecage"&&f.Spell.Name!="Prismatic Wall"){
            var at=FocusLocation(f);
            bool present=true;
            if(f.Item!=0){
                var item=equipmentObjects.Find(f.Item);
                present=item!=null&&DispelPosition(new Dispelling{Item=item},out at,out _);
            }
            else if(f.Bodies.Count>0){
                present=false;
                foreach(int id in f.Bodies)if(FocusAffects(f,id)&&map.OnScene(id)&&(id==0||LocationKnown(0,id))&&map.MovementBody(id,out at,out _)){present=true;break;}
            }
            if(present)Add("focus:"+f.Spell.Name,f.Spell.Name,f.Level,at,()=>EndConcentration("解除魔法"),()=>dispelFocus==f);
        }
        foreach(var force in forceCarriers)
            if((force is Disk||force is InvisibleServant)&&force.Scene==map.Scene&&force.Until>worldRounds)
                Add("force:"+force.Serial,force is Disk?DiskName:ServantName,force.Slot,force.Cell,
                    ()=>EndForce(force,"解除魔法"),()=>forceCarriers.Contains(force));
        var hand=spectralHand;
        if(hand!=null&&hand.Scene==map.Scene&&hand.Until>worldRounds)
            Add("hand",HandSpell,0,hand.Cell,EndMageHand,()=>spectralHand==hand);
        foreach(var dog in hounds)
            if(dog.Scene==map.Scene&&worldRounds<dog.Expires)
                Add("hound:"+dog.Revision,HoundName,dog.Slot,dog.Cell,()=>hounds.Remove(dog),()=>hounds.Contains(dog));
        foreach(var guard in faithGuards)
            if(PresentGuard(guard))
                Add("guard:"+guard.Revision,"Guardian of Faith",guard.Slot,guard.Cell,
                    ()=>{guard.Expires=worldRounds;faithGuards.Remove(guard);},()=>PresentGuard(guard));
        if(HutHere){var instance=hut;Add("hut",HutName,AppliedLevel(HutName,0),map.Player,()=>EndHut("解除魔法"),()=>hut==instance);}
        foreach(var field in grease.Existing(worldRounds,map.Scene))
            Add("grease:"+field.Id,"Grease",field.Slot,new Vector2Int(field.X,field.Y),()=>grease.Remove(field),()=>field.Active(worldRounds));
        foreach(var glyph in glyphs)if(glyph.Scene==map.Scene&&glyph.Active(worldRounds)){
            Add("glyph:"+glyph.GetHashCode(),glyph.Name,glyph.Slot,glyph.Cell,
                ()=>EndGlyph(glyph),()=>glyphs.Contains(glyph)&&glyph.Active(worldRounds));
            list[list.Count-1].Label=glyph.IsSymbol?"徽记术 · "+glyph.EffectName:"守卫刻纹 · "+glyph.EffectName;
        }
        foreach(var w in siteWards)if(w.Active(map.Scene,worldRounds))
            Add("site:"+w.GetHashCode(),w.Circle?CircleName:SanctumName,w.Slot,w.Anchor,()=>siteWards.Remove(w),()=>siteWards.Contains(w));
        foreach(var w in prohibitions)if(w.Here(map.Scene,worldRounds)&&w.Cells.Count>0)
            Add("forbid:"+w.Id,ForbidName,w.Slot,w.Cells.OrderBy(c=>map.DistanceToCell(true,c)).First(),
                ()=>{w.Until=worldRounds;prohibitions.Remove(w);},()=>prohibitions.Contains(w));
        foreach(var z in truthZones)if(z.Scene==map.Scene&&z.End>worldRounds)
            Add("truth:"+z.Id,"Zone of Truth",z.Slot,z.Center,()=>{z.End=worldRounds;truthZones.Remove(z);},()=>truthZones.Contains(z));
        foreach(var cue in performances)if(!cue.Mouth&&cue.Image.Scene==map.Scene)
            Add("program:"+cue.GetHashCode(),ProgramName,cue.Slot,cue.Image.Cell,
                ()=>{performances.Remove(cue);projections.Remove(cue.Image);},()=>performances.Contains(cue));
        foreach(var image in projections)
            if(image!=focusedImage&&image.Name!=ProgramName&&image.Name!=MouthName&&image.Scene==map.Scene&&image.Expires>worldRounds)
                Add("image:"+image.GetHashCode(),image.Name,image.Slot,image.Cell,()=>projections.Remove(image),()=>projections.Contains(image));
        foreach(var site in shieldedPlaces)
            if(site.Scene==map.Scene&&site.Until>worldRounds)
                Add("ward:"+site.GetHashCode(),"Nondetection",site.Slot,site.Choice.Cell,()=>shieldedPlaces.Remove(site),()=>shieldedPlaces.Contains(site));
        if(map.Scene==0)foreach(var z in vision.Zones.ToArray()){
            if(z.LightGroup!=0||z.Dark||z.Fog||z.End<=worldRounds)continue;
            Add("daylight:"+z.GetHashCode(),"Daylight",z.Level,new Vector2Int(Mathf.RoundToInt((float)z.X/5),Mathf.RoundToInt((float)z.Y/5)),
                ()=>vision.Zones.Remove(z),()=>vision.Zones.Contains(z));
        }
        foreach(var e in influences)if(InfluenceOrigin(e,out var p,out _,out int scene)&&scene==map.Scene)
            Add("polarity:"+e.Serial,PolarityName,e.Level,p,()=>RemoveInfluence(e),()=>influences.Contains(e));
        return list;
    }
}
