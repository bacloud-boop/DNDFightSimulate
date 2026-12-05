using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class BeastRecord {public string name;}
    readonly Dictionary<int,BeastRecord> forms=new Dictionary<int,BeastRecord>();
    BeastRecord CurrentBeastBody(int id){BeastRecord body;return forms.TryGetValue(id,out body)?body:null;}
    readonly BattleMap map=new BattleMap();
    readonly VisionState vision=new VisionState();
    static Vector2Int V(int x,int y)=>new Vector2Int(x,y);
    static void C(bool ok,string message){if(!ok)throw new Exception(message);}
    void Beetle(int actor){forms[actor]=new BeastRecord{name="Giant Fire Beetle"};}
    TrainingGame(){C(map.Place(false,V(1,0))&&map.Lock(),"deploy illumination test");vision.BaseLight=2;vision.NaturalLight=BeastIlluminationAt;}
    public static void CheckIllumination()
    {
        var g=new TrainingGame();C(g.vision.Light(0,0,0)==2,"no native source by default");g.Beetle(0);
        C(g.vision.Light(10,0,0)==0&&g.vision.Light(10.01,0,0)==1&&g.vision.Light(20,0,0)==1&&g.vision.Light(20.01,0,0)==2,"exact bright and outer dim boundaries");
        C(g.vision.Quality(25,0,10,0,0,0)==0,"observer outside native light can see illuminated target");
        g.vision.AddZone(true,10,0,2,0);C(g.vision.Light(0,0,0)==2&&g.vision.Quality(-10,0,30,0,150,0)==2,"native light cannot illuminate magical darkness or reveal through it");
        C(g.vision.Zones.Count==1,"native light is not stored as a dispellable spell");g.vision.EndDarkness();C(g.vision.Light(0,0,0)==0,"illumination immediately returns without recasting");
        g.vision.AbsoluteDarkness=(x,y,t)=>true;C(g.vision.Light(0,0,0)==2,"absolute darkness overrides native illumination");g.vision.AbsoluteDarkness=null;
        C(g.map.BeginContainment(true)&&g.vision.Light(0,0,0)==2,"swallowed body's light does not escape host");C(g.map.ReleaseContainedAt(V(0,0),5)&&g.vision.Light(0,0,0)==0,"release restores current light origin");
        g.forms[0].name="Rat";C(g.vision.Light(0,0,0)==2,"new visible body suppresses older luminous form");g.forms.Clear();g.Beetle(-1);
        C(g.vision.Light(5,0,0)==0,"monster form shares native illumination");g.map.SetActorScene(-1,1);C(g.vision.Light(5,0,0)==2,"offscene body cannot light training scene");g.map.ViewScene(1);C(g.vision.Light(5,0,0)==0,"source appears in its own viewed scene");g.map.ViewScene(0);g.forms.Clear();
        C(g.map.DeployRescue(V(8,0),1,false),"deploy rescuer");g.Beetle(BattleMap.RescueId);C(g.vision.Light(40,0,0)==0,"rescue form provides illumination");g.forms.Clear();
        var unit=new SummonedUnit(7,"luminous ally",20,10,30,2,1);C(g.map.AddSummon(unit,V(4,4)),"deploy ally");g.Beetle(7);C(unit.BeginTurn(1),"begin luminous ally movement turn");
        C(g.vision.Light(20,20,0)==0&&g.map.MoveSummon(7,V(6,4)),"shaped summon illuminates and moves");C(g.vision.Light(30,20,0)==0&&g.vision.Light(5,20,0)==2,"light follows actual movement without old cached halo");
        g.forms.Clear();C(g.vision.Light(30,20,0)==2,"reversion removes summon light");g.Beetle(0);g.vision.ClearEffects();C(g.vision.Light(0,0,0)==0,"clearing spell effects does not erase physical trait");
        Console.WriteLine("PASS: native beetle illumination boundaries, visibility, darkness suppression/recovery, containment, scene isolation, all actor bodies, movement and reversion");
    }
}
class BeastIlluminationChecks {static void Main(){TrainingGame.CheckIllumination();}}
