using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string HallowName="Hallow";
    enum Consecration {Courage,Darkness,Daylight,Rest,Interference,Fear,Resistance,Silence,Tongues,Vulnerability}
    static readonly string[] sacredNames={"勇气","黑暗","昼明","安息","异次元干扰","恐惧","伤害抗性","静默","巧舌","伤害易伤"};
    sealed class SanctuarySite
    {
        public int Radius,Scene,Slot,Excluded,Types,Damage,Serial;
        public Vector2Int Center;
        public Consecration Rite;
        public VisionZone Light;
        public bool Covers(Vector2Int p,int n)
        {
            int x=Math.Max(p.x,Math.Min(p.x+n-1,Center.x))-Center.x;
            int y=Math.Max(p.y,Math.Min(p.y+n-1,Center.y))-Center.y;
            return 25L*(x*x+y*y)<=Radius*Radius;
        }
        public bool Contains(double x,double y)=>VisionState.Distance(x,y,Center.x*5,Center.y*5)<=Radius;
        public bool Bars(int type)=>type>=0&&type<14&&(Excluded&(1<<type))!=0;
        public bool Includes(int type)=>type>=0&&type<14&&(Types&(1<<type))!=0;
        public bool Selective=>Rite==Consecration.Courage||Rite==Consecration.Interference||
            Rite==Consecration.Fear||Rite==Consecration.Resistance||Rite==Consecration.Vulnerability||Rite==Consecration.Tongues;
    }
    sealed class Burial
    {
        public long Generation;
        public Vector2Int At;
        public int Scene,Spaces;
    }
    readonly List<SanctuarySite> sacredSites=new List<SanctuarySite>();
    readonly Dictionary<int,Burial> interred=new Dictionary<int,Burial>();
    readonly GridInput holyPoint=new GridInput();
    string holyRadius="60";
    int wardAgainst=1<<13,holyTypes=(1<<14)-1,holyDamage,siteSerial;
    Consecration rite;
    void ClearSanctuaries(){sacredSites.Clear();interred.Clear();siteSerial=0;}
    SanctuarySite PickHallow()
    {
        int.TryParse(holyRadius,out int radius);
        return new SanctuarySite{Center=holyPoint.Cell,Radius=radius,Scene=map.SceneOf(0),Excluded=wardAgainst,
            Rite=rite,Types=holyTypes,Damage=holyDamage,Slot=directSlotLevel};
    }
    string HallowError(SanctuarySite s)
    {
        if(s.Radius<1||s.Radius>60)return "圣居半径须为1至60尺。";
        if(map.SceneOf(0)!=s.Scene||!InSpellPath(s.Center,1,5,false))return "需要持续触及所选地点。";
        if(s.Selective&&s.Types==0)return "请指定额外效果的生物类型。";
        foreach(var existing in sacredSites)if(existing.Scene==s.Scene&&
            VisionState.Distance(existing.Center.x*5,existing.Center.y*5,s.Center.x*5,s.Center.y*5)<=existing.Radius+s.Radius)
            return "不能与已有圣居重叠。";
        return "";
    }
    IEnumerator FinishHallow(SanctuarySite s)
    {
        string error=HallowError(s);
        if(error!=""){history.Insert(0,error);yield break;}
        s.Serial=++siteSerial;
        if(s.Rite==Consecration.Darkness||s.Rite==Consecration.Daylight)
            s.Light=new VisionZone{X=s.Center.x*5,Y=s.Center.y*5,Level=s.Slot,Dark=s.Rite==Consecration.Darkness,
                WardRadius=s.Radius,DimRadius=s.Radius,BrightRadius=s.Radius,End=-1};
        sacredSites.Add(s);
        history.Insert(0,"圣居 #"+s.Serial+" · "+sacredNames[(int)s.Rite]+" · 半径"+s.Radius+"尺，直至解除。");
    }
    SanctuarySite SacredAt(int id)
    {
        if(sacredSites.Count==0||!map.SceneBody(id,out var p,out int n)||AntiActor(id))return null;
        foreach(var s in sacredSites)
            if(s.Scene==map.SceneOf(id)&&s.Covers(p,id==0?map.PlayerSpaces:n))return s;
        return null;
    }
    bool HolyRite(int id,Consecration mode,int damage=-1)
    {
        if(sacredSites.Count==0)return false;
        var s=SacredAt(id);
        return s!=null&&s.Rite==mode&&(damage<0||s.Damage==damage)&&(!s.Selective||s.Includes(MagicalType(id)));
    }
    bool HolyShield(int target,int source)
    {
        if(sacredSites.Count==0||target==source)return false;
        var s=SacredAt(target);
        return s!=null&&s.Bars(MagicalType(source));
    }
    bool HolyTerror(int actor)=>HolyRite(actor,Consecration.Fear)&&!FearConditionImmune(actor);
    bool FearOfSite(int actor,Vector2Int to)
    {
        if(!HolyTerror(actor)||!map.MovementBody(actor,out var p,out int size))return false;
        var source=SacredAt(actor).Center;
        return BattleMap.BodyDistance(p,size,source,1)>BattleMap.BodyDistance(to,size,source,1);
    }
    bool HolyBarrier(int actor,Vector2Int to,int size,bool teleport)
    {
        if(sacredSites.Count==0||!map.MovementBody(actor,out var from,out int n))return false;
        foreach(var site in sacredSites){
            if(site.Scene!=map.SceneOf(actor))continue;
            int type=MagicalType(actor);
            bool within=site.Covers(from,n);
            if(teleport){
                bool dest=site.Covers(to,size);
                if(site.Rite==Consecration.Interference&&site.Includes(type)&&within!=dest)return true;
                if(site.Bars(type)&&!within&&dest)return true;
            }else if(site.Bars(type)){
                foreach(var cell in BattleMap.MovementAnchors(from,to)){
                    bool next=site.Covers(cell,n);
                    if(!within&&next)return true;
                    within=next;
                }
            }
        }
        return false;
    }
    bool SacredSilence(double x,double y)
    {
        foreach(var s in sacredSites)if(s.Scene==map.Scene&&s.Rite==Consecration.Silence&&s.Contains(x*5,y*5))return true;
        return false;
    }
    int HolyBrightness(double x,double y)
    {
        foreach(var s in sacredSites){
            var light=s.Light;
            if(light==null||s.Scene!=map.Scene||!s.Contains(x,y)||light.ClearedAt(x,y))continue;
            if(!light.Dark)return 0;
            int level=2;
            foreach(var z in vision.Zones)
                if(!z.Dark&&!z.Fog&&z.Level>=s.Slot&&VisionState.Distance(x,y,z.X,z.Y)<=z.Radius)
                    level=Math.Min(level,VisionState.Distance(x,y,z.X,z.Y)<=z.BrightRadius?0:1);
            return level;
        }
        return -1;
    }
    bool HolyLightBlocks(double ax,double ay,double bx,double by,VisionZone dark)
    {
        if(sacredSites.Count==0)return dark!=null&&VisionState.BlocksSegment(dark,ax,ay,bx,by,vision.Zones);
        if(dark!=null){
            var allowed=new List<VisionZone>(vision.Zones);
            foreach(var site in sacredSites)
                if(site.Scene==map.Scene&&site.Rite==Consecration.Daylight&&site.Slot>dark.Level)allowed.Add(site.Light);
            return VisionState.BlocksSegment(dark,ax,ay,bx,by,allowed);
        }
        foreach(var s in sacredSites){
            if(s.Scene!=map.Scene||s.Rite!=Consecration.Darkness)continue;
            var lights=vision.Zones.FindAll(z=>!z.Dark&&!z.Fog&&z.Level>=s.Slot);
            if(VisionState.BlocksSegment(s.Light,ax,ay,bx,by,lights))return true;
        }
        return false;
    }
    bool Buried(int actor)
    {
        if(!interred.TryGetValue(actor,out var b))return false;
        if(b.Generation==(CurrentCorpse(actor)?.Generation??0)&&map.SceneOf(actor)==b.Scene&&
            AnimateBodyInfo(actor,out var p,out int size,out _)&&p==b.At&&size==b.Spaces)return true;
        interred.Remove(actor);return false;
    }
    bool PeacefulRest(int actor)
    {
        if(!Buried(actor))return false;
        var b=interred[actor];
        foreach(var s in sacredSites)if(s.Scene==b.Scene&&s.Rite==Consecration.Rest&&s.Covers(b.At,b.Spaces))return true;
        return false;
    }
    bool GraveReach(int by,int actor)
    {
        if(by==actor||!map.SameScene(by,actor)||!AnimateBodyInfo(actor,out var p,out int n,out _)||
            !map.SceneBody(by,out var start,out int size)||PlatformOf(actor)!=null||!TransportFree(actor)||
            BattleMap.BodyDistance(start,size,p,n)>5||WallBetween(start,size,p,n))return false;
        for(int i=0;i<n;i++)for(int j=0;j<n;j++)if(map.IsWater(new Vector2Int(p.x+i,p.y+j)))return false;
        return true;
    }
    bool TendGrave(int by,int id)
    {
        if(rolling||!combat.Aftermath||!GraveReach(by,id)||!AnimateBodyInfo(id,out var p,out int n,out string name))return false;
        if(by==0?!PlayerTurnAllowed||!combat.TryUseObjectAction():by!=BattleMap.RescueId||!RescueTurnAllowed||!rescueCarrier.UseAction())return false;
        if(Buried(id)){interred.Remove(id);history.Insert(0,"掘出"+name+"。");}
        else {
            interred[id]=new Burial{Scene=map.SceneOf(id),At=p,Spaces=n,Generation=CurrentCorpse(id)?.Generation??0};
            history.Insert(0,"安葬"+name+(PeacefulRest(id)?"，受到圣居安息保护。":"。"));
        }
        return true;
    }
    void DrawGraves(int by)
    {
        if(!combat.Aftermath||!map.BodyPresent(by))return;
        foreach(int id in AnimateBodies()){
            if(!GraveReach(by,id)||!AnimateBodyInfo(id,out _,out _,out string name))continue;
            if(GUILayout.Button((Buried(id)?"掘出":"安葬")+name+" · 1动作"+(PeacefulRest(id)?" · 安息":""),button)){
                TendGrave(by,id);return;
            }
        }
    }
    void DrawHallow()
    {
        DrawGridInput(holyPoint,"触及地点");
        GUILayout.Label("半径（1至60尺）",small);holyRadius=IntegerField(holyRadius,false);
        GUILayout.Label("禁止自愿进入的类型",small);
        foreach(int t in forbidTypes)ToggleType(t,ref wardAgainst);
        rite=(Consecration)GUILayout.SelectionGrid((int)rite,sacredNames,2,button);
        if(rite==Consecration.Resistance||rite==Consecration.Vulnerability)
            holyDamage=GUILayout.SelectionGrid(holyDamage,DamageTypes.Names,3,button);
        if(PickHallow().Selective){
            GUILayout.Label("额外效果影响的类型",small);
            for(int i=0;i<14;i++)ToggleType(i,ref holyTypes);
        }
        if(rite==Consecration.Rest)GUILayout.Label("安息保护已安葬的遗体。战后靠近陆地上的遗体可安葬或掘出。",small);
        if(rite==Consecration.Tongues)GUILayout.Label("区域内指定生物可以与其他生物跨语言交流，仍须能感知对方。",small);
    }
    void ToggleType(int index,ref int bits)
    {
        int bit=1<<index;
        if(GUILayout.Toggle((bits&bit)!=0,CreatureProfile.TypeNames[index],label))bits|=bit;
        else bits&=~bit;
    }
    void DrawHallowMap(Rect board)
    {
        void Mark(SanctuarySite site)
        {
            if(site.Scene!=map.Scene||site.Radius<1||site.Radius>60||!map.Inside(site.Center,1))return;
            for(int x=0;x<map.Size;x++)for(int y=0;y<map.Size;y++){
                var p=new Vector2Int(x,y);
                if(site.Covers(p,1))Fill(CellRect(board,p),new Color(.96f,.78f,.3f,.19f));
            }
            GUI.Label(CellRect(board,site.Center),"圣",centered);
        }
        foreach(var s in sacredSites)Mark(s);
        if(panel=="spells"&&selectedSpellName==HallowName)Mark(PickHallow());
        foreach(int id in new List<int>(interred.Keys))
            if(Buried(id)&&interred[id].Scene==map.Scene)GUI.Label(CellRect(board,interred[id].At),"墓",centered);
    }
}
