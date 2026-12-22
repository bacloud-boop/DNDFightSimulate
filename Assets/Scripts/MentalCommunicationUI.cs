using UnityEngine;

public sealed partial class TrainingGame
{
    static readonly string[] mentalModes={"心语","图像","声音","其他感官"};
    void DrawCommunication(string name)
    {
        if(name==GroupLinkSpell){
            GUILayout.Label("勾选即确认自愿且能使用至少一种语言。可选1至8名成员，玩家也占名额。",small);
            bondGroup.RemoveWhere(id=>!ContactAlive(id));
            foreach(int id in Correspondents()){
                string text=TransitActorName(id)+(LocalContact(id,30)&&!ConcealedFromSensor(id)?"":"（不符合）");
                if(GUILayout.Toggle(bondGroup.Contains(id),text,label))bondGroup.Add(id);
                else bondGroup.Remove(id);
            }
            return;
        }
        foreach(int id in Correspondents()){
            if(id==0)continue;
            string info=(map.SameScene(0,id)?"":" · 异位面")+(FamiliarContact(id)?" · 熟悉":"");
            if(GUILayout.Button((id==contactTarget?"✓ ":"")+TransitActorName(id)+info,button)&&id!=contactTarget){
                contactTarget=id;consentLink=metContact=blockSending=false;replyText="";
            }
        }
        if(name==MindLinkSpell){
            consentLink=GUILayout.Toggle(consentLink,"目标自愿建立心灵感应",label);
            GUILayout.Label("熟悉程度沿用定位术的观察记录与准备阶段资料。",small);
            return;
        }
        if(name==SendingSpell){
            if(!FamiliarContact(contactTarget))metContact=GUILayout.Toggle(metContact,"曾见过目标，或已听亲历者描述过它",label);
            GUILayout.Label("短讯和回复各限25词，中文按每个汉字一词计算。",small);
        }
        GUILayout.Label("讯息"+(name==SendingSpell?" · "+SendingWords(messageText)+"/25":""),small);
        messageText=GUILayout.TextField(messageText,256,fieldStyle);
        GUILayout.Label("代目标填写即时回复，可留空"+(name==SendingSpell?" · "+SendingWords(replyText)+"/25":""),small);
        replyText=GUILayout.TextField(replyText,256,fieldStyle);
        if(name==SendingSpell)blockSending=GUILayout.Toggle(blockSending,"目标收到后屏蔽后续短讯8小时",label);
        else GUILayout.Label("耳语会打断水下屏息，沉默会截断传讯。",small);
    }
    void DrawMindChannels()
    {
        foreach(var channel in channels){
            GUILayout.Label((channel.Pair?"心灵感应":"拉瑞心灵联结")+" · 剩余 "+(channel.Until-worldRounds)+" 轮",small);
            string[] names=channel.Members.ConvertAll(m=>TransitActorName(m.Id)).ToArray();
            if(names.Length<2){GUILayout.Label("当前成员不足两名。",small);continue;}
            GUILayout.Label("发送者",small);channel.From=GUILayout.SelectionGrid(channel.From,names,2,button);
            GUILayout.Label("接收者",small);channel.To=GUILayout.SelectionGrid(channel.To,names,2,button);
            if(channel.Pair)channel.Mode=GUILayout.SelectionGrid(channel.Mode,mentalModes,2,button);
            channel.Draft=GUILayout.TextField(channel.Draft,256,fieldStyle);
            bool old=GUI.enabled;
            GUI.enabled=old&&!rolling&&!reactionPending&&CanTransmit(channel);
            if(GUILayout.Button("发送心灵讯息（同位面）",button))Transmit(channel);
            GUI.enabled=old;
        }
    }
}
