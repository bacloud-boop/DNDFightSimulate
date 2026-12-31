using UnityEngine;

public sealed partial class TrainingGame
{
    sealed class AwakenedPlant
    {
        // TrainingGame uses Wisdom before Intelligence.
        static readonly int[] ShrubScores={3,8,11,10,10,6},TreeScores={19,6,15,10,10,7};
        static readonly BeastAttack Rake=new BeastAttack("Awakened Shrub","启蒙灌木","抓挠",1,0,0,1,"挥砍");
        static readonly BeastAttack Slam=new BeastAttack("Awakened Tree","启蒙树木","猛击",6,3,6,4,"钝击",reach:10);
        public readonly SummonedUnit Unit;
        public readonly bool Tree;
        public string Kind="橡树";
        public AwakenedPlant(int id,bool tree)
        {
            Tree=tree;
            Unit=new SummonedUnit(id,tree?"启蒙树木":"启蒙灌木",tree?59:10,tree?13:9,20,tree?4:1,1){
                CreatureType=12,ChallengeEighths=tree?16:0,
                IntrinsicVulnerability=type=>type==5,
                IntrinsicResistance=type=>type==1||tree&&type==0
            };
        }
        public int Ability(int index)=>(Tree?TreeScores:ShrubScores)[index];
        public BeastAttack Attack=>Tree?Slam:Rake;
    }
    AwakenedPlant NativePlant(SummonedUnit unit)=>unit!=null&&awakenedPlants.TryGetValue(unit.Id,out var plant)
        &&plant.Unit==unit?plant:null;
    BeastAttack BaseNaturalStrike(SummonedUnit unit)=>SnowUnit(unit)&&snow.Gear.Equipped==null?snow.Natural:NativePlant(unit)?.Attack;
    string NaturalPlantError(AwakeningChoice c,bool finished)
    {
        if(nextSummonId==int.MaxValue||c.Kind<1||c.Kind>2)return "无效的植物或编号。";
        var p=c.Cell;
        int n=c.Kind==2?3:1;
        if(map.IsContained(true)||map.Scene!=c.Scene||map.SceneOf(0)!=c.Scene||!map.Inside(p,n))
            return "请选择同一场景内完整的植物占地。";
        for(int x=0;x<n;x++)for(int y=0;y<n;y++){
            var cell=new Vector2Int(p.x+x,p.y+y);
            if(map.IsWater(cell)||barrenCells.Contains(cell))return "请选择有自然植物的陆地。";
        }
        if(finished&&(BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)>5||WallBetween(map.Player,map.PlayerSpaces,p,n)||
            !ShellPointTouchAllowed(0,new AntilifeShellEffect.Body(p.x,p.y,n),null)))return "需要能触及植物。";
        if(!map.CanAddSummon(new AwakenedPlant(nextSummonId,c.Kind==2).Unit,p))return "植物需要完整、未被占用的合法落位。";
        return "";
    }
    int GrowAwakenedPlant(AwakeningChoice c)
    {
        int id=nextSummonId;
        var plant=new AwakenedPlant(id,c.Kind==2);
        if(plant.Tree&&treeMarkers.TryGetValue((map.Selected,c.Cell),out var marker))plant.Kind=marker.Kind;
        awakenedPlants.Add(id,plant);
        if(!map.AddSummon(plant.Unit,c.Cell)){awakenedPlants.Remove(id);return 0;}
        nextSummonId++;
        ActorHitDice(id).Configure(plant.Tree?7:3,plant.Tree?12:6);
        for(int y=0;y<plant.Unit.Spaces;y++)for(int x=0;x<plant.Unit.Spaces;x++)
            barrenCells.Add(new Vector2Int(c.Cell.x+x,c.Cell.y+y));
        return id;
    }
}
