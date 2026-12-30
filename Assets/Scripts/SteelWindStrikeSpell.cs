using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string SteelName="Steel Wind Strike";
    readonly List<int> steelTargets=new List<int>();
    readonly List<Vector2Int> steelLandings=new List<Vector2Int>();
    Vector2Int? steelLanding;
    bool steelChoosing;
    Vector2 steelScroll;

    bool SteelLegal(int id) => SanctuaryLegal(0,id,30,sight:true)
        && SummonTarget(id,out var p,out int n,out _) && !WallAttackBlocked(0,id,spell:true);
    string SteelError()
    {
        if(map.IsContained(true))return "吞咽内部没有可用的传送落点。";
        if(steelTargets.Count<1||steelTargets.Count>5)return "请选择1至5名目标。";
        foreach(int id in steelTargets)if(!SteelLegal(id))return "请选择30尺内可见且施法路径畅通的生物。";
        return "";
    }
    void DrawSteelChoices()
    {
        steelTargets.RemoveAll(id=>!SteelLegal(id));
        GUILayout.Label("按点击顺序逐一攻击，再次点击可取消。",small);
        foreach(int id in BreathActors())
        {
            if(!SteelLegal(id))continue;
            int index=steelTargets.IndexOf(id);
            if(!GUILayout.Button((index<0?"":(index+1)+" · ")+TransitActorName(id),button))continue;
            if(index>=0)steelTargets.RemoveAt(index);
            else if(steelTargets.Count<5)steelTargets.Add(id);
        }
    }
    void FindSteelLandings(List<(Vector2Int Cell,int Size)> targets)
    {
        steelLandings.Clear();
        int n=map.RiderBodySpaces;
        for(int y=0;y<=map.Size-n;y++)for(int x=0;x<=map.Size-n;x++)
        {
            var p=new Vector2Int(x,y);
            if(BattleMap.Overlap(p,n,map.Player,map.PlayerSpaces)||
                !targets.Exists(t=>BattleMap.BodyDistance(p,n,t.Cell,t.Size)==5))continue;
            if(map.CanTeleportPlayer(p,int.MaxValue)&&VisibilityAt(true,p,n)<2)steelLandings.Add(p);
        }
    }
    void DrawSteelLanding()
    {
        Surface(new Rect(355,115,890,680),paperTexture);
        GUILayout.BeginArea(new Rect(380,145,325,600));
        GUILayout.Label("钢风斩 · 传送",heading);
        GUILayout.Label("选择任一目标5尺内可见的空位。传送不消耗移动力。",small);
        steelScroll=GUILayout.BeginScrollView(steelScroll);
        foreach(var cell in steelLandings)
            if(GUILayout.Button("列 "+(cell.x+1)+"   行 "+(cell.y+1),button))steelLanding=cell;
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        var board=new Rect(735,200,465,465);
        DrawMap(board,false);
        foreach(var cell in steelLandings)Fill(CellRect(board,cell),new Color(.2f,.91f,.83f,.68f));
        var e=Event.current;
        var pointer=BoardPointer();
        if(e.type!=EventType.MouseDown||e.button!=0||!board.Contains(pointer))return;
        foreach(var cell in steelLandings)if(CellRect(board,cell).Contains(pointer))
        {
            steelLanding=cell;
            e.Use();
            break;
        }
    }
    IEnumerator CastSteelWind(List<int> targets,int caster)
    {
        var plan=new SanctuaryPlan(targets,"钢风斩");
        yield return CheckSanctuary(0,plan,(id,i)=>SteelLegal(id)&&(plan.Targets[i]==id||!plan.Targets.Contains(id)));
        if(!plan.Accepted)yield break;
        NoteDuelSpellTargets(plan.Targets);
        var anchors=new List<(Vector2Int Cell,int Size)>();
        outcomeDeferDepth++;
        try
        {
            foreach(int id in ImpactTargets(plan.Targets))
            {
                if(!PlayerCanSustainCast)yield break;
                if(!map.SceneBody(id,out var cell,out int n))continue;
                anchors.Add((cell,n));
                var attack=new SpellAttackResult();
                yield return RollMappedSpellAttack(0,id,caster,"钢风斩 · "+TransitActorName(id),attack,true,sanctuaryChecked:true);
                if(!attack.Hit)continue;
                var diceRolls=new int[attack.Critical?12:6];
                int sum=0;
                for(int i=0;i<diceRolls.Length;i++)sum+=diceRolls[i]=Random.Range(1,11);
                yield return PresentRoll(10,diceRolls,"钢风斩 · "+diceRolls.Length+"d10 力场 = "+sum);
                var raw=new long[13];
                raw[6]=sum;
                yield return AddMoonlightDamage(attack.Critical,raw);
                yield return AddMinorDamage(id,attack.Critical,raw);
                if(id==0||id==-1)
                {
                    var bonus=new ExtraMarkDamage();
                    yield return RollMarkDamage(id==0,attack.Critical,bonus);
                    if(bonus.Raw>0)raw[mark.DamageType]+=bonus.Raw;
                }
                var reduced=new RayDamage();
                yield return ReduceRayPacket(true,raw,true,"钢风斩",reduced);
                var counter=id==0?CaptureHitRetaliation(0,true):null;
                int amount=ApplyMappedDamagePacket(id,0,reduced.Raw,attack.Critical);
                history.Insert(0,"钢风斩 · "+TransitActorName(id)+"受到 "+amount+" 点伤害。");
                if(counter!=null)
                {
                    yield return ResolveHitRetaliation(0,counter);
                    yield return MaintainConcentration(amount);
                    yield return MaintainRetaliationConcentration(counter);
                }
                RefreshBestialSpirit();
                RefreshUndeadFollowers();
            }
            if(!PlayerCanSustainCast)yield break;
            FindSteelLandings(anchors);
            if(steelLandings.Count==0){history.Insert(0,"钢风斩 · 没有可见的合法空位，留在原地。");yield break;}
            steelLanding=null;
            steelChoosing=true;
            steelScroll=Vector2.zero;
            while(!steelLanding.HasValue&&steelChoosing)yield return null;
            steelChoosing=false;
            if(!steelLanding.HasValue)yield break;
            var failed=new HashSet<int>();
            var landing=steelLanding.Value;
            yield return CageEscape(0,landing,map.RiderBodySpaces,failed);
            if(failed.Count==0&&map.TeleportPlayer(landing,int.MaxValue))
            {
                history.Insert(0,"钢风斩 · 传送到列 "+(landing.x+1)+" 行 "+(landing.y+1)+"。");
                if(PendingTerrainCount>0)yield return DrainGreaseEntries();
            }
        }
        finally
        {
            steelChoosing=false;
            steelLandings.Clear();
            outcomeDeferDepth--;
            CheckBattleOutcome();
        }
    }
}
