using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string ShellName="Antilife Shell",ShellTitle="生命之壳";
    readonly AntilifeShellEffect antilifeShell=new AntilifeShellEffect();
    bool ShellActive=>concentrationSpell==ShellTitle&&antilifeShell.Active(worldRounds)&&combat.PlayerHp>0&&!combat.PlayerDead&&!combat.PlayerParalyzed&&!combat.PlayerFeignDeath&&!combat.ConditionIncapacitated(true)&&!combat.PlayerBanished;
    bool monsterReachWeaponDraft;
    void InitializeAntilifeShell(){map.PhysicalPathAllowed=ShellMoveAllowed;map.PhysicalTouchAllowed=ShellMapTouchAllowed;}
    bool ShellBody(int actor,out AntilifeShellEffect.Body body)
    {
        Vector2Int p;int n;bool found=map.SceneBody(actor,out p,out n);body=new AntilifeShellEffect.Body(p.x,p.y,n);if(!found){var remains=map.Remains.Find(actor);if(remains!=null){body=new AntilifeShellEffect.Body(remains.X,remains.Y,remains.Spaces);found=true;}}return found;
    }
    bool ShellAffected(int actor)=>actor!=0&&BanishLiving(actor)&&map.SameScene(0,actor)&&!AntilifeShellEffect.ExemptType(DivineCreatureType(actor))&&!map.IsContained(true)&&!(actor==-1&&map.IsContained(false));
    HashSet<int> ShellTravelers(int actor)
    {
        var ids=new HashSet<int>{actor};if(actor==map.RiderMountId&&map.Riding)ids.Add(0);
        if(map.HasContainedCreature&&actor==(map.IsContained(true)?-1:0))ids.Add(actor==0?-1:0);
        if(actor==BattleMap.RescueId&&map.RescueCargoId.HasValue)ids.Add(map.RescueCargoId.Value);
        return ids;
    }
    bool ShellMoveAllowed(int actor,Vector2Int from,Vector2Int to,int spaces)
    {
        if(!HutTravel(actor,from,to,spaces))return false;
        if(!ShellActive)return true;var ids=ShellTravelers(actor);if(ids.Contains(0))return true;
        AntilifeShellEffect.Body actual;ShellBody(actor,out actual);
        foreach(int id in ids){AntilifeShellEffect.Body body;if(!ShellAffected(id)||!ShellBody(id,out body))continue;
            if(id==actor)body=new AntilifeShellEffect.Body(from.x,from.y,spaces);
            else body=new AntilifeShellEffect.Body(body.X+from.x-actual.X,body.Y+from.y-actual.Y,body.Spaces);
            if(antilifeShell.CrossesBody(body,new AntilifeShellEffect.Body(body.X+to.x-from.x,body.Y+to.y-from.y,body.Spaces)))return false;
        }return true;
    }
    bool ShellAttackAllowed(int actor,int target,int range,bool ranged=false,bool reachWeapon=false,CreatureCover.Body? targetAt=null,CreatureCover.Body? sourceAt=null)
    {
        if(WallAttackBlocked(actor,target,targetAt,sourceAt))return false;
        if(!ShellActive||!ShellAffected(actor)||!map.SameScene(0,target))return true;
        AntilifeShellEffect.Body from,to;if(!ShellBody(actor,out from)||!ShellBody(target,out to))return false;
        if(sourceAt.HasValue)from=new AntilifeShellEffect.Body(sourceAt.Value.X,sourceAt.Value.Y,(int)sourceAt.Value.Size);
        if(targetAt.HasValue)to=new AntilifeShellEffect.Body(targetAt.Value.X,targetAt.Value.Y,(int)targetAt.Value.Size);
        return antilifeShell.AllowsReach(from,to,range,ranged,reachWeapon);
    }
    bool MonsterShellAttackAllowed(int target,CreatureCover.Body? targetAt=null)
    {
        bool reach=!MonsterInBeastForm&&combat.MonsterAttackIsWeapon&&combat.MonsterWeaponIsHeld&&combat.MonsterWeaponReach;
        if(targetAt.HasValue)return ShellMovingTargetAttackAllowed(-1,target,MonsterAttackReach,!MonsterMeleeAttack,reach,targetAt.Value);
        return ShellAttackAllowed(-1,target,MonsterAttackReach,!MonsterMeleeAttack,reach);
    }
    bool ShellMovingTargetAttackAllowed(int attacker,int mover,int range,bool ranged,bool reachWeapon,CreatureCover.Body at)
    {
        if(WallAttackBlocked(attacker,mover,at))return false;
        if(!ShellActive||!ShellAffected(attacker))return true;
        var group=ShellTravelers(mover);if(!group.Contains(0))return ShellAttackAllowed(attacker,mover,range,ranged,reachWeapon,at);
        AntilifeShellEffect.Body old,from;if(!ShellBody(mover,out old)||!ShellBody(attacker,out from))return false;
        var projected=new AntilifeShellEffect.Body(antilifeShell.Origin.X+at.X-old.X,antilifeShell.Origin.Y+at.Y-old.Y,antilifeShell.Origin.Spaces);
        var others=new List<AntilifeShellEffect.Body>();foreach(int id in BreathActors()){AntilifeShellEffect.Body body;if(!group.Contains(id)&&ShellAffected(id)&&ShellBody(id,out body))others.Add(body);}
        // An opportunity attack occurs along the route. Earlier shell collapse
        // is predicted without ending live concentration during a preview.
        if(antilifeShell.CasterCrosses(projected,others))return true;
        var view=new AntilifeShellEffect();view.Begin(projected,map.SceneOf(0),worldRounds);
        return view.AllowsReach(from,new AntilifeShellEffect.Body(at.X,at.Y,(int)at.Size),range,ranged,reachWeapon);
    }
    int NearestMonsterShellVictim(Vector2Int origin,int? reachOverride=null)
    {
        int reach=reachOverride??MonsterAttackReach;
        if(!ShellActive&&!HutHere&&!HasSolidWalls){int ignored;int old=map.NearestEnemyFrom(origin,map.MonsterSpaces,!combat.PlayerDead,reach,out ignored);return old<0?-2:old;}
        int chosen=-2,best=int.MaxValue;foreach(int id in BreathActors()){Vector2Int p;int n;string name;
            if(id==-1||id==BattleMap.RescueId||!MonsterLocatedEnemy(id)||!SummonTarget(id,out p,out n,out name)||!map.SameScene(-1,id))continue;
            int distance=BattleMap.BodyDistance(origin,map.MonsterSpaces,p,n);
            if(distance>reach||distance>=best||!ShellAttackAllowed(-1,id,reach,!MonsterMeleeAttack,!MonsterInBeastForm&&combat.MonsterAttackIsWeapon&&combat.MonsterWeaponIsHeld&&combat.MonsterWeaponReach,null,new CreatureCover.Body(origin.x,origin.y,map.MonsterSpaces)))continue;
            chosen=id;best=distance;
        }return chosen;
    }
    bool ShellMapTouchAllowed(int actor,Vector2Int target,int spaces)=>ShellPointTouchAllowed(actor,new AntilifeShellEffect.Body(target.x,target.y,spaces));
    bool ShellPointTouchAllowed(int actor,AntilifeShellEffect.Body target,Vector2Int? origin=null)
    {
        if(HutHere&&ShellBody(actor,out var start)){
            if(origin.HasValue)start=new AntilifeShellEffect.Body(origin.Value.x,origin.Value.y,start.Spaces);
            if(HutStopsReach(actor,start,target))return false;
        }
        if(HasSolidWalls&&WallTouchBlocked(actor,target,origin))return false;
        if(!ShellActive||!ShellAffected(actor))return true;AntilifeShellEffect.Body from;if(!ShellBody(actor,out from))return false;
        if(origin.HasValue)from=new AntilifeShellEffect.Body(origin.Value.x,origin.Value.y,from.Spaces);
        return antilifeShell.AllowsReach(from,target,5);
    }
    bool ShellObjectTouchAllowed(int actor,GroundWeaponState item,Vector2Int? origin=null)=>ShellPointTouchAllowed(actor,new AntilifeShellEffect.Body(item.CenterX2*.5-.5,item.CenterY2*.5-.5,1),origin);
    bool ShellTouchAllowed(int actor,int target)=>ShellAttackAllowed(actor,target,5);
    string ShellSpellError(int actor,int target,string spell)
    {
        if(OrbBarrier(actor,target)&&spell!="Disintegrate"&&spell!=SphereName&&
            (actor!=0||DirectSpell.Find(spell)?.Range>0&&spell!=KinesisName&&spell!=BigbyName))return "弹力法球阻断了施法路径。";
        if(WallSpellBlocked(actor,target,spell))return "实体墙阻挡施法路径。";
        if(!ShellActive)return "";var info=SpellInfo(spell);
        return info!=null&&(info.range=="接触"||info.range=="Touch")&&!ShellTouchAllowed(actor,target)?"生命之壳阻止伸手穿过壳面，不能进行接触施法。":"";
    }
    string ShellError(bool self)=>!self?"生命之壳只能以自身为中心。":!AntilifeShellEffect.ValidTime(worldRounds)?"世界时间超出范围。":"";
    void ApplyAntilifeShell()
    {
        AntilifeShellEffect.Body body;if(!ShellBody(0,out body)||!antilifeShell.Begin(body,map.SceneOf(0),worldRounds))return;
        concentrationSpell=ShellTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=antilifeShell.Expires;
        history.Insert(0,"生命之壳：10尺外壳随施法者移动，专注至多1小时。已有生物不被推离；非构装、非亡灵不能穿越壳面或伸手穿壳，远程与触及武器、非接触法术可穿过。施法者移动迫使其他生物穿壳时，法术结束。");
    }
    void ObserveShellMovement(int actor,Vector2Int from,Vector2Int to,int oldSpaces,int spaces,bool landing)
    {
        if(!ShellActive)return;AntilifeShellEffect.Body body;if(!ShellBody(0,out body))return;
        bool physical=!landing||map.MovementIsJump;
        if(physical&&antilifeShell.Scene==map.SceneOf(0)&&antilifeShell.Origin.Spaces==body.Spaces){
            var group=ShellTravelers(actor);var others=new List<AntilifeShellEffect.Body>();
            foreach(int id in BreathActors()){AntilifeShellEffect.Body other;if(!group.Contains(id)&&ShellAffected(id)&&ShellBody(id,out other))others.Add(other);}
            if(antilifeShell.CasterCrosses(body,others)){EndConcentration("施法者移动迫使受阻生物穿过生命之壳");return;}
        }
        antilifeShell.Follow(body,map.SceneOf(0));
    }
    void EndAntilifeShell()=>antilifeShell.Clear();
    void DrawShellMap(Rect board)
    {
        if(!ShellActive||map.Scene!=map.SceneOf(0)||map.IsContained(true))return;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if(antilifeShell.Inside(x,y)){
            bool rim=!antilifeShell.Inside(x+1,y)||!antilifeShell.Inside(x-1,y)||!antilifeShell.Inside(x,y+1)||!antilifeShell.Inside(x,y-1);
            Fill(CellRect(board,new Vector2Int(x,y)),new Color(.38f,.77f,.59f,rim?.35f:.08f));
        }
    }
}
