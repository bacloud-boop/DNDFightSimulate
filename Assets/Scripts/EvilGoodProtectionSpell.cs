using UnityEngine;
public sealed partial class TrainingGame
{
 const string EvilGoodName="Protection from Evil and Good",EvilGoodTitle="防护善恶";
 readonly EvilGoodProtectionEffect evilGoodProtection=new EvilGoodProtectionEffect();int evilGoodTarget;bool evilGoodWilling;
 int ProtectionSourceType(int actor)=>MagicalType(actor);
 bool EvilGoodOpposes(int target,int source)=>evilGoodProtection.Opposes(target,ProtectionSourceType(source),worldRounds);
 bool EvilGoodAttackPenalty(int source,int target)=>CircleProtects(target,source)||BestowAttackPenalty(source,target)||target==0&&DispelEvilActive&&DispelEvilType(source)||VineHeld(source)||source!=target&&HolyAura(target)||DancePenalty(source)||EvilGoodOpposes(target,source)||DuelAttackPenalty(source,target)||ForesightAttackPenalty(source,target);
 bool NewCharmImmune(int target,int source)=>CircleProtects(target,source)||CharmConditionImmune(target)||EvilGoodOpposes(target,source);
 bool NewFearImmune(int target,int source)=>CircleProtects(target,source)||FearConditionImmune(target)||EvilGoodOpposes(target,source);
 void EndEvilGoodProtection()=>evilGoodProtection.Clear();
 void RefreshEvilGoodProtection(){if(concentrationSpell==EvilGoodTitle&&(!evilGoodProtection.Active(evilGoodProtection.Target,worldRounds)||!LaughterAlive(evilGoodProtection.Target)))EndConcentration("防护善恶到期或目标死亡");}
 bool EvilGoodTouch(int target)=>LaughterAlive(target)&&HealingHandsCanTouch(0,target);
 string EvilGoodError(){if(!evilGoodWilling)return "请确认目标自愿接受防护善恶。";if(!EvilGoodProtectionEffect.ValidTime(worldRounds))return "世界时间超出范围。";return EvilGoodTouch(evilGoodTarget)?"":"目标须存活且在5尺可接触范围内。";}
 void DrawEvilGoodChoices(){foreach(int actor in BreathActors())if(GUILayout.Toggle(evilGoodTarget==actor,TransitActorName(actor)+(EvilGoodTouch(actor)?"":"（不可接触）"),label))evilGoodTarget=actor;evilGoodWilling=GUILayout.Toggle(evilGoodWilling,"确认目标自愿接受法术",label);GUILayout.Label("1动作、接触、声音与姿势，专注至多10分钟，仅1名目标，升环不增加目标。异怪、天界、元素、妖精、邪魔和亡灵对目标的攻击具有劣势，并阻止这些来源新施加的魅惑、恐慌或附身；已有状态不解除、不压制，但之后对相关效果的豁免具有优势。",small);}
 void CastEvilGoodProtection(int target){EndConcentration("开始新的专注法术");if(!EvilGoodTouch(target)||!evilGoodProtection.Begin(target,worldRounds)){history.Insert(0,"防护善恶：施放时目标不再合法，动作已消耗。");return;}concentrationSpell=EvilGoodTitle;concentrationExpiresRound=int.MaxValue;concentrationExpiresWorld=evilGoodProtection.Expires;history.Insert(0,"防护善恶保护"+TransitActorName(target)+"，专注10分钟；按来源生物类型判定，已有状态不被解除。");}
 string EvilGoodStatus(int actor)=>evilGoodProtection.Active(actor,worldRounds)?" · 防护善恶":"";
}
