using System;
using System.Collections;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    sealed class GateShot
    {
        public Vector2Int Aim,Exit;
        public int Range;
        public bool Deflected;
    }
    GateShot PlanGateShot(Vector2Int aim,bool near)
    {
        if(!GateActive||!map.Inside(aim,1)||map.IsContained(true)||ActorDiving(0))return null;
        var entry=near?gates.A:gates.B;var exit=near?gates.B:gates.A;
        var start=P.Center(map.Player,map.PlayerSpaces);var end=P.Center(aim,1);
        if(entry.Face(start)<=0||exit.Face(end)<=0)return null;
        bool deflect=false;
        foreach(var w in walls){
            if(!LiveWall(w)||!w.Cross(start,entry.Center)&&!w.Cross(exit.Center,end))continue;
            if(w.Solid||w.Prism&&w.Layer<=5)return null;
            if(w.Name=="Wind Wall")deflect=true;
        }
        double cells=start.Distance(entry.Center)+exit.Center.Distance(end);
        return new GateShot{Aim=aim,Range=(int)Math.Round(cells*5,MidpointRounding.AwayFromZero),Exit=exit.Anchor,Deflected=deflect};
    }
    bool GateShotHasTarget(GateShot shot)=>map.SameScene(0,-1)&&!map.IsContained(false)&&
        !OrbBarrier(0,-1)&&BattleMap.Overlap(shot.Aim,1,map.Monster,map.MonsterSpaces);
    void FireGateShot(Weapon weapon,GateShot shot)
    {
        if(!combat.PlayerCanAct||weapon.IsMelee||!weapon.CanReach(shot.Range)||CharmBlocksHarm(0,-1)){
            dice="武器射程不足或无法攻击。";return;
        }
        string error=WeaponHandError(weapon);
        if(error!=""||weaponGrip.Stowed){dice=error!=""?error:"请先取出武器。";return;}
        if(fighter.AttacksRemaining==0){
            if(!combat.TryUseAction())return;
            actionWeapon=weapon;alterAttackAction=false;fighter.BeginAttackAction(classes[0]);
        }
        fighter.ConsumeAttack();weaponGrip.BeginAttack(combat.PlayerRound,worldRounds);
        if(weapon.HasLight)lightAttacksThisTurn.Add(weapon);
        panel="";
        StartCoroutine(Roll(weapon,weapon.AttackModifier(attributes),classes.ProficiencyBonus,
            weapon.UsesDexterity(attributes)?"敏捷修正":"力量修正",false,"隔门射击",gateShot:shot));
    }
    IEnumerator MissEmptyGate(Weapon w)
    {
        ammunition.Fire(w.Name,PlayerReloadHandFree);
        bool high=fighter.ConsumeAdvantage(classes[0])||Foresight(0);
        int a=UnityEngine.Random.Range(1,21);
        var faces=high?new[]{a}:new[]{a,UnityEngine.Random.Range(1,21)};
        BreakOrdinaryInvisibility(true,"隔门射击");
        yield return PresentRoll(20,faces,"隔门射击 · 未命中指定格内的目标");
        fighter.RecordMiss(classes[0]);history.Insert(0,"隔门射击未命中。");
        rolling=false;
    }
}
