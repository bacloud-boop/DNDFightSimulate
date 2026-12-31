using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class TrainingGame
{
    const string WeatherName="Control Weather";
    static readonly string[] RainSteps={"晴","薄云","多云或有雾","雨、雹或雪","暴雨、冰雹或暴雪"};
    static readonly string[] HeatSteps={"酷热","炎热","温暖","凉爽","寒冷","极寒"};
    static readonly string[] WindSteps={"无风","和风","强风","大风","暴风"};
    static readonly string[] WindDirections={"向东","东南","向南","西南","向西","西北","向北","东北"};
    struct Weather
    {
        public int Rain,Heat,Wind,Direction;
        public string Label=>RainSteps[Rain]+" · "+HeatSteps[Heat]+" · "+WindSteps[Wind]+(Wind>0?" "+WindDirections[Direction]:"");
        public bool Same(Weather b)=>Rain==b.Rain&&Heat==b.Heat&&Wind==b.Wind&&Direction==b.Direction;
        public Weather StepTo(Weather b)=>new Weather{Rain=Rain+Math.Sign(b.Rain-Rain),Heat=Heat+Math.Sign(b.Heat-Heat),
            Wind=Wind+Math.Sign(b.Wind-Wind),Direction=b.Direction};
    }
    Weather initialWeather=new Weather{Heat=2},weather=new Weather{Heat=2},forecast;
    bool outdoors=true,weatherControlled;
    long changeWeatherAt=-1;
    int rainShift=1,heatShift=1,windShift=1,windDirection;
    readonly Queue<int> weatherRolls=new Queue<int>();
    bool WeatherExposure(int id)=>outdoors&&map.SceneOf(id)==0&&!ActorDiving(id)&&!InsideActor(map,id).HasValue&&!InOrb(id);
    bool outdoorStorm=>outdoors&&map.SceneOf(0)==0&&(weather.Rain==4||weather.Wind==4);
    bool WindPenalty(int id)=>weather.Wind>=2&&WeatherExposure(id);
    bool HeavyRain(int id)=>weather.Rain==4&&WeatherExposure(id);
    bool ControlOutdoors=>outdoors&&map.SceneOf(0)==0&&!map.IsContained(true);
    void ResetWeather()
    {
        weather=initialWeather;changeWeatherAt=-1;weatherControlled=false;weatherRolls.Clear();ResetShifts();
    }
    void ResetShifts(){rainShift=heatShift=windShift=1;windDirection=weather.Direction;}
    void DrawWeatherConfiguration()
    {
        bool old=GUI.enabled;GUI.enabled=old&&!combat.BattleStarted;
        DrawStartingClock();DrawBinSetup();DrawCraftSetup();DrawSoilSetup();DrawFloorSetup();
        outdoors=GUILayout.SelectionGrid(outdoors?0:1,new[]{"室外","室内"},2,button)==0;
        if(outdoors){
            GUILayout.Label("初始天气 · "+initialWeather.Label,small);
            initialWeather.Rain=GUILayout.SelectionGrid(initialWeather.Rain,RainSteps,2,button);
            initialWeather.Heat=GUILayout.SelectionGrid(initialWeather.Heat,HeatSteps,3,button);
            initialWeather.Wind=GUILayout.SelectionGrid(initialWeather.Wind,WindSteps,3,button);
            if(initialWeather.Wind>0)initialWeather.Direction=GUILayout.SelectionGrid(initialWeather.Direction,WindDirections,4,button);
            GUILayout.Label("最高档降水或风势强化召雷术。强风及以上会驱散云雾，远程武器攻击具有劣势。",small);
        }
        if(!combat.BattleStarted&&!initialWeather.Same(weather))ResetWeather();
        GUI.enabled=old;
    }
    Weather WeatherChoice()=>new Weather{Rain=weather.Rain+rainShift-1,Heat=weather.Heat+heatShift-1,
        Wind=weather.Wind+windShift-1,Direction=windShift==1?weather.Direction:windDirection};
    string WeatherError(Weather next)
    {
        if(!ControlOutdoors)return "只能在室外训练场施放。";
        if(worldRounds>long.MaxValue-8000)return "世界时间超出范围。";
        if(next.Direction<0||next.Direction>=WindDirections.Length||next.Rain<0||next.Rain>=RainSteps.Length||next.Heat<0||next.Heat>=HeatSteps.Length||
            next.Wind<0||next.Wind>=WindSteps.Length||!weather.StepTo(next).Same(next))
            return "每项最多调整一级，不能超过天气表的上下限。";
        return next.Same(weather)?"请选择要改变的天气。":"";
    }
    void DrawWeatherChoice()
    {
        GUILayout.Label("天气 · "+weather.Label+"。每项最多调整一级，1d4×10分钟后同时生效。",small);
        rainShift=GUILayout.SelectionGrid(rainShift,new[]{"减少降水","不变","增加降水"},3,button);
        heatShift=GUILayout.SelectionGrid(heatShift,new[]{"升温","不变","降温"},3,button);
        windShift=GUILayout.SelectionGrid(windShift,new[]{"减弱风势","不变","增强风势"},3,button);
        if(windShift!=1)windDirection=GUILayout.SelectionGrid(windDirection,WindDirections,4,button);
        var next=WeatherChoice();if(WeatherError(next)=="")GUILayout.Label("变为 "+next.Label,small);
    }
    void DrawWeatherControls()
    {
        if(!weatherControlled&&changeWeatherAt<0)return;
        GUILayout.Label("当前天气 · "+weather.Label,heading);
        if(changeWeatherAt>=0){
            GUILayout.Label((weatherControlled?"天气改变":"天气恢复")+" · "+Math.Max(0,changeWeatherAt-worldRounds)*6+"秒后 "+forecast.Label,small);
        }else if(weatherControlled){
            DrawWeatherChoice();var next=WeatherChoice();string reason=WeatherError(next);
            if(reason!="")GUILayout.Label(reason,small);
            else if(PlayerTurnAllowed&&!rolling&&combat.PlayerHp>0&&GUILayout.Button("调整天气",button))StartCoroutine(ChangeWeather(next,false));
        }
    }
    void ScheduleWeather(Weather next,long start)
    {
        int roll=Random.Range(1,5);forecast=next;
        changeWeatherAt=start>long.MaxValue-roll*100?long.MaxValue:start+roll*100;
        weatherRolls.Enqueue(roll);
        history.Insert(0,(weatherControlled?"天气变化":"天气恢复")+" · "+roll*10+"分钟后变为"+next.Label+"。");
    }
    void EndWeather()
    {
        if(!weatherControlled)return;
        weatherControlled=false;changeWeatherAt=-1;
        if(!weather.Same(initialWeather))ScheduleWeather(weather.StepTo(initialWeather),Math.Min(worldRounds,concentrationExpiresWorld));
    }
    IEnumerator ChangeWeather(Weather next,bool first)
    {
        if(!first&&(!weatherControlled||changeWeatherAt>=0))yield break;
        string error=WeatherError(next);if(error!=""){history.Insert(0,error);yield break;}
        if(first){
            weatherControlled=true;concentrationSpell="操控天气";
            concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=worldRounds+4800;
        }
        ScheduleWeather(next,worldRounds);ResetShifts();
        yield return AdvanceWeather();
    }
    IEnumerator AdvanceWeather()
    {
        if(weatherControlled&&(worldRounds>=concentrationExpiresWorld||!ControlOutdoors))
            EndConcentration(ControlOutdoors?"操控天气到期":"离开户外");
        while(changeWeatherAt>=0&&worldRounds>=changeWeatherAt){
            long at=changeWeatherAt;changeWeatherAt=-1;weather=forecast;ResetShifts();
            history.Insert(0,"天气变为"+weather.Label+"。");
            DisperseWeatherClouds();
            if(!weatherControlled&&!weather.Same(initialWeather))ScheduleWeather(weather.StepTo(initialWeather),at);
        }
        if(weatherRolls.Count==0)yield break;
        bool busy=rolling;rolling=true;
        try{
            while(weatherRolls.Count>0){
                int roll=weatherRolls.Dequeue();dice="天气变化耗时";
                yield return PresentRoll(4,new[]{roll},roll+"×10分钟");
            }
        }finally{rolling=busy;}
    }
    bool DisperseWeatherClouds()
    {
        if(!outdoors||weather.Wind<2)return false;
        bool gone=vision.Zones.RemoveAll(z=>z.Fog&&z.End>worldRounds)>0;
        if(stinkingCloud.Scene==0&&stinkingCloud.Active(worldRounds)){gone=true;EndStinkingCloud();}
        if(CloudActive&&surfaceHazard.Scene==0){gone=true;EndSurfaceHazard();}
        if(!gone)return false;
        history.Insert(0,"室外强风将云雾吹散。");
        if(concentrationSpell=="云雾术"||concentrationSpell=="臭云术"||concentrationSpell=="死云术"||concentrationSpell=="焚云术")
            EndConcentration("强风吹散云雾");
        return true;
    }
}
