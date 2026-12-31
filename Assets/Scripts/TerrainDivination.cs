using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string NatureCommune="Commune with Nature";
    static readonly string[] natureAreas={"户外","天然地下","人工建筑区"};
    static readonly string[] natureFacts={"聚居地位置","跨位面传送门","高挑战等级生物","最常见种类","水域位置"};
    static readonly string[] natureKinds={"植物","矿物","野兽"};
    readonly HashSet<int> selectedNatureFacts=new HashSet<int>();
    readonly List<string> natureFindings=new List<string>();
    int natureSetting,natureKind;
    sealed class NatureQuery
    {
        public int Setting,Kind,Scene;
        public List<int> Facts;
        public int Radius=>Setting==0?4500:300;
    }
    NatureQuery CaptureNature()=>new NatureQuery{Setting=natureSetting,Kind=natureKind,Scene=map.SceneOf(0),
        Facts=new List<int>(selectedNatureFacts)};
    void ResetNatureSurvey()
    {
        natureFindings.Clear();selectedNatureFacts.Clear();natureSetting=natureKind=0;
    }
    string NatureError()
    {
        if(minuteCast?.Name==NatureCommune)return "正在问道自然，请继续或取消。";
        if(!map.OnScene(0)||worldRounds>long.MaxValue-11)return "请检查当前位面和施法时间。";
        if(natureSetting==2)return "自然环境已被人工建筑取代，问道自然无效。";
        return selectedNatureFacts.Count==3?"":"请恰好选择三项信息。";
    }
    void DrawNatureCommune()
    {
        natureSetting=GUILayout.SelectionGrid(natureSetting,natureAreas,3,button);
        GUILayout.Label("选择三项 · 已选"+selectedNatureFacts.Count+"/3。仅查询当前训练场已建模的信息。",small);
        for(int i=0;i<natureFacts.Length;i++){
            bool before=selectedNatureFacts.Contains(i),old=GUI.enabled;
            GUI.enabled=old&&(before||selectedNatureFacts.Count<3);
            bool selected=GUILayout.Toggle(before,natureFacts[i],label);
            GUI.enabled=old;
            if(selected)selectedNatureFacts.Add(i);else selectedNatureFacts.Remove(i);
            if(selected&&i==3)natureKind=GUILayout.SelectionGrid(natureKind,natureKinds,3,button);
        }
    }
    IEnumerable<int> NatureSubjects(NatureQuery query)
    {
        foreach(int id in BreathActors())
            if(!ConcealedFromSensor(id)&&map.SceneBody(id,out var p,out int n)&&
                BattleMap.BodyDistance(map.Player,map.PlayerSpaces,p,n)<=query.Radius)yield return id;
    }
    string HighChallengeLocation(NatureQuery query)
    {
        foreach(int id in NatureSubjects(query)){
            int type=MagicalType(id);
            if(type!=2&&type!=5&&type!=6&&type!=7&&type!=13)continue;
            var beast=CurrentBeastBody(id);
            int cr=beast!=null?(int)(beast.challenge*8):id==-1?ChallengeRatings.Eighths(monsterProfile.ChallengeIndex):
                id==0||id==BattleMap.RescueId?0:FindSummon(id)?.ChallengeEighths??0;
            if(cr>=80&&map.SceneBody(id,out var cell,out _))return CreatureProfile.TypeNames[type]+" · "+GridName(cell);
        }
        return "未感知到符合条件的CR10以上生物。";
    }
    bool NatureCell(NatureQuery query,Vector2Int p)=>!WardAt(p)&&map.DistanceToCell(true,p)<=query.Radius;
    string PrevalentNature(NatureQuery query)
    {
        if(query.Kind==1){
            for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
                var p=new Vector2Int(x,y);
                if(NatureCell(query,p)&&!map.IsWater(p))return "可感知石质地面，未记录具体矿物种类。";
            }
            return "未感知到矿物。";
        }
        int wanted=query.Kind==0?12:1;
        var counts=new Dictionary<string,int>();
        int max=0;
        foreach(int id in NatureSubjects(query)){
            if(MagicalType(id)!=wanted)continue;
            var beast=CurrentBeastBody(id);
            string kind=beast!=null&&wanted==1?BeastAttack.Find(beast.name)?.Chinese??beast.name:
                id>0&&id!=BattleMap.RescueId?TransitActorName(id):CreatureProfile.TypeNames[wanted]+"（未指定种类）";
            counts.TryGetValue(kind,out int n);
            counts[kind]=n+1;max=Math.Max(max,n+1);
        }
        if(max==0)return "未感知到已记录的"+natureKinds[query.Kind]+"。";
        var leaders=new List<string>();
        foreach(var pair in counts)if(pair.Value==max)leaders.Add(pair.Key);
        return string.Join("、",leaders);
    }
    IEnumerable<string> WaterLines(NatureQuery query)
    {
        // Compress contiguous columns on each row, without filling gaps or revealing warded locations.
        for(int y=0;y<map.Size;y++){
            var spans=new List<string>();
            int start=-1;
            for(int x=0;x<=map.Size;x++){
                var p=new Vector2Int(x,y);
                if(x<map.Size&&map.IsWater(p)&&NatureCell(query,p)){
                    if(start<0)start=x;
                }else if(start>=0){
                    spans.Add(start+1==x?x.ToString():(start+1)+"至"+x);
                    start=-1;
                }
            }
            if(spans.Count!=0)yield return "第"+(y+1)+"行 · 第"+string.Join("、",spans)+"列";
        }
    }
    IEnumerator ResolveNature(NatureQuery query)
    {
        if(!map.OnScene(0)||query.Scene!=map.SceneOf(0)||query.Setting==2){
            history.Insert(0,"问道自然中断，已离开原环境。");yield break;
        }
        natureFindings.Clear();
        natureFindings.Add("问道自然 · "+natureAreas[query.Setting]+" · "+query.Radius+"尺内的场内记录");
        foreach(int fact in query.Facts){
            string detail;
            switch(fact){
                case 0:detail="场内未记录聚居地。";break;
                case 1:detail="场内未记录跨位面传送门。";break;
                case 2:detail=HighChallengeLocation(query);break;
                case 3:detail=natureKinds[query.Kind]+" · "+PrevalentNature(query);break;
                default:
                    var lines=new List<string>(WaterLines(query));
                    detail=lines.Count==0?"未感知到水域。":string.Join("／",lines);
                    break;
            }
            natureFindings.Add(natureFacts[fact]+" · "+detail);
        }
        history.Insert(0,string.Join("  ",natureFindings));
        yield break;
    }
    void DrawNatureFindings()
    {
        if(natureFindings.Count==0)return;
        foreach(string line in natureFindings)GUILayout.Label(line,small);
        if(GUILayout.Button("收起问道自然记录",button))natureFindings.Clear();
    }
    bool TrapInSight(Vector2Int p)=>!WardAt(p)&&map.DistanceToCell(true,p)<=120&&
        VisibilityBetween(true,map.Player.x,map.Player.y,map.PlayerSpaces,p.x,p.y,1,remote:false)<2;
    string TrapReport()
    {
        if(!map.OnScene(0)||map.IsContained(true))return "未感知到陷阱。";
        var hazards=new List<string>();
        foreach(var glyph in glyphs)
            if(glyph.Armed&&glyph.Scene==map.Scene&&glyph.Active(worldRounds)&&TrapInSight(glyph.Cell)&&!hazards.Contains(glyph.Danger))
                hazards.Add(glyph.Danger);
        foreach(var area in prohibitions){
            if(!area.Here(map.Scene,worldRounds))continue;
            foreach(var cell in area.Cells)if(TrapInSight(cell)){
                hazards.Add("进入或停留时可能受到"+DamageTypes.Names[area.Damage]+"伤害");break;
            }
        }
        foreach(var field in cordon.Fields){
            if(field.Scene!=map.Scene||!field.Active(worldRounds))continue;
            if(Array.Exists(field.Arrows,a=>!a.Spent&&TrapInSight(new Vector2Int(a.X,a.Y)))){
                hazards.Add("触发射击，可能受到穿刺伤害");break;
            }
        }
        if(spikeGrowth.Active(worldRounds)&&map.Scene==0){
            bool found=false;
            for(int y=0;y<map.Size&&!found;y++)for(int x=0;x<map.Size;x++){
                if(spikeGrowth.Cell(x,y,worldRounds)&&TrapInSight(new Vector2Int(x,y))){found=true;break;}
            }
            if(found)hazards.Add("伪装的尖刺，通行时可能受到穿刺伤害");
        }
        return hazards.Count==0?"未感知到陷阱。":"感知到陷阱 · "+string.Join("、",hazards)+"。";
    }
}
