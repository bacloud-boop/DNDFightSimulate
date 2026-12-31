using System;
using Spirit=SpiritualWeaponEffect;
using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly SpiritualWeaponEffect spiritualWeapon=new SpiritualWeaponEffect();
    string SpiritTitle=>Spirit.Title(spiritualWeapon.Name);
    int spiritualTarget=-1,spiritualHost=int.MaxValue;
    bool spiritualAttack=true,spiritualCreateInside;
    string spiritualColumn="1",spiritualRow="1";
    Vector2 spiritualScroll;
    bool SpiritualInput(out Vector2Int p){int x,y;bool valid=int.TryParse(spiritualColumn,out x)&int.TryParse(spiritualRow,out y);p=new Vector2Int(x-1,y-1);return valid&&map.Inside(p,1);}
    void EndSpiritualWeapon(){feyFearTarget=int.MaxValue;spiritualWeapon.Clear();spiritualHost=int.MaxValue;}
    void RefreshSpiritualWeapon()
    {
        if(spiritualHost==int.MaxValue)return;
        Vector2Int p;int n;
        if(!map.HasContainedCreature||!map.SceneBody(spiritualHost,out p,out n)||map.SceneOf(spiritualHost)!=spiritualWeapon.Scene||!BattleMap.Overlap(spiritualWeapon.Cell,1,p,n))spiritualHost=int.MaxValue;
    }
    int SpiritualCreationHost(Vector2Int cell)
    {
        if(!map.HasContainedCreature)return int.MaxValue;
        int host=map.IsContained(true)?-1:0;Vector2Int p;int n;
        return (map.IsContained(true)||spiritualCreateInside)&&map.SceneBody(host,out p,out n)&&BattleMap.Overlap(cell,1,p,n)?host:int.MaxValue;
    }
    int SpiritualHostAt(Vector2Int cell)
    {
        Vector2Int p;int n;return spiritualHost!=int.MaxValue&&map.SceneBody(spiritualHost,out p,out n)&&BattleMap.Overlap(cell,1,p,n)?spiritualHost:int.MaxValue;
    }
    bool SpiritualTargetAllowed(Vector2Int cell,int scene,int host,int target)
    {
        Vector2Int p;int n;string name;
        if(CharmBlocksHarm(0,target)||target==BattleMap.RescueId||map.SceneOf(target)!=scene||!HealingHandsTarget(target,out p,out n,out name))return false;
        if(host!=int.MaxValue){if(target!=0&&target!=-1)return false;}
        else if((target==0||target==-1)&&map.IsContained(target==0))return false;
        return BattleMap.BodyDistance(cell,1,p,n)<=5&&!WallBetween(cell,1,p,n);
    }
    string SpiritualWeaponError(string name=Spirit.Weapon)
    {
        Vector2Int p;if(!SpiritualInput(out p))return "请选择地图内的生成格（列／行）。";
        if(!Spirit.ValidTime(worldRounds,name))return "世界时间超出范围。";
        if(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,1)>Spirit.Range(name))return "生成点超出"+Spirit.Range(name)+"尺。";
        string error=SpiritPositionError(name,p,false);if(error!="")return error;
        int host=SpiritualCreationHost(p);
        if(map.HasContainedCreature&&spiritualCreateInside&&!map.IsContained(true)&&host==int.MaxValue)return "体内模式的生成点须位于容纳者占地内。";
        if(map.IsContained(true)&&host==int.MaxValue)return "被吞咽时不能在体外创造灵体武器。";
        return (name==Spirit.Sword||spiritualAttack)&&!SpiritualTargetAllowed(p,map.SceneOf(0),host,spiritualTarget)?"请选择显现位置5尺内、没有阻隔的合法目标。":"";
    }
    void DrawSpiritualTargets(Vector2Int cell,int scene,int host,bool required=false)
    {
        if(!required)spiritualAttack=GUILayout.Toggle(spiritualAttack,"本次进行一次攻击（可不攻击）",label);
        if(!required&&!spiritualAttack)return;
        foreach(int actor in BreathActors())if(actor!=BattleMap.RescueId){bool valid=SpiritualTargetAllowed(cell,scene,host,actor);if(GUILayout.Button((spiritualTarget==actor?"✓ ":"")+TransitActorName(actor)+(valid?"":"（不在武器攻击范围内）"),button))spiritualTarget=actor;}
    }
    void DrawSpiritualWeaponChoices(string name)
    {
        if(spiritualWeapon.Active(worldRounds)&&GUILayout.Button("操控现存"+SpiritTitle+"（不重新施法）",button))OpenSpiritualWeaponControl();
        GUILayout.Label("生成点列／行 · "+Spirit.Range(name)+"尺内 · "+(name==Spirit.Fey?"需可见空格":name==Spirit.Sword?"必须指定初次攻击目标":"初始攻击可选"),small);
        spiritualColumn=IntegerField(spiritualColumn,false);spiritualRow=IntegerField(spiritualRow,false);
        if(name==Spirit.Fey)spiritualCreateInside=false;
        if(name!=Spirit.Fey&&map.HasContainedCreature&&!map.IsContained(true))spiritualCreateInside=GUILayout.Toggle(spiritualCreateInside,"在当前吞咽者体内创造（须选择其占地）",label);
        Vector2Int p;if(SpiritualInput(out p))DrawSpiritualTargets(p,map.SceneOf(0),SpiritualCreationHost(p),name==Spirit.Sword);
        GUILayout.Label("后续自己的回合，附赠动作"+(name==Spirit.Fey?"传送":"移动")+"至多"+Spirit.Travel(name)+"尺并可攻击一次。无需再次施法、开口或空手；专注与持续时间仍照常。跨位面暂停操控，返回同一位面可继续。",small);
    }
    IEnumerator CastSpiritualWeapon(Vector2Int p,int caster,int slot,int target,bool attack,int host,string name=Spirit.Weapon)
    {
        if(name==Spirit.Sword&&!attack||SpiritPositionError(name,p,false)!="")yield break;
        if(attack){var sanctuary=new SanctuaryPlan(target,"整次"+Spirit.Title(name)+"施法");yield return CheckSanctuary(0,sanctuary,(id,index)=>SpiritualTargetAllowed(p,map.SceneOf(0),host,id));if(!sanctuary.Accepted)yield break;target=sanctuary.Targets[0];}
        if(!spiritualWeapon.Begin(p,slot,caster,map.SceneOf(0),combat.PlayerRound,worldRounds,name))yield break;
        spiritualHost=host;RefreshSpiritualWeapon();concentrationSpell=SpiritTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=spiritualWeapon.Expires;
        history.Insert(0,SpiritTitle+"出现在（"+(p.x+1)+","+(p.y+1)+"），专注至多"+(Spirit.Duration(name)/10)+"分钟。" );
        if(attack)yield return SpiritualWeaponAttack(target,true);
    }
    void OpenSpiritualWeaponControl(){spiritualColumn=(spiritualWeapon.Cell.x+1).ToString();spiritualRow=(spiritualWeapon.Cell.y+1).ToString();panel="spiritualWeapon";}
    string SpiritualControlError(out Vector2Int p)
    {
        RefreshSpiritualWeapon();p=spiritualWeapon.Cell;
        if(!spiritualWeapon.Active(worldRounds)||concentrationSpell!=SpiritTitle)return SpiritTitle+"已结束。";
        if(map.SceneOf(0)!=spiritualWeapon.Scene)return "不在同一位面：暂停操控，专注与持续时间照常。";
        if(!spiritualWeapon.CanControl(combat.PlayerRound,worldRounds,map.SceneOf(0)))return "后续操控从施法后的下个自身回合开始。";
        if(page!="battle"||!map.Locked||rolling||reactionPending||spellTargeting||draggingToken>=0||summonTurns.Active)return "请先完成当前操作。";
        if(!PlayerTurnAllowed||!combat.PlayerCanAct||!combat.BonusActionAvailable)return "当前没有可用的玩家附赠动作。";
        if(!SpiritualInput(out p)||!spiritualWeapon.CanMove(p,map.Size))return "落点须在地图内且距原位置不超过"+Spirit.Travel(spiritualWeapon.Name)+"尺。";
        string error=SpiritPositionError(spiritualWeapon.Name,p,true);if(error!="")return error;
        int host=SpiritualHostAt(p);
        return spiritualAttack&&!SpiritualTargetAllowed(p,spiritualWeapon.Scene,host,spiritualTarget)?"所选目标须在移动后的武器5尺内；可取消攻击，仅移动。":"";
    }
    void DrawSpiritualWeaponControl()
    {
        Surface(new Rect(350,110,900,745),paperTexture);if(Btn(new Rect(1140,125,90,46),"关闭",!rolling)){panel="";return;}
        GUILayout.BeginArea(new Rect(375,190,390,620));spiritualScroll=GUILayout.BeginScrollView(spiritualScroll);
        GUILayout.Label("操控"+SpiritTitle,heading);
        GUILayout.Label("附赠动作 · "+(spiritualWeapon.Name==Spirit.Fey?"传送至可见空格":spiritualWeapon.Name==Spirit.Sword?"移动至可见位置":"移动")+" · 至多"+Spirit.Travel(spiritualWeapon.Name)+"尺，可对5尺内一个生物进行一次近战法术攻击。",small);
        spiritualColumn=IntegerField(spiritualColumn,false);spiritualRow=IntegerField(spiritualRow,false);Vector2Int preview;if(SpiritualInput(out preview))DrawSpiritualTargets(preview,spiritualWeapon.Scene,SpiritualHostAt(preview));
        Vector2Int p;string error=SpiritualControlError(out p);GUILayout.Label(error==""?"可以移动并结算所选攻击。":error,small);
        bool enabled=GUI.enabled;GUI.enabled=enabled&&error=="";if(GUILayout.Button("确认操控（附赠动作）",button))StartCoroutine(ControlSpiritualWeapon());GUI.enabled=enabled;
        GUILayout.EndScrollView();GUILayout.EndArea();
        var board=new Rect(800,250,400,400);DrawMap(board,false);var ev=Event.current;var pointer=BoardPointer();
        if(!rolling&&ev.type==EventType.MouseDown&&ev.button==0&&board.Contains(pointer)){float step=board.width/map.Size;spiritualColumn=((int)((pointer.x-board.x)/step)+1).ToString();spiritualRow=((int)((pointer.y-board.y)/step)+1).ToString();ev.Use();}
    }
    IEnumerator ControlSpiritualWeapon()
    {
        Vector2Int p;if(SpiritualControlError(out p)!=""||!combat.TryUseBonusAction())yield break;
        bool busy=rolling;rolling=true;panel="";int target=spiritualTarget;bool attack=spiritualAttack;
        try{spiritualWeapon.Move(p);RefreshSpiritualWeapon();if(attack)yield return SpiritualWeaponAttack(target);}finally{rolling=busy;}
    }
    IEnumerator SpiritualWeaponAttack(int target,bool sanctuaryChecked=false)
    {
        RefreshSpiritualWeapon();if(!spiritualWeapon.Active(worldRounds)||map.SceneOf(0)!=spiritualWeapon.Scene||!SpiritualTargetAllowed(spiritualWeapon.Cell,spiritualWeapon.Scene,spiritualHost,target))yield break;
        if(!sanctuaryChecked){var sanctuary=new SanctuaryPlan(target,"本次"+SpiritTitle+"攻击");yield return CheckSanctuary(0,sanctuary,(id,index)=>SpiritualTargetAllowed(spiritualWeapon.Cell,spiritualWeapon.Scene,spiritualHost,id));if(!sanctuary.Accepted)yield break;target=sanctuary.Targets[0];}
        var hit=new SpellAttackResult();yield return RollMappedSpellAttack(0,target,spiritualWeapon.Caster,SpiritTitle,hit,true,spiritualWeapon.Cell,sanctuaryChecked:true);if(hit.SanctuaryBlocked)yield break;target=hit.Target;
        if(!hit.Hit){history.Insert(0,SpiritTitle+" · "+(hit.Intercepted?"镜像拦截":"未命中")+"，伤害0；武器保留。");yield break;}
        int count=spiritualWeapon.AttackDice(hit.Critical),sides=spiritualWeapon.Sides,sum=0;var rolls=new int[count];for(int i=0;i<count;i++){rolls[i]=UnityEngine.Random.Range(1,sides+1);sum+=rolls[i];}
        int modifier=AcidSplash.Modifier(attributes[SpellAbilityIndex(spiritualWeapon.Caster)]);
        yield return PresentRoll(sides,rolls,SpiritTitle+" · "+count+"d"+sides+"＋施法调整值 "+modifier+(spiritualWeapon.Name==Spirit.Fey?" 心灵":" 力场")+"伤害 "+Math.Max(0,sum+modifier));
        var raw=new long[13];raw[spiritualWeapon.DamageType]=Math.Max(0,sum+modifier);
        if(target==0||target==-1){var extra=new ExtraMarkDamage();yield return RollMarkDamage(target==0,hit.Critical,extra);if(extra.Raw>0)raw[mark.DamageType]+=extra.Raw;}
        var reduced=new RayDamage();yield return ReduceRayPacket(true,raw,true,SpiritTitle,reduced);
        outcomeDeferDepth++;try{var retaliation=target==0?CaptureHitRetaliation(0,true):null;int amount=ApplyMappedDamagePacket(target,0,reduced.Raw,hit.Critical);if(spiritualWeapon.Name==Spirit.Fey)InflictFeyFear(target);if(retaliation!=null)yield return ResolveHitRetaliation(0,retaliation);history.Insert(0,SpiritTitle+"对"+TransitActorName(target)+"造成 "+amount+" 点结算伤害。");yield return MaintainConcentration(target==0?amount:0);if(retaliation!=null)yield return MaintainRetaliationConcentration(retaliation);RefreshBestialSpirit();ReconcileFallenRescue();}finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
    void DrawSpiritualWeaponMap(Rect board)
    {
        if(spiritualWeapon.Active(worldRounds)&&map.Scene==spiritualWeapon.Scene&&spiritualHost==int.MaxValue){var r=CellRect(board,spiritualWeapon.Cell);Fill(r,new Color(.7f,.7f,1,.55f));GUI.Label(r,spiritualWeapon.Name==Spirit.Fey?"妖":spiritualWeapon.Name==Spirit.Sword?"剑":"灵",centered);}
        Vector2Int p;if((panel=="spiritualWeapon"&&map.Scene==spiritualWeapon.Scene||panel=="spells"&&Spirit.ValidSpell(selectedSpellName))&&SpiritualInput(out p))Fill(CellRect(board,p),new Color(.5f,.7f,1,.3f));
    }
}
