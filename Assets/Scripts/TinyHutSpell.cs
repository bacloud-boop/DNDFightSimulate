using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Body=AntilifeShellEffect.Body;

public sealed partial class TrainingGame
{
    const string HutName="Leomund’s Tiny Hut";
    const int HutDuration=4800;
    sealed class Shelter
    {
        public int Scene,Color,Light;
        public long Until;
        public readonly AntilifeShellEffect Boundary=new AntilifeShellEffect();
        public readonly Dictionary<int,object> Guests=new Dictionary<int,object>();
        public readonly HashSet<int> Equipment=new HashSet<int>();
        public bool Overlaps(Vector2Int p,int n,out bool complete)
        {
            bool any=false;complete=true;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                bool inside=Boundary.Inside(p.x+x,p.y+y);
                any|=inside;complete&=inside;
            }
            return any;
        }
        public bool Cross(Body a,Body b)=>Boundary.Crosses(a.X+(a.Spaces-1)*.5,a.Y+(a.Spaces-1)*.5,
            b.X+(b.Spaces-1)*.5,b.Y+(b.Spaces-1)*.5);
    }
    Shelter hut;
    int hutColor,hutLighting;
    static readonly string[] HutTints={"琥珀","苍蓝","翠绿","绛红","银白","墨黑"};
    static readonly Color[] HutColors={new Color(1,.69f,.22f),new Color(.35f,.75f,1),new Color(.32f,.87f,.56f),
        new Color(.95f,.32f,.35f),new Color(.92f,.96f,1),new Color(.13f,.11f,.18f)};
    static readonly string[] HutLamps={"自然光","微光","黑暗"};
    bool HutLive=>hut!=null&&worldRounds<hut.Until&&map.SceneOf(0)==hut.Scene;
    bool HutHere=>HutLive&&map.Scene==hut.Scene;
    string HutError()=>map.IsContained(true)?"须先离开吞咽者体内。":
        worldRounds>long.MaxValue-HutDuration-10?"世界时间超出范围。":"";
    void BeginHut(int color,int light)
    {
        StartMinuteCasting(HutName,()=>FinishHut(color,light),HutTints[color]+"色穹顶");
    }
    IEnumerator FinishHut(int color,int light)
    {
        if(map.IsContained(true)||!map.OnScene(0)||worldRounds>long.MaxValue-HutDuration){
            history.Insert(0,"李欧蒙小屋未成形，施法者当前的位置不允许展开。");yield break;
        }
        var draft=new Shelter{Scene=map.Scene,Color=color,Light=light,Until=worldRounds+HutDuration};
        draft.Boundary.Follow(new Body(map.Player.x,map.Player.y,map.PlayerSpaces),map.Scene);
        foreach(int id in BreathActors()){
            if(!map.SceneBody(id,out var p,out int n))continue;
            if(id==0)n=map.PlayerSpaces;
            if(!draft.Overlaps(p,n,out bool full))continue;
            if(!full){
                history.Insert(0,"李欧蒙小屋施放失败，"+TransitActorName(id)+"只有部分占地在小屋内。");yield break;
            }
            draft.Guests[id]=FriendsIdentity(id);
        }
        // Bodies and dropped items present at completion retain their own permissions.
        foreach(int id in new[]{0,-1,BattleMap.RescueId})
            if(!draft.Guests.ContainsKey(id)&&map.OnScene(id)&&map.SceneBody(id,out var p,out int n)
                &&draft.Overlaps(p,n,out bool full)&&full)draft.Guests[id]=FriendsIdentity(id);
        foreach(var body in map.Remains.Bodies)
            if(map.BodyPresent(body.Id)&&map.SceneOf(body.Id)==draft.Scene&&
                draft.Overlaps(new Vector2Int(body.X,body.Y),body.Spaces,out bool full)&&full)draft.Guests[body.Id]=body;
        SyncEquipmentObjects();
        foreach(var item in equipmentObjects.Objects)
            if(!item.Destroyed&&EquipmentObjectPose(item,out var pose)&&pose.Scene==draft.Scene&&
                draft.Boundary.Inside(pose.X/5,pose.Y/5))draft.Equipment.Add(item.Id);
        hut=draft;
        history.Insert(0,"李欧蒙小屋成形，固定在"+GridName(map.Player)+"，持续8小时。外侧不透明，内侧可以向外观察。");
    }
    void EndHut(string reason)
    {
        if(hut==null)return;
        hut=null;history.Insert(0,"李欧蒙小屋消失 · "+reason);
    }
    void ObserveHutMove(int id,Vector2Int from,Vector2Int to,int oldN,int n,bool landing)
    {
        if(hut==null)return;
        if(!HutLive){EndHut(worldRounds>=hut.Until?"持续时间结束":"施法者离开场景");return;}
        if(id==0&&!hut.Overlaps(to,n,out _))EndHut("施法者离开范围");
    }
    bool HutAdmits(int id)
    {
        if(!hut.Guests.TryGetValue(id,out var body))return false;
        return ReferenceEquals(body,FriendsIdentity(id))||ReferenceEquals(body,map.Remains.Find(id));
    }
    bool HutTravel(int actor,Vector2Int from,Vector2Int to,int n)
    {
        if(!HutLive||map.SceneOf(actor)!=hut.Scene||
            !hut.Boundary.CrossesBody(new Body(from.x,from.y,n),new Body(to.x,to.y,n)))return true;
        var moving=ShellTravelers(actor);
        foreach(int id in GateGroup(actor))moving.Add(id);
        foreach(int id in moving)if(!HutAdmits(id))return false;
        foreach(var item in equipmentObjects.Objects){
            if(item.Destroyed||hut.Equipment.Contains(item.Id)||!EquipmentObjectPose(item,out var pose))continue;
            if(pose.Carrier.HasValue&&moving.Contains(pose.Carrier.Value))return false;
        }
        return true;
    }
    bool HutStopsReach(int actor,Body a,Body b)=>HutHere&&!HutAdmits(actor)&&hut.Cross(a,b);
    bool HutStopsSight(double ax,double ay,double bx,double by)=>HutHere&&
        !hut.Boundary.Inside(ax/5,ay/5)&&hut.Boundary.Crosses(ax/5,ay/5,bx/5,by/5);
    int ShelterLight(double x,double y,int ambient)=>HutHere&&hut.Light>0&&hut.Boundary.Inside(x/5,y/5)?hut.Light:ambient;

    bool HutCrossing(int actor,Vector2Int target,int spaces)
    {
        return HutHere&&map.OnScene(actor)&&ShellBody(actor,out var origin)&&
            hut.Cross(origin,new Body(target.x,target.y,spaces));
    }
    bool HutCrossing(int actor,int target)
    {
        return HutHere&&actor!=target&&map.SameScene(actor,target)&&ShellBody(actor,out var a)&&
            ShellBody(target,out var b)&&hut.Cross(a,b);
    }
    bool HutOccupantCanReach(int actor,int other,CreatureCover.Body? projected,CreatureCover.Body? source)
    {
        if(!HutHere||HutAdmits(actor)||!ShellBody(actor,out var a)||!ShellBody(other,out var b))return true;
        if(projected.HasValue)b=new Body(projected.Value.X,projected.Value.Y,(int)projected.Value.Size);
        if(source.HasValue)a=new Body(source.Value.X,source.Value.Y,(int)source.Value.Size);
        return !hut.Cross(a,b);
    }
    const string HutPathError="李欧蒙小屋阻挡三环及以下法术，请选择同侧目标或升环。";
    string HutCastError(DirectSpell spell,bool self,int slot)
    {
        if(!HutHere||spell.Level>0&&slot>3)return "";
        string name=spell.Name;
        if(name=="Misty Step")return TeleportDestination(out var dest)&&HutCrossing(0,dest,map.PlayerSpaces)?HutPathError:"";
        if(wallPointSpells.Contains(name)||spell.BurstRadius>0||name=="Plant Growth"||name=="Zone of Truth"||
            name=="Cloud of Daggers"||name=="Moonbeam"||name=="Call Lightning"||name=="Mage Hand"||
            name==DiskName||name==ServantName||name=="Flaming Sphere")
            return VisionPoint(out var cell)&&HutCrossing(0,cell,1)?HutPathError:"";
        if(name=="Chromatic Orb")return HutCrossing(0,orbTarget)?HutPathError:"";
        if(name=="Witch Bolt")return HutCrossing(0,witchTarget)?HutPathError:"";
        if(name=="Dragon’s Breath")return HutCrossing(0,dragonBreathTarget)?HutPathError:"";
        if(name=="Melf’s Acid Arrow")return HutCrossing(0,acidArrowTarget)?HutPathError:"";
        if(name=="Protection from Evil and Good")return HutCrossing(0,evilGoodTarget)?HutPathError:"";
        if(name=="Compelled Duel")return HutCrossing(0,duelTarget)?HutPathError:"";
        if(name=="Haste")return HutCrossing(0,hasteTarget)?HutPathError:"";
        if(name=="Dissonant Whispers")return HutCrossing(0,whispersTarget)?HutPathError:"";
        if(name=="Command")return System.Linq.Enumerable.Any(commandTargets,id=>HutCrossing(0,id))?HutPathError:"";
        if(name=="Magic Missile"||name=="Scorching Ray"||name=="Eldritch Blast"){
            int count=spell.DiceCount(classes.TotalLevel,slot);
            for(int i=0;i<count&&i<missileTargetsPlayer.Length;i++)
                if(!missileTargetsPlayer[i]&&HutCrossing(0,-1))return HutPathError;
            return "";
        }
        if(name=="Warding Bond")return HutCrossing(0,bondTarget)?HutPathError:"";
        if(name=="Sanctuary")return HutCrossing(0,sanctuaryTarget)?HutPathError:"";
        if(name=="Feign Death")return HutCrossing(0,feignTarget)?HutPathError:"";
        if(name=="Starry Wisp")return HutCrossing(0,starryTarget)?HutPathError:"";
        if(name=="Hunter's Mark"||name=="Hex"||name=="True Strike")return HutCrossing(0,name=="True Strike"?-1:self?0:-1)?HutPathError:"";
        if(SpellRoutes.Find(name)!=null||IsSimpleEmanation(name)||MonsterSpellCatalog.IsLine(spell)||MonsterSpellCatalog.IsCone(spell))return "";
        if(!spell.Attack&&!spell.Healing&&!spell.Control&&!spell.Stable&&!SanctuaryPrimaryDamage(spell)&&
            name!="Blindness/Deafness"&&name!="Aid"&&name!="Jump"&&name!="Barkskin"&&name!="Longstrider"&&
            name!="Mage Armor"&&name!="Darkvision"&&name!="Lesser Restoration"&&name!="Protection from Poison")return "";
        return (!self||directBothTargets)&&HutCrossing(0,-1)?HutPathError:"";
    }
    void DrawHutChoice()
    {
        GUILayout.Label("1分钟 · 每轮投入魔法动作。完成时固定10尺范围，若边界切过生物占地则施法失败。",small);
        GUILayout.Label("外侧颜色",small);
        hutColor=GUILayout.SelectionGrid(hutColor,HutTints,3,button);
        GUILayout.Label("内部光照",small);
        hutLighting=GUILayout.SelectionGrid(hutLighting,HutLamps,3,button);
    }
    void ShowHut()
    {
        if(!HutHere)return;
        GUILayout.Label("李欧蒙小屋 · "+HutTints[hut.Color]+" · 剩余"+(hut.Until-worldRounds)+"轮",small);
        GUILayout.Label("内部光照 · 不消耗动作",small);
        hut.Light=GUILayout.SelectionGrid(hut.Light,HutLamps,3,button);
    }
    void DrawHut(Rect board)
    {
        if(!HutHere)return;
        var edge=HutColors[hut.Color];var tint=edge;tint.a=.15f;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            if(!hut.Boundary.Inside(x,y))continue;
            var r=CellRect(board,new Vector2Int(x,y));Fill(r,tint);
            if(x==0||!hut.Boundary.Inside(x-1,y))Fill(new Rect(r.x,r.y,3,r.height),edge);
            if(y==0||!hut.Boundary.Inside(x,y-1))Fill(new Rect(r.x,r.y,r.width,3),edge);
            if(x==map.Size-1||!hut.Boundary.Inside(x+1,y))Fill(new Rect(r.xMax-3,r.y,3,r.height),edge);
            if(y==map.Size-1||!hut.Boundary.Inside(x,y+1))Fill(new Rect(r.x,r.yMax-3,r.width,3),edge);
        }
    }
}
