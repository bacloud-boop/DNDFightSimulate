using Random=UnityEngine.Random;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using P = WallGeometry.Point;

public sealed partial class TrainingGame
{
    const int WallTrigger=22;
    readonly List<WallGeometry> walls=new List<WallGeometry>();
    WallGeometry focusWall;
    long wallRevision;
    bool LiveWall(WallGeometry w)=>w.Scene==map.Scene&&(!w.Prism||w.Layer<7) && (w.Permanent || worldRounds<w.Expires);
    bool HasSolidWalls=>HasRelief||walls.Exists(w=>w.Solid&&LiveWall(w)&&w.Edges.Exists(e=>!e.Panel.Broken));
    bool WallBetween(Vector2Int a,int m,Vector2Int b,int n)=>WallBlocks(P.Center(a,m),P.Center(b,n));
    bool BurstReaches(Vector2Int center,bool player,int radius)=>map.DistanceToCell(player,center)<=radius&&
        !WallBetween(center,1,player?map.Player:map.Monster,player?map.PlayerSpaces:map.MonsterSpaces)&&!ExcludedTarget(player?0:-1);
    bool WallTouchBlocked(int actor,AntilifeShellEffect.Body target,Vector2Int? origin)
    {
        if(!map.SceneBody(actor,out var cell,out int n))return false;
        return WallBlocks(P.Center(origin??cell,n),new P(target.X+target.Spaces*.5,target.Y+target.Spaces*.5));
    }
    bool WallSpellBlocked(int actor,int target,string name)
    {
        if(!HasSolidWalls&&!PrismBlocksSpells || name=="Misty Step" || name=="Dimension Door" || name=="Thunder Step")return false;
        var spell=DirectSpell.Find(name);
        if(actor==0){
            if(name=="Passwall"||name=="Stone Shape"||name==MoveEarthName||name==MirageName||name==TerrainImageName||name==ProgramName||name==MouthName||name==ProjectName||name==CircleName||name==SanctumName||name==WishName||name==TrueFormName||name==ShapeName||name==JarName||name==PrisonName||name==FortName||name==HallowName||name==ForbidName||name==IdentifyName||name==PotSpell||name=="Creation"||name=="Fabricate"||name==FeastName||name==ProvisionsName||name==PurifyName||name==WaterName||name==AnimalShapesName||name==AntiName||name==SnowName||name==CloneName||name==RaiseName||name==ContingencyName||name==RuneName||name==SymbolName||name==DispelName||name==PolarityName||name==MeldName||name==WeatherName||name==TimeStopName||name==TsunamiName||name==VengeanceName||name=="Earthquake"||name==HutName||name==InvulnerabilityName||name==GateName||name==SphereName||name==KinesisName||name==BigbyName||name==BlinkName||name==PhantomName||name==DiskName||name==ServantName||name==DreamName||name==MemoryName||name==SequesterName||name==InstantName||name==BindingName||name==AllyName||name==AwakenName||name==FindPathName||name=="Find Traps"||IsOrder(name)||name=="Remove Curse"||name==PhantasmName||name==DeadSpeechSpell||name==TonguesSpell||name==WhisperSpell||name==GroupLinkSpell||name=="Dominate Beast"||name=="Dominate Person"||name=="Dominate Monster"||name=="Crown of Madness"||name=="Seeming"||name=="Zone of Truth"||name=="Nondetection"||name==MaskSpell||name=="Arcane Eye"||name=="Clairvoyance"||name==BestowName||name=="Contagion"||name=="Grasping Vine"||name=="Maze"||name=="Steel Wind Strike"||name=="Conjure Celestial"||name=="Conjure Elemental"||name=="Summon Undead"||name=="Summon Fiend"||name=="Giant Insect"||name=="Summon Dragon"||name=="Summon Construct"||name=="Summon Aberration"||name=="Summon Celestial"||name=="Summon Fey"||name=="Summon Elemental"||name==HoundName||name=="Guardian of Faith"||name=="Mind Blank"||name=="Otto’s Irresistible Dance"||name=="Prismatic Spray"||name=="Flesh to Stone"||name=="Prismatic Wall"||name=="Disintegrate"||name=="Forcecage"||WallNames.Contains(name)||name=="Plant Growth"||SpiritualWeaponEffect.ValidSpell(name))return false;
            if(spell!=null&&spell.BurstRadius>0||wallPointSpells.Contains(name))
                return VisionPoint(out var center)&&WallBetween(map.Player,map.PlayerSpaces,center,1);
            if(name=="True Strike")return WallAttackBlocked(0,-1);
            if(spell==null||spell.Range<=0||spell.EmanationRadius>0)return false;
        }
        return WallAttackBlocked(actor,target,spell:true);
    }
    static readonly HashSet<string> wallPointSpells=new HashSet<string>{
        "Fog Cloud","Silence","Darkness","Daylight","Web",MinorImage,SilentImage,MajorImage,"Confusion","Slow","Hypnotic Pattern","Evard’s Black Tentacles",
        "Entangle","Grease","Spike Growth","Sleet Storm","Stinking Cloud","Sleep","Insect Plague","Cloudkill",
        "Incendiary Cloud","Moonbeam","Cloud of Daggers","Hunger of Hadar","Flaming Sphere","Acid Splash"};
    bool WallAt(Vector2Int cell,int n)=>ReliefBlocks(cell,n)||GuardAt(cell,n)||walls.Exists(w=>LiveWall(w)&&w.Solid&&w.Cuts(cell,n));
    bool PhysicalWall(Vector2Int a,Vector2Int b,int n)=>ReliefLine(P.Center(a,n),P.Center(b,n),n)||CrossGuard(a,b,n)||walls.Exists(w=>LiveWall(w)&&w.Solid&&
        w.Cross(P.Center(a,n),P.Center(b,n),n*.5));
    bool WallSight(double ax,double ay,double bx,double by)=>HutStopsSight(ax,ay,bx,by)||GateMist(new P(ax/5+.5,ay/5+.5),new P(bx/5+.5,by/5+.5))||ScreenBetween(SiteWard.Screen.Sight,ax/5,ay/5,bx/5,by/5)||walls.Exists(w=>LiveWall(w)&&w.Opaque&&
        w.Cross(new P(ax/5+.5,ay/5+.5),new P(bx/5+.5,by/5+.5)));
    bool WallBlocks(P a,P b)=>ReliefLine(a,b)||walls.Exists(w=>LiveWall(w)&&(w.Solid&&!w.Bars||w.Prism&&w.Layer<=5)&&w.Cross(a,b));
    static P BodyPoint(CreatureCover.Body b)=>new P(b.X+b.Size*.5,b.Y+b.Size*.5);
    bool WallAttackBlocked(int actor,int target,CreatureCover.Body? projected=null,CreatureCover.Body? source=null,bool wind=false,bool spell=false)
    {
        if(OrbBarrier(actor,target))return true;
        if(!spell&&!wind&&!HutOccupantCanReach(actor,target,projected,source))return true;
        if(walls.Count==0&&!HasRelief || actor==target || !map.SameScene(actor,target))return false;
        if(!map.SceneBody(actor,out var a,out int m)||!map.SceneBody(target,out var b,out int n))return false;
        var start=source.HasValue?BodyPoint(source.Value):P.Center(a,m);
        var end=projected.HasValue?BodyPoint(projected.Value):P.Center(b,n);
        if(!wind&&ReliefLine(start,end))return true;
        bool passBars=spell||actor==-1&&!MonsterInBeastForm&&!MonsterMeleeAttack&&
            (!combat.MonsterAttackIsWeapon||!combat.OrdinaryProjectile);
        return walls.Exists(w=>LiveWall(w)&&(wind?w.Name=="Wind Wall":w.Solid&&(!w.Bars||!passBars)||w.Prism&&(spell?w.Layer<=5:PrismDeflects(w,actor)))&&w.Cross(start,end));
    }
    bool MonsterWindMiss(int target,CreatureCover.Body? at)=>!MonsterInBeastForm && !MonsterMeleeAttack &&
        combat.MonsterAttackIsWeapon && combat.OrdinaryProjectile && WallAttackBlocked(-1,target,at,wind:true);
    bool WallBladeCover(CreatureCover.Body source,CreatureCover.Body target)=>
        walls.Exists(w=>LiveWall(w)&&(w.Bars&&w.Cross(BodyPoint(source),BodyPoint(target))||w.Name=="Blade Barrier"&&w.BladeCover(source,target)));
    bool BladeTerrain(int x,int y)=>walls.Exists(w=>LiveWall(w)&&w.Name=="Blade Barrier"&&w.Cuts(new Vector2Int(x,y),1));
    bool QuadStep(int actor,Vector2Int from,Vector2Int to,int n)
    {
        if(PlantOvergrowth(to,n)&&!WishImmune(actor,"Plant Growth"))return true;
        if(WishImmune(actor,"Wall of Thorns"))return false;
        return walls.Exists(w=>LiveWall(w)&&w.Name=="Wall of Thorns"&&
            w.Cross(P.Center(from,n),P.Center(to,n),n*.5));
    }
    void InitializeWalls()
    {
        InitializeSiteWards();
        playerWeight.Weight.StoneBody=()=>Petrified(0);
        monsterWeight.Weight.StoneBody=()=>Petrified(-1);
        rescueCarrier.Weight.StoneBody=()=>Petrified(BattleMap.RescueId);
        combat.StoneBody=player=>Petrified(player?0:-1);
        var resist=combat.DamageResistance;var immune=combat.DamageImmunity;
        combat.DamageResistance=(player,type)=>Petrified(player?0:-1)||resist?.Invoke(player,type)==true;
        combat.DamageImmunity=(player,type)=>type==9&&Petrified(player?0:-1)||type==10&&MindBlank(player?0:-1)||immune?.Invoke(player,type)==true;
        map.Incorporeal=id=>bestialSpirit.Unit?.Id==id&&ProfileFor(bestialSpirit.Unit)?.Kind==SpiritKind.Ghostly;
        map.SpiritPathBlocked=(a,b,n)=>CrossGuard(a,b,n)||walls.Exists(w=>LiveWall(w)&&(w.Cage||w.Name=="Wall of Force")&&
            w.Cross(P.Center(a,n),P.Center(b,n),n*.5));
        map.WallPathBlocked=PhysicalWall;
        map.WallSpaceBlocked=WallAt;
        map.QuadrupleStep=QuadStep;
        map.BladeCover=WallBladeCover;map.ExtraHalfCover=PalmCover;
        map.SceneChanged+=(id,scene)=>{if(id==0&&hut!=null&&scene!=hut.Scene)EndHut("施法者离开场景");};
        map.SceneChanged+=(id,scene)=>{if(id==0&&stoppedTime!=null&&scene!=stoppedTime.Scene)ResumeTime("离开施法场景");};
        map.MovementObserved+=(id,from,to,oldSize,newSize,landing)=>ObserveStoppedMovement(id,to,newSize);
        map.MovementObserved+=(id,from,to,oldSize,newSize,landing)=>ScanInfluences();
        map.MovementObserved+=ObserveHutMove;
        map.WaveWater=WaveAt;
        vision.AmbientLight=ShelterLight;
        map.MovementObserved+=ObserveStorm;
        map.MovementObserved+=ObserveTruthMove;
        map.MovementObserved+=ObservePillarMove;
        map.SummonAdded+=unit=>QueuePillar(unit.Id);
        map.MovementObserved+=ObserveElementMove;
        map.SummonAdded+=unit=>ObserveElementMove(unit.Id,Vector2Int.zero,new Vector2Int(unit.X,unit.Y),0,unit.Spaces,true);
        map.MovementObserved+=ObserveGuardMove;
        map.MovementObserved+=ObserveHoundMovement;
        map.MovementObserved+=ObserveForbid;
        map.MovementObserved+=FortMoved;
        map.SummonAdded+=u=>FortMoved(u.Id,default,new Vector2Int(u.X,u.Y),0,u.Spaces,true);
        map.MovementObserved+=(id,from,to,oldSize,newSize,landing)=>CheckMinuteContact();
        map.SummonAdded+=unit=>ObserveForbid(unit.Id,default,new Vector2Int(unit.X,unit.Y),0,unit.Spaces,true);
        map.MovementObserved+=ObservePrismMove;
        map.MovementObserved+=ObserveWallMovement;
        map.SummonAdded+=u=>ObserveWallMovement(u.Id,new Vector2Int(-1,-1),new Vector2Int(u.X,u.Y),0,u.Spaces,true);
    }
    void ResetWalls()
    {
        faithGuards.Clear();
        feyShadows.Clear();fumingActor=0;
        hounds.Clear();houndSpeakers.Clear();houndPassword="守望";
        startStatuses.RemoveAll(e=>e.Kind==HoundTrigger);
        startStatuses.RemoveAll(e=>e.Kind==FaithTrigger);
        ResetPrisms();
        ResetStonePassages();
        walls.Clear();focusWall=null;monsterWallTarget=null;wallTargetIndex=0;wallDraftName="";wallVertices.Clear();wallSides.Clear();plantAreas.Clear();plantExcluded.Clear();
        startStatuses.RemoveAll(e=>e.Kind==WallTrigger);
    }
    void EndWall()
    {
        if(focusWall==null)return;
        if(focusWall.Name=="Wall of Stone"&&worldRounds>=focusWall.Expires)
        {
            focusWall.Permanent=true;
            history.Insert(0,"石墙术维持满10分钟，墙体永久保留至战斗重置。");
        }
        else walls.Remove(focusWall);
        focusWall=null;
        startStatuses.RemoveAll(e=>e.Kind==WallTrigger);
    }

    bool WallBody(int id,out Vector2Int p,out int n) => map.MovementBody(id,out p,out n) && LaughterAlive(id);
    bool WallEndAvailable(int id)
    {
        var w=focusWall;
        if(w==null || !LiveWall(w) || WishImmune(id,w.Name) || !WallBody(id,out var p,out int n))return false;
        if(w.Name=="Wall of Fire")return w.Hot(p,n)&&(!w.EndTurns.TryGetValue(id,out long end)||end!=terrainTurn);
        return (w.Name=="Blade Barrier"||w.Name=="Wall of Thorns")&&w.Cuts(p,n)&&
            (!w.Entries.TryGetValue(id,out long turn)||turn!=terrainTurn);
    }
    void QueueWallEnd(int id)
    {
        if(!WallEndAvailable(id))return;
        if(focusWall.Name=="Wall of Fire")focusWall.EndTurns[id]=terrainTurn;
        QueueWallTrigger(id);
    }
    void QueueWallTrigger(int id)
    {
        focusWall.Entries[id]=terrainTurn;
        startStatuses.Add(new StartStatus{Actor=id,Kind=WallTrigger,Revision=focusWall.Revision});
    }
    void ObserveWallMovement(int id,Vector2Int from,Vector2Int to,int oldSize,int size,bool landing)
    {
        var w=focusWall;
        if(w==null || !LiveWall(w)||WishImmune(id,w.Name)||!LaughterAlive(id)||w.Entries.TryGetValue(id,out long turn)&&turn==terrainTurn)return;
        bool broken=w.Name=="Wall of Ice";
        if(!broken && w.Name!="Wall of Fire"&&w.Name!="Wall of Thorns"&&w.Name!="Blade Barrier")return;
        if(oldSize>0&&w.Cuts(from,oldSize,broken))return;
        bool movedThrough=oldSize>0&&(!landing||map.MovementIsJump)&&w.Cross(P.Center(from,oldSize),P.Center(to,size),size*.5,broken);
        if(movedThrough||w.Cuts(to,size,broken))QueueWallTrigger(id);
    }
    IEnumerator ResolveWallTrigger(int id,long revision)
    {
        if(focusWall==null||focusWall.Revision!=revision||!LiveWall(focusWall)||!LaughterAlive(id))yield break;
        yield return WallDamage(focusWall,new List<int>{id},false);
    }
    IEnumerator WallDamage(WallGeometry wall,List<int> targets,bool initial)
    {
        targets.RemoveAll(id=>WishImmune(id,wall.Name));
        if(targets.Count==0)yield break;
        int count,sides,type,save=1;
        switch(wall.Name)
        {
            case "Wall of Fire": count=wall.Slot+1;sides=8;type=5;if(!initial)save=-1;break;
            case "Wall of Thorns": count=wall.Slot+1;sides=8;type=initial?1:2;break;
            case "Blade Barrier": count=6;sides=10;type=6;break;
            case "Wind Wall": count=4;sides=8;type=0;save=0;break;
            case "Wall of Ice": count=(wall.Slot-1)*(initial?2:1);sides=6;type=4;if(!initial)save=2;break;
            default: yield break;
        }
        string title=DirectSpell.Find(wall.Name).Chinese;
        var failed=new HashSet<int>();
        outcomeDeferDepth++;
        try
        {
            foreach(int id in targets)
            {
                if(initial && wall.Name!="Wall of Fire")wall.Entries[id]=terrainTurn;
                if(save<0)failed.Add(id);
                else yield return RollMappedAbilitySave(id,0,wall.Dc,failed,title,save);
            }
            int total=0;var rolls=new int[count];
            for(int i=0;i<count;i++)total+=rolls[i]=Random.Range(1,sides+1);
            yield return PresentRoll(sides,rolls,title+" · "+count+"d"+sides+" "+DamageTypes.Names[type]+" = "+total);
            var reduced=new RayDamage();
            yield return ReduceRayDamage(true,total,DamageTypes.Names[type],title,reduced);
            int self=0;
            foreach(int id in targets)
            {
                bool full=failed.Contains(id);
                int amount=ApplyMappedAreaDamage(id,0,full?reduced.Amount:reduced.Amount/2,type,title,save<0?(bool?)null:full);
                if(id==0)self=amount;
            }
            if(self>0)yield return MaintainConcentration(self);
            ReconcileFallenRescue();RefreshBestialSpirit();NoticeCastingInterruption();
        }
        finally{outcomeDeferDepth--;CheckBattleOutcome();}
    }
}
