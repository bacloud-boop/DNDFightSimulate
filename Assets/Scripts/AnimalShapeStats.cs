using System;
// Animal Shapes replaces physical scores and proficiencies, retaining the target's mental scores.
public sealed class AnimalShapeStats
{
 readonly int[] abilities,saves,skills;
 public AnimalShapeStats(int[] beastScores,int[] beastSaves,int[] beastSkills,int[] retainedScores){
  if(beastScores==null||beastScores.Length!=6||beastSaves==null||beastSaves.Length!=6||beastSkills==null||beastSkills.Length!=18||retainedScores==null||retainedScores.Length!=6)throw new ArgumentException("Invalid form statistics");
  abilities=(int[])beastScores.Clone();saves=new int[6];skills=new int[18];
  for(int i=0;i<6;i++){if(beastScores[i]<1||beastScores[i]>30||retainedScores[i]<1||retainedScores[i]>30)throw new ArgumentException("Invalid ability score");if(i>=3)abilities[i]=retainedScores[i];saves[i]=beastSaves[i]+Modifier(abilities[i])-Modifier(beastScores[i]);}
  for(int i=0;i<18;i++){int ability=SkillCheckRules.Abilities[i];skills[i]=beastSkills[i]<=-999?Modifier(abilities[ability]):beastSkills[i]+Modifier(abilities[ability])-Modifier(beastScores[ability]);}
 }
 static int Modifier(int score)=>(int)Math.Floor((score-10)/2.0);
 public int Ability(int index)=>abilities[index];public int Save(int index)=>saves[index];public int Skill(int index)=>skills[index];
}
