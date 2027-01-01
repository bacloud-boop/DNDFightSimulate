using System.Collections.Generic;
using UnityEngine;
using P=WallGeometry.Point;

public sealed partial class TrainingGame
{
    const string MaskSpell="Nystul’s Magic Aura";
    const int DayRounds=14400;
    static readonly string[] AuraSchools={"隐藏魔法","显为魔法","防护","咒法","预言","附魔","塑能","幻术","死灵","变化"};
    sealed class MagicalSignature
    {
        public object Identity;
        public long ProtectedUntil,AuraUntil,Day=-2;
        public int Streak,Appearance,AuraSlot=2,ProtectionSlot=3;
        public bool Permanent;
        public bool HasAura(long now)=>Permanent||AuraUntil>now;
        public void Cast(long now,int appearance)
        {
            long today=now/DayRounds;
            if(today!=Day)Streak=today==Day+1?System.Math.Min(Streak+1,30):1;
            Day=today;Appearance=appearance;Permanent|=Streak>=30;AuraUntil=now+DayRounds;
        }
    }
    struct WardChoice {public int Mode,Actor,Item,Width,Height,Appearance;public Vector2Int Cell;public bool Willing;}
    sealed class WardedPlace {public int Slot;public WardChoice Choice;public int Scene;public long Until;}
    WardChoice wardDraft=new WardChoice{Width=1,Height=1,Appearance=1};
    readonly Dictionary<int,MagicalSignature> bodySigns=new Dictionary<int,MagicalSignature>();
    readonly Dictionary<int,MagicalSignature> itemSigns=new Dictionary<int,MagicalSignature>();
    readonly List<WardedPlace> shieldedPlaces=new List<WardedPlace>();
    MagicalSignature Signature(int id,bool item=false,bool create=false)
    {
        var signs=item?itemSigns:bodySigns;
        if(!create&&!signs.ContainsKey(id))return null;
        object identity=item?(object)equipmentObjects.Find(id):FriendsIdentity(id);
        if(identity==null)return null;
        if(signs.TryGetValue(id,out var s)&&ReferenceEquals(s.Identity,identity))return s;
        return create?signs[id]=new MagicalSignature{Identity=identity}:null;
    }
    bool Nondetected(int actor)=>Confined(actor)||Sequestered(actor)||Signature(actor)?.ProtectedUntil>worldRounds||ScreenOnActor(SiteWard.Screen.Divination,actor);
    bool ConcealedFromSensor(int actor)=>Nondetected(actor)||MindBlank(actor);
    bool HiddenFromRemoteView(int actor)=>Confined(actor)||Sequestered(actor)||Signature(actor)?.ProtectedUntil>worldRounds||MindBlank(actor);
    bool WardAt(Vector2Int cell)=>shieldedPlaces.Exists(p=>p.Scene==map.Scene&&worldRounds<p.Until
        &&cell.x>=p.Choice.Cell.x&&cell.y>=p.Choice.Cell.y&&cell.x<p.Choice.Cell.x+p.Choice.Width&&cell.y<p.Choice.Cell.y+p.Choice.Height);
    int RealType(int actor)=>actor==0&&Shapechanging?9:CurrentBeastBody(actor)!=null?GreaterBodyType(CurrentBeastBody(actor).name):actor==-1?monsterProfile.TypeIndex:
        actor==0||actor==BattleMap.RescueId?9:FindSummon(actor)?.CreatureType??9;
    int MagicalType(int actor)
    {
        var s=Signature(actor);
        return s!=null&&s.HasAura(worldRounds)?s.Appearance:RealType(actor);
    }
    string WardError(WardChoice c,bool mask)
    {
        if(worldRounds>long.MaxValue-DayRounds)return "世界时间超出范围。";
        if(c.Mode==0){
            if(mask&&(c.Appearance<0||c.Appearance>=CreatureProfile.TypeNames.Length))return "请选择生物类型。";
            if(!c.Willing||!LaughterAlive(c.Actor)||!HealingHandsCanTouch(0,c.Actor)||WallAttackBlocked(0,c.Actor,spell:true))
                return "请选择可接触且自愿的生物。";
            if(mask&&c.Appearance==RealType(c.Actor))return "请选择与实际类型不同的生物类型。";
        }
        else if(c.Mode==1){
            if(mask&&(c.Appearance<0||c.Appearance>=AuraSchools.Length))return "请选择伪装的灵光。";
            var item=equipmentObjects.Find(c.Item);
            if(item==null||item.AnimatedActor.HasValue||!EquipmentObjectPose(item,out var pose)||!EquipmentInTouch(pose)
                ||WallBlocks(P.Center(map.Player,map.PlayerSpaces),new P(pose.X/5+.5,pose.Y/5+.5)))return "需要能接触到的物件。";
            if(mask&&pose.Carrier.HasValue)return "不能选择穿戴或携带中的物件。";
            if(!mask&&EffectiveObjectSize(item,pose)>3)return "目标物件不能超过10尺。";
        }
        else {
            if(mask||map.IsContained(true)||c.Width<1||c.Width>2||c.Height<1||c.Height>2||
                !map.Inside(c.Cell,1)||!map.Inside(c.Cell+new Vector2Int(c.Width-1,c.Height-1),1))return "请选择地图内至多10尺×10尺的地点。";
            for(int x=0;x<c.Width;x++)for(int y=0;y<c.Height;y++){
                var cell=c.Cell+new Vector2Int(x,y);
                if(map.DistanceToCell(true,cell)<=5&&!WallBetween(map.Player,map.PlayerSpaces,cell,1))return "";
            }
            return "必须能触碰区域。";
        }
        return "";
    }
    void CastWard(WardChoice c,bool mask,int slot=0)
    {
        if(WardError(c,mask)!="")return;
        if(c.Mode==2){
            shieldedPlaces.RemoveAll(p=>p.Until<=worldRounds);
            shieldedPlaces.Add(new WardedPlace{Slot=System.Math.Max(3,slot),Choice=c,Scene=map.Scene,Until=worldRounds+4800});
            history.Insert(0,"回避侦测保护地点8小时，区域内生物不自动受保护。");return;
        }
        var s=Signature(c.Mode==0?c.Actor:c.Item,c.Mode==1,true);
        string name=c.Mode==0?TransitActorName(c.Actor):equipmentObjects.Find(c.Item).Name;
        if(mask){
            s.AuraSlot=System.Math.Max(2,slot);s.Cast(worldRounds,c.Appearance);
            history.Insert(0,name+" · 涅斯图魔法灵光 · "+(c.Mode==0?CreatureProfile.TypeNames[c.Appearance]:AuraSchools[c.Appearance])
                +(s.Permanent?" · 持续至解除":" · 持续24小时，连续第"+s.Streak+"天"));
        }else{
            s.ProtectionSlot=System.Math.Max(3,slot);s.ProtectedUntil=worldRounds+4800;
            history.Insert(0,name+"获得回避侦测保护，持续8小时。");
        }
    }
    void DrawSurveyPoint(string text)
    {
        GUILayout.Label(text+"（列、行）",small);
        GUILayout.BeginHorizontal();visionColumn=IntegerField(visionColumn,false);visionRow=IntegerField(visionRow,false);GUILayout.EndHorizontal();
    }
    void DrawWard(bool mask)
    {
        int mode=GUILayout.SelectionGrid(mask&&wardDraft.Mode==2?0:wardDraft.Mode,mask?new[]{"生物","物件"}:new[]{"生物","物件","地点"},3,button);
        if(mode!=wardDraft.Mode){wardDraft.Mode=mode;wardDraft.Willing=false;wardDraft.Appearance=1;}
        if(mode==0){
            foreach(int id in BreathActors())if(LaughterAlive(id)&&HealingHandsCanTouch(0,id)&&
                GUILayout.Button((wardDraft.Actor==id?"✓ ":"")+TransitActorName(id),button)&&id!=wardDraft.Actor){
                    wardDraft.Actor=id;wardDraft.Willing=false;
                }
            wardDraft.Willing=GUILayout.Toggle(wardDraft.Willing,"确认目标自愿",label);
            if(mask)wardDraft.Appearance=GUILayout.SelectionGrid(wardDraft.Appearance,CreatureProfile.TypeNames,3,button);
        }else if(mode==1){
            SyncEquipmentObjects();
            foreach(var item in equipmentObjects.Objects)
                if(EquipmentObjectPose(item,out var pose)&&EquipmentInTouch(pose)&&(!mask||!pose.Carrier.HasValue)
                    &&GUILayout.Button((wardDraft.Item==item.Id?"✓ ":"")+item.Name+" · "+pose.Location,button))wardDraft.Item=item.Id;
            if(mask)wardDraft.Appearance=GUILayout.SelectionGrid(wardDraft.Appearance,AuraSchools,3,button);
        }else{
            DrawSurveyPoint("区域起点");
            if(!VisionPoint(out wardDraft.Cell))wardDraft.Cell=new Vector2Int(-1,-1);
            wardDraft.Width=1+GUILayout.SelectionGrid(wardDraft.Width-1,new[]{"宽5尺","宽10尺"},2,button);
            wardDraft.Height=1+GUILayout.SelectionGrid(wardDraft.Height-1,new[]{"长5尺","长10尺"},2,button);
        }
    }
    string DivinationTargetError(string name,bool player)
    {
        int id=player?0:-1;
        switch(name){
            case "Foresight":id=foresightTarget;break;
            case "Beast Sense":id=sharedBeast;break;
            case "Augury":case "Commune":case "Commune with Nature":case "Contact Other Plane":
            case "Detect Evil and Good":case "Detect Magic":case "Detect Poison and Disease":case "Detect Thoughts":
            case "Divination":case "Find the Path":case "Legend Lore":case "Locate Animals or Plants":
            case "Locate Creature":case "Locate Object":case "See Invisibility":case "Speak with Animals":
            case "True Strike":return ScreenOnActor(SiteWard.Screen.Divination,0)?"私人密室阻止以自身为目标的预言法术。":"";
            case "Hunter's Mark":case "Mind Spike":case "True Seeing":case "Guidance":break;
            default:return "";
        }
        return Nondetected(id)?"目标受到保护，无法成为预言法术的目标。":"";
    }
}
