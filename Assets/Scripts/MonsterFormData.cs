using System;
public sealed class MonsterFormData {
 public MonsterActionPolicy ActionPolicy=new MonsterActionPolicy();
 public int SpellAbility=4,SpellLevel=1;public bool CanCounterspell;public MonsterSpellEntry[] Spells=new MonsterSpellEntry[0];
 public int ChallengeIndex;
 public int HitDiceCount=1,HitDieSides=8;
 public SpeciesProfile Species=new SpeciesProfile();
 public string KindTag="";
 public bool NativeToTraining=true;
 public bool Venomous,NoSleep,ExhaustionImmune,HeldWeapon,ReachWeapon;
 public int HeldWeaponOunces=16;
 public int AttackAbility;
 public int BaseWeaponDamageType;
 public int ArmorIndex,ArmorTrainingFlags=15;public bool CustomArmor=true,HasShield;
 public int BodyPounds=150,EquipmentPounds;
 public int Type=9,Size=2,MaxHp=1000,Armor=10,Proficiency,AttackRange=5,Speed=30,Darkvision,Bonus;public bool Melee=true,Weapon=true,OrdinaryProjectile=true;
 public int[] Abilities={10,10,10,10,10,10},Skills=new int[18],Dice=new int[5],DamageTypes=new int[6];
 public MonsterFormData Copy(){var copy=(MonsterFormData)MemberwiseClone();copy.ActionPolicy=ActionPolicy==null?null:ActionPolicy.Copy();copy.Species=Species==null?null:Species.Copy();copy.Abilities=(int[])Abilities.Clone();copy.Skills=(int[])Skills.Clone();copy.Dice=(int[])Dice.Clone();copy.DamageTypes=(int[])DamageTypes.Clone();copy.Spells=Spells==null?null:(MonsterSpellEntry[])Spells.Clone();return copy;}
 public bool Valid(out string error){
  error="生命骰数量或面数无效。";if(HitDiceCount<0||(HitDieSides!=4&&HitDieSides!=6&&HitDieSides!=8&&HitDieSides!=10&&HitDieSides!=12&&HitDieSides!=20))return false;
  error="生前行动优先级无效。";if(ActionPolicy==null)return false;
  error="生前种族资料或种族特性等级无效。";if(Species==null||!Species.Valid())return false;
  error="手持武器重量必须为非负整数盎司。";if(HeldWeaponOunces<0)return false;
  error="基础武器伤害类型无效。";if(BaseWeaponDamageType<0||BaseWeaponDamageType>=global::DamageTypes.Names.Length)return false;
  error="攻击属性无效。";if(!MonsterAttackAbility.Valid(AttackAbility))return false;
  error="生前法术配置无效。";if(!new MonsterSpellSequence().Configure(SpellAbility,SpellLevel,CanCounterspell,Spells))return false;
  error="生前类型须为非亡灵，体型与所有数字须符合怪物配置规则。";
  if(ArmorIndex<0||ArmorIndex>=ArmorDefinition.All.Length||(ArmorTrainingFlags&~15)!=0)return false;
  if(Abilities!=null&&Abilities.Length==6&&!EquipmentLoadRules.AllowedOunces(Abilities[0],Species.CapacitySize(Size),((long)EquipmentPounds+(CustomArmor?0:ArmorDefinition.All[ArmorIndex].Weight)+(HasShield?6:0))*16+(HeldWeapon?HeldWeaponOunces:0))){error="生前装备总重超过该力量／体型的携带上限。";return false;}
  if(BodyPounds<1||EquipmentPounds<0||!ChallengeRatings.Valid(ChallengeIndex)||Type<0||Type>=13||Size<0||Size>5||MaxHp<1||Armor<5||Armor>30||AttackRange<0||Speed<0||Darkvision<0)return false;
  if(Abilities==null||Abilities.Length!=6||Skills==null||Skills.Length!=18||Dice==null||Dice.Length!=5||DamageTypes==null||DamageTypes.Length!=6)return false;
  foreach(int value in Abilities)if(value<3||value>20)return false;foreach(int value in Skills)if(value<0||value>2)return false;long total=0;foreach(int value in Dice){if(value<0)return false;total+=value;}if(total>10000){error="伤害骰总数不能超过10000。";return false;}foreach(int value in DamageTypes)if(value<0||value>=13)return false;error="";return true;
 }
}
