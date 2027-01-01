using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string TrueFormName="True Polymorph",ShapeName="Shapechange";
    const string TrueTitle="完全变形术",ShapeTitle="形体变化";
    const string BodySource="https://www.dndbeyond.com/sources/dnd/br-2024/creature-stat-blocks";
    static BeastRecord GreaterBody(string name,string size,float cr,int armor,int hp,int speed,int dark,int[] abilities)
    {
        var stats=new BeastRecord{name=name,size=size,challenge=cr,challengeLabel=cr==.125f?"1/8":cr.ToString(),
            armor=armor,hp=hp,walk=speed,darkvision=dark,abilities=abilities,source=BodySource,
            actionNames=new[]{BeastAttack.Find(name).AttackName},saves=new int[6],skillModifiers=new int[18]};
        for(int i=0;i<6;i++)stats.saves[i]=AcidSplash.Modifier(abilities[i]);
        for(int i=0;i<18;i++)stats.skillModifiers[i]=-999;
        if(name=="Guard")stats.skillModifiers[12]=2;
        return stats;
    }
    static readonly Dictionary<string,BeastRecord> greaterBodies=new Dictionary<string,BeastRecord>{
        {"Guard",GreaterBody("Guard","Medium",.125f,16,11,30,0,new[]{13,12,12,11,10,10})},
        {"Bandit",GreaterBody("Bandit","Medium",.125f,12,11,30,0,new[]{11,12,12,10,10,10})},
        {"Ogre",GreaterBody("Ogre","Large",2,11,68,40,60,new[]{19,8,16,7,5,7})}
    };
    static int GreaterBodyType(string name)=>name=="Ogre"?8:greaterBodies.ContainsKey(name)?9:1;
    static IEnumerable<BeastAttack> HigherFormChoices(){
        foreach(var a in BeastAttack.GreaterForms)yield return a;
        foreach(var a in BeastAttack.Supported)yield return a;
    }
    readonly HashSet<string> preparedBodies=new HashSet<string>();
    readonly HashSet<string> seenBodies=new HashSet<string>();
    bool GreaterKnown(string name)=>preparedBodies.Contains(name)||seenBodies.Contains(name)||observations.Exists(t=>!t.Item&&t.Form==name);
    void ObserveGreaterBody(int id)
    {
        if(id==0||!map.OnScene(id)||!map.SameScene(0,id)||!LocationKnown(0,id)||HidingRawVisibility(0,id)>=2)return;
        var form=CurrentBeastBody(id);
        if(form!=null)seenBodies.Add(form.name);
        else if(id==-1)foreach(var a in HigherFormChoices())
            if((monsterProfile.KindTag==a.Form||monsterProfile.KindTag==a.Chinese)&&monsterProfile.TypeIndex==GreaterBodyType(a.Form))seenBodies.Add(a.Form);
    }
    void ResetGreaterForms()
    {
        ResetExchanges();polymorph.Clear();polymorphTemporaryHp=null;seenBodies.Clear();greaterDraft=new GreaterChoice();
    }
    sealed class GreaterChoice
    {
        public string Name="Guard";
        public ExchangeKind Kind;
        public Exchange Exchange;
        public bool Player=true,Willing,Retain,Drop,Again;
        public Vector2Int? Cell;
        public GreaterChoice Copy()=> (GreaterChoice)MemberwiseClone();
    }
    GreaterChoice greaterDraft=new GreaterChoice();
    Vector2 reshapeScroll;
    GreaterChoice PickGreater(bool retain,bool again=false)
    {
        var p=greaterDraft.Copy();p.Retain=retain;p.Again=again;
        if(retain)p.Player=true;
        CaptureExchange(p);
        return p;
    }
    int RestoreSpaces(GreaterChoice p)=>p.Again?polymorph.OriginalSpaces:p.Player?map.RiderBodySpaces:map.MonsterSpaces;
    string GreaterError(GreaterChoice p)
    {
        if(worldRounds>long.MaxValue-600)return "世界时间超出范围。";
        if(p.Exchange!=null)return ExchangeError(p);
        if(p.Again?(!Shapechanging||concentrationSpell!=ShapeTitle||polymorph.Expires<=worldRounds):polymorph.Active)
            return "已有变形术生效，或更换形态的时限已过。";
        int actor=p.Player?0:-1;
        if(!BanishLiving(actor)||!map.OnScene(actor)||!p.Retain&&!PrisonReach(actor))return "目标须存活，完全变形术要求30尺内可见且路径畅通。";
        if(map.HasContainedCreature||Confined(actor))return "请先解除吞咽或禁锢。";
        var f=FindBeast(p.Name);
        if(f==null||f.fly>0||BeastAttack.Find(p.Name)==null)return "请选择已开放的非飞行形态。";
        if(CurrentBeastBody(actor)?.name==p.Name)return "请选择不同形态。";
        if(p.Retain&&!GreaterKnown(f.name))return "尚未见过该形态，可在首次操作前补录。";
        int limit=p.Player?classes.TotalLevel*8:ChallengeRatings.Eighths(monsterProfile.ChallengeIndex);
        if(f.challenge*8>limit)return "形态CR超过目标等级或挑战等级。";
        if(!CanKeepCorpseInForm(p.Player,f))return "此形态负重不足，请先放下搬运对象。";
        if(!p.Cell.HasValue||!map.CanTransformAt(p.Player,BeastSpaces(f),p.Cell.Value,RestoreSpaces(p)))return "请选择能容纳新形态并保留复原空间的落位。";
        return "";
    }
    void DrawGreaterForms(bool retain,bool again)
    {
        var d=greaterDraft;
        if(!retain){
            DrawExchangeTarget();
            if(d.Kind==ExchangeKind.ToItem)return;
        }else{
            GUILayout.Label("仅限见过的形态。首次行动前可勾选补录。",small);
            d.Drop=GUILayout.Toggle(d.Drop,"让装备落地（无法适配的物品总会落地）",label);
        }
        foreach(var a in HigherFormChoices()){
            var f=FindBeast(a.Form);if(f==null||f.fly>0)continue;
            if(retain&&!combat.BattleStarted){
                bool mark=GUILayout.Toggle(preparedBodies.Contains(f.name),"已见 · "+a.Chinese,label);
                if(mark)preparedBodies.Add(f.name);else preparedBodies.Remove(f.name);
            }
            if(retain&&!GreaterKnown(f.name))continue;
            if(GUILayout.Button((d.Name==f.name?"✓ ":"")+a.Chinese+"  CR "+f.challengeLabel+" · AC "+f.armor+" · 临时HP "+f.hp,button)){
                d.Name=f.name;d.Cell=null;
            }
        }
        var p=PickGreater(retain,again);var choice=FindBeast(p.Name);
        if(choice==null||retain&&!GreaterKnown(p.Name))return;
        DrawBeastWeight(choice);
        var origin=p.Player?map.Player:map.Monster;
        int n=BeastSpaces(choice),m=p.Player?map.RiderBodySpaces:map.MonsterSpaces;
        if(p.Kind==ExchangeKind.FromItem){if(!ExchangeAnchor(p,out origin))return;m=1;}
        GUILayout.Label("选择"+n+"×"+n+"占地的左上格",small);
        for(int y=1-n;y<m;y++)for(int x=1-n;x<m;x++){
            var cell=origin+new Vector2Int(x,y);
            if((p.Kind==ExchangeKind.FromItem?map.CanAddSummon(MakeExchangeUnit(choice),cell):map.CanTransformAt(p.Player,n,cell,RestoreSpaces(p)))&&GUILayout.Button((cell==d.Cell?"✓ ":"")+(cell.x+1)+"列 "+(cell.y+1)+"行",button))d.Cell=cell;
        }
    }
    void DrawReshape()
    {
        if(!Shapechanging){panel="";return;}
        Surface(new Rect(350,110,480,745),paperTexture);
        if(Btn(new Rect(720,125,90,46),"返回")){panel="spells";return;}
        GUILayout.BeginArea(new Rect(375,185,430,635));
        reshapeScroll=GUILayout.BeginScrollView(reshapeScroll);
        GUILayout.Label("更换形态 · 剩余 "+(polymorph.Expires-worldRounds)+" 轮",heading);
        DrawGreaterForms(true,true);var p=PickGreater(true,true);string error=GreaterError(p);
        if(error!="")GUILayout.Label(error,small);
        else if(GUILayout.Button("更换形态 · 魔法动作",button)&&!rolling&&!summonTurns.Active&&PlayerTurnAllowed&&
                (combat.Aftermath?combat.TryUseAftermathMagicAction():combat.TryUseMagicAction())){
            panel="";StartCoroutine(Reshape(p));
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    IEnumerator Reshape(GreaterChoice p){
        rolling=true;
        try{yield return ApplyGreater(p,0);}finally{rolling=false;}
    }
    void FitGreaterGear(GreaterChoice p,Vector2Int from,int oldSize)
    {
        bool hands=greaterBodies.ContainsKey(p.Name)||p.Name=="Baboon";
        bool armor=greaterBodies.ContainsKey(p.Name);
        SyncEquipmentObjects();
        if(p.Drop||!hands){
            carriedWeapons.BeginBattle();
            foreach(var w in carriedWeapons.Items)
                if(w.Location==WeaponLocation.Carried)carriedWeapons.Drop(w.Key,from.x,from.y,oldSize,WeaponFallsInWater(from,oldSize));
            weaponGrip.DropHeld();SyncWeaponInventory();
        }
        foreach(var item in equipmentObjects.Objects){
            if(item.Owner!=0||item.Place!=EquipmentObjectPlace.Equipped)continue;
            if(item.Kind==EquipmentObjectKind.Shield&&(p.Drop||!hands)||item.Kind==EquipmentObjectKind.Armor&&(p.Drop||!armor))
                DropArmorItem(item,from);
        }
    }
    IEnumerator ApplyGreater(GreaterChoice p,int caster)
    {
        string error=GreaterError(p);if(error!=""){history.Insert(0,error);yield break;}
        if(p.Exchange!=null){yield return ApplyExchange(p,caster);yield break;}
        int actor=p.Player?0:-1;
        if(ExcludedTarget(actor))yield break;
        if(!p.Retain&&!p.Willing){
            var failed=new HashSet<int>();
            yield return RollMappedAbilitySave(actor,0,RouteSaveDc(caster),failed,TrueTitle,3);
            if(!failed.Contains(actor)||GreaterError(p)!="")yield break;
        }
        int original=RestoreSpaces(p),oldSize=map.RiderBodySpaces;
        var old=map.Player;var f=FindBeast(p.Name);
        long expires=p.Again?polymorph.Expires:worldRounds+600;
        if(!map.TransformAt(p.Player,BeastSpaces(f),p.Cell.Value,original))yield break;
        var stats=(int[])f.abilities.Clone();var saves=(int[])f.saves.Clone();
        if(p.Retain){
            for(int a=3;a<6;a++){
                int kept=attributes[a];
                saves[a]+=AcidSplash.Modifier(kept)-AcidSplash.Modifier(stats[a]);stats[a]=kept;
            }
            FitGreaterGear(p,old,oldSize);
        }
        var proficiency=(int[])f.skillModifiers.Clone();
        if(p.Retain&&proficiency[12]>-999)proficiency[12]+=AcidSplash.Modifier(stats[3])-AcidSplash.Modifier(f.abilities[3]);
        polymorph.Begin(p.Player,f.name,worldRounds,f.armor,f.walk,f.darkvision,f.blindsight,BeastSpaces(f),stats,saves,proficiency);
        polymorph.ConfigureGreater(p.Retain,original,expires);
        concentrationSpell=p.Retain?ShapeTitle:TrueTitle;
        concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=expires;
        if(p.Player){RefreshFlameBlade();RefreshShillelagh();combat.SetPlayerArmorOverride(f.armor);}
        else combat.MonsterFormArmor=f.armor;
        fighter.CancelAttackAction();actionWeapon=null;
        if(!p.Again)polymorphTemporaryHp=null;
        yield return OfferActorTemporaryHp(actor,f.hp,concentrationSpell,take=>{if(take)polymorphTemporaryHp=CaptureTemporaryHp(actor);});
        SyncTimedBuffs();
        history.Insert(0,concentrationSpell+" · "+TransitActorName(actor)+"变为"+BeastAttack.Find(f.name).Chinese+"，剩余 "+(expires-worldRounds)+" 轮。");
        RefreshPolymorph();
    }
    void SettleGreaterDuration()
    {
        TickExchanges();
        if(!polymorph.TrueForm||polymorph.Permanent||concentrationSpell!=TrueTitle||worldRounds<polymorph.Expires)return;
        bool alive=polymorph.TargetPlayer?!combat.PlayerDead&&combat.PlayerTemporaryHp>0:combat.Hp>0&&combat.MonsterTemporaryHp>0;
        if(!alive||combat.PlayerDead||combat.PlayerHp==0||combat.ConditionIncapacitated(true))return;
        if(!polymorph.CompleteHour(worldRounds))return;
        concentrationSpell="";concentrationExpiresWorld=-1;dispelFocus=null;
        history.Insert(0,"完全变形术 · 专注已满一小时，形态持续至解除、死亡或临时生命耗尽。");
    }
}
