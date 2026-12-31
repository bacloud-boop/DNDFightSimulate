using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    void DrawFloorPlan(bool preparing)
    {
        var board=GUILayoutUtility.GetRect(350,350,GUILayout.ExpandWidth(false));
        var f=fortDraft;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var p=new Vector2Int(x,y);
            bool water=map.IsWater(p),selected=f.Cells.ContainsKey(p);
            var old=GUI.backgroundColor;
            GUI.backgroundColor=water?Color.cyan:!preparing&&selected?Color.green:Color.gray;
            string marker=water?"水":floorNames[(int)FloorAt(p)].Substring(0,1);
            if(!preparing&&f.Secret.Contains(p))marker="隐";
            if(!preparing&&f.Points.Contains(p))marker=(f.Points.IndexOf(p)+1).ToString();
            if(GUI.Button(CellRect(board,p),new GUIContent(marker,GridName(p)))&&!water){
                if(preparing)ThisFloor[p]=paintFloor;
                else if(fortBrush==0){
                    if(selected){f.Cells.Remove(p);f.Points.Remove(p);f.Secret.Remove(p);}
                    else if(f.Cells.Count<100)f.Cells[p]=FloorAt(p);
                }else if(selected&&fortBrush==1&&FloorAt(p)==FloorMark.Door){
                    if(!f.Secret.Remove(p)&&f.Secret.Count<10)f.Secret.Add(p);
                }else if(selected&&fortBrush==2&&!f.Points.Remove(p)&&f.Points.Count<4)f.Points.Add(p);
            }
            GUI.backgroundColor=old;
        }
    }
    void DrawFloorSetup()
    {
        floorEditor=GUILayout.Toggle(floorEditor,"铜墙铁壁 · 平面场地标记",label);
        if(!floorEditor||combat.BattleStarted)return;
        paintFloor=(FloorMark)GUILayout.SelectionGrid((int)paintFloor,floorNames,3,button);
        DrawFloorPlan(true);
        if(GUILayout.Button("清空本图标记",button))ThisFloor.Clear();
    }
    void DrawFort()
    {
        var f=fortDraft;
        GUILayout.Label("选择连续陆地 · "+f.Cells.Count*25+" / 2500平方尺",small);
        if(GUILayout.Button("从左上角选择10×10格",button)){
            f.Cells.Clear();f.Points.Clear();f.Secret.Clear();
            for(int x=0;x<10;x++)for(int y=0;y<10;y++){
                var p=new Vector2Int(x,y);if(!map.IsWater(p))f.Cells[p]=FloorAt(p);
            }
        }
        if(GUILayout.Button("清空选区",button)){f.Cells.Clear();f.Secret.Clear();f.Points.Clear();}
        fortBrush=GUILayout.SelectionGrid(fortBrush,new[]{"区域","伪装门","法术落点"},3,button);
        var mode=(FortMagic)GUILayout.SelectionGrid((int)f.Magic,fortMagicNames,3,button);
        if(mode!=f.Magic){f.Points.Clear();f.Magic=mode;}
        DrawFloorPlan(false);
        if(mode==FortMagic.Wind)f.Direction=GUILayout.SelectionGrid(f.Direction,new[]{"右","左","下","上"},4,button);
        if(mode==FortMagic.Mouth||mode==FortMagic.Order){
            GUILayout.Label(mode==FortMagic.Order?"进入落点时收到的暗示":"进入任一落点时播放的留言",small);
            f.Text=GUILayout.TextField(f.Text,fieldStyle);
            if(mode==FortMagic.Order)f.Safe=GUILayout.Toggle(f.Safe,"已确认暗示可行且无明显伤害",label);
        }
        if(mode==FortMagic.Lights)GUILayout.Label("光点每轮依次轮换至下一处走廊，循环往复。",small);
        GUILayout.Label("口令（可留空） · 交叉口的误判只改变认知，不强制转向。",small);
        f.Password=GUILayout.TextField(f.Password,fieldStyle);
        foreach(int id in BreathActors()){
            if(GUILayout.Toggle(HasPassword(f.Guests,id),TransitActorName(id)+" · 直接豁免",label))f.Guests[id]=FriendsIdentity(id);
            else f.Guests.Remove(id);
            if(f.Password!=""&&!HasPassword(f.Guests,id)){
                if(GUILayout.Toggle(HasPassword(f.Speakers,id),"靠近时自动说口令",label))f.Speakers[id]=FriendsIdentity(id);
                else f.Speakers.Remove(id);
            }
        }
    }
    void DrawFortReport(int actor)
    {
        if(forts.Count==0||map.SceneOf(actor)!=0)return;
        foreach(var f in forts){
            if(worldRounds>=f.Until)continue;
            string parts="";
            for(int i=0;i<4;i++)if(f.Part(i,worldRounds))parts+=" · "+(i==3?fortMagicNames[(int)f.Magic]:fortParts[i]);
            GUILayout.Label("铜墙铁壁 #"+f.Id+parts+(f.Until==long.MaxValue?" · 永久":" · 剩余"+(f.Until-worldRounds)+"轮"),small);
            if(HasPassword(f.Guests,actor)){GUILayout.Label("已获豁免",small);continue;}
            if(f.Password=="")continue;
            fortPass=GUILayout.TextField(fortPass,fieldStyle);
            if(!rolling&&GlobeReady(actor)&&GUILayout.Button("说出口令",button)&&!SayFortPass(f,actor,fortPass.Trim()))
                history.Insert(0,"需要在区域5尺内、能够说话且口令正确。");
        }
    }
    void DrawFortMap(Rect board)
    {
        if(map.Scene!=0)return;
        foreach(var f in forts)if(worldRounds<f.Until){
            foreach(var pair in f.Cells){
                var p=pair.Key;var r=CellRect(board,p);
                Fill(r,new Color(.28f,.73f,.9f,.17f));
                if(f.Web(p,worldRounds))GUI.Label(r,"网",centered);
                if(f.Fog(p,worldRounds)&&!FortExempt(f,0))GUI.Label(r,"雾",centered);
                if(f.Part(1,worldRounds)&&pair.Value==FloorMark.Door)GUI.Label(r,f.Secret.Contains(p)&&!FortExempt(f,0)?"墙":"锁",centered);
            }
            if(f.Part(3,worldRounds))foreach(var p in f.Points){
                if(f.Magic==FortMagic.Cloud&&!f.Vapor(p,worldRounds))continue;
                int index=f.Points.IndexOf(p);
                string marker=f.Magic==FortMagic.Lights?"光"+(1+(index+4-(int)(worldRounds%4))%4):fortMagicNames[(int)f.Magic].Substring(0,1);
                GUI.Label(CellRect(board,p),marker,centered);
            }
        }
    }
}
