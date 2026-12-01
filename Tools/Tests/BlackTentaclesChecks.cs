using System;
class BlackTentaclesChecks
{
 static void C(bool ok,string reason){if(!ok)throw new Exception(reason);}static void Main(){var e=new BlackTentaclesEffect();e.Begin(3,4,65534,17,0);C(!e.Cell(3,4,0)&&e.Cell(4,4,0)&&e.Intersects(3,4,2,0),"land mask and multi-cell intersection");C(e.Claim(0,5,0)&&!e.Claim(0,5,0)&&e.Claim(0,6,0)&&e.Claim(-1,6,0),"all actor IDs, one claim per global turn, independent targets");C(e.Bind(0,0)&&e.Bind(-1,0)&&e.Restrained(0,0),"caster can be restrained");C(e.Release(0)&&!e.Restrained(0,0)&&e.Restrained(-1,0)&&e.Active(0),"release is actor-specific and keeps field");C(!e.Active(10)&&!e.Restrained(-1,10),"exact one minute duration");long version=e.Revision;e.Clear();C(e.Revision!=version&&!e.Active(0),"stale queued triggers invalidated");Console.WriteLine("PASS: Black Tentacles land mask, all-target restraint, per-turn trigger ledger, exact expiry and revision cleanup");}
}
