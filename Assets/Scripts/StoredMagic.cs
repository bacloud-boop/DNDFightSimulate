using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Storage is separate from casting. A released spell never re-reads the active
// spell panel and never pays a second action, even if its effect yields for dice.
internal sealed class StoredMagic
{
    public enum Aim { Self, Creature, Area }
    public readonly string Name;
    public readonly int Slot, Caster;
    public readonly Aim Target;
    public readonly bool Concentration;
    readonly Func<int,IEnumerator> resolve;

    public StoredMagic(SpellMetadata spell,int slot,int caster,Aim target,Func<int,IEnumerator> captured)
    {
        if(spell==null||string.IsNullOrEmpty(spell.name)||spell.level<0||slot<spell.level||
           slot>9||spell.level==0&&slot!=0)throw new ArgumentException("法术或储存环阶无效。");
        Name=spell.name;Slot=slot;Caster=caster;Target=target;Concentration=spell.concentration;
        action=spell.castingTime=="动作"||spell.castingTime=="1动作"||spell.castingTime=="1 动作";
        resolve=captured??throw new ArgumentNullException(nameof(captured));
    }
    readonly bool action;
    public bool FitsContingency=>action&&Target==Aim.Self&&Slot<=5;
    public bool FitsGlyph(int slot)=>slot>=3&&slot<=9&&Slot<=slot&&(Target==Aim.Creature||Target==Aim.Area);
    public IEnumerator Release(int actor)=>resolve(Target==Aim.Self?0:actor);
}

internal sealed class ContingentSpell
{
    public const long Duration=10L*14400;
    public readonly StoredMagic Spell;
    public readonly int Slot;
    public readonly long Until;
    public readonly string Trigger;
    public ContingentSpell(int slot,long now,string trigger,StoredMagic spell)
    {
        if(slot<6||slot>9||now<0||now>long.MaxValue-Duration||string.IsNullOrWhiteSpace(trigger)||
           spell==null||!spell.FitsContingency)throw new ArgumentException("触发术的设置无效。");
        Slot=slot;Spell=spell;Trigger=trigger.Trim();Until=now+Duration;
    }
    // Consume before the first yield so a nested damage event cannot trigger it again.
    public static IEnumerator Fire(ref ContingentSpell pending,long now)
    {
        var effect=pending;
        pending=null;
        return effect!=null&&now<effect.Until?effect.Spell.Release(0):null;
    }
}

internal sealed class MagicGlyph
{
    public enum Effect { Explosion, Stored, Death, Discord, Fear, Pain, Sleep, Stunning }
    public readonly Effect Kind;
    public readonly int Scene,Slot,DamageType;
    public readonly long Dc;
    public readonly Vector2Int Cell;
    public readonly StoredMagic Spell;
    public int LightGroup;
    public readonly long Created;
    public bool IsSymbol=>Kind>=Effect.Death;
    public string Name=>IsSymbol?"Symbol":"Glyph of Warding";
    public bool Armed {get;private set;}=true;
    public long Until {get;private set;}
    public int SaveAbility=>Kind==Effect.Explosion?1:Kind==Effect.Pain||Kind==Effect.Death?2:3;
    public int Radius=>IsSymbol?60:Kind==Effect.Explosion?20:0;
    public int Dice=>Kind==Effect.Explosion?Slot+2:Kind==Effect.Death?10:0;
    public int Sides=>Kind==Effect.Death?10:Kind==Effect.Explosion?8:0;
    public int ConditionRounds=>Kind==Effect.Sleep?100:Kind>=Effect.Discord?10:0;
    public string Danger=>Kind==Effect.Stored?"触发储存的法术":Dice>0?
        "触发后可能受到"+DamageTypes.Names[DamageType]+"伤害":"触发后可能导致"+EffectName;
    public string EffectName=>labels[(int)Kind];
    static readonly string[] labels={"爆裂","法术","死亡","纷争","恐惧","痛苦","睡眠","震慑"};
    readonly Dictionary<int,long> affected=new Dictionary<int,long>();
    public MagicGlyph(Effect kind,int slot,long dc,int scene,Vector2Int cell,long now,int type=-1,StoredMagic spell=null)
    {
        if(kind<Effect.Explosion||kind>Effect.Stunning||slot<(kind>=Effect.Death?7:3)||slot>9||now<0||
            (kind==Effect.Stored?spell==null||!spell.FitsGlyph(slot):spell!=null))
            throw new ArgumentException("刻纹类型、环阶或储存的法术无效。");
        if(kind==Effect.Explosion&&type!=3&&type!=4&&type!=5&&type!=7&&type!=12)
            throw new ArgumentException("爆裂刻纹的伤害类型无效。");
        Kind=kind;Slot=slot;Dc=dc;Scene=scene;Cell=cell;Created=now;Spell=spell;
        DamageType=kind==Effect.Death?8:kind==Effect.Explosion?type:-1;
    }
    public bool Active(long now)=>now>=Created&&(Armed||IsSymbol&&now>=Until-100&&now<Until);
    public bool Detect(long perception,long now)=>Armed&&Active(now)&&perception>=Dc;
    public bool Activate(long now)
    {
        if(!Armed||now<Created||IsSymbol&&now>long.MaxValue-100)return false;
        Armed=false;
        Until=IsSymbol?now+100:now;
        return true;
    }
    // Activation, entry and end-of-turn checks share the very same turn stamp.
    public bool Claim(int actor,long turn,long now)
    {
        if(Armed||!IsSymbol||now<Until-100||now>=Until||affected.TryGetValue(actor,out long last)&&last>=turn)
            return false;
        affected[actor]=turn;
        return true;
    }
    public void End(){Armed=false;Until=0;}
}
