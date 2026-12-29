using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string BigbyName="Bigby’s Hand";
    enum PalmMode {Guard,Fist,Push,Grab,Crush,Move}
    sealed class Palm:ForceCarrier
    {
        public override string Label=>"毕格比之手";
        public override int Spaces=>2;
        public int Hp,Caster,Slot,Modifier;
        public long Turn;
        public bool Guard;
        public override void Release(TrainingGame game)
        {
            if(game.palm!=this)return;
            game.palm=null;game.EndVine();
            if(game.concentrationSpell==Label)game.EndConcentration("巨手消失");
        }
    }
    sealed class PalmOrder
    {
        public Vector2Int Origin,To;
        public PalmMode Mode;
        public int Actor,Push;
        public bool Carry;
    }
    Palm palm;
    bool PalmActive=>palm!=null&&worldRounds<palm.Until&&palm.Hp>0;
    void ClearPalm()
    {
        if(palm!=null)forceCarriers.Remove(palm);
        palm=null;
    }
    bool PalmTerrain(int actor,int x,int y)=>actor==-1&&PalmActive&&palm.Guard&&map.Scene==palm.Scene&&
        BattleMap.Overlap(new Vector2Int(x,y),1,palm.Cell,2);
    bool PalmCover(CreatureCover.Body source,CreatureCover.Body target)
    {
        if(!PalmActive||!palm.Guard||palm.Scene!=map.Scene||target.X!=map.Player.x||
            target.Y!=map.Player.y||target.Size!=map.PlayerSpaces)return false;
        var obstacle=new CreatureCover.Body(palm.Cell.x,palm.Cell.y,2);
        return source.X+source.Size>=obstacle.X&&source.X<=obstacle.X+2&&
            source.Y+source.Size>=obstacle.Y&&source.Y<=obstacle.Y+2&&
            (source.Size==0||source.X+source.Size>obstacle.X&&source.X<obstacle.X+2&&source.Y+source.Size>obstacle.Y&&source.Y<obstacle.Y+2)||
            CreatureCover.Blocks(source.X+source.Size/2,source.Y+source.Size/2,target.X+target.Size/2,target.Y+target.Size/2,obstacle);
    }
    int? PalmGrip()
    {
        if(PalmActive&&vine!=null)foreach(int actor in vine.Held.Keys)
            if(VineHeld(actor)&&map.MovementBody(actor,out var p,out int n)&&BattleMap.BodyDistance(p,n,palm.Cell,2)<=5)return actor;
        return null;
    }
    bool PalmTarget(Vector2Int hand,int id,PalmMode mode)
    {
        if(id==BattleMap.RescueId&&mode==PalmMode.Fist)return false;
        return MotionTarget(id,out var at,out int n)&&LocationKnown(0,id)&&!CharmBlocksHarm(0,id)&&
            (mode==PalmMode.Fist||EnsnareSize(id)<=4)&&BattleMap.BodyDistance(hand,2,at,n)<=5&&!WallBetween(hand,2,at,n);
    }
    int PalmDice(PalmMode mode,int slot,bool critical)=>
        ((mode==PalmMode.Fist?5:4)+(slot-5)*2)*(critical?2:1);
    void DamagePalm(long[] packet)
    {
        if(!PalmActive)return;
        int damage=DamageTypes.Total(DamageTypes.Resolve(packet,null,null,null));
        palm.Hp=Math.Max(0,palm.Hp-damage);
        history.Insert(0,"巨手受到"+damage+"点伤害，剩余"+palm.Hp+" HP。");
        if(palm.Hp==0)EndForce(palm,"HP归零");
    }
    int PalmPush(int modifier)=>Math.Max(0,5+5*modifier);
    string PalmError(PalmOrder c,bool first)
    {
        if(first){
            if(worldRounds>long.MaxValue-10||nextForce==int.MaxValue||!InSpellPath(c.Origin,2,120)||!map.CanPlaceSummon(c.Origin,2))
                return "巨手需要120尺内可见的2×2空位。";
        }else if(!PalmActive||map.Scene!=palm.Scene||palm.Turn==terrainTurn)return "本回合不能再次指挥。";
        if(c.Mode==PalmMode.Crush)return !first&&PalmGrip().HasValue?"":"需要已擒抱的目标。";
        int? held=first?null:PalmGrip();
        int limit=held.HasValue&&c.Carry&&EnsnareSize(held.Value)>1?30:60;
        if(!map.Inside(c.To,2)||BattleMap.FeetBetween(c.Origin,c.To)>limit)return "移动距离上限"+limit+"尺。";
        var prev=c.Origin;
        foreach(var step in BattleMap.MovementAnchors(prev,c.To)){
            if(PhysicalWall(prev,step,2)||WallAt(step,2))return "巨手不能穿墙。";
            prev=step;
        }
        if(c.Mode==PalmMode.Guard||c.Mode==PalmMode.Move)return "";
        if(!PalmTarget(c.To,c.Actor,c.Mode))return "请选择巨手5尺内的合法目标。";
        if(c.Mode==PalmMode.Push&&(c.Push<0||c.Push>100))return "请填写非负推离距离。";
        return "";
    }
    IEnumerator OrderPalm(PalmOrder c,bool first,int caster=0,int slot=5)
    {
        if(PalmError(c,first)!="")yield break;
        if(first){
            StartMotionFocus("毕格比之手",10);
            palm=new Palm{Hp=combat.PlayerMaxHp,Cell=c.Origin,Scene=map.Scene,Serial=++nextForce,Until=concentrationExpiresWorld,
                Caster=caster,Slot=slot,Modifier=AcidSplash.Modifier(attributes[SpellAbilityIndex(caster)])};
            forceCarriers.Add(palm);
            vine=new Vine{Cell=c.Origin,Scene=map.Scene,Caster=caster,Limit=1,Dc=RouteSaveDc(caster)};
        }else if(!MotionReady||!PayMotionBonus())yield break;
        bool busy=rolling;rolling=true;panel="";
        var hand=palm;
        try{
            hand.Turn=terrainTurn;
            int? held=PalmGrip();
            if(c.Mode==PalmMode.Crush){
                if(held.HasValue)yield return PalmDamage(hand,held.Value,false,false);
                yield break;
            }
            hand.Guard=c.Mode==PalmMode.Guard;
            if(!c.Carry||c.Mode==PalmMode.Grab)vine.Held.Clear();
            foreach(var step in BattleMap.MovementAnchors(hand.Cell,c.To)){
                if(held.HasValue&&VineHeld(held.Value)){
                    if(!map.MovementBody(held.Value,out var p,out _)||!MotionStep(held.Value,p+(step-hand.Cell)))break;
                }
                hand.Cell=step;vine.Cell=step;
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
                if(palm!=hand)yield break;
            }
            if(c.Mode==PalmMode.Guard||c.Mode==PalmMode.Move||!PalmTarget(hand.Cell,c.Actor,c.Mode))yield break;
            var plan=new SanctuaryPlan(c.Actor,hand.Label);
            yield return CheckSanctuary(0,plan,(id,index)=>PalmTarget(hand.Cell,id,c.Mode));
            if(!plan.Accepted||palm!=hand)yield break;
            int target=plan.Targets[0];
            if(c.Mode==PalmMode.Fist){
                var hit=new SpellAttackResult();
                yield return RollMappedSpellAttack(0,target,hand.Caster,"金刚拳",hit,true,hand.Cell,2,sanctuaryChecked:true);
                if(hit.Hit)yield return PalmDamage(hand,target,true,hit.Critical);
                yield break;
            }
            var failed=new HashSet<int>();
            bool grab=c.Mode==PalmMode.Grab;
            yield return RollMappedAbilitySave(target,0,vine.Dc,failed,grab?"擒拿掌":"飞击掌",grab?1:0,hand.Cell,2);
            if(palm!=hand||!failed.Contains(target))yield break;
            if(grab){
                if(!MovementFreedom(target)){
                    vine.Held[target]=FriendsIdentity(target);SyncTimedBuffs();
                    history.Insert(0,"擒拿掌抓住"+TransportName(target)+" · 逃脱 DC "+vine.Dc);
                }
            }else yield return PalmPushTarget(hand,target,Math.Min(c.Push,PalmPush(hand.Modifier)));
        }finally{rolling=busy;}
    }
    IEnumerator PalmPushTarget(Palm hand,int id,int limit)
    {
        if(!map.MovementBody(id,out var p,out int n))yield break;
        int dx=Math.Sign(p.x*2+n-hand.Cell.x*2-2),dy=Math.Sign(p.y*2+n-hand.Cell.y*2-2);
        if(dx==0&&dy==0)yield break;
        var delta=new Vector2Int(dx,dy);
        var at=p;
        while(palm==hand&&BattleMap.FeetBetween(p,at+delta)<=limit){
            var next=hand.Cell+delta;
            if(!map.Inside(next,2)||PhysicalWall(hand.Cell,next,2)||WallAt(next,2)||!MotionStep(id,at+delta))break;
            hand.Cell=next;vine.Cell=next;at+=delta;
            if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            if(!LaughterAlive(id))break;
        }
    }
    IEnumerator PalmDamage(Palm hand,int target,bool fist,bool critical)
    {
        int sides=fist?8:6,type=fist?6:0;
        int[] diceValues=new int[PalmDice(fist?PalmMode.Fist:PalmMode.Crush,hand.Slot,critical)];
        int total=fist?0:hand.Modifier;
        for(int i=0;i<diceValues.Length;i++)total+=diceValues[i]=Random.Range(1,sides+1);
        string title=fist?"金刚拳":"擒拿掌挤压";
        total=Math.Max(0,total);
        yield return PresentRoll(sides,diceValues,title+" · "+diceValues.Length+"d"+sides+" 合计 "+total);
        var reduced=new RayDamage();yield return ReduceRayDamage(true,total,DamageTypes.Names[type],title,reduced);
        var packet=new long[13];packet[type]=reduced.Amount;
        var counter=fist&&target==0?CaptureHitRetaliation(0,true):null;
        int damage=ApplyMappedDamagePacket(target,0,packet,critical);
        history.Insert(0,title+"对"+TransportName(target)+"造成"+damage+"点"+DamageTypes.Names[type]+"伤害。");
        if(counter!=null){yield return ResolveHitRetaliation(0,counter);yield return MaintainRetaliationConcentration(counter);}
        if(target==0)yield return MaintainConcentration(damage);
        RefreshBestialSpirit();RefreshUndeadFollowers();CheckBattleOutcome();
    }
}
