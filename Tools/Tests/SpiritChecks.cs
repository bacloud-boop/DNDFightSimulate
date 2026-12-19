using UnityEngine;
using Spirit=SpiritualWeaponEffect;

public sealed partial class TrainingGame
{
    static void CheckSpiritEffects()
    {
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
