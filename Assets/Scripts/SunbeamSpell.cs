using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const int SunbeamGroup = 10;
    long sunbeamDc;
    int sunbeamSlot;
    readonly Dictionary<int,object> sunbeamBlind = new Dictionary<int,object>();
    bool SunbeamActive => concentrationSpell == "阳炎射线" && worldRounds < concentrationExpiresWorld;
    int ClearSunbeamBlindness(int actor) => sunbeamBlind.Remove(actor) ? 1 : 0;
    bool SunbeamBlind(int actor) => sunbeamBlind.TryGetValue(actor,out var target) &&
        ReferenceEquals(target,FriendsIdentity(actor)) && LaughterAlive(actor);

    void RefreshSunbeamLight()
    {
        if (!SunbeamActive) return;
        if (map.Scene != map.SceneOf(0) || map.IsContained(true)) { vision.HideLightGroup(SunbeamGroup); return; }
        double x=(map.Player.x+(map.PlayerSpaces-1)*.5)*5, y=(map.Player.y+(map.PlayerSpaces-1)*.5)*5;
        vision.SetLightGroup(SunbeamGroup,new[]{new[]{x,y}},30,60,sunbeamSlot,concentrationExpiresWorld,worldRounds,sunlight:true);
    }

    BreathTemplate SunbeamTemplate()
    {
        PlayerLightningTemplate(out var template,60);
        return template;
    }

    string SunbeamError() => worldRounds > long.MaxValue-10 ? "世界时间超出范围。" :
        SunbeamTemplate().Valid ? "" : "请选择有效的线形源点和朝向。";

    string SunbeamRepeatError(BreathTemplate line)
    {
        if (!SunbeamActive) return "阳炎射线已结束。";
        if (rolling || reactionPending || spellTargeting || draggingToken>=0 || summonTurns.Active) return "请先完成当前操作。";
        if (terrainActor!=0 || !PlayerTurnAllowed || !(combat.Aftermath ? combat.AftermathMagicActionAvailable : combat.MagicActionAvailable))
            return "当前没有可用的魔法动作。";
        if (!line.Valid || !line.Line || line.LengthFeet!=60) return "请重新选择60尺线形方向。";
        return CharmSafeTargets(0,BreathTargets(0,line)) ? "" : CharmTargetError;
    }

    IEnumerator RepeatSunbeam(BreathTemplate line)
    {
        if (SunbeamRepeatError(line)!="" || !combat.TryUseAftermathMagicAction()) yield break;
        bool busy=rolling;
        string saved=panel;
        rolling=true;
        panel="";
        try { yield return ResolveSunbeam(line); }
        finally { rolling=busy; panel=saved; }
    }

    IEnumerator CastSunbeam(BreathTemplate line, int caster, int slot)
    {
        if (!line.Valid || !line.Line || line.LengthFeet!=60 || worldRounds>long.MaxValue-10) yield break;
        sunbeamSlot=slot;
        sunbeamDc=RouteSaveDc(caster);
        concentrationSpell="阳炎射线";
        concentrationExpiresWorld=worldRounds+10;
        concentrationExpiresRound=int.MaxValue;
        RefreshSunbeamLight();
        yield return ResolveSunbeam(line);
    }

    IEnumerator ResolveSunbeam(BreathTemplate line)
    {
        var targets=BreathTargets(0,line);
        var failed=new HashSet<int>();
        var oldTemplate=burningTemplate;
        bool oldPreview=burningPreview;
        int oldSource=burningSource;
        burningPreview=true;
        burningTemplate=line;
        burningSource=0;
        outcomeDeferDepth++;
        try
        {
            foreach (int actor in targets)
                yield return RollMappedAbilitySave(actor,0,sunbeamDc,failed,"阳炎射线",2,otherPurityCondition:true);
            var rolls=new int[6];
            int total=0;
            for (int i=0;i<rolls.Length;i++) total+=rolls[i]=Random.Range(1,9);
            yield return PresentRoll(8,rolls,"阳炎射线 · 6d8 光耀 = "+total);
            var reduced=new RayDamage();
            yield return ReduceRayDamage(true,total,"光耀","阳炎射线",reduced);
            int self=0;
            foreach (int actor in targets)
            {
                bool blind=failed.Contains(actor);
                var packet=new long[13];
                packet[11]=blind ? reduced.Amount : reduced.Amount/2;
                int damage=ApplyMappedDamagePacket(actor,0,packet);
                if (actor==0) self=damage;
                // The blindness from an emitted ray has its own turn boundary.
                if (blind && LaughterAlive(actor)) sunbeamBlind[actor]=FriendsIdentity(actor);
                history.Insert(0,"阳炎射线 · "+TransitActorName(actor)+(blind?"体质豁免失败":"体质豁免成功，伤害减半")+
                    "，受到"+damage+"点光耀伤害"+(blind && LaughterAlive(actor)?"，目盲至玩家下回合开始":"")+"。");
            }
            if (self>0) yield return MaintainConcentration(self);
            ReconcileFallenRescue();
            RefreshBestialSpirit();
            NoticeCastingInterruption();
            dice="阳炎射线 · "+targets.Count+"名目标已结算";
        }
        finally
        {
            outcomeDeferDepth--;
            burningPreview=oldPreview;
            burningTemplate=oldTemplate;
            burningSource=oldSource;
            CheckBattleOutcome();
        }
    }
}
