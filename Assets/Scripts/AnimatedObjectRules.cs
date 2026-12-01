using System;
public sealed class AnimatedObjectRules
{
 public readonly int Size,Slot,AttackBonus,CastingModifier;
 public int Cost=>Size<3?1:Size==3?2:3;public int Hp=>Size<3?10:Size==3?20:40;
 public int Dice=> (Size<3?1:2)+Slot-5;public int Sides=>Size<3?4:Size==3?6:12;public int Bonus=>3+(Size<3?0:CastingModifier);
 public AnimatedObjectRules(int size,int slot,int attack,int modifier){if(size<0||size>4||slot<5||slot>9)throw new ArgumentException("Invalid Animated Object");Size=size;Slot=slot;AttackBonus=attack;CastingModifier=modifier;}
 public int Ability(int ability){int[] scores={16,10,10,3,3,1};return scores[ability];}
 public static bool Overlaps(double centerX,double centerY,int spaces,int x,int y){double left=centerX-(spaces-1)*.5,top=centerY-(spaces-1)*.5;return x<left+spaces&&x+spaces>left&&y<top+spaces&&y+spaces>top;}
 public SummonedUnit Create(int id,string name){var u=new SummonedUnit(id,"活化·"+name,Hp,15,30,Size,1);u.CreatureType=3;u.NoSleep=u.ExhaustionImmune=u.CharmImmune=u.FearImmune=u.ParalysisImmune=u.PoisonImmune=true;u.IntrinsicImmunity=t=>t==9||t==10;return u;}
}
