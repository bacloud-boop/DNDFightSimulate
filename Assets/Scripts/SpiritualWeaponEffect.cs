using UnityEngine;
public sealed class SpiritualWeaponEffect
{
    public const string Sword="Mordenkainen’s Sword",Fey="Conjure Fey",Weapon="Spiritual Weapon";
    public string Name {get;private set;}=Weapon;
    public static string Title(string name)=>name==Sword?"魔邓肯之剑":name==Fey?"咒唤妖精":"灵体武器";
    public static int Range(string name)=>name==Sword?90:60;
    public static int Travel(string name)=>name==Weapon?20:30;
    public static int Duration(string name)=>name==Fey?100:10;
    public static bool ValidSpell(string name)=>name==Weapon||name==Sword||name==Fey;
    public int Sides=>Name==Weapon?8:12;
    public int DamageType=>Name==Fey?10:6;
    public int AttackDice(bool crit)=>Name==Weapon?Dice(Slot,crit):(Name==Sword?4:3+2*(Slot-6))*(crit?2:1);
    public Vector2Int Cell {get;private set;}
    public int Slot {get;private set;}
    public int Caster {get;private set;}
    public int Scene {get;private set;}
    public int CastRound {get;private set;}
    public long Expires {get;private set;}=-1;
    public static bool ValidTime(long now,string name=Weapon)=>now>=0&&now<=long.MaxValue-Duration(name);
    public static int Dice(int slot,bool critical=false)=>slot>=2&&slot<=9?(slot-1)*(critical?2:1):0;
    public bool Active(long now)=>now>=0&&now>=Expires-Duration(Name)&&now<Expires;
    public bool Begin(Vector2Int cell,int slot,int caster,int scene,int round,long now,string name=Weapon)
    {
        if(!ValidSpell(name)||slot<(name==Sword?7:name==Fey?6:2)||slot>9||scene<0||round<1||!ValidTime(now,name))return false;
        Name=name;
        Cell=cell;Slot=slot;Caster=caster;Scene=scene;CastRound=round;Expires=now+Duration(name);return true;
    }
    public bool CanControl(int round,long now,int scene)=>Active(now)&&round>CastRound&&scene==Scene;
    public bool CanMove(Vector2Int to,int size)=>size>0&&to.x>=0&&to.y>=0&&to.x<size&&to.y<size&&BattleMap.FeetBetween(Cell,to)<=Travel(Name);
    public void Move(Vector2Int to){Cell=to;}
    public void Clear(){Expires=-1;Slot=0;}
}
