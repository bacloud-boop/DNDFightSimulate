using UnityEngine;
using Spirit=SpiritualWeaponEffect;

public sealed partial class TrainingGame
{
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
