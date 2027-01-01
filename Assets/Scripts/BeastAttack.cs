public sealed class BeastAttack
{
    public readonly string Form,Chinese,AttackName,DamageType;
    public readonly int HitBonus,Count,Sides,Fixed,ExtraCount,ExtraSides,Ability,ProneMaximumSize,Reach;
    public readonly bool Agile,KnockProne;
    public readonly bool WoundedPrey;
    public bool CanKnockProne(int size)=>KnockProne&&size>=0&&size<=ProneMaximumSize;
    public bool HasWoundedPreyAdvantage(int hp,int maximum)=>WoundedPrey&&maximum>0&&hp>=0&&hp<maximum;
    public int BrightLight=>Form=="Giant Fire Beetle"?10:0;
    public bool ResistsDamage(int type)=>type==9&&PoisonResistant||type==5&&Form=="Giant Fire Beetle";
    public bool PoisonResistant=>Form=="Badger"||Form=="Giant Badger";
    public BeastAttack(string form,string chinese,string attack,int hit,int count,int sides,int fixedValue,string damage,bool agile=false,bool prone=false,int extraCount=0,int extraSides=0,int ability=0,bool woundedPrey=false,int proneMaximumSize=2,int reach=5)
    {if(reach<1)throw new System.ArgumentOutOfRangeException(nameof(reach));Reach=reach;if(proneMaximumSize<0||proneMaximumSize>5)throw new System.ArgumentOutOfRangeException(nameof(proneMaximumSize));ProneMaximumSize=proneMaximumSize;if(ability<0||ability>5)throw new System.ArgumentOutOfRangeException(nameof(ability));Form=form;Chinese=chinese;AttackName=attack;HitBonus=hit;Count=count;Sides=sides;Fixed=fixedValue;DamageType=damage;Agile=agile;KnockProne=prone;ExtraCount=extraCount;ExtraSides=extraSides;Ability=ability;WoundedPrey=woundedPrey;}
    public static readonly BeastAttack[] Supported={
        new BeastAttack("Giant Lizard","巨蜥","啮咬",4,1,8,2,"穿刺"),
        new BeastAttack("Giant Wolf Spider","巨狼蛛","啮咬",5,1,4,3,"穿刺",extraCount:2,extraSides:4,ability:1),
        new BeastAttack("Reef Shark","礁鲨","啮咬",4,2,4,2,"穿刺"),
        new BeastAttack("Hunter Shark","猎鲨","啮咬",6,3,6,4,"穿刺",woundedPrey:true),
        new BeastAttack("Killer Whale","虎鲸","啮咬",6,5,6,4,"穿刺"),
        new BeastAttack("Badger","獾","啮咬",2,0,0,1,"穿刺"),
        new BeastAttack("Giant Badger","巨獾","啮咬",3,2,4,1,"穿刺"),
        new BeastAttack("Camel","骆驼","啮咬",4,1,4,2,"钝击"),
        new BeastAttack("Rat","老鼠","啮咬",2,0,0,1,"穿刺",agile:true,ability:1),
        new BeastAttack("Spider","蜘蛛","啮咬",4,0,0,1,"穿刺",extraCount:1,extraSides:4,ability:1),
        new BeastAttack("Wolf","狼","啮咬",4,1,6,2,"穿刺",prone:true),
        new BeastAttack("Riding Horse","乘用马","蹄击",5,1,8,3,"钝击"),
        new BeastAttack("Cat","猫","抓挠",4,0,0,1,"挥砍",ability:1),
        new BeastAttack("Weasel","鼬","啮咬",5,0,0,1,"穿刺",ability:1),
        new BeastAttack("Baboon","狒狒","啮咬",1,1,4,-1,"穿刺"),
        new BeastAttack("Deer","鹿","冲撞",2,1,4,0,"钝击",agile:true),
        new BeastAttack("Mule","骡","蹄击",4,1,4,2,"钝击"),
        new BeastAttack("Pony","矮种马","蹄击",4,1,4,2,"钝击"),
        new BeastAttack("Frog","蛙","啮咬",3,0,0,1,"穿刺",ability:1),
        new BeastAttack("Crab","蟹","钳击",2,0,0,1,"钝击",ability:1),
        new BeastAttack("Draft Horse","挽用马","蹄击",6,1,4,4,"钝击"),
        new BeastAttack("Giant Weasel","巨鼬","啮咬",5,1,4,3,"穿刺",ability:1),
        new BeastAttack("Jackal","胡狼","啮咬",1,1,4,-1,"穿刺"),
        new BeastAttack("Lizard","蜥蜴","啮咬",2,0,0,1,"穿刺",ability:1),
        new BeastAttack("Scorpion","蝎","螫刺",2,0,0,1,"穿刺",extraCount:1,extraSides:6,ability:1),
        new BeastAttack("Venomous Snake","毒蛇","啮咬",4,1,4,2,"穿刺",extraCount:1,extraSides:6,ability:1),
        new BeastAttack("Piranha","食人鱼","啮咬",5,0,0,1,"穿刺",ability:1,woundedPrey:true),
        new BeastAttack("Mastiff","獒犬","啮咬",3,1,6,1,"穿刺",prone:true),
        new BeastAttack("Giant Rat","巨鼠","啮咬",5,1,4,3,"穿刺",ability:1),
        new BeastAttack("Hyena","鬣狗","啮咬",2,1,6,0,"穿刺"),
        new BeastAttack("Dire Wolf","恐狼","啮咬",5,1,10,3,"穿刺",prone:true,proneMaximumSize:3),
        new BeastAttack("Giant Fire Beetle","巨型火甲虫","啮咬",1,0,0,1,"火焰"),
        new BeastAttack("Giant Venomous Snake","巨型毒蛇","啮咬",6,1,4,4,"穿刺",extraCount:1,extraSides:8,ability:1,reach:10)
    };
    // Keep non-Beasts out of wild shape and ordinary Polymorph selection.
    public static readonly BeastAttack[] GreaterForms={
        new BeastAttack("Guard","卫兵","矛刺",3,1,6,1,"穿刺"),
        new BeastAttack("Bandit","强盗","弯刀",3,1,6,1,"挥砍",ability:1),
        new BeastAttack("Ogre","食人魔","巨棒",6,2,8,4,"钝击")
    };
    public static BeastAttack Find(string form){
        foreach(var attack in Supported)if(attack.Form==form)return attack;
        foreach(var attack in GreaterForms)if(attack.Form==form)return attack;
        return null;
    }
}
