using UnityEngine;
using Spirit=SpiritualWeaponEffect;

public sealed partial class TrainingGame
{
    static void CheckSynapticStatic()
    {
        var g=MindGame();
        int hp=g.combat.Hp,player=g.combat.PlayerHp;
        g.results.Enqueue(20);g.results.Enqueue(1);
        for(int i=0;i<8;i++)g.results.Enqueue(1);
        g.RunHide(g.CastStatic(g.map.Monster,1));
        AssertHide(g.combat.Hp==hp-8&&g.combat.PlayerHp==player-4&&g.Muddled(-1)&&!g.Muddled(0),"static shared psychic damage, save halves");
        g.QueueStaticSaves(-1);g.results.Enqueue(20);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.Muddled(-1),"end of turn repeat success");
        g=MindGame();
        g.results.Enqueue(1);g.results.Enqueue(20);
        for(int i=0;i<8;i++)g.results.Enqueue(1);
        g.RunHide(g.CastStatic(g.map.Player,1));
        AssertHide(g.Muddled(0)&&g.results.Count==0&&!g.IsConcentrating,"no focus required");
        g.results.Enqueue(11);g.results.Enqueue(6);
        var hit=new SpellAttackResult();
        g.RunHide(g.RollMappedSpellAttack(0,-1,1,"test",hit,true));
        AssertHide(!hit.Hit&&g.results.Count==0,"muddled attack subtracts d6");
        g.results.Enqueue(20);g.results.Enqueue(6);
        g.RunHide(g.RollMappedSpellAttack(0,-1,1,"test",hit,true));
        AssertHide(hit.Hit&&hit.Critical,"static does not invalidate natural 20");
        g.results.Enqueue(12);g.results.Enqueue(6);
        bool success=true;
        g.RunHide(g.RollSkillCheck(10,resolved:ok=>success=ok,forcedSkill:6));
        AssertHide(!success&&g.results.Count==0,"muddled skill check subtracts d6");
        g.results.Enqueue(11);
        var failed=new System.Collections.Generic.HashSet<int>();
        g.RunHide(g.RollMappedAbilitySave(0,-1,10,failed,"normal",2));
        AssertHide(failed.Count==0&&g.results.Count==0,"ordinary CON save is not concentration");
        g.CastPurity();
        g.results.Enqueue(11);g.results.Enqueue(6);
        g.RunHide(g.MaintainConcentrationCore(1));
        AssertHide(!g.IsConcentrating,"concentration save penalized");
        g.worldRounds=10;
        AssertHide(!g.Muddled(0),"static expires");
        System.Console.WriteLine("PASS: synaptic damage, repeat, attacks, checks and concentration only");
    }
    static void CheckTruthZone()
    {
        var g=MindGame();
        g.PlaceTruthZone(g.map.Monster,1);
        AssertHide(g.startStatuses.Count==0,"no save at placement");
        g.StartTruth(-1);g.StartTruth(-1);
        AssertHide(g.startStatuses.Count==1,"one start");
        g.results.Enqueue(1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.TruthRequired(-1)&&!g.TruthRequired(0),"per creature truth");
        var far=new Vector2Int(9,0);
        g.ObserveTruthMove(-1,far,g.map.Monster,1,1,false);g.ObserveTruthMove(-1,far,g.map.Monster,1,1,false);
        AssertHide(g.startStatuses.Count==1,"one first entry separate from start");
        g.results.Enqueue(20);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.TruthRequired(-1),"later success does not remove ongoing restriction");
        g.worldRounds=100;
        AssertHide(!g.TruthRequired(-1),"truth expiry");
    }
    static void CheckSwiftQuiver()
    {
        var g=MindGame();
        AssertHide(!UsesArrowsOrBolts("手铳")&&!UsesArrowsOrBolts("飞镖")&&UsesArrowsOrBolts("手弩"),"arrow and bolt restrictions");
        g.RunHide(g.SwiftVolley(true));
        AssertHide(g.SwiftActive&&!g.rolling&&g.swiftShot==0,"may cast before equipping a bow");
        foreach(var w in Weapon.Available)if(w.Name=="长弓")g.selectedWeapon=w;
        AssertHide(g.carriedWeapons.TrySetCarried("长弓",true,v=>true),"equip longbow");
        AssertHide(g.SwiftError(g.selectedWeapon)=="","legal bow shot");
        var volley=g.SwiftVolley(false);
        AssertHide(volley.MoveNext()&&g.swiftShot==1&&!g.combat.BonusActionAvailable&&g.combat.ActionAvailable,"one bonus action for volley");
        g.swiftChoice=1;
        AssertHide(volley.MoveNext()&&volley.Current is System.Collections.IEnumerator,"first independent roll");
        AssertHide(volley.MoveNext()&&g.swiftShot==2,"second shot offered");
        g.swiftChoice=-1;
        AssertHide(!volley.MoveNext()&&!g.rolling&&g.swiftShot==0&&g.fighter.AttacksRemaining==0,"decline second without fighter attacks");
        g.worldRounds=10;
        AssertHide(!g.SwiftActive,"quiver expires");
    }
    static void CheckFeySpirit()
    {
        foreach(FeySpiritRules.Mood mood in System.Enum.GetValues(typeof(FeySpiritRules.Mood))){
            var g=MindGame();
            g.InitializeHadar();
            var levels=new string[PlayerClasses.Names.Length];
            for(int j=0;j<levels.Length;j++)levels[j]=j==4?"7":"0";
            AssertHide(g.classes.TryApply(levels,4),"warlock caster");
            var p=new Vector2Int(3,0);
            var dest=new Vector2Int(2,0);
            var shadow=new Vector2Int(3,0);
            g.CastSummonFey(4,5,mood,p);
            var unit=g.bestialSpirit.Unit;
            AssertHide(unit!=null&&unit.CharmImmune&&unit.CreatureType==6&&unit.MaxHp==50&&unit.Armor==17&&unit.AttacksPerAction==2,"fey stats");
            AssertHide(unit.ReceiveVerbalOrders(SummonCommand.AssistCombat,out bool changed)&&unit.BeginTurn(1,false),"commanded fey");
            AssertHide(g.FeyStepError(unit,g.map.Monster,shadow,-1)!=""&&unit.BonusAvailable,"occupied landing rejected");
            if(mood==FeySpiritRules.Mood.Mirthful)g.results.Enqueue(1);
            g.RunHide(g.SpiritFeyStep(unit,dest,shadow,-1));
            AssertHide(unit.X==dest.x&&unit.MovementRemaining==30&&!unit.BonusAvailable&&unit.ActionAvailable,"fey step consumes only bonus action");
            if(mood==FeySpiritRules.Mood.Fuming){
                int hp=g.combat.Hp;
                g.results.Enqueue(1);g.results.Enqueue(20);
                for(int i=0;i<4;i++)g.results.Enqueue(6);
                g.RunHide(g.ResolveSpiritAttack(unit,-1));
                AssertHide(g.combat.Hp==hp-32&&g.results.Count==0&&!g.UseFumingStrike(unit.Id),"fuming advantage once and 4d6 critical");
            }else if(mood==FeySpiritRules.Mood.Mirthful){
                AssertHide(g.CharmedBy(-1,0)&&g.CharmedBy(-1,unit.Id),"mirthful dual charm");
                g.NoteCharmDamage(-1,null,0);
                AssertHide(g.CharmedBy(-1,0),"no charm loss for zero");
                g.NoteCharmDamage(-1,null,1);
                AssertHide(!g.CharmedBy(-1,0)&&!g.CharmedBy(-1,unit.Id),"any damage ends fey charm");
            }else{
                AssertHide(g.vision.Light(15,0,0)==2&&g.vision.Light(20,5,0)==2&&g.vision.Light(25,5,0)==0,"tricksy footprint");
                AssertHide(g.vision.Quality(10,0,25,0,60,0)==2&&g.vision.Quality(10,0,25,0,60,0,0,true)==0,"magical darkness and truesight");
                g.ApplySharedTurnEnd(unit.Id);
                AssertHide(g.vision.Light(15,0,0)==2,"shadow survives this turn");
                g.DispelSunburstDarkness(0,new Vector2Int(15,0));
                AssertHide(g.vision.Light(15,0,0)==0&&g.vision.Light(15,5,0)==2,"partial shadow removal");
                g.ApplySharedTurnEnd(unit.Id);
                AssertHide(g.vision.Light(15,5,0)==0,"shadow ends on next turn");
            }
        }
    }
    static TrainingGame ProfileGame(SpiritProfile.Template form,int caster,Vector2Int cell,int slot=6)
    {
        var g=MindGame();
        string[] levels=new string[PlayerClasses.Names.Length];
        for(int i=0;i<levels.Length;i++)levels[i]=i==caster?"11":"0";
        AssertHide(g.classes.TryApply(levels,caster),"profile caster");
        g.CastProfile(form,cell,caster,slot);
        g.RefreshBestialSpirit();
        var u=g.bestialSpirit.Unit;
        AssertHide(u!=null&&u.ReceiveVerbalOrders(SummonCommand.AssistCombat,out bool changed)&&u.BeginTurn(1,false),"command profile");
        return g;
    }
    void RunConstruct(System.Collections.IEnumerator flow,params int[] picks)
    {
        var choices=new System.Collections.Generic.Queue<int>(picks);
        RunConstructStep(flow,choices);
        AssertHide(choices.Count==0,"missing construct prompt");
    }
    void RunConstructStep(System.Collections.IEnumerator flow,System.Collections.Generic.Queue<int> picks)
    {
        if(flow.GetType().Name.Contains("<PresentRoll>"))return;
        while(flow.MoveNext()){
            if(flow.Current is System.Collections.IEnumerator nested)RunConstructStep(nested,picks);
            else if(constructPending)constructChoice=picks.Dequeue();
            else throw new System.Exception("unexpected pause "+flow.GetType().Name);
        }
    }
    static void CheckUndeadSpirits()
    {
        var near=new Vector2Int(2,0);
        var g=ProfileGame(SpiritProfile.UndeadForms[0],4,near,3);
        var u=g.bestialSpirit.Unit;
        AssertHide(u.Spaces==1&&u.Hp==30&&u.Armor==14&&u.CreatureType==13&&u.FearImmune&&
            u.IsDamageImmune(8)&&u.IsDamageImmune(9)&&u.ParalysisImmune&&u.PoisonImmune&&u.ExhaustionImmune,"undead defenses");
        g.results.Enqueue(15);g.results.Enqueue(6);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.GhostFearActive(-1)&&g.FearDisadvantage(-1)&&!g.FearAllowsMovement(-1,near),"deathly touch");
        g.turnConditions.EndTurn(-1);
        AssertHide(!g.GhostFearActive(-1),"fear expiry");
        var wall=new WallGeometry("Wall of Stone"){Scene=0,Expires=100};
        wall.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,10));
        g.walls.Add(wall);
        var embedded=new Vector2Int(3,0);
        AssertHide(g.map.MoveSummon(u.Id,embedded)&&u.MovementRemaining==20,"wall transit as difficult terrain");
        g.results.Enqueue(8);
        g.RunHide(g.EndGhostPassage(u));
        AssertHide(u.Hp==22&&u.X==2&&u.Y==0,"object shunt and damage");
        g.walls.Clear();
        var force=new WallGeometry("Wall of Force"){Scene=0,Expires=100};
        force.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,10));
        g.walls.Add(force);
        AssertHide(!g.map.CanMoveSummon(u.Id,new Vector2Int(5,0)),"force barrier blocks incorporeal movement");
        g.walls.Clear();
        AssertHide(g.map.MoveMonster(new Vector2Int(1,2))&&g.map.MoveMonster(new Vector2Int(3,2))&&g.map.MoveMonster(new Vector2Int(3,0)),"set up transit");
        AssertHide(!g.map.CanMoveSummon(u.Id,g.map.Monster)&&g.map.MoveSummon(u.Id,new Vector2Int(4,0))&&
            u.MovementRemaining==5,"through creature costs extra but cannot end there");
        g=ProfileGame(SpiritProfile.UndeadForms[1],1,near);
        g.InitializeStinkingCloud();
        g.combat.ExtraParalysis=player=>g.turnConditions.Has(player?0:-1,2,g.worldRounds);
        g.combat.ExtraConditionRemoval=(player,c,t)=>g.EndAuxiliaryCondition(player?0:-1,c,t);
        u=g.bestialSpirit.Unit;
        g.SpiritTurnStart(0);g.SpiritTurnStart(u.Id);
        AssertHide(g.startStatuses.Count==0,"festering aura excludes caster and spirit");
        g.SpiritTurnStart(-1);g.results.Enqueue(1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.MonsterPoisoned&&!g.combat.MonsterParalyzed,"festering aura");
        g.results.Enqueue(17);g.results.Enqueue(5);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.combat.MonsterParalyzed&&!g.combat.MonsterCanAct&&g.combat.Hp==986,"claw paralysis after first damage");
        g.combat.MonsterParalyzed=false;
        AssertHide(g.combat.MonsterParalyzed,"hold source cannot remove claw");
        g.SpiritTurnStart(-1);
        AssertHide(!g.combat.MonsterPoisoned&&g.combat.MonsterParalyzed,"poison expires before paralysis");
        g.turnConditions.EndTurn(-1);
        AssertHide(!g.combat.MonsterParalyzed,"claw expires");
        g.UndeadSpiritHit(u,g.ProfileFor(u),-1,true);
        g.ApplyLesserRestoration(false,2);
        AssertHide(!g.combat.MonsterParalyzed,"restoration clears claw");
        g=ProfileGame(SpiritProfile.UndeadForms[2],1,new Vector2Int(7,0),3);
        u=g.bestialSpirit.Unit;
        AssertHide(u.Hp==20&&!g.CanSpiritOpportunity(u)&&g.SpiritAttackRange(u)==150,"skeletal stats");
        g.results.Enqueue(20);
        for(int i=0;i<4;i++)g.results.Enqueue(4);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.combat.Hp==978&&g.results.Count==0,"grave bolt critical");
    }
    static void CheckFiendSpirits()
    {
        foreach(bool killed in new[]{true,false}){
            var g=ProfileGame(SpiritProfile.Fiends[0],4,new Vector2Int(3,0));
            var u=g.bestialSpirit.Unit;
            AssertHide(u.Spaces==2&&u.Hp==50&&u.Speed==40&&u.Armor==18&&u.CreatureType==7&&
                u.ResistsType(5)&&u.IsDamageImmune(9)&&u.PoisonImmune,"fiend defenses");
            if(killed){u.Damage(100,0);g.RefreshBestialSpirit();}
            g.EndConcentration("test");
            AssertHide(g.deathThroes.Count==1&&g.deathThroes.Peek().Targets.Count==1,"one explosion with original targets");
            g.results.Enqueue(killed?1:20);g.results.Enqueue(7);g.results.Enqueue(8);
            g.RunHide(g.DrainDamageEffects());
            AssertHide(g.combat.Hp==(killed?979:990)&&g.results.Count==0&&!g.PendingDamageEffects,"death throes and saved half");
        }
        var d=ProfileGame(SpiritProfile.Fiends[1],1,new Vector2Int(3,0),7);
        var devil=d.bestialSpirit.Unit;
        AssertHide(devil.Hp==55&&d.SpiritAttackRange(devil)==5,"devil scaling");
        d.vision.AddZone(true,5,0,2,d.worldRounds);
        AssertHide(d.SpiritSees(devil,-1,d.map.Monster,1),"devil sees magical darkness");
        d.vision.AddFog(5,0,1,d.worldRounds);
        AssertHide(!d.SpiritSees(devil,-1,d.map.Monster,1),"fog blocks devil sight");
        d.vision.EndDarkness();d.vision.EndFog();
        d.results.Enqueue(1);d.results.Enqueue(19);
        var save=d.RollSummonSavingThrow(devil,2);
        AssertHide(save.Value==19&&save.Dice.Length==2,"fiend magic resistance");
        d.results.Enqueue(4);
        AssertHide(d.RollSummonSavingThrow(devil,2,magical:false).Dice.Length==1,"mundane save");
        d.ProfileFor(devil).FireRanged=true;
        AssertHide(d.SpiritAttackRange(devil)==150&&d.CanSpiritOpportunity(devil)&&d.UndeadOpportunityReach(devil)==5,"devil modes");
        d.results.Enqueue(15);d.results.Enqueue(2);d.results.Enqueue(4);
        d.RunHide(d.ResolveSpiritAttack(devil,-1));
        AssertHide(d.combat.Hp==984&&d.results.Count==0,"ranged fiery strike");
        foreach(int roll in new[]{1,15}){
            var g=ProfileGame(SpiritProfile.Fiends[2],4,new Vector2Int(2,0));
            var u=g.bestialSpirit.Unit;
            AssertHide(u.Hp==60&&!g.CanYugolothStep(u,new Vector2Int(9,0))&&!g.CanYugolothStep(u,new Vector2Int(1,0)),"illegal teleport");
            g.results.Enqueue(roll);if(roll!=1)g.results.Enqueue(4);
            var flow=g.ResolveSpiritAttack(u,-1);
            while(flow.MoveNext()){
                var next=(System.Collections.IEnumerator)flow.Current;
                if(!next.GetType().Name.Contains("<YugolothStep>")){g.RunHide(next);continue;}
                AssertHide(next.MoveNext()&&g.yugolothPending==u,"teleport prompt");
                g.yugolothCell=new Vector2Int(8,0);g.yugolothDecision=1;
                g.RunHide(next);
            }
            AssertHide(u.X==8&&u.Y==0&&u.MovementRemaining==40&&u.BonusAvailable&&g.yugolothPending==null,"after hit or miss teleport");
        }
    }
    static void CheckGiantInsects()
    {
        var g=ProfileGame(SpiritProfile.Insects[0],11,new Vector2Int(1,2));
        g.InitializeStinkingCloud();
        var u=g.bestialSpirit.Unit;
        AssertHide(u.CreatureType==1&&u.Hp==50&&u.Armor==17&&u.Spaces==2&&u.Speed==40&&!u.IsDamageImmune(10)&&
            g.bestialSpirit.Expires==g.worldRounds+100&&g.concentrationExpiresWorld==g.bestialSpirit.Expires,"giant insect statistics");
        g.results.Enqueue(1);
        g.RunHide(g.SpewVenom(u,-1));
        AssertHide(g.combat.MonsterPoisoned&&!u.BonusAvailable&&u.ActionAvailable,"venomous spew");
        g.combat.ClearPoison(false);
        AssertHide(!g.combat.MonsterPoisoned,"venom cure");
        g.results.Enqueue(20);g.results.Enqueue(6);g.results.Enqueue(6);g.results.Enqueue(4);g.results.Enqueue(4);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.combat.Hp==971&&g.results.Count==0,"critical jab doubles both dice");
        g=ProfileGame(SpiritProfile.Insects[1],11,new Vector2Int(1,2));
        u=g.bestialSpirit.Unit;
        g.ProfileFor(u).WebSelected=true;
        AssertHide(g.SpiritAttackRange(u)==60&&g.UndeadOpportunityReach(u)==10&&g.CanSpiritOpportunity(u),"spider modes");
        g.results.Enqueue(20);g.results.Enqueue(10);g.results.Enqueue(10);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.combat.Hp==971&&g.TimeSpellSpeed(-1,30)==0,"web bolt slows on hit");
        g.results.Enqueue(20);g.results.Enqueue(6);g.results.Enqueue(6);g.results.Enqueue(4);g.results.Enqueue(4);
        g.RunHide(g.ResolveSpiritAttack(u,-1,true));
        AssertHide(g.combat.Hp==942&&g.results.Count==0&&u.AttacksRemaining==2,"reaction uses jab without changing mode");
        g.turnConditions.EndTurn(u.Id);g.SpiritTurnStart(-1);
        AssertHide(g.TimeSpellSpeed(-1,30)==0,"web persists through victim turn");
        g.SpiritTurnStart(u.Id);
        AssertHide(g.TimeSpellSpeed(-1,30)==30,"web expires at spider start");
        g.worldRounds=g.bestialSpirit.Expires;g.RefreshBestialSpirit();
        AssertHide(!g.bestialSpirit.Active,"insect expires after ten minutes");
    }
    static void CheckDragonSpirit()
    {
        var g=MindGame();
        g.InitializePoisonProtection();
        var form=SpiritProfile.Dragons[0];
        var rules=new SpiritProfile(form,5,4,12,4,9);
        var choice=System.Array.Find(g.SpiritChoices,c=>c.Name=="Summon Dragon");
        AssertHide(g.CheckSpiritSite(choice.Name,new Vector2Int(13,0),rules.CreateUnit(1),choice.Range)!=""&&
            g.CheckSpiritSite(choice.Name,new Vector2Int(12,0),rules.CreateUnit(1),choice.Range)=="","dragon range");
        g.CastProfile(form,new Vector2Int(1,2),1,5,4,9);
        var u=g.bestialSpirit.Unit;
        AssertHide(u!=null&&u.Spaces==2&&u.SwimSpeed==30&&u.Armor==19&&u.Hp==50&&u.CreatureType==4,"dragon body");
        AssertHide(g.combat.AdjustIncomingTypedDamage(true,11,9)==5&&g.combat.AdjustIncomingTypedDamage(true,11,4)==11&&
            u.ResistsType(4)&&u.ResistsType(5)&&u.ResistsType(7)&&u.ResistsType(9)&&u.ResistsType(3)&&!u.ResistsType(1),"shared resistance");
        AssertHide(u.ReceiveVerbalOrders(SummonCommand.AssistCombat,out bool changed)&&g.summonTurns.Begin(new[]{u},1),"dragon initiative");
        AssertHide(g.CanSpiritOpportunity(u)&&g.UndeadOpportunityReach(u)==10,"dragon reach");
        AssertHide(BreathTemplate.TryCreate(1,2,2,3,1,1.5,.5,false,out var cone,false,30)&&
            g.BreathTargets(u.Id,cone).Count==1&&g.BreathTargets(u.Id,cone).Contains(-1),"dragon cone");
        g.results.Enqueue(1);g.results.Enqueue(5);g.results.Enqueue(6);
        g.RunHide(g.UseDragonBreath(u.Id,cone));
        AssertHide(g.combat.Hp==989&&g.results.Count==0&&!g.DragonBreathReady(u.Id)&&!u.ActionAvailable&&u.AttacksRemaining==2,"breath opens multiattack once");
        g.results.Enqueue(20);g.results.Enqueue(6);g.results.Enqueue(6);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.combat.Hp==968&&u.AttacksRemaining==1,"10 foot rend");
        AssertHide(u.Attack()&&!u.Attack()&&!u.UseMultiattackExtra(),"no extra rend or breath");
        g.summonTurns.EndCurrent();
        AssertHide(g.summonTurns.Begin(new[]{u},2)&&u.Attack()&&u.Attack()&&g.DragonBreathReady(u.Id),"breath after rend");
        g.results.Enqueue(20);g.results.Enqueue(3);g.results.Enqueue(4);
        g.RunHide(g.UseDragonBreath(u.Id,cone));
        AssertHide(g.combat.Hp==965&&!u.Attack()&&!u.UseMultiattackExtra(),"successful save halves");
        u.Damage(100,0);g.RefreshBestialSpirit();
        AssertHide(g.DragonWardActive(9)&&g.bestialSpirit.Unit==null,"shared ward survives spirit");
        g.EndConcentration("test");
        AssertHide(!g.DragonWardActive(9),"ward ends with spell");
    }
    static void CheckConstructs()
    {
        var near=new Vector2Int(2,0);
        var g=ProfileGame(SpiritProfile.Constructs[1],1,near);
        var u=g.bestialSpirit.Unit;
        AssertHide(u.Hp==70&&u.Armor==19&&u.CreatureType==3&&u.PoisonImmune&&u.ExhaustionImmune&&
            u.CharmImmune&&u.FearImmune&&u.ParalysisImmune&&u.Damage(9,9)==4,"construct stats and poison resistance");
        g.results.Enqueue(10);
        g.RunHide(g.MeleeContact(-1,u.Id));
        AssertHide(g.combat.Hp==990&&g.results.Count==0,"heated body");
        g=ProfileGame(SpiritProfile.Constructs[2],1,near);
        u=g.bestialSpirit.Unit;
        g.results.Enqueue(1);
        g.SpiritTurnStart(-1);
        g.RunConstruct(g.ResolveStartStatus(),0);
        AssertHide(g.combat.MonsterOpportunityBlocked&&g.TimeSpellSpeed(-1,30)==15,"stony lethargy");
        g.SpiritTurnStart(-1);
        g.RunConstruct(g.ResolveStartStatus(),1);
        AssertHide(g.TimeSpellSpeed(-1,30)==30&&g.results.Count==0,"stone expiration");
        g=ProfileGame(SpiritProfile.Constructs[0],1,near);
        u=g.bestialSpirit.Unit;
        u.Damage(2,0,sourceActor:-1);
        g.results.Enqueue(20);g.results.Enqueue(8);g.results.Enqueue(8);
        g.RunConstruct(g.DrainDamageEffects(),0);
        AssertHide(g.combat.Hp==974&&!u.ReactionAvailable&&u.ActionAvailable,"clay retaliatory slam");
        u.Damage(1,0,sourceActor:-1);
        AssertHide(!g.PendingDamageEffects,"clay cannot react twice");
        g=ProfileGame(SpiritProfile.Constructs[0],1,new Vector2Int(6,0));
        u=g.bestialSpirit.Unit;
        u.Damage(2,0,sourceActor:-1);
        g.RunConstruct(g.DrainDamageEffects(),0,0,0);
        AssertHide(u.X==3&&u.Y==0&&u.MovementRemaining==30&&!u.ReactionAvailable,"clay free movement");
    }
    static void CheckProfiles()
    {
        var near=new Vector2Int(2,0);
        var g=ProfileGame(SpiritProfile.Aberrations[2],1,near);
        var u=g.bestialSpirit.Unit;
        AssertHide(u.MaxHp==60&&u.Armor==17&&u.CreatureType==0&&u.IsDamageImmune(10),"aberrant spirit stats");
        u.Damage(9,0);
        g.results.Enqueue(20);g.results.Enqueue(10);g.results.Enqueue(10);
        g.RunHide(g.ResolveSpiritAttack(u,-1));
        AssertHide(g.combat.Hp==971&&g.combat.HealMonster(8)==0,"slaad critical and wound");
        g.SpiritTurnStart(-1);
        AssertHide(g.combat.MonsterHealingBlocked,"wound spans target turn");
        g.SpiritTurnStart(u.Id);g.RunHide(g.ResolveStartStatus());
        AssertHide(u.Hp==56&&g.combat.HealMonster(8)==8,"regeneration and healing unlock");
        g=ProfileGame(SpiritProfile.Aberrations[1],4,new Vector2Int(1,1));
        u=g.bestialSpirit.Unit;
        g.results.Enqueue(1);g.results.Enqueue(5);g.results.Enqueue(6);
        g.SpiritTurnStart(u.Id);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==989&&g.combat.PlayerHp==g.combat.PlayerMaxHp&&g.results.Count==0,"whispering aura excludes owner");
        u.SleepStage=1;
        g.SpiritTurnStart(u.Id);
        AssertHide(g.startStatuses.Count==0,"incapacitated aura");
        foreach(bool angel in new[]{false,true}){
            g=ProfileGame(angel?SpiritProfile.Celestials[0]:SpiritProfile.Aberrations[0],angel?6:4,new Vector2Int(7,0));
            u=g.bestialSpirit.Unit;
            AssertHide(g.SpiritAttackRange(u)==(angel?600:150)&&!g.SpiritThreatened(u),"ranged profiles");
            g.RunHide(g.ResolveSpiritAttack(u,-1,true));
            AssertHide(g.combat.Hp==1000,"no ranged opportunity");
            g.results.Enqueue(20);
            for(int i=0;i<(angel?4:2);i++)g.results.Enqueue(6);
            g.RunHide(g.ResolveSpiritAttack(u,-1));
            AssertHide(g.combat.Hp==(angel?968:979)&&g.results.Count==0,"ranged critical");
        }
        g=ProfileGame(SpiritProfile.Celestials[1],9,new Vector2Int(0,1));
        u=g.bestialSpirit.Unit;
        AssertHide(u.Spaces==2&&u.MaxHp==50&&u.Armor==19&&u.ResistsType(11)&&u.CharmImmune&&u.FearImmune,"celestial stats");
        g.combat.ApplyPlayerDamage(7);
        g.results.Enqueue(2);g.results.Enqueue(2);
        g.RunHide(g.SpiritHealingTouch(u,0));
        AssertHide(g.combat.PlayerHp==g.combat.PlayerMaxHp&&!u.ActionAvailable,"healing touch");
        u.EndTurn();u.BeginTurn(2,false);
        AssertHide(!g.CanSpiritHeal(u,0),"no second touch");
        var ward=g.DefenderWard(u,g.map.Monster,1,null);
        AssertHide(ward.MoveNext()&&g.defenderPending&&g.defenderCandidates.Contains(0),"defender chooses a visible recipient");
        g.defenderChoice=g.defenderCandidates.IndexOf(0);
        g.results.Enqueue(9);g.RunHide(ward);
        AssertHide(g.ActorTemporaryHp(0)==9,"defender temporary hit points");
        g.spiritColumn="20";g.spiritRow="1";
        AssertHide(g.ProfileError(System.Array.Find(g.SpiritChoices,c=>c.Name=="Summon Celestial"),9,6)!="","reject clipped footprint");
        g.EndConcentration("test");
        AssertHide(g.map.Summons.Count==0,"dismissal");
    }
    static void CheckElementalSpirit()
    {
        int[] damageTypes={7,0,5,4};
        for(int i=0;i<4;i++){
            var g=MindGame();
            var levels=new string[PlayerClasses.Names.Length];
            for(int j=0;j<levels.Length;j++)levels[j]=j==1?"7":"0";
            AssertHide(g.classes.TryApply(levels,1),"wizard caster");
            var p=new Vector2Int(2,0);
            g.CastSummonElemental(1,7,(ElementalSpiritRules.Form)i,p);
            var unit=g.bestialSpirit.Unit;
            AssertHide(unit!=null&&unit.Speed==40&&unit.MaxHp==80&&unit.Armor==18&&unit.AttacksPerAction==3,"summon elemental stats");
            AssertHide(g.SummonDamageType(unit)==damageTypes[i]&&g.SummonDamageBonus(unit)==11&&g.SummonAttackBonus(unit)==3,"elemental damage and spell modifier");
            AssertHide(unit.ResistsType(7)==(i==0)&&unit.ResistsType(12)==(i==0)&&unit.ResistsType(1)==(i==1)&&unit.ResistsType(2)==(i==1)&&unit.IsDamageImmune(5)==(i==2)&&unit.ResistsType(3)==(i==3),"elemental defenses");
            AssertHide(!unit.HasVerbalOrders&&unit.ReceiveVerbalOrders(SummonCommand.AssistCombat,out bool changed)&&unit.BeginTurn(1,false),"commanded elemental");
            int hp=g.combat.Hp;
            g.results.Enqueue(20);g.results.Enqueue(10);g.results.Enqueue(10);
            g.RunHide(g.ResolveSpiritAttack(unit,-1));
            AssertHide(g.combat.Hp==hp-31&&unit.AttacksRemaining==2&&g.results.Count==0,"elemental critical with no pack tactics");
            g.EndConcentration("test");
            AssertHide(!unit.Alive&&g.map.Summons.Count==0,"spirit cleanup");
        }
    }
    static void CheckPowerCircle()
    {
        var g=MindGame();
        g.steedRules=new OtherworldlySteedRules(5,SteedKind.Fey);
        var ally=g.steed=g.steedRules.CreateUnit(42);
        AssertHide(g.map.AddSummon(ally,new Vector2Int(0,6)),"circle ally");
        g.CastPowerCircle();
        AssertHide(g.PowerBenefits(0)&&!g.PowerBenefits(-1)&&g.PowerBenefits(42),"30 feet and allies only");
        g.results.Enqueue(3);g.results.Enqueue(18);
        AssertHide(g.RollArmorSave(true,3).Value==18&&g.results.Count==0,"magic save advantage");
        g.results.Enqueue(4);
        AssertHide(g.RollArmorSave(true,1,magical:false).Dice.Length==1,"nonmagical saves unaffected");
        g.results.Enqueue(1);g.results.Enqueue(20);
        g.results.Enqueue(1);g.results.Enqueue(20);
        for(int i=0;i<8;i++)g.results.Enqueue(1);
        int hp=g.combat.PlayerHp;
        g.RunHide(g.ResolveMonsterAreaSpellCore(DirectSpell.Find("Fireball"),3,new Vector2Int(0,3)));
        AssertHide(g.results.Count==0&&g.combat.PlayerHp==hp&&ally.Hp==ally.MaxHp,"successful saves inside avoid damage");
        AssertHide(ally.BeginTurn(1,false)&&g.map.MoveSummon(42,new Vector2Int(0,7))&&!g.PowerBenefits(42),"leaving aura");
        g.results.Enqueue(20);
        for(int i=0;i<8;i++)g.results.Enqueue(1);
        g.RunHide(g.ResolveMonsterAreaSpellCore(DirectSpell.Find("Fireball"),3,new Vector2Int(0,9)));
        AssertHide(ally.Hp==ally.MaxHp-4&&g.results.Count==0,"successful save outside takes half");
        AssertHide(g.ApplyMappedAreaDamage(0,-1,3,6,"test",false)==0,"mapped save avoidance");
        AssertHide(g.ApplyMappedAreaDamage(0,-1,3,6,"test",true)==3,"failed magic save still full");
        g.EndConcentration("test");
        AssertHide(!g.PowerBenefits(0)&&g.ApplyMappedAreaDamage(0,-1,2,6,"test",false)==2,"normal half damage after expiry");
        g=MindGame();
        g.steedRules=new OtherworldlySteedRules(5,SteedKind.Fey);
        ally=g.steed=g.steedRules.CreateUnit(44);
        AssertHide(g.map.AddSummon(ally,new Vector2Int(0,6)),"second circle ally");
        g.CastPowerCircle();
        g.results.Enqueue(1);g.results.Enqueue(1);
        g.results.Enqueue(20);g.results.Enqueue(20);
        for(int i=0;i<8;i++)g.results.Enqueue(2);
        g.RunHide(g.ResolveMonsterAreaSpellCore(DirectSpell.Find("Fireball"),3,new Vector2Int(0,3)));
        AssertHide(g.combat.PlayerHp==0&&!g.PowerBenefits(44)&&ally.Hp==ally.MaxHp,"simultaneous saves before concentration loss");
    }
    static void CheckWatchHound()
    {
        var g=MindGame();
        var p=new Vector2Int(2,0);
        g.houndPassword=" ";
        AssertHide(g.HoundError(p)!="","password required");
        g.houndPassword="门卫";
        g.houndSpeakers.Add(0);
        AssertHide(g.HoundError(p)==""&&g.HoundError(g.map.Player)!="","visible empty space");
        g.CastHound(p,1);
        var dog=g.hounds[0];
        AssertHide(!g.IsConcentrating&&g.map.CanPlaceSummon(p,1)&&g.history.FindAll(x=>x.Contains("大声吠叫")).Count==1,"only unknown entrant alerts, intangible");
        g.HoundTurnStart(0);
        AssertHide(g.startStatuses.Count==0&&!g.CanMoveHound(dog,new Vector2Int(3,0)),"no immediate bite or movement");
        int before=g.combat.Hp;
        g.terrainTurn++;
        g.HoundTurnStart(-1);
        AssertHide(g.startStatuses.Count==0,"player turn only");
        g.HoundTurnStart(0);g.HoundTurnStart(0);
        AssertHide(g.startStatuses.Count==1,"one bite per turn");
        g.results.Enqueue(1);
        for(int i=0;i<4;i++)g.results.Enqueue(3);
        g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==before-12,"4d8 force on failed save");
        g.terrainTurn++;
        g.HoundTurnStart(0);
        g.results.Enqueue(20);
        g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==before-12&&g.results.Count==0,"saved bite");
        AssertHide(!g.CanMoveHound(dog,new Vector2Int(9,0)),"move cap");
        g.MoveHound(dog,new Vector2Int(8,0));
        AssertHide(!g.combat.MagicActionAvailable&&dog.Cell.x==8,"move costs magic action");
        g.terrainTurn++;
        g.HoundTurnStart(0);
        AssertHide(g.startStatuses.Count==0,"out of reach");
        g.worldRounds=4800;
        g.RefreshHounds();
        AssertHide(g.hounds.Count==0,"hound expires");
    }
    static void CheckDispelEvil()
    {
        var g=MindGame();
        g.CastDispelEvil(1);
        for(int type=0;type<=13;type++){
            g.monsterProfile.TryApply(type,2);
            bool eligible=type==2||type==5||type==6||type==7||type==13;
            AssertHide(g.EvilGoodAttackPenalty(-1,0)==eligible&&g.DismissalTarget(-1)==eligible,"dispel evil type "+type);
        }
        g.charms.Add("fixture",-1,0,0);
        g.charms.Add("fixture",0,0,0);
        AssertHide(g.CanBreakEnchantment(0)&&g.DispelEvilReady,"dispel self by touch");
        g.RunHide(g.UseDispelEvil(0,false));
        AssertHide(!g.IsConcentrating&&!g.combat.MagicActionAvailable&&!g.charms.Active(0,-1,0)&&g.charms.Active(0,0,0),"cure only affected sources");
        for(int i=0;i<3;i++){
            g=MindGame();
            g.monsterProfile.TryApply(6,2);
            g.monsterProfile.NativeToTraining=i==1;
            g.CastDispelEvil(1);
            g.results.Enqueue(i==0?20:1);
            g.RunHide(g.UseDispelEvil(-1,true));
            AssertHide(!g.IsConcentrating&&g.results.Count==0&&(g.map.SceneOf(-1)<0)==(i==2),"dismissal save and native plane "+i);
            AssertHide(g.divineWord.CanEnter(-1,0,0),"dismissal has no divine word lockout");
        }
    }
    static void CheckMoonlight()
    {
        var g=MindGame();
        g.vision.BaseLight=2;
        g.InitializeLifeAura();
        g.CastMoonlight(1,4);
        AssertHide(g.vision.Light(20,0,0)==0&&g.vision.Light(40,0,0)==1&&g.vision.Light(45,0,0)==2,"moonlight radii");
        AssertHide(g.combat.DamageResistance(true,11)&&!g.AuraResistance(-1,11),"personal radiant resistance");
        long[] packet=new long[13];
        for(int i=0;i<6;i++)g.results.Enqueue(2);
        g.RunHide(g.AddMoonlightDamage(false,packet));
        AssertHide(packet[11]==4,"moonlight melee damage");
        g.RunHide(g.AddMoonlightDamage(true,packet));
        AssertHide(packet[11]==12&&g.results.Count==0,"moonlight critical dice");
        g.QueueMoonlight(true,null,5);
        g.QueueMoonlight(true,-1,0);
        g.QueueMoonlight(true,-1,1);
        AssertHide(g.moonDamage.Count==1,"only creature damage triggers");
        g.terrainActor=0;
        var flow=g.DrainDamageEffects();
        while(flow.MoveNext()){
            var sub=(System.Collections.IEnumerator)flow.Current;
            if(g.moonDamage.Count==0&&!g.moonPrompt&&g.combat.PlayerReactionAvailable){
                AssertHide(sub.MoveNext()&&g.moonPrompt,"reaction choice");
                g.results.Enqueue(1);g.moonChoice=1;
            }
            g.RunHide(sub);
        }
        AssertHide(!g.combat.PlayerReactionAvailable&&g.turnConditions.Has(-1,0,0),"moonlight uses reaction");
        g.turnConditions.EndTurn(0);
        AssertHide(g.turnConditions.Has(-1,0,0),"blind through caster turn");
        g.turnConditions.EndTurn(0);
        AssertHide(!g.turnConditions.Has(-1,0,0),"blind expires next turn");
        g.ResetMoonlight();
        AssertHide(g.vision.Light(0,0,0)==2,"remove light");
    }
    static void CompleteScryChannel(TrainingGame g)
    {
        AssertHide(g.ScryError()=="","legal Scrying");
        g.BeginScry(g.CaptureScry(),5);
        var clock=g.sensor.Casting;
        for(int i=1;i<100;i++)AssertHide(clock.Continue(i+1,i),"Scrying channel");
        g.worldRounds=100;
        g.FinishSensor();
        AssertHide(!g.SensorReady&&g.ScryDue,"Scrying awaits its own save");
        g.RunHide(g.FinishScry());
    }
    static void CheckTerrainDivination()
    {
        var g=WallGame(true);
        g.selectedNatureFacts.Add(2);g.selectedNatureFacts.Add(4);
        AssertHide(g.NatureError()!="","exactly three topics");
        g.selectedNatureFacts.Add(3);g.natureSetting=2;
        AssertHide(g.NatureError()!="","built area");
        g.natureSetting=1;g.natureKind=1;
        AssertHide(g.NatureError()=="","underground survey");
        var query=g.CaptureNature();
        g.selectedNatureFacts.Clear();
        g.monsterProfile.TryApply(13,2);g.monsterProfile.TryApplyChallenge(12);
        AssertHide(!g.HighChallengeLocation(query).Contains("亡灵"),"CR9 not detected");
        g.monsterProfile.TryApplyChallenge(13);
        g.RunHide(g.ResolveNature(query));
        string report=string.Join(" ",g.natureFindings);
        AssertHide(g.natureFindings.Count==4&&report.Contains("300尺")&&report.Contains("亡灵")&&
            report.Contains("第2行 · 第5列")&&report.Contains("石质"),"captured facts, CR10, water and mineral");
        g.Signature(-1,false,true).ProtectedUntil=10;
        AssertHide(!g.HighChallengeLocation(query).Contains("亡灵"),"warded creature excluded");
        AssertHide(g.map.TeleportPlayer(new Vector2Int(4,0),30),"touch the water for nondetection");
        g.CastWard(new WardChoice{Mode=2,Width=1,Height=1,Cell=new Vector2Int(4,1)},false);
        AssertHide(new System.Collections.Generic.List<string>(g.WaterLines(query)).Count==0,"warded water hidden");
        g=WallGame();
        var field=g.cordon.Add(new[]{new CordonArrowsEffect.Arrow(8,0)},2,10,0,0,new int[0],0);
        var far=g.cordon.Add(new[]{new CordonArrowsEffect.Arrow(19,19)},2,10,0,0,new int[0],0);
        string traps=g.TrapReport();
        AssertHide(traps.Contains("射击")&&!traps.Contains("列")&&!traps.Contains("行"),"nature only, no coordinates");
        var wall=new WallGeometry("Wall of Ice"){Expires=100};
        wall.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,4));
        g.walls.Add(wall);
        AssertHide(!g.TrapReport().Contains("射击"),"line of sight and 120 feet");
        g.walls.Clear();
        field.Arrows[0].Spent=true;
        AssertHide(!g.TrapReport().Contains("射击")&&far.Remaining==1,"spent arrow and distant trap");
        g.spikeGrowth.Begin(4,4,10,0);
        AssertHide(g.TrapReport().Contains("尖刺"),"concealed spikes");
        g.worldRounds=100;
        AssertHide(!g.TrapReport().Contains("尖刺"),"expired spikes");
    }
    static void CheckScrying()
    {
        var g=WallGame();
        g.BeginScry(g.CaptureScry(),5);
        g.combat.EndRound();g.SensorCastingEnd();
        AssertHide(!g.IsConcentrating&&g.sensor==null,"interruption removes pending Scrying");
        g=WallGame();
        AssertHide(ScryModifier(0,0)==5&&ScryModifier(1,1)==-2&&ScryModifier(2,2)==-9&&ScryModifier(2,3)==-15,
            "knowledge and physical connection");
        g.results.Enqueue(6);
        CompleteScryChannel(g);
        AssertHide(!g.IsConcentrating&&g.ScryLocked(-1)&&g.ScryError()!=""&&g.results.Count==0,"secondhand bonus and lock");
        g.worldRounds+=14399;
        AssertHide(g.ScryLocked(-1),"full 24h immunity");
        g.worldRounds++;
        AssertHide(!g.ScryLocked(-1),"lock expires");
        g=WallGame();g.scryKnowledge=2;g.scryLink=3;g.scryOffset=5;g.scryDistance=1;
        var wall=new WallGeometry("Wall of Ice"){Expires=500};
        wall.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,4));
        g.walls.Add(wall);
        AssertHide(!g.PlayerSeesMonster,"ordinary sight blocked");
        g.results.Enqueue(20);
        CompleteScryChannel(g);
        AssertHide(g.SensorReady&&g.SensorHears(-1)&&g.PlayerSeesMonster&&g.concentrationExpiresWorld==200&&
            g.WallAttackBlocked(0,-1,spell:true)&&g.results.Count==0,"scry sees and hears across wall without enabling attacks");
        AssertHide(g.map.MoveMonster(new Vector2Int(7,0))&&g.SensorReady&&g.sensor.Cell==new Vector2Int(9,0),
            "Scrying follows movement");
        g.map.SetActorScene(-1,1);
        AssertHide(!g.SensorReady&&!g.SensorHears(-1)&&g.ScryError()!="","plane separation");
        g.map.SetActorScene(-1,0);g.Signature(-1,false,true).ProtectedUntil=150;
        AssertHide(!g.SensorReady&&!g.SensorHears(-1),"nondetection");
        g.worldRounds=150;
        AssertHide(g.SensorReady,"nondetection expires");
        g.worldRounds=200;
        AssertHide(!g.SensorReady&&!g.SensorHears(-1),"sensor expires");
        g=WallGame();g.scryLocation=true;g.visionColumn="9";g.visionRow="1";
        g.walls.Add(wall);
        AssertHide(g.ScryError()!="","unseen location blocked");
        g.walls.Clear();g.ObservePlaces();g.walls.Add(wall);
        CompleteScryChannel(g);
        AssertHide(g.SensorReady&&g.SensorHears(-1)&&g.PlayerSeesMonster&&g.sensor.Cell==new Vector2Int(8,0),
            "remembered fixed point, no save");
        AssertHide(g.map.MoveMonster(new Vector2Int(7,0))&&g.SensorReady&&g.sensor.Cell==new Vector2Int(8,0),"no movement in location mode");
        g.EndConcentration("test");g.ResetSurvey();
        AssertHide(!g.SeenScryPlace(new Vector2Int(8,0)),"survey memory resets");
    }
    static void CheckSurveys()
    {
        var g=WallGame();
        g.vision.BaseLight=2;
        AssertHide(!g.PlayerSeesMonster,"dark without eye");
        g.StartSensor(new Vector2Int(5,0),false,false);
        AssertHide(g.PlayerSeesMonster&&g.map.DistanceFeet==40,"eye uses darkvision without changing caster distance");
        var wall=new WallGeometry("Wall of Ice"){Expires=100};
        wall.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,3));
        g.walls.Add(wall);
        AssertHide(g.PlayerSeesMonster&&g.WallAttackBlocked(0,-1,spell:true),"sensor cannot bypass spell path");
        g.visionColumn="3";g.visionRow="1";
        AssertHide(g.SensorError(false,true)!="","eye cannot cross solid wall");
        g.Signature(-1,false,true).ProtectedUntil=10;
        AssertHide(!g.PlayerSeesMonster,"ward hides subject from eye");
        g.worldRounds=10;
        AssertHide(g.PlayerSeesMonster,"sensor sees subject again on expiry");
        g.EndConcentration("test");
        AssertHide(!g.PlayerSeesMonster,"sensor ends with focus");
        g=MindGame();
        g.StartSensor(g.map.Monster,true,true);
        var clock=g.sensor.Casting;
        for(int i=1;i<100;i++)AssertHide(clock.Continue(i+1,i),"Clairvoyance channel action");
        g.worldRounds=100;g.FinishSensor();
        AssertHide(g.SensorHears(-1)&&g.concentrationExpiresWorld==200,"Clairvoyance starts after ten minutes");
        g.EndConcentration("test");
        var ward=new WardChoice{Mode=2,Width=2,Height=2,Cell=g.map.Player};
        g.CastWard(ward,false);
        AssertHide(g.WardAt(g.map.Monster)&&!g.Nondetected(-1),"place does not shield occupant");
        g.ObserveNearby();
        var creature=g.observations.Find(t=>!t.Item&&t.Id==-1);
        AssertHide(creature!=null,"nearby creature recorded");
        g.StartSurvey("生物定位术",600,new SearchChoice{Target=creature});
        AssertHide(g.LocateReport().Contains("右"),"locate bearing");
        ward.Mode=0;ward.Actor=-1;ward.Willing=true;ward.Appearance=13;
        g.CastWard(ward,false);
        AssertHide(g.LocateReport().Contains("未感知")&&g.DivinationTargetError("Mind Spike",false)!="","nondetection protects selected creature");
        g.monsterVenomous=true;
        AssertHide(!g.PoisonReport().Contains("能注毒"),"ward hides venom");
        g.worldRounds+=4800;
        AssertHide(g.PoisonReport().Contains("能注毒"),"venom independent of attack");
        g.CastWard(ward,true);g.CastWard(ward,true);
        AssertHide(g.Signature(-1).Streak==1&&g.MagicalType(-1)==13&&g.RealType(-1)==9,"same day and magical mask");
        g.worldRounds+=2*DayRounds;
        AssertHide(g.MagicalType(-1)==9,"temporary aura expires");
        for(int day=0;day<30;day++){g.CastWard(ward,true);g.worldRounds+=DayRounds;}
        AssertHide(g.Signature(-1).Streak==30&&g.MagicalType(-1)==13,"30 consecutive days");
        g.PrepareSurvey();
        var familiarItem=g.observations.Find(t=>t.Item);
        AssertHide(familiarItem!=null,"record visible inventory");
        g.StartSurvey("物件定位术",100,new SearchChoice{Target=familiarItem});
        AssertHide(g.LocateReport().Contains("原位"),"locate carried object");
        g.Signature(familiarItem.Id,true,true).ProtectedUntil=g.worldRounds+4800;
        AssertHide(g.LocateReport().Contains("未感知"),"object ward blocks tracking");
        var item=g.equipmentObjects.Weapon(0,"test","test",1,true);
        var aura=g.Signature(item.Id,true,true);
        aura.Cast(g.worldRounds,6);
        AssertHide(g.ObjectAura(item)=="塑能"&&!item.PermanentMagic,"false aura changes reading only");
        g.equipmentObjects.SetMagic(item.Id,true);
        aura.Cast(g.worldRounds,0);
        AssertHide(g.ObjectAura(item)==""&&item.PermanentMagic,"hide magic without suppressing enchantment");
        g=MindGame();
        g.monsterProfile.TryApply(1,2);
        AssertHide(g.NatureReport("野兽").Contains("5尺")&&!g.NatureReport("植物").Contains("5尺"),"nature search type and distance");
        AssertHide(g.BeastSenseError(-1,false)!=""&&g.BeastSenseError(-1,true)=="","willing beast only");
        g.Signature(-1,false,true).ProtectedUntil=1;
        AssertHide(g.BeastSenseError(-1,true)!=""&&g.NatureReport("野兽").Contains("未感知"),"beast divination ward");
        g.worldRounds=1;
        g.ShareSenses(-1);
        AssertHide(g.SensorReady&&g.SensorHears(0)&&g.sensor.Animal==-1,"shared animal hearing");
        g.EndConcentration("test");
        g=MindGame();
        g.deathWard.Cast(false,0);
        g.StartSurvey("侦测魔法",100);
        AssertHide(g.ReadAuras(null),"detect ward");
        g.InspectAuras();
        AssertHide(!g.combat.ActionAvailable&&g.history[0].Contains("防护"),"inspect school consumes action");
        System.Console.WriteLine("PASS: remote perception, channels, wards, tracking, venom and daily aura");
    }
    static void CheckVineAndDisease()
    {
        var g=WallGame(true);
        g.InitializeHaste();
        g.visionColumn="5";g.visionRow="2";
        AssertHide(g.VineError()!="","no water vine");
        g.visionRow="1";
        AssertHide(g.VineError()=="","dry land vine");
        g.results.Enqueue(20);
        for(int i=0;i<8;i++)g.results.Enqueue(1);
        g.RunHide(g.CastVine(new Vector2Int(4,0),-1,1,4));
        AssertHide(g.VineHeld(-1)&&g.map.Monster.x==4&&g.vine.Limit==1,"vine pull and hold");
        g.results.Enqueue(20);
        g.RunHide(g.EscapeVine(-1,0));
        AssertHide(!g.VineHeld(-1)&&!g.combat.MonsterActionAvailable,"vine escape costs action");
        g=MindGame();
        g.InitializeStinkingCloud();
        int hp=g.combat.Hp;
        for(int j=0;j<2;j++)
        {
            g.results.Enqueue(1);
            for(int i=0;i<11;i++)g.results.Enqueue(1);
            g.RunHide(g.CastContagion(-1,j,1));
        }
        AssertHide(g.infections.Count==2&&g.combat.Hp==hp-22&&g.combat.MonsterPoisoned&&g.ContagionPenalty(-1,1),"latest infection on tie");
        g.infections[0].Dc++;
        AssertHide(g.ContagionPenalty(-1,0)&&!g.ContagionPenalty(-1,1),"highest DC wins");
        for(int j=0;j<3;j++){
            g.QueueInfections(-1,false);
            AssertHide(g.startStatuses.Count==2,"suppressed infection still saves");
            g.results.Enqueue(1);g.results.Enqueue(20);
            g.RunHide(g.ResolveStartStatus());g.RunHide(g.ResolveStartStatus());
        }
        AssertHide(!g.HasRepeatInfection(-1)&&g.infections.Count==1&&g.combat.MonsterPoisoned,"three failures versus three successes");
        g.stinkingCloud.Poison(-1,g.terrainTurn,g.worldRounds);
        g.combat.ClearPoison(false);
        g.results.Enqueue(1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.MonsterPoisoned&&!g.Nauseated(-1),"failed cure only keeps infection");
        g.combat.ClearPoison(false);
        g.results.Enqueue(20);g.RunHide(g.ResolveStartStatus());
        AssertHide(!g.combat.MonsterPoisoned,"successful cure");
        System.Console.WriteLine("PASS: vine terrain, pull, escape, contagion priority, saves and separate cures");
    }
    static void CheckMaze()
    {
        var g=WallGame();
        var previous=g.map.Monster;
        g.monsterProfile.TryApply(7,2);
        g.RunHide(g.CastMaze(-1,1,8));
        AssertHide(g.InMaze(-1)&&!g.map.SameScene(-1,0)&&g.combat.MonsterCanAct&&g.banishment.Expires==100,"maze no initial save or incapacitation");
        g.map.ViewActorScene(-1);
        g.results.Enqueue(1);
        g.RunHide(g.StudyMaze(-1));
        AssertHide(g.InMaze(-1)&&!g.combat.MonsterActionAvailable,"failed investigation uses action");
        g.combat.StartMonsterTurn();
        g.results.Enqueue(20);
        g.RunHide(g.StudyMaze(-1));
        AssertHide(!g.IsConcentrating&&g.map.SameScene(-1,0)&&g.map.Monster==previous,"successful investigation restores original position");
        g.RunHide(g.CastMaze(-1,1,9));
        g.worldRounds=99;
        g.RefreshConcentration();
        AssertHide(g.InMaze(-1),"maze not limited to ten rounds");
        g.worldRounds=100;
        g.RefreshConcentration();
        AssertHide(!g.InMaze(-1)&&!g.combat.MonsterDeparted&&g.map.SceneOf(-1)==0,"fiends also return at full duration");
        g=MindGame();
        g.RunHide(g.CastMaze(0,1,8));
        AssertHide(g.InMaze(0)&&g.combat.PlayerCanAct,"self maze preserves study action");
        g.results.Enqueue(20);
        g.RunHide(g.StudyMaze(0));
        AssertHide(!g.IsConcentrating&&!g.combat.ActionAvailable&&g.map.SceneOf(0)==0,"player study DC20");
        System.Console.WriteLine("PASS: Maze study action, player and monster escape, no incapacitation or permanent departure");
    }
    static void CheckSteelWind()
    {
        var g=WallGame();
        AssertHide(!g.SteelLegal(-1),"outside Steel Wind range");
        foreach(bool hit in new[]{true,false})
        {
            g=MindGame();
            g.steelTargets.Add(-1);
            AssertHide(g.SteelError()=="","adjacent visible target");
            int hp=g.combat.Hp,move=g.map.MovementRemaining;
            g.results.Enqueue(hit?20:1);
            if(hit)for(int i=0;i<12;i++)g.results.Enqueue(2);
            var flow=g.CastSteelWind(g.steelTargets,1);
            while(flow.MoveNext())
            {
                if(flow.Current is System.Collections.IEnumerator sub)g.RunHide(sub);
                else
                {
                    AssertHide(g.steelChoosing&&g.steelLandings.Count>0,"choice after attacks");
                    var landing=new Vector2Int(2,0);
                    AssertHide(g.steelLandings.Contains(landing)&&!g.steelLandings.Contains(g.map.Monster)&&!g.steelLandings.Contains(g.map.Player),"only empty landings");
                    g.steelLanding=landing;
                }
            }
            AssertHide(g.map.Player==new Vector2Int(2,0)&&g.map.MovementRemaining==move&&g.combat.Hp==hp-(hit?24:0)&&g.results.Count==0,"teleport on hit or miss without movement, critical damage");
        }
        System.Console.WriteLine("PASS: Steel Wind Strike reach, crit, miss, target-adjacent teleport and movement");
    }
    static void CheckPillar()
    {
        var g=WallGame();
        g.RunHide(g.CastPillar(new Vector2Int(4,0),1,8));
        AssertHide(g.PillarActive&&g.vision.Zones.Exists(z=>z.LightGroup==CelestialGroup&&z.BrightRadius==10),"bright 10 ft column");
        g.visionColumn="6";g.visionRow="1";
        AssertHide(g.PillarMoveError(out var target)!="","actual movement required");
        g.AllowPillarMovement();
        AssertHide(g.PillarMoveError(out target)=="","first move available");
        g.RunHide(g.MovePillar());
        g.AllowPillarMovement();
        AssertHide(g.pillar.Cell.x==5&&g.pillar.Remaining==25,"shared movement budget");
        g.terrainTurn++;
        g.AllowPillarMovement();
        AssertHide(g.pillar.Remaining==30,"new turn refresh");
        g.pillar.Cell=new Vector2Int(6,0);
        g.QueuePillar(-1,true);
        AssertHide(g.startStatuses.Count==1,"ten foot boundary");
        var attack=g.ResolvePillar(g.startStatuses[0]);
        AssertHide(attack.MoveNext()&&g.pillarPrompt&&g.pillarRequired,"required initial choice");
        g.startStatuses.Clear();
        g.pillarChoice=2;
        int hp=g.combat.Hp;
        g.results.Enqueue(20);
        for(int i=0;i<7;i++)g.results.Enqueue(2);
        g.RunHide(attack);
        AssertHide(g.combat.Hp==hp-7&&!g.PillarEndAvailable(-1),"saved upcast and once per turn");
        g.terrainTurn++;
        g.QueuePillar(-1);
        var heal=g.ResolvePillar(g.startStatuses[0]);
        AssertHide(heal.MoveNext()&&g.pillarPrompt&&!g.pillarRequired,"optional later choice");
        g.startStatuses.Clear();
        g.pillarChoice=1;
        for(int i=0;i<5;i++)g.results.Enqueue(1);
        g.RunHide(heal);
        AssertHide(g.combat.Hp==hp-2&&g.results.Count==0,"upcast healing");
        g.EndConcentration("test");
        AssertHide(!g.PillarActive&&!g.vision.Zones.Exists(z=>z.LightGroup==CelestialGroup),"light cleared");
        System.Console.WriteLine("PASS: Celestial pillar light, movement budget, per-turn limit, save, healing and concentration");
    }
    static void CheckElementSpirits()
    {
        var g=MindGame();
        g.CastMinor(5);
        AssertHide(g.MinorCanHit(-1)&&g.MinorTerrain(-1,1,0)&&!g.MinorTerrain(0,1,0),"enemy terrain");
        AssertHide(g.map.DifficultTerrainCost(new Vector2Int(1,0),new Vector2Int(2,0),1,-1)==5,"rough terrain cost");
        var raw=new long[13];
        raw[1]=5;
        foreach(int type in MinorTypes)
        {
            var flow=g.AddMinorDamage(-1,true,raw);
            AssertHide(flow.MoveNext()&&g.minorPrompt&&g.minorChoice==-1,"choose type for each hit");
            g.minorChoice=type;
            for(int i=0;i<6;i++)g.results.Enqueue(2);
            g.RunHide(flow);
            AssertHide(raw[type]==12&&raw[1]==5&&g.results.Count==0,"critical 5th level bonus, combined packet");
        }
        g.EndConcentration("end minor");
        AssertHide(!g.MinorCanHit(-1)&&!g.MinorTerrain(-1,1,0),"ends bonus and terrain");
        g=WallGame();
        var p=new Vector2Int(6,0);
        AssertHide(g.ElementError(p)=="","unoccupied 60ft");
        g.CastElement(p,0,6,1);
        g.ElementStart(-1);
        AssertHide(g.startStatuses.Count==1,"optional effect at five feet");
        var flow2=g.ResolveElement(g.startStatuses[0]);
        AssertHide(flow2.MoveNext()&&g.elementPrompt,"offered save");
        g.elementAccept=false;
        g.RunHide(flow2);
        g.startStatuses.Clear();
        AssertHide(!g.ElementHeld(-1),"declined, no dice required");
        AssertHide(g.map.MoveMonster(new Vector2Int(7,0))&&g.startStatuses.Count==1,"intangible, entry trigger");
        flow2=g.ResolveElement(g.startStatuses[0]);
        AssertHide(flow2.MoveNext()&&g.elementPrompt,"entry offer");
        g.elementAccept=true;
        int before=g.combat.Hp;
        for(int i=0;i<10;i++)g.results.Enqueue(1);
        g.RunHide(flow2);
        g.startStatuses.Clear();
        AssertHide(g.ElementHeld(-1)&&!g.CanEscapeRestraint(-1)&&g.combat.MonsterRestrained&&g.combat.Hp==before-9,"9d8 and no escape action");
        g.ElementStart(-1);
        for(int i=0;i<7;i++)g.results.Enqueue(1);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.combat.Hp==before-14&&g.results.Count==0,"repeat at disadvantage, 5d8 no prompt");
        g.ElementStart(-1);
        g.results.Enqueue(20);g.results.Enqueue(20);
        g.RunHide(g.DrainGreaseEntries());
        AssertHide(!g.ElementHeld(-1)&&!g.combat.MonsterRestrained&&g.IsConcentrating,"success frees spirit for later entries");
        g.EndConcentration("test");
        AssertHide(g.element==null,"cleanup");
        var fey=new Spirit();
        fey.Begin(p,9,11,0,1,0,Spirit.Fey);
        AssertHide(fey.AttackDice(false)==6&&fey.AttackDice(true)==12,"2024 corrected Fey upcast");
        System.Console.WriteLine("PASS: both elemental spells, enemy terrain, independent crit types, entry, repeat saves, escape, and Fey errata");
    }
    static void CheckSpiritEffects()
    {
        CheckSynapticStatic();
        CheckTruthZone();
        CheckSwiftQuiver();
        CheckFeySpirit();
        CheckUndeadSpirits();
        CheckFiendSpirits();
        CheckGiantInsects();
        CheckDragonSpirit();
        CheckConstructs();
        CheckProfiles();
        CheckElementalSpirit();
        CheckPowerCircle();
        CheckWatchHound();
        CheckDispelEvil();
        CheckMoonlight();
        CheckTerrainDivination();
        CheckScrying();
        CheckSurveys();
        CheckVineAndDisease();
        CheckMaze();
        CheckSteelWind();
        CheckPillar();
        CheckElementSpirits();
        var g=WallGame();
        var p=new Vector2Int(9,0);
        AssertHide(g.SpiritPositionError(Spirit.Fey,g.map.Monster,false)!=""&&g.SpiritPositionError(Spirit.Fey,p,false)=="","fey requires empty space");
        g.spiritualWeapon.Begin(p,6,11,0,g.combat.Round,0,Spirit.Fey);
        g.spiritualWeapon.Move(p);
        g.InflictFeyFear(-1);
        g.worldRounds++;
        AssertHide(g.ActorFrightened(-1)&&g.FeyFearVisible(-1),"fear persists through monster turn");
        AssertHide(!g.FeyMovementAllowed(-1,new Vector2Int(7,0))&&!g.FeyMovementAllowed(-1,p)
            &&g.FeyMovementAllowed(-1,new Vector2Int(8,1)),"both fear sources");
        g.combat.EndRound(false);
        AssertHide(!g.ActorFrightened(-1)&&g.spiritualWeapon.Active(g.worldRounds),"fear expires before spirit");
        var w=new WallGeometry("Wall of Force"){Expires=20};w.Line(new WallGeometry.Point(5,0),new WallGeometry.Point(5,8));
        g.walls.Add(w);
        var landing=new Vector2Int(3,0);
        AssertHide(g.SpiritPositionError(Spirit.Fey,landing,true)==""&&g.SpiritPositionError(Spirit.Sword,landing,true)!="","teleport vs moving across wall");
        g.vision.BaseLight=2;
        AssertHide(g.SpiritPositionError(Spirit.Fey,landing,true)!=""&&g.SpiritPositionError(Spirit.Sword,landing,true)!="","visible destinations");
        g.EndSpiritualWeapon();
        AssertHide(!g.spiritualWeapon.Active(g.worldRounds),"focus cleanup");
        System.Console.WriteLine("PASS: spectral sword and fey placement, movement, sight and two fear sources");
    }
}
