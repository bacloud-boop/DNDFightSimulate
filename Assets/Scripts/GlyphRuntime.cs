using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    ContingentSpell contingency;
    readonly List<MagicGlyph> glyphs=new List<MagicGlyph>();
    readonly List<SymbolCondition> symbolConditions=new List<SymbolCondition>();
    sealed class SymbolCondition
    {
        public MagicGlyph Origin;
        public int Actor;
        public object Body;
        public long Until;
    }
    bool SymbolAffects(int id,MagicGlyph.Effect condition)=>symbolConditions.Exists(x=>x.Actor==id&&x.Origin.Kind==condition&&
        x.Until>worldRounds&&ReferenceEquals(x.Body,FriendsIdentity(id)));
    bool SymbolAsleep(int id)=>SymbolAffects(id,MagicGlyph.Effect.Sleep);
    bool SymbolDisables(int id)=>SymbolAsleep(id)||SymbolAffects(id,MagicGlyph.Effect.Pain);
    void WakeSymbol(int id)
    {
        if(symbolConditions.RemoveAll(x=>x.Actor==id&&x.Origin.Kind==MagicGlyph.Effect.Sleep&&x.Until>worldRounds)>0)
            history.Insert(0,TransitActorName(id)+"从徽记术的睡眠中醒来。");
    }
    void ApplySymbolCondition(MagicGlyph glyph,int id)
    {
        if(glyph.Kind==MagicGlyph.Effect.Fear&&FearConditionImmune(id))return;
        var body=FriendsIdentity(id);
        var unit=FindSummon(id);
        if(glyph.Kind==MagicGlyph.Effect.Sleep&&((id==0||id==-1)&&EffectiveNoSleep(id==0)||
            unit!=null&&(CurrentBeastBody(id)?.noSleep??unit.NoSleep)))return;
        long until=worldRounds>long.MaxValue-glyph.ConditionRounds?long.MaxValue:worldRounds+glyph.ConditionRounds;
        if(glyph.Kind==MagicGlyph.Effect.Stunning){
            turnConditions.Sustain("徽记术 · 震慑",0,id,4,worldRounds,until);
            return;
        }
        symbolConditions.RemoveAll(x=>x.Until<=worldRounds||x.Actor==id&&(x.Origin==glyph||!ReferenceEquals(x.Body,body)));
        symbolConditions.Add(new SymbolCondition{Origin=glyph,Actor=id,Body=body,Until=until});
        if(glyph.Kind==MagicGlyph.Effect.Sleep){
            if(id==0){combat.PlayerProne=true;CommandDrop(0);EndWildShape("徽记术导致昏迷");}
            else if(id==-1){combat.MonsterProne=true;DropSleepingMonsterWeapon();}
            else if(id==BattleMap.RescueId)rescueCarrier.Prone=true;
            else if(unit!=null){
                unit.Prone=true;
                var follower=Undead(unit);
                if(follower?.Equipped!=null)DropUndeadItem(follower,follower.Equipped);
            }
        }
    }
    void ResetStoredMagic()
    {
        contingency=null;standingTrigger=null;
        foreach(var g in glyphs)if(g.LightGroup!=0)vision.ClearLightGroup(g.LightGroup);
        inscriptions.Clear();passDrafts.Clear();glyphPasses.Clear();glyphId=0;
        startStatuses.RemoveAll(e=>e.Kind==ContingencyEvent||e.Kind==GlyphEvent);
        glyphs.Clear();runeBeasts.Clear();
        symbolConditions.Clear();
    }
    void EndGlyph(MagicGlyph glyph)
    {
        if(glyph.LightGroup!=0)vision.ClearLightGroup(glyph.LightGroup);
        inscriptions.Remove(glyph);glyphPasses.Remove(glyph);passDrafts.Remove(glyph);
        glyph.End();
        glyphs.Remove(glyph);
    }
    bool GlyphCovers(MagicGlyph glyph,int actor)
    {
        if(glyph.Scene!=map.Scene||!map.OnScene(actor)||!LaughterAlive(actor)||
            (actor==0||actor==-1)&&map.IsContained(actor==0))return false;
        if(!map.MovementBody(actor,out var cell,out int spaces))return false;
        return BattleMap.BodyDistance(glyph.Cell,1,cell,spaces)<=glyph.Radius&&
            !WallBetween(glyph.Cell,1,cell,spaces);
    }
    // Resolve the spell from the inscription. The caster can move, be swallowed
    // or leave this scene after the glyph was drawn.
    IEnumerator ActivateGlyph(MagicGlyph glyph,int actor)
    {
        if(!glyphs.Contains(glyph)||glyph.Scene!=map.Scene||!glyph.Activate(worldRounds))yield break;
        if(!glyph.IsSymbol)EndGlyph(glyph);
        else{
            glyph.LightGroup=1000000+(++glyphId);
            vision.SetDimLightGroup(glyph.LightGroup,new[]{new double[]{glyph.Cell.x*5,glyph.Cell.y*5}},60,glyph.Slot,glyph.Until,worldRounds);
        }
        if(glyph.Spell!=null){
            yield return glyph.Spell.Release(actor);
            yield break;
        }
        yield return ResolveGlyph(glyph,BreathActors());
    }
    IEnumerator ResolveGlyph(MagicGlyph glyph,IEnumerable<int> candidates)
    {
        var targets=new List<int>();
        foreach(int id in candidates.Distinct()){
            if(!GlyphCovers(glyph,id))continue;
            if(!glyph.IsSymbol||glyph.Claim(id,terrainTurn,worldRounds))targets.Add(id);
        }
        if(targets.Count==0)yield break;
        var title=glyph.IsSymbol?"徽记术 · "+glyph.EffectName:"守卫刻纹 · 爆裂";
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try{
            foreach(int id in targets)
                yield return RollMappedAbilitySave(id,0,glyph.Dc,failed,title,glyph.SaveAbility,glyph.Cell,
                    avoidsFrightened:glyph.Kind==MagicGlyph.Effect.Fear);
            if(glyph.Dice!=0){
                int[] rolls=new int[glyph.Dice];
                for(int i=0;i<rolls.Length;i++)rolls[i]=Random.Range(1,glyph.Sides+1);
                int total=rolls.Sum(),self=0;
                dice=title+" · "+DamageTypes.Names[glyph.DamageType];
                yield return PresentRoll(glyph.Sides,rolls,glyph.Dice+"d"+glyph.Sides+" = "+total);
                foreach(int id in targets){
                    bool full=failed.Contains(id);
                    int dealt=ApplyMappedAreaDamage(id,0,full?total:total/2,glyph.DamageType,title,full,creatureSource:false);
                    if(id==0)self=dealt;
                }
                yield return MaintainConcentration(self);
            }else{
                foreach(int id in failed){
                    if(!LaughterAlive(id))continue;
                    ApplySymbolCondition(glyph,id);
                    if(id==0&&(SymbolDisables(0)||ActorStunned(0)))EndConcentration("徽记术导致失能");
                    history.Insert(0,title+" · "+TransitActorName(id)+"豁免失败，持续"+glyph.ConditionRounds+"回合。");
                }
            }
            RefreshConcentration();RefreshWildShape();SyncTimedBuffs();
            RefreshUndeadFollowers();RefreshBestialSpirit();ReconcileFallenRescue();RefreshHiding();
        }finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
