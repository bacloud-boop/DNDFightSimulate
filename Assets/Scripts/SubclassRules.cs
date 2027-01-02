using System;
using System.Collections.Generic;

// Each row uses the class and subclass indices in Subclasses2024. Never use total level here.
public static class SubclassRules
{
    public static bool Has(PlayerClasses classes,int job,int path,int level=3)
        =>classes[job]>=level&&classes.Subclass(job)==path;

    public static int ChampionCritical(PlayerClasses classes)
        =>!Has(classes,0,1)?20:classes[0]>=15?18:19;
    public static int MartialDie(int monk)=>monk>=17?12:monk>=11?10:monk>=5?8:6;
    public static readonly string[] LandNames={"干旱","极地","温带","热带"};
    public static readonly int[] LandTypes={5,4,7,9};
    public static readonly int[] DragonTypes={3,4,5,7,9};
    public static readonly int[] FiendTypes={0,1,2,3,4,5,7,8,9,10,11,12};

    public sealed class Grant
    {
        public readonly int Job,Path,Level,Land;
        public readonly string[] Names;
        public Grant(int job,int path,int level,string spells,int land=-1)
        {Job=job;Path=path;Level=level;Names=spells.Split('|');Land=land;}
        public bool Matches(int job,int path,int land)=>Job==job&&Path==path&&(Land<0||Land==land);
    }
    public static readonly Grant[] Grants={
        new Grant(3,2,3,"Alter Self|Chromatic Orb|Command|Dragon’s Breath"),
        new Grant(3,2,5,"Fear|Fly"),
        new Grant(3,2,7,"Arcane Eye|Charm Monster"),
        new Grant(3,2,9,"Legend Lore|Summon Dragon"),
        new Grant(4,2,3,"Burning Hands|Command|Scorching Ray|Suggestion"),
        new Grant(4,2,5,"Fireball|Stinking Cloud"),
        new Grant(4,2,7,"Fire Shield|Wall of Fire"),
        new Grant(4,2,9,"Geas|Insect Plague"),
        new Grant(6,0,3,"Aid|Bless|Cure Wounds|Lesser Restoration"),
        new Grant(6,0,5,"Mass Healing Word|Revivify"),
        new Grant(6,0,7,"Aura of Life|Death Ward"),
        new Grant(6,0,9,"Greater Restoration|Mass Cure Wounds"),
        new Grant(9,0,3,"Protection from Evil and Good|Shield of Faith"),
        new Grant(9,0,5,"Aid|Zone of Truth"),
        new Grant(9,0,9,"Beacon of Hope|Dispel Magic"),
        new Grant(9,0,13,"Freedom of Movement|Guardian of Faith"),
        new Grant(9,0,17,"Commune|Flame Strike"),
        new Grant(11,0,3,"Blur|Burning Hands|Fire Bolt",0),
        new Grant(11,0,5,"Fireball",0),
        new Grant(11,0,7,"Blight",0),
        new Grant(11,0,9,"Wall of Stone",0),
        new Grant(11,0,3,"Fog Cloud|Hold Person|Ray of Frost",1),
        new Grant(11,0,5,"Sleet Storm",1),
        new Grant(11,0,7,"Ice Storm",1),
        new Grant(11,0,9,"Cone of Cold",1),
        new Grant(11,0,3,"Misty Step|Shocking Grasp|Sleep",2),
        new Grant(11,0,5,"Lightning Bolt",2),
        new Grant(11,0,7,"Freedom of Movement",2),
        new Grant(11,0,9,"Tree Stride",2),
        new Grant(11,0,3,"Acid Splash|Ray of Sickness|Web",3),
        new Grant(11,0,5,"Stinking Cloud",3),
        new Grant(11,0,7,"Polymorph",3),
        new Grant(11,0,9,"Insect Plague",3)
    };
    static readonly Dictionary<string,List<Grant>> bySpell=BuildIndex();
    static Dictionary<string,List<Grant>> BuildIndex()
    {
        var index=new Dictionary<string,List<Grant>>(StringComparer.Ordinal);
        foreach(var row in Grants)foreach(string name in row.Names){
            if(!index.TryGetValue(name,out var list))index[name]=list=new List<Grant>();
            list.Add(row);
        }
        return index;
    }
    public static bool Prepared(PlayerClasses classes,int job,int land,string name)
    {
        if(name==null||!bySpell.TryGetValue(name,out var rows))return false;
        foreach(var row in rows)
            if(row.Matches(job,classes.Subclass(job),land)&&classes[job]>=row.Level)return true;
        return false;
    }
}
