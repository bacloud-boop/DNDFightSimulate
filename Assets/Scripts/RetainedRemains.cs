using System;
using System.Collections.Generic;

// An old body is an independent object; its former creature keeps its own actor ID.
public sealed class RetainedRemains
{
    public int Id {get;}
    public int Owner {get;}
    public int X {get;internal set;}
    public int Y {get;internal set;}
    public int Spaces {get;private set;}
    public string Name {get;}
    public BodyWeight Weight {get;}
    public int ArmorIndex {get;private set;}
    public bool Shield {get;private set;}
    public int CreatureType {get;set;}=9;public int BodySize {get;set;}=2;
    public bool Bones {get;set;}public bool Frozen {get;set;}
    public bool NonWeaponGearRecovered {get;private set;}
    public RetainedRemains(int id,int owner,int x,int y,int spaces,string name,BodyWeight weight,int armorIndex,bool shield)
    {
        if(id>=-1||id==int.MinValue||(owner!=0&&owner!=-1&&owner!=int.MinValue)||x<0||y<0||spaces<1||spaces>4||string.IsNullOrEmpty(name)||weight==null||!weight.Known||armorIndex<0)throw new ArgumentException("Invalid retained body");
        Id=id;Owner=owner;X=x;Y=y;Spaces=spaces;Name=name;Weight=weight.Copy();ArmorIndex=armorIndex;Shield=shield;
    }
    BodyWeight animalOriginalWeight;int animalOriginalSize;long animalExpires;Func<long,bool> animalSourceActive;
    public bool GearMelded=>animalOriginalWeight!=null;
    public string AnimalFormName {get;private set;}="";
    static int BodySpaces(int size)=>size<=2?1:size-1;
    void CopyWeight(BodyWeight source){Weight.SetStoredGear(0);Weight.SetWeaponWeight(0);Weight.SetArmorWeight(0);Weight.TryApply(source.BodyPounds.Value.ToString(),source.EquipmentPounds.ToString());Weight.SetArmorWeight(source.ArmorPounds);Weight.SetWeaponWeight(source.WeaponOunces);Weight.SetStoredGear(source.StoredGearOunces);}
    public bool ArchiveAnimalForm(string form,int animalSize,BodyWeight animalWeight,int originalSize,BodyWeight originalWeight,long expires,Func<long,bool> sourceActive){
        if(GearMelded||string.IsNullOrEmpty(form)||animalSize<0||animalSize>3||originalSize<0||originalSize>5||animalWeight==null||!animalWeight.Known||originalWeight==null||!originalWeight.Known||expires<0||sourceActive==null)return false;
        animalOriginalWeight=originalWeight.Copy();animalOriginalSize=originalSize;animalExpires=expires;animalSourceActive=sourceActive;AnimalFormName=form;BodySize=animalSize;Spaces=BodySpaces(animalSize);CopyWeight(new BodyWeight(animalWeight.BodyPounds,0));return true;
    }
    public bool AnimalRestorationDue(long now)=>GearMelded&&now>=0&&(now>=animalExpires||!animalSourceActive(now));
    public long AnimalRestorationOunces=>GearMelded?animalOriginalWeight.TotalOunces:Weight.TotalOunces;
    public int AnimalRestorationSpaces=>GearMelded?BodySpaces(animalOriginalSize):Spaces;
    // The map owner validates and commits a legal placement before the size and mass change.
    public bool RestoreAnimalForm(long now,Func<int,bool> place){if(!AnimalRestorationDue(now)||place==null||!place(AnimalRestorationSpaces))return false;BodySize=animalOriginalSize;Spaces=BodySpaces(BodySize);CopyWeight(animalOriginalWeight);animalOriginalWeight=null;animalSourceActive=null;AnimalFormName="";return true;}
    public long NonWeaponGearOunces=>Weight.GearOunces-Weight.WeaponOunces;
    public bool RemoveGearPiece(bool shield,int index,int pounds,bool stored)
    {
        if(GearMelded||NonWeaponGearRecovered||pounds<=0||!Weight.Known)return false;
        if(!stored&&(shield?Shield:ArmorIndex==index&&index>0)&&Weight.ArmorPounds>=pounds){
            Weight.SetArmorWeight(Weight.ArmorPounds-pounds);
            if(shield)Shield=false;else ArmorIndex=0;
        }else if(Weight.StoredGearOunces>=pounds*16L)Weight.SetStoredGear(Weight.StoredGearOunces-pounds*16L);
        else return false;
        return true;
    }
    public bool RecoverGear(BodyWeight recipient,Func<long,bool> fits,Func<bool> pay)
    {
        long ounces=NonWeaponGearOunces;
        if(GearMelded||NonWeaponGearRecovered||ounces<1||recipient==null||ReferenceEquals(recipient,Weight)||recipient.StoredGearOunces>long.MaxValue-ounces||recipient.GearOunces>long.MaxValue-ounces||fits==null||pay==null||!fits(ounces)||!pay())return false;
        recipient.SetStoredGear(recipient.StoredGearOunces+ounces);
        Weight.TryApply(Weight.BodyPounds.Value.ToString(),"0");Weight.SetArmorWeight(0);Weight.SetStoredGear(0);NonWeaponGearRecovered=true;return true;
    }
}
public sealed class RemainsArchive
{
    readonly List<RetainedRemains> bodies=new List<RetainedRemains>();
    int nextId=-2;
    public int NextId=>nextId;
    public IReadOnlyList<RetainedRemains> Bodies=>bodies.AsReadOnly();
    public RetainedRemains Find(int id)=>bodies.Find(b=>b.Id==id);
    public bool CanAdd=>nextId>int.MinValue;
    public RetainedRemains Add(int owner,int x,int y,int spaces,string name,BodyWeight weight,int armorIndex,bool shield)
    {
        if(!CanAdd)return null;
        var body=new RetainedRemains(nextId,owner,x,y,spaces,name,weight,armorIndex,shield);nextId--;bodies.Add(body);return body;
    }
    public void Clear(){bodies.Clear();nextId=-2;}
}
