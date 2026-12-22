using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class TrainingGame
{
    const string ScriptName="Illusory Script";
    sealed class Letter
    {
        public string Original,Decoy,Language,Hand;
        public long Until;
        public readonly Dictionary<int,object> Readers=new Dictionary<int,object>();
    }
    readonly List<Letter> letters=new List<Letter>();
    readonly HashSet<int> designatedReaders=new HashSet<int>();
    string scriptBody="",scriptDecoy="",scriptLanguage="",scriptHand="";
    bool substituteText,knownScriptLanguage;
    int letterIndex,letterViewer;

    void ResetLetters()
    {
        letters.Clear();designatedReaders.Clear();letterIndex=letterViewer=0;
        scriptBody=scriptDecoy=scriptLanguage=scriptHand="";
        substituteText=knownScriptLanguage=false;
    }
    string LetterError()
    {
        if(minuteCast?.Name==ScriptName)return "手稿书写中。";
        if(worldRounds>long.MaxValue-144010)return "世界时间超出范围。";
        if(string.IsNullOrWhiteSpace(scriptBody))return "请填写原文。";
        if(substituteText&&(string.IsNullOrWhiteSpace(scriptDecoy)||string.IsNullOrWhiteSpace(scriptLanguage)||
            !knownScriptLanguage))return "请填写伪文、语言并确认掌握该语言。";
        return "";
    }
    Letter CaptureLetter()
    {
        var letter=new Letter{Original=scriptBody.Trim(),Decoy=substituteText?scriptDecoy.Trim():"",
            Language=scriptLanguage.Trim(),Hand=scriptHand.Trim()};
        foreach(int reader in Correspondents())if(reader!=0&&designatedReaders.Contains(reader))
            letter.Readers[reader]=FriendsIdentity(reader);
        return letter;
    }
    void DrawLetter()
    {
        GUILayout.Label("书写随身手稿 · 原文",small);
        scriptBody=GUILayout.TextField(scriptBody,fieldStyle);
        GUILayout.Label("除自己以外，指定可见原文的读者",small);
        foreach(int id in Correspondents()){
            if(id==0)continue;
            if(GUILayout.Toggle(designatedReaders.Contains(id),TransitActorName(id),label))designatedReaders.Add(id);
            else designatedReaders.Remove(id);
        }
        substituteText=GUILayout.Toggle(substituteText,"其他读者看见伪文（默认无法辨认）",label);
        if(!substituteText)return;
        GUILayout.Label("伪文内容",small);scriptDecoy=GUILayout.TextField(scriptDecoy,fieldStyle);
        GUILayout.Label("语言",small);
        var language=GUILayout.TextField(scriptLanguage,fieldStyle);
        if(language!=scriptLanguage){scriptLanguage=language;knownScriptLanguage=false;}
        knownScriptLanguage=GUILayout.Toggle(knownScriptLanguage,"施法者掌握上述语言",label);
        GUILayout.Label("伪装的笔迹（可留空）",small);scriptHand=GUILayout.TextField(scriptHand,fieldStyle);
    }
    IEnumerator WriteLetter(Letter letter)
    {
        letter.Until=worldRounds+144000;
        letters.Add(letter);letterIndex=letters.Count-1;letterViewer=0;
        history.Insert(0,"迷幻手稿已写成，持续10天。");
        yield break;
    }
    bool CanReadLetter(int viewer)
    {
        if(!HidingObserverAwake(viewer)||ActorOtherBlinded(viewer)||!HealingHandsCanTouch(0,viewer)||
            !map.SameScene(0,viewer)||WallAttackBlocked(0,viewer,spell:true))return false;
        if(viewer==0)return VisibilityAt(true,map.Player,map.PlayerSpaces)<2;
        return HidingRawVisibility(viewer,0)<2;
    }
    string ReadLetter(Letter letter,int viewer)
    {
        if(!letters.Contains(letter)||!CanReadLetter(viewer))return "目前无法看清手稿。";
        if(viewer==0||worldRounds>=letter.Until||viewer==-1&&senses.TrueSight(false,worldRounds)||
            letter.Readers.TryGetValue(viewer,out object person)&&ReferenceEquals(person,FriendsIdentity(viewer)))return letter.Original;
        if(letter.Decoy=="")return "陌生的魔法文字，无法辨认。";
        return letter.Language+(letter.Hand==""?"":" · "+letter.Hand)+" · "+letter.Decoy;
    }
    void DrawLetters()
    {
        if(letters.Count==0)return;
        GUILayout.Label("随身手稿",small);
        for(int i=0;i<letters.Count;i++){
            if(GUILayout.Button((letterIndex==i?"✓ ":"")+"手稿 "+(i+1)+(worldRounds>=letters[i].Until?" · 幻术到期":""),button))
                letterIndex=i;
        }
        var letter=letters[letterIndex];
        foreach(int reader in BreathActors())if(CanReadLetter(reader)&&
            GUILayout.Button((letterViewer==reader?"✓ ":"")+"以"+TransitActorName(reader)+"的视角阅读",button))letterViewer=reader;
        GUILayout.Label(ReadLetter(letter,letterViewer),small);
        if(worldRounds<letter.Until&&GUILayout.Button("记录手稿被驱散（原文与幻文消失）",button)){
            letters.RemoveAt(letterIndex);letterIndex=0;letterViewer=0;
            history.Insert(0,"迷幻手稿已被驱散，手稿上的文字全部消失。");
        }
    }
}
