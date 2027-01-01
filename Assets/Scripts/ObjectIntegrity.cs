using System;
using System.Collections.Generic;
public enum ObjectMaterial {Cloth,Crystal,Wood,Stone,Iron,Mithral,Adamantine}
// Object HP is separate from any temporary Animated Object creature's HP.
public sealed class ObjectIntegrity
{
 public sealed class Section {public int X{get;internal set;}public int Y{get;internal set;}public int Width{get;internal set;}public int Height{get;internal set;}public int MaxHp{get;internal set;}public int Hp{get;internal set;}}
 public sealed class Break
 {
     public readonly int SectionIndex,LostHp;
     internal Break(int section,int lost){SectionIndex=section;LostHp=lost;}
 }
 readonly List<Break> breaks=new List<Break>();
 public IReadOnlyList<Break> Breaks=>breaks.AsReadOnly();
 public bool CanMend(Break damage)=>damage!=null&&breaks.Contains(damage);
 public bool Mend(Break damage)
 {
     if(!CanMend(damage))return false;
     var section=sections[damage.SectionIndex];
     if(damage.LostHp>section.MaxHp-section.Hp)return false;
     section.Hp+=damage.LostHp;
     breaks.Remove(damage);
     return true;
 }
 // Ash is not a fragment. Erase all older breaks on the vaporized section.
 public void Disintegrate(int index)
 {
     if(index<0||index>=sections.Count)throw new ArgumentOutOfRangeException(nameof(index));
     sections[index].Hp=0;
     breaks.RemoveAll(b=>b.SectionIndex==index);
 }
 public static readonly string[] MaterialNames={"布／纸／绳（柔性材质）","水晶／玻璃／冰","木","石","铁／钢","秘银","精金"};
 static readonly int[] armor={11,13,15,17,19,21,23},fragile={2,3,4,5},resilient={5,10,18,27};
 readonly List<Section> sections=new List<Section>();
 public IReadOnlyList<Section> Sections=>sections.AsReadOnly();
 public ObjectMaterial Material{get;private set;}public bool Fragile{get;private set;}public int Size{get;private set;}public int Threshold{get;private set;}
 public int Armor=>armor[(int)Material];public bool Metal=>Material>=ObjectMaterial.Iron;
 public int Hp{get{int total=0;foreach(var s in sections)total+=s.Hp;return total;}}
 public int MaxHp{get{int total=0;foreach(var s in sections)total+=s.MaxHp;return total;}}
 public long DamageRevision{get;private set;}
 public bool Destroyed=>Hp==0;
 public ObjectIntegrity(int size,ObjectMaterial material,bool fragile=false,int threshold=0){if(!Configure(size,material,fragile,threshold))throw new ArgumentException("Invalid object properties");}
 public bool Configure(int size,ObjectMaterial material,bool fragile,int threshold=0){if(size<0||size>5||!Enum.IsDefined(typeof(ObjectMaterial),material)||threshold<0)return false;Size=size;Material=material;Fragile=fragile;Threshold=threshold;sections.Clear();breaks.Clear();int spaces=size<3?1:size==3?2:size==4?3:4;
  for(int y=0;y<spaces;y+=2)for(int x=0;x<spaces;x+=2){int w=Math.Min(2,spaces-x),h=Math.Min(2,spaces-y),sectionSize=size>3?(w>1||h>1?3:2):size;int hp=(fragile?ObjectIntegrity.fragile:resilient)[sectionSize];sections.Add(new Section{X=x,Y=y,Width=w,Height=h,MaxHp=hp,Hp=hp});}return true;}
 // Damage is a whole resolved instance: poison/psychic ignored before threshold;
 // threshold grants immunity below its value, rather than subtracting its value.
 public long EligibleDamage(long[] packet){if(packet==null)throw new ArgumentNullException(nameof(packet));long total=0;for(int i=0;i<packet.Length;i++)if(i!=9&&i!=10){long n=Math.Max(0,packet[i]);total=n>long.MaxValue-total?long.MaxValue:total+n;}return total<Threshold?0:total;}
 public int DamageSection(int index,long[] packet){if(index<0||index>=sections.Count)throw new ArgumentOutOfRangeException(nameof(index));return ApplySection(index,EligibleDamage(packet));}
 public long LastOverflow {get;private set;}
 public int ApplySection(int index,long resolved){if(index<0||index>=sections.Count||resolved<0)throw new ArgumentOutOfRangeException();var s=sections[index];int lost=(int)Math.Min(s.Hp,resolved);s.Hp-=lost;LastOverflow=lost>0&&Destroyed?resolved-lost:0;if(lost>0){DamageRevision++;breaks.Add(new Break(index,lost));}return lost;}
}
