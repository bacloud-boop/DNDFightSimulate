using System;
using System.Collections.Generic;

// Hand-authored mechanical effects; descriptions are project summaries, not copied rule text.
public sealed class DirectSpell
{
    public readonly string Name,Chinese,Effect,Summary,DamageType;
    public readonly int Level,Range,Sides,SaveAbility,BaseDice,UpcastDice;
    public readonly bool Bonus,Attack,Healing,Stable,HalfSave,Control,Melee;
    public DirectSpell(string name,string chinese,string effect,int level,int range,int sides,bool bonus=false,bool attack=false,bool healing=false,bool stable=false,int save=-1,string damageType="",int baseDice=0,int upcastDice=0,bool halfSave=false,bool control=false,bool melee=false,string duration=null)
    {
        Name=name;Chinese=chinese;Effect=effect;DamageType=damageType;BaseDice=baseDice;UpcastDice=upcastDice;HalfSave=halfSave;Control=control;Melee=melee;Level=level;Range=range;Sides=sides;Bonus=bonus;Attack=attack;Healing=healing;Stable=stable;SaveAbility=save;
        Summary = chinese + "｜" + name + "\n" + effect + "\n" +
            (duration ?? (control ? "专注，至多1分钟。" : "非专注，即时。"));
    }
    public int EmanationRadius=>Name=="Arms of Hadar"?10:Name=="Thunderclap"||Name=="Word of Radiance"?5:0;
    public int BurstRadius=>Name=="Vitriolic Sphere"?20:Name=="Flame Strike"?10:Name=="Conjure Volley"?40:Name=="Ice Storm"?20:Name=="Mass Cure Wounds"||Name=="Weird"?30:Name=="Fireball"?20:Name=="Shatter"?10:Name=="Circle of Death"||Name=="Sunburst"?60:0;
    public bool AllowsCreatureType(int type)=>Name!="Hold Person"||type==9;
    public int DiceCount(int totalLevel,int slotLevel) => Name=="Scorching Ray"?1+Math.Max(2,slotLevel):Name=="Magic Missile"?2+Math.Max(1,slotLevel):Healing?(BaseDice>0?BaseDice+Math.Max(0,slotLevel-Level)*UpcastDice:2*Math.Max(1,slotLevel)):Stable?0:BaseDice>0?BaseDice+Math.Max(0,slotLevel-Level)*UpcastDice:AcidSplash.DiceCount(totalLevel);
    public int EffectiveRange(int totalLevel) => Stable?Range*(1<<(AcidSplash.DiceCount(totalLevel)-1)):Range;
    public static readonly DirectSpell[] Available={
        new DirectSpell("Guardian of Faith","信仰守卫","1动作 · 30尺 · 声音。可见空位显现无敌的大型守卫。敌人在其10尺内开始回合或每回合首次移动至该范围时进行敏捷豁免，失败受到20点光耀伤害，成功减半。累计造成至少60点伤害后消失。",4,30,0,duration:"无需专注，持续8小时。"),
        new DirectSpell("Holy Aura","圣洁灵光","1动作 · 自身30尺光环 · 声音、姿势。范围内选定生物的所有豁免具有优势，其他生物对它们的攻击具有劣势。邪魔或亡灵近战命中受保护者时须进行体质豁免，失败目盲至其下回合结束。",8,0,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Aura of Life","生命灵光","1动作 · 自身 · 声音。30尺内自己和盟友获得死灵抗性，生命上限不能被削减。存活的盟友以0HP开始回合时恢复1HP。",4,0,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Greater Restoration","高等复原术","1动作 · 接触 · 声音、姿势。任选一项：力竭减少1级、解除魅惑或石化、解除一项诅咒、恢复属性值或生命上限削减。也能解除摧心术。",5,5,0),
        new DirectSpell("Befuddlement","摧心术","1动作 · 150尺 · 声音、姿势。可见生物智力豁免失败受到10d12心灵伤害，不能施法或使用魔法动作，每30天重试。医疗术、高等复原术或祈愿术可解除。豁免成功只受半伤。",8,150,12,save:4,damageType:"心灵",baseDice:10,halfSave:true),
        new DirectSpell("Slow","缓慢术","1动作 · 120尺 · 声音、姿势。40尺立方内至多6名生物感知豁免失败后速度减半，AC与敏捷豁免−2，不能反应。每回合只能用一个动作或一个附赠动作，攻击动作限一次攻击，不能动作如潮。姿势施法先掷1d4，出1失败。每回合末再豁免，成功解除自身效果。",3,120,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Weird","怪影杀手","1动作 · 120尺 · 声音、姿势。选择指定点30尺半径内的生物，感知豁免失败受到10d10心灵伤害并恐慌，成功只受半伤。恐慌者每回合末重新豁免，失败受5d10心灵伤害，成功解除自身效果。",9,120,10,save:3,damageType:"心灵",baseDice:10,halfSave:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Phantasmal Killer","魅影杀手","1动作 · 120尺 · 声音、姿势。可见生物感知豁免，成功仅受半伤，失败受4d10心灵伤害，攻击与属性检定具有劣势。每回合末重试，失败再次受伤，成功结束。每升环增加1d10。",4,120,10,save:3,damageType:"心灵",baseDice:4,upcastDice:1,halfSave:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Haste","加速术","1动作、30尺、声音与姿势。一名可见的自愿生物速度翻倍，护甲等级+2，敏捷豁免具有优势。每回合可额外攻击一次、疾走、撤离、躲藏或使用物件。结束时失能且速度为0，直到其下回合结束。",3,30,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Alter Self","变身术","1动作、自身、声音与姿势。选择水生适应、改变外观或天生武器，专注1小时；魔法动作切换模式，不延长持续时间。",2,0,0,duration:"专注，至多1小时。"),
        new DirectSpell("Foresight","预警术","持续施法1分钟 · 接触 · 声音、姿势。自愿目标的D20检定具有优势，其他生物对它的攻击具有劣势；持续8小时，无需专注，再次施放结束旧效果。",9,5,0,duration:"持续施法1分钟；完成后非专注持续8小时。"),
        new DirectSpell("Compelled Duel","强令对决","附赠动作 · 30尺可见生物 · 声音。感知失败后，攻击施法者之外的生物劣势且不能主动移至其30尺外；施法者攻击其他生物、对其他敌人施法、盟友伤害目标或施法者回合结束距离超过30尺时解除。",1,30,0,bonus:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Friends","交友术","1动作 · 10尺可见生物 · 姿势。感知失败魅惑，专注1分钟；非类人、已交战或24小时内已对其施放者自动成功。被反制也记入重复限制。受伤或施法者攻击、造成伤害、迫使豁免时结束，目标知道曾被魅惑。",0,10,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Sanctuary","庇护术","附赠动作 · 30尺 · 声音、姿势。攻击或用伤害法术指定受护者前感知豁免，失败重选或失去攻击／法术；范围效果不受阻。受护者攻击、施法或造成伤害后结束。",1,30,0,bonus:true,duration:"非专注，持续1分钟。"),
        new DirectSpell("Protection from Evil and Good","防护善恶","1动作 · 接触 · 声音、姿势。自愿目标抵御异怪、天界、元素、妖精、邪魔、亡灵：这些来源攻击劣势，不能新施加魅惑、恐慌或附身；已有相关效果的后续豁免具有优势。",1,5,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Hypnotic Pattern","催眠图纹","1动作 · 120尺 · 姿势。30尺立方内看得见图案者感知豁免，失败魅惑并失能、速度0；受正数伤害或被其他生物动作摇醒时解除。专注1分钟，不倒地、不掉落，无持续入场触发。",3,120,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Evard’s Black Tentacles","艾伐黑触手","1动作 · 90尺可见地面 · 声音、姿势。20尺方形陆地困难地形，施放、进入和回合末力量豁免；每回合最多一次，失败3d6钝击并束缚，动作力量（运动）脱困。专注1分钟。",4,90,6,duration:"专注，至多1分钟。"),
        new DirectSpell("Animate Objects","活化物件","1动作 · 120尺 · 声音、姿势。活化未穿戴、未携带的非魔法物件；额度等于施法属性调整值，中型以下1、大型2、巨型3。专注1分钟，附赠动作精神命令。0HP复原并将溢出伤害交给原物件。",5,120,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Enthrall","注目术","1动作 · 60尺内可见生物 · 声音、姿势。各自感知豁免，已与施法者或伙伴交战自动成功；失败者感知（察觉）及被动察觉减10，专注至多1分钟。非魅惑、无重复豁免。",2,60,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Animal Friendship","化兽为友","1动作 · 30尺可见野兽 · 声音、姿势。感知失败魅惑24小时，无需专注；每升环额外1目标。施法者或其盟友伤害目标时结束。不追加友善、交战优势或结束知情。",1,30,4,duration:"非专注，持续24小时。"),
        new DirectSpell("Charm Person","魅惑类人","1动作 · 30尺可见类人生物 · 声音、姿势。感知失败魅惑并对施法者友善1小时，无需专注；已交战敌人初始豁免优势，每升环额外1目标。施法者或其盟友造成伤害时结束，目标知道曾被魅惑。",1,30,4,duration:"非专注，持续1小时。"),
        new DirectSpell("Charm Monster","魅惑怪物","1动作 · 30尺可见生物 · 声音、姿势。感知失败魅惑并对施法者友善1小时，无需专注；已交战敌人初始豁免优势，每升环额外1目标。施法者或其盟友造成伤害时结束，目标知道曾被魅惑。",4,30,4,duration:"非专注，持续1小时。"),
        new DirectSpell("Calm Emotions","安定心神","1动作 · 60尺 · 声音、姿势。20尺半径内各类人生物魅力豁免，失败后分别选择免疫并抑制魅惑／恐慌，或对指定敌人漠然；受伤或目睹盟友受伤会结束该目标的漠然。升环不增强。",2,60,6,duration:"专注，至多1分钟。"),
        new DirectSpell("Fear","恐惧术","1动作 · 自身30尺锥形 · 声音、姿势。感知失败丢弃手持物并恐慌；回合自动动作疾走，先减少危险与借机路段，再尽量远离。回合末看不见施法者才可重复感知豁免，成功结束该目标效果。升环不增强。",3,0,6,duration:"专注，至多1分钟。"),
        new DirectSpell("Hunger of Hadar","哈达之欲","1动作 · 150尺 · 声音、姿势。20尺半径球形黑暗与困难地形；完全在内目盲，任何光不能照亮。回合开始2d6寒冷；回合结束敏捷豁免失败2d6强酸，成功无伤。每升环选一种伤害＋1d6。",3,150,6,duration:"专注，至多1分钟。"),
        new DirectSpell("Lightning Arrows","闪电箭矢","自身回合远程武器命中或失手后立即附赠动作，声音、姿势。替换原攻击全部伤害与效果：命中4d8闪电，未命中半伤，暴击翻倍直接骰；周围10尺其他生物敏捷豁免2d8，成功半伤。每升环两组各＋1d8。",3,0,8,bonus:true),
        new DirectSpell("Ensnaring Strike","捕获打击","仅在自身回合武器命中后，立即消耗附赠动作施放。力量豁免失败束缚，大型及以上初始豁免有优势；目标回合开始每环1d6穿刺，动作力量（运动）成功结束。",1,0,6,bonus:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Cordon of Arrows","警戒箭阵","1动作 · 接触 · 声音、姿势。自身占地内陆地格栽下至多4支箭，每升环多2支；30尺内首次移动进入格位与回合末分别触发，敏捷失败2d4穿刺，成功0，均耗箭。",2,5,4,duration:"非专注，持续8小时或箭矢耗尽。"),
        new DirectSpell("Summon Beast","野兽召唤术","1动作 · 90尺可见空格 · 声音、姿势。召出小型大地／海洋野兽灵魄，HP与攻击随环阶增强；口头指令免费，天空形态暂缓。",2,90,8,duration:"专注，至多1小时。"),
        new DirectSpell("Prayer of Healing","治疗祷言","持续施法10分钟 · 30尺 · 声音。至多5名生物始终在射程内，完成后获得短休收益及2d8治疗；每升环加1d8，每名目标长休前仅一次。",2,30,8),
        new DirectSpell("Tasha’s Hideous Laughter","塔莎狂笑术","1动作 · 30尺 · 声音、姿势。每环至多一名可见生物；感知失败后倒地、失能，不能自行起身。回合末或受伤重复豁免，受伤豁免具有优势。",1,30,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Moonbeam","月华之光","1动作 · 120尺 · 声音、姿势。5尺半径光柱，体质豁免每环1d10光耀，成功半伤；失败的变形者恢复原形，离开前不能再变形。",2,120,10,duration:"专注，至多1分钟。"),
        new DirectSpell("Resistance","抵抗术","1动作 · 接触 · 声音、姿势。选择一种允许的伤害类型，每回合首次有效该类伤害减1d4，最低0；不包括力场与心灵。",0,5,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Gust of Wind","造风术","1动作 · 自身60尺×10尺风线 · 声音、姿势。出现及回合末力量豁免，失败沿风线推离15尺；逆风靠近额外耗移动力。后续回合附赠动作转向。",2,0,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Stinking Cloud","臭云术","1动作 · 90尺 · 声音、姿势。20尺半径重度遮蔽；在内开始回合体质豁免，失败中毒至本回合结束，期间不能动作或附赠动作，仍可移动和反应。",3,90,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Conjure Woodland Beings","咒唤林地卫士","1动作 · 自身10尺光环 · 声音、姿势。光环移入可见生物所在位置、生物进入或在其中结束回合时，可要求其进行感知豁免，失败受5d8力场伤害，成功减半。每个目标每回合至多一次。每升环加1d8。持续期间可用附赠动作撤离。",4,0,8,baseDice:5,upcastDice:1,duration:"专注，至多10分钟。"),
        new DirectSpell("Spirit Guardians","灵体卫士","1动作 · 自身15尺光环 · 声音、姿势。指定免受影响者；其他生物速度减半，感知豁免每环1d8光耀或死灵，成功半伤，每回合每目标至多一次。",3,0,8,duration:"专注，至多10分钟。"),
        new DirectSpell("Sleet Storm","雪雨暴","1动作 · 150尺 · 声音、姿势。20尺半径重度遮蔽；陆地困难地形，首次进入或在内开始回合敏捷豁免，失败倒地并失去专注。",3,150,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Call Lightning","召雷术","1动作 · 120尺 · 声音、姿势。云下可见点周围5尺敏捷豁免，每环1d10闪电，成功半伤；施法时室外风暴额外1d10，后续魔法动作可再次落雷。",3,120,10,duration:"专注，至多10分钟。"),
        new DirectSpell("Hail of Thorns","荆棘之雨","远程武器命中后立即附赠动作 · 自身 · 声音。目标与周围5尺内所有生物敏捷豁免，每环1d10穿刺，成功半伤；不继承原攻击暴击。",1,0,10,bonus:true),
        new DirectSpell("Conjure Animals","咒唤兽群","1动作 · 60尺 · 声音、姿势。创造大型无实体兽群；10尺内可见生物触发敏捷豁免，失败受3d10挥砍，每升环＋1d10，每名生物每回合至多一次。",3,60,10,duration:"专注，至多10分钟。"),
        new DirectSpell("Elemental Weapon","元素武器","1动作 · 接触（5尺） · 声音、姿势。非魔法武器命中＋1、额外1d4能量伤害；五至六环＋2／2d4，七环以上＋3／3d4。",3,5,4,duration:"专注，至多1小时。"),
        new DirectSpell("Crusader's Mantle","十字军披风","1动作 · 自身30尺光环 · 声音。自己与盟友以武器或徒手命中额外1d4光耀，暴击翻倍；无需看见盟友。",3,0,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Fire Shield","火焰护盾","1动作 · 自身 · 声音、姿势。暖盾给予寒冷抗性、反伤2d8火焰；寒盾给予火焰抗性、反伤2d8寒冷。5尺内生物以近战攻击检定命中时自动反伤，不消耗反应，不因原攻击暴击翻倍。10尺明亮与外围10尺微光；升环不增加伤害。",4,0,8,duration:"非专注，持续10分钟。"),
        new DirectSpell("Flame Blade","焰刃","附赠动作 · 自身 · 声音、姿势。在空手中生成焰刃；用魔法动作进行一次近战法术攻击，命中3d6＋施法调整值火焰，每升环＋1d6。发出10尺明亮与外围10尺微光。放开或进入兽形时刀刃消失，专注仍可保留，恢复空手后可用附赠动作重召；兽形暂不能持握。",2,0,6,bonus:true,duration:"专注，至多10分钟。"),
        new DirectSpell("Banishing Smite","放逐斩","附赠动作 · 自身回合近战命中后立即选择 · 声音。追加5d10力场，暴击10d10，升环不增强。此次攻击实际减少HP且剩余≤50时进行魅力豁免，失败放逐至无害半位面并失能；专注至多1分钟，结束后始终返回。",5,0,10,bonus:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Staggering Smite","惊惧斩","附赠动作 · 自身回合近战命中后立即选择 · 声音。此次命中额外4d6心灵，每升环＋1d6，暴击翻倍。感知豁免失败后震慑至施法者下回合结束；无重复豁免，无需专注。",4,0,6,bonus:true),
        new DirectSpell("Blinding Smite","致盲斩","附赠动作 · 自身回合近战命中后立即选择 · 声音。此次命中额外3d8光耀，每升环＋1d8，暴击翻倍。目标直接目盲，无初始豁免；每回合末体质豁免成功结束。非专注至多1分钟。",3,0,8,bonus:true,duration:"非专注，持续至多1分钟。"),
        new DirectSpell("Chromatic Orb","繁彩球","1动作 · 90尺 · 声音、姿势。选择强酸／寒冷／火焰／闪电／毒素／雷鸣，远程法术攻击命中3d8，每升环＋1d8。该次法术d8有重复骰值时可选前一目标30尺内新目标，最多弹射等同环阶次数，同一生物每次施法只选一次；可射向环境直接结束。",1,90,8,attack:true,baseDice:3,upcastDice:1),
        new DirectSpell("Mordenkainen’s Sword","魔邓肯之剑","1动作 · 90尺 · 声音、姿势。创造一把幽灵剑，立即对剑5尺内的一个目标进行近战法术攻击。命中造成4d12＋施法调整值力场伤害。后续自身回合可用附赠动作将剑移动至多30尺至可见位置并重复攻击。",7,90,12,duration:"专注，至多1分钟。"),
        new DirectSpell("Conjure Fey","咒唤妖精","1动作 · 60尺 · 声音、姿势。在可见空格显现中型妖精灵体，可对其5尺内的一名生物进行近战法术攻击。命中造成3d12＋施法调整值心灵伤害，每升环增加2d12。目标恐慌至你下一回合开始，恐惧源为你和灵体。后续自身回合可用附赠动作传送灵体至30尺内的可见空格并攻击。",6,60,12,duration:"专注，至多10分钟。"),
        new DirectSpell("Spiritual Weapon","灵体武器","附赠动作 · 60尺 · 声音、姿势。创造一个不占格的浮空灵体，可立即对它5尺内的一个生物进行近战法术攻击，命中1d8＋施法调整值力场伤害，每升环＋1d8。后续自身回合可用附赠动作移动至多20尺并攻击一次；跨位面暂停操控，持续时间照常。",2,60,8,bonus:true,attack:true,damageType:"力场",baseDice:1,upcastDice:1,melee:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Shining Smite","闪耀斩","附赠动作 · 自身回合近战命中后立即选择 · 声音。此次攻击额外2d6光耀，每升环＋1d6，暴击翻倍。目标发出5尺明亮光照，所有对其攻击检定具有优势，且无法受益于隐形；专注至多1分钟。",2,0,6,bonus:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Wrathful Smite","激愤斩","附赠动作 · 自身回合近战武器或徒手／自然攻击命中后立即选择 · 声音。此次命中额外1d6暗蚀，每升环＋1d6，暴击翻倍。目标感知豁免失败恐慌至多1分钟，回合末重复豁免成功结束；无需专注。",1,0,6,bonus:true,duration:"非专注，持续至多1分钟。"),
        new DirectSpell("Thunderous Smite","雷鸣斩","附赠动作 · 自身回合近战武器或徒手／自然攻击命中后立即选择 · 声音。此次命中额外2d6雷鸣，每升环＋1d6，暴击翻倍。目标力量豁免失败推离10尺并倒地，成功不影响附加伤害；300尺声响保留说明。即时，无需专注。",1,0,6,bonus:true),
        new DirectSpell("Divine Smite","神圣斩","附赠动作 · 自身回合的近战武器或徒手／自然攻击命中后立即选择 · 声音。此次攻击额外2d8光耀，每升环增加1d8；目标为邪魔或亡灵再增加1d8。所有附加骰均受暴击翻倍；即时生效，无需专注。",1,0,8,bonus:true),
        new DirectSpell("Searing Smite","炽焰斩","附赠动作 · 在自身回合用近战武器或徒手／自然攻击命中后立即选择 · 声音。此次命中额外1d6火焰；之后每目标回合开始先受1d6火焰，再进行体质豁免，成功结束。每升环初始与持续伤害各增加1d6；暴击仅翻倍初始附加骰。",1,0,6,bonus:true,duration:"非专注，持续至多1分钟。"),
        new DirectSpell("Witch Bolt","巫术箭","1动作 · 60尺 · 声音、姿势。远程法术攻击命中2d12闪电，每升环初始伤害增加1d12。无论初始未命中或被镜像拦截，后续自身回合均可用附赠动作自动造成1d12闪电；后续伤害不升环、不暴击。距离超过60尺、形成全身掩护或专注结束时断开绑定。",1,60,12,attack:true,damageType:"闪电",baseDice:2,upcastDice:1,duration:"专注，至多1分钟。"),
        new DirectSpell("Regenerate","再生术","持续施法1分钟 · 接触 · 声音、姿势。完成时治疗4d8＋15；持续1小时，目标每回合开始恢复1HP，缺失身体部位在2分钟后再生。无升环效果，完成后无需专注；手动缺失部位记录不产生额外战斗减益。",7,5,8,duration:"持续施法需专注1分钟；完成后效果非专注持续1小时。"),
        new DirectSpell("Banishment","放逐术","1动作 · 30尺 · 声音、姿势。可见生物魅力豁免失败后进入无害半位面并失能。提前结束时返回原位置或最近空位；持续满1分钟后异怪、天界、元素、妖精及邪魔永久离场。每升环可增加一名目标。",4,30,0,save:5,duration:"专注，至多1分钟。"),
        new DirectSpell("Vampiric Touch","吸血之触","1动作 · 自身 · 声音、姿势。对5尺内一个生物进行近战法术攻击，命中3d6死灵，恢复结算死灵伤害的一半，向下取整；每升环增加1d6。持续期间可在自身回合消耗魔法动作再次攻击，不重新施法；暴击翻倍伤害骰。",3,5,6,attack:true,damageType:"死灵",baseDice:3,upcastDice:1,melee:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Vitriolic Sphere","浓酸球","1动作 · 150尺 · 声音、姿势。20尺半径球状范围内所有生物敏捷豁免；失败10d4强酸，目标下回合末另受5d4强酸，成功仅初始伤害减半。每升环初始伤害增加2d4，残留保持5d4；非专注即时，多次残留独立计时结算。",4,150,4,save:1,damageType:"强酸",baseDice:10,upcastDice:2,halfSave:true),
        new DirectSpell("Melf’s Acid Arrow","马友夫强酸箭","1动作 · 90尺 · 声音、姿势。远程法术攻击命中4d4强酸，目标下个回合末另受2d4强酸；未命中仅初始伤害减半，不留下残留。两组伤害每升环各+1d4。暴击只翻倍初始骰，多次命中独立留下残留，非专注即时。",2,90,4,attack:true,damageType:"强酸",baseDice:4,upcastDice:1),
        new DirectSpell("Dragon’s Breath","龙息术","附赠动作 · 接触自愿生物 · 声音、姿势。施法时选择强酸、寒冷、火焰、闪电或毒素；目标可反复用魔法动作喷吐15尺锥形，敏捷豁免失败3d6所选伤害，成功减半。每升环+1d6；喷吐不是再次施法，不触发额外攻击。",2,5,6,bonus:true,save:1,baseDice:3,upcastDice:1,halfSave:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Dissonant Whispers","不谐低语","1动作 · 60尺可见生物 · 声音。感知豁免失败3d6心灵，并立即用可用反应沿安全路线尽量远离；成功半伤且不移动。每升环+1d6。反应移动使用独立额度，借机照常，不疾走、不消耗动作和本回合移动。非专注即时。",1,60,6,save:3,damageType:"心灵",baseDice:3,upcastDice:1,halfSave:true),
        new DirectSpell("Cone of Cold","寒冰锥","1动作 · 自身60尺锥形 · 声音、姿势。范围内所有生物体质豁免，失败8d8寒冷，成功减半；每升环+1d8。被杀死的生物遗体冻结，可免费手动解冻，重量、搬运和复活照常。非专注即时。",5,60,8,save:2,damageType:"寒冷",baseDice:8,upcastDice:1,halfSave:true),
        new DirectSpell("Finger of Death","死亡一指","1动作 · 60尺 · 声音、姿势。可见生物体质豁免，失败7d8＋30死灵，成功减半。被本法术杀死的类人生物在施法者下回合开始变为服从口头指令的僵尸。升环不增强，不需要专注；仅倒地未死不触发起尸。",7,60,8,save:2,damageType:"死灵",baseDice:7,halfSave:true),
        new DirectSpell("Disintegrate","解离术","1动作 · 60尺 · 声音、姿势。可见生物敏捷豁免失败受10d6＋40力场伤害，每升环增加3d6。生命因此降至0则与非魔法随身物品化灰，只有完全复生术或祈愿术可复活。也能解离非魔法物件、力场造物并摧毁力场墙。",6,60,6),
        new DirectSpell("Prismatic Wall","虹光法墙","1动作 · 60尺 · 声音、姿势。创造长至多90尺的直墙或直径至多30尺的球形屏障。占据生物空间则立即失效。阻挡视线，100尺明亮、再100尺微光。未获豁免者靠近可能目盲，穿越时依次结算七层豁免。紫层感知豁免失败将离开本场战斗。",9,60,0,duration:"无需专注，持续10分钟。"),
        new DirectSpell("Mind Blank","心灵屏障","1动作 · 接触 · 声音、姿势。保护一名自愿生物，免疫心灵伤害和魅惑。阻断思想、情绪与阵营感知，魔法定位、遥视、信息探查和心智控制。",8,5,0,duration:"无需专注，持续24小时。"),
        new DirectSpell("Prismatic Spray","虹光喷射","1动作 · 自身60尺锥形 · 声音、姿势。每个目标进行敏捷豁免并掷1d8决定射线。红橙黄绿蓝造成12d6火焰、强酸、闪电、毒素或寒冷，成功减半。靛色失败束缚，回合末体质豁免累计三次成功解除或三次失败石化。紫色失败目盲，施法者下回合开始感知豁免失败离场。8为双射线，重掷后续的8。",7,0,6,save:1),
        new DirectSpell("Otto’s Irresistible Dance","奥图迷舞","1动作 · 30尺 · 声音。可见生物进行感知豁免。成功则原地舞蹈至其下回合结束。失败则受魅惑，必须原地舞蹈，攻击和敏捷豁免劣势，其他生物攻击它有优势。可用动作再做感知豁免，成功结束。",6,30,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Flesh to Stone","石化术","1动作 · 60尺 · 声音、姿势。可见生物进行体质豁免，构装自动成功。成功则速度降至0到施法者下回合开始。失败则束缚，回合末再次豁免，累计成功3次解除，失败3次石化。维持专注满1分钟则石化持续至被解除。",6,60,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Forcecage","力场监牢","1动作 · 100尺 · 声音、姿势。栅栏边长至多20尺，挡住生物、近战及普通投射物，穿栏法术可通过且提供四分之三掩护。实心箱边长至多10尺，阻隔物质和法术。部分重叠者向外推，传送离开须通过魅力豁免。",7,100,0,duration:"专注，至多1小时。"),
        new DirectSpell("Dimension Door","任意门","1动作 · 500尺 · 声音。可携带5尺内一名自愿生物，一同传送至指定位置及其5尺内。落点被占据则传送失败，同行双方各受4d6力场伤害。",4,500,0),
        new DirectSpell("Wind Wall","风墙术","1动作 · 120尺 · 声音、姿势。连续风墙最长50尺，出现时力量豁免，失败4d8钝击，成功减半。驱散相交云雾，穿墙普通投射物自动未命中。",3,120,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Wall of Fire","火墙术","1动作 · 120尺 · 声音、姿势。最长60尺直墙或直径至多20尺圆环，阻挡视线。出现时敏捷豁免，失败5d8火焰，成功减半。每回合首次进入、在墙内或灼热侧10尺内结束回合时受全额伤害。每升环加1d8。",4,120,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Wall of Stone","石墙术","1动作 · 120尺 · 声音、姿势。至多10块石板。围困目标可进行敏捷豁免，成功可用反应逃出。AC15，每英寸厚度30HP，专注满10分钟后永久保留。",5,120,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Wall of Force","力场墙","1动作 · 120尺 · 声音、姿势。透明力墙，垂直面板或半径至多10尺圆环，阻挡实体移动和攻击路径，可传送穿越。免疫伤害。",5,120,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Wall of Ice","冰墙术","1动作 · 120尺 · 声音、姿势。不透明冰墙，出现时敏捷豁免，失败10d6寒冷，成功减半。每段AC12、30HP，火焰易伤。穿过破口时体质豁免，失败5d6寒冷，成功减半。升环分别增加2d6和1d6。",6,120,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Wall of Thorns","棘墙术","1动作 · 120尺 · 声音、姿势。最长60尺或直径20尺圆环。遮挡视线，移动消耗四倍。初现7d8穿刺，进入或回合末7d8挥砍，每回合至多一次，敏捷豁免成功减半。升环加1d8。",6,120,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Blade Barrier","剑刃护壁","1动作 · 90尺 · 声音、姿势。最长100尺直墙或直径至多60尺圆环。困难地形及四分之三掩护。出现、进入或回合末敏捷豁免，失败6d10力场，成功减半，每回合至多一次。",6,90,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Plant Growth","植物滋长","1动作 · 150尺 · 声音、姿势。半径100尺内的普通植物繁茂，可逐格排除。每移动1尺花费4尺。8小时丰产效果仅作说明。",3,150,0),
        new DirectSpell("Incendiary Cloud","焚云术","1动作 · 150尺 · 声音、姿势。半径20尺重度遮蔽。出现、移动覆盖、进入或回合末敏捷豁免，失败10d8火焰，成功减半。每名生物每回合至多一次。玩家回合开始时选择远离自身的方向移动10尺。强风可驱散。",8,150,8,save:1,damageType:"火焰",baseDice:10,halfSave:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Cloudkill","死云术","1动作 · 120尺 · 声音、姿势。半径20尺毒雾重度遮蔽，出现、移动覆盖、进入或回合末体质豁免，失败5d8毒素，成功减半，每名生物每回合至多一次。每升环增加1d8。你的回合开始时毒雾远离你10尺，强风可驱散。",5,120,8,save:2,damageType:"毒素",baseDice:5,upcastDice:1,halfSave:true,duration:"专注，至多10分钟。"),
        new DirectSpell("Insect Plague","疫病虫群","1动作 · 300尺 · 声音、姿势。半径20尺球形区域轻度遮蔽，视为困难地形。出现、进入或回合末，区域内生物体质豁免失败受4d10穿刺，成功减半。每名生物每回合至多一次。升环每环增加1d10。",5,300,10,save:2,damageType:"穿刺",baseDice:4,upcastDice:1,halfSave:true,duration:"专注，至多10分钟。"),
        new DirectSpell("Sunbeam","阳炎射线","1动作 · 自身 · 声音、姿势。60尺长、5尺宽线形内生物体质豁免失败受6d8光耀，并目盲至你的下回合开始，成功仅受半伤。持续期间可以魔法动作再次发射。周围30尺明亮、再30尺微光，均为日光。",6,0,8,save:2,damageType:"光耀",baseDice:6,halfSave:true,duration:"专注，至多1分钟。"),
        new DirectSpell("Meteor Swarm","流星爆","1动作 · 1500尺 · 声音、姿势。选择4个不同的可见落点，各自半径40尺。范围内生物敏捷豁免失败受到20d6火焰和20d6钝击，成功两类各减半。重叠只结算一次。未穿戴或携带的非魔法物件也会受伤，可燃物起火（环境效果暂缓）。",9,1500,6,save:1,damageType:"火焰",baseDice:20,halfSave:true),
        new DirectSpell("Fire Storm","火焰风暴","1动作 · 150尺 · 声音、姿势。布置至多10块10尺立方区域，各生物敏捷豁免；失败7d10火焰，成功减半。可单块；多块时每块至少与另一块共边，可有分离组。升环不增强，非专注即时。",7,150,10,save:1,damageType:"火焰",baseDice:7,halfSave:true),
        new DirectSpell("Animate Dead","操纵死尸","持续施法1分钟 · 10尺 · 声音、姿势。小型／中型类人生物遗体成为僵尸，骨堆成为骷髅；消耗原遗体、沿用原装备，不生成武器。基础创造1只，每升环+2只；或续控4只，每升环+2只。控制24小时，60尺内附赠动作精神命令。失控后中立停留，可重施恢复控制。",3,10,0,duration:"持续施法期间需要专注；完成后即时生效，亡灵无需专注、不因失控消失。"),
        new DirectSpell("Flame Strike","焰击术","1动作 · 60尺 · 声音、姿势。10尺半径、40尺高圆柱中所有生物敏捷豁免；失败5d6火焰＋5d6光耀，成功每类各减半。每升环两类伤害各增加1d6。即时、无需专注，不产生困难地形。",5,60,6,save:1,damageType:"火焰",baseDice:5,upcastDice:1,halfSave:true),
        new DirectSpell("Conjure Barrage","箭如雨下","1动作 · 自身60尺锥形 · 声音、姿势。选择范围内可见生物，敏捷豁免失败5d8力场，成功减半；每升环+1d8。不产生实体武器，无需专注。",3,60,8,save:1,damageType:"力场",baseDice:5,upcastDice:1,halfSave:true),
        new DirectSpell("Conjure Volley","万箭齐发","1动作 · 150尺 · 声音、姿势。选择一点40尺半径、20尺高圆柱内的可见生物，敏捷豁免失败8d8力场，成功减半；升环不增强，不产生实体武器，无需专注。",5,150,8,save:1,damageType:"力场",baseDice:8,halfSave:true),
        new DirectSpell("Ice Storm","冰雹暴","1动作 · 300尺 · 声音、姿势。20尺半径、40尺高圆柱，范围内生物敏捷豁免；失败2d10钝击＋4d6寒冷，成功每类各减半。每升环只增加1d10钝击。陆地困难地形至施法者下回合结束，无需专注；伤害影响水面与潜水，困难地形仅陆地。",4,300,10,save:1,damageType:"钝击",baseDice:2,upcastDice:1,halfSave:true),
        new DirectSpell("Produce Flame","燃火术","附赠动作 · 自身 · 声音、姿势。生成20尺明亮、外围20尺微光的掌中火焰。随后每次可用魔法动作对60尺内目标进行远程法术攻击，命中1d8火焰，按总等级强化；投射后火焰保留，重施结束旧效果。",0,0,0,bonus:true,duration:"非专注，持续10分钟。"),
        new DirectSpell("Continual Flame","不灭明焰","1动作 · 接触物件 · 声音、姿势。20尺明亮和外围20尺微光，直到驱散。无热、不耗燃料，可遮盖但不能闷灭或浇灭；支持现有武器、护甲与盾牌，可为多个物件分别施法。",2,5,0,duration:"非专注，直到驱散。"),
        new DirectSpell("Pass without Trace","无踪步","1魔法动作 · 自身30尺光环 · 声音、姿势。自身和选中的生物在光环内进行敏捷（隐匿）检定时+10，并不留踪迹。离开范围暂停、返回恢复；不自动躲藏或隐形，升环不增强。踪迹环境效果保留说明。",2,0,0,duration:"专注，至多1小时。"),
        new DirectSpell("Beacon of Hope","希望信标","1魔法动作 · 30尺 · 声音、姿势。选择任意数量生物，持续期间感知豁免与死亡豁免具有优势，并从任何治疗中恢复最大可能生命值。无需可见，升环不增强；固定治疗与临时生命不额外增加。",3,30,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Aura of Vitality","活力灵光","1魔法动作 · 自身30尺光环 · 声音。创建灵光时及之后每个自身回合开始，可以为范围内一名生物恢复2d6生命。每次可另选目标或跳过，不耗后续动作或附赠动作，不加施法调整值。无需看见目标，可治疗自身，升环不增强。",3,0,6,baseDice:2,duration:"专注，至多1分钟。"),
        new DirectSpell("Lightning Bolt","闪电束","1魔法动作 · 自身100尺长、5尺宽线形 · 声音、姿势。各生物敏捷豁免失败受到8d6闪电，成功减半向下取整；每升环增加1d6。共享伤害骰，无攻击检定；格心进入线形即受影响，包含盟友，多格生物只结算一次。",3,100,6,save:1,damageType:"闪电",baseDice:8,upcastDice:1,halfSave:true),
        new DirectSpell("Freedom of Movement","行动自如","1动作 · 接触 · 声音、姿势。自愿目标忽略困难地形；魔法不能降低速度或造成麻痹、束缚；获得等于自身速度的游泳速度。每升环增加1名目标。已有魔法状态在保护期间受抑制，原持续时间继续；不能用5尺移动直接逃出吞咽。",4,5,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Water Walk","水面行走","1动作 · 30尺 · 声音、姿势。至多10名自愿生物在1小时内可将液面视为坚实地面。主动切换水面和潜水消耗附赠动作。陆地被推拉入水或跳跃落水直接潜水；不提供水下呼吸，不会自动上浮。",3,30,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Warding Bond","守护之链","1动作 · 接触另一名自愿生物 · 声音、姿势。目标AC与所有豁免+1、全伤害抗性；每次受伤向施法者转移同额、同类型伤害，再结算施法者自身抗性。非专注1小时；施法者0HP、距离超过60尺或重施时结束。",2,5,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Flaming Sphere","炽焰法球","1动作 · 60尺 · 声音、姿势。空闲陆地生成直径5尺法球；生成不立即伤害。生物回合结束时距球5尺内敏捷豁免，失败2d6火焰，成功减半；升环每环+1d6。附赠动作沿地面滚动30尺，首次撞入生物占格后伤害并停止。水域仅可跨越至多10尺，不在水中落位。20尺明亮、外围再20尺微光。",2,60,6,baseDice:2,upcastDice:1,duration:"专注，至多1分钟。"),
        new DirectSpell("Heat Metal","灼热金属","1动作 · 60尺 · 声音、姿势。一个可见制造金属物件的手持或穿戴者受到2d8火焰，每升环+1d8。后续自己的回合可用附赠动作再次造成伤害，物件仍须在60尺内。受伤者体质豁免失败须放下能放下的物件；未放下则攻击与属性检定劣势至施法者下回合开始。收起武器不视为接触。",2,60,8,baseDice:2,upcastDice:1,duration:"专注，至多1分钟。"),
        new DirectSpell("Heroism","英雄气概","1动作 · 接触 · 声音、姿势。自愿生物在专注期间免疫恐慌，且各自回合开始获得等于本次施法调整值的临时生命，不叠加、不恢复实际HP。每升环增加1名目标。专注至多1分钟；结束后已有临时生命保留。",1,5,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Command","命令术","1动作 · 60尺 · 声音。选择可见生物，各自感知豁免；失败者下回合执行接近、丢弃、逃跑、趴下或站住，同次施法使用同一命令。每升一环增加1名目标。接近仅普通移动后结束；逃跑仅普通移动及不消耗次数的疾走，不自动施法或消耗职业／种族次数。",1,60,0),
        new DirectSpell("Destructive Wave","湮灭波","1动作 · 自身30尺光环 · 声音。自选范围内生物，体质豁免失败承受5d6雷鸣和5d6光耀或死灵（施法时选择）并倒地；成功只受减半伤害。每类伤害分别结算抗性／免疫，升环不增加伤害。",5,0,6,save:2,halfSave:true),
        new DirectSpell("Chain Lightning","连锁闪电","1动作 · 150尺 · 声音、姿势。首目标必须可见，另选至多3名距其30尺内的不同生物；分别敏捷豁免，失败10d8闪电，成功减半。每升环只增加一个次级目标。物件目标等待环境系统。",6,150,8,save:1,damageType:"闪电",baseDice:10,halfSave:true),
        new DirectSpell("Mass Heal","群体医疗术","1动作 · 60尺 · 声音、姿势。在可见的任意数量生物间分配至多700治疗。仅实际恢复至少1HP的目标解除目盲、耳聋与中毒；满血或恢复生命受阻时不解除。",9,60,0),
        new DirectSpell("Power Word Stun","律令震慑","1动作 · 60尺可见生物 · 声音。当前HP不超过150则震慑，每次自身回合结束体质豁免成功解除；超过150HP则只降速为0，至施法者下回合开始。无需专注、无初始豁免。",8,60,0),
        new DirectSpell("Antilife Shell","生命之壳","1动作 · 自身10尺发散 · 声音、姿势，专注至多1小时。非构装、非亡灵不能穿过外壳边界或伸手穿壳；远程、触及武器及非接触法术可穿过。已有生物不被推离；施法者移动迫使其他生物穿壳时结束。",5,0,0,duration:"专注，至多1小时。"),
        new DirectSpell("Glibness","花言巧语","1动作 · 自身 · 声音。1小时内每次魅力检定可选择将采用的骰值替换为15，其他调整值照常相加；魔法测谎均判定为诚实。不是攻击或豁免加成，无需专注。",8,0,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Divine Word","圣言","附赠动作 · 30尺自选生物 · 声音。魅力豁免失败后，按当前HP造成直接死亡或固定时长的目盲、耳聋、震慑；非原生位面的天界、元素、妖精、邪魔另被驱逐至原生位面，并被禁止返回24小时。无需视线或听觉，无重复豁免。",7,30,0,bonus:true,save:5),
        new DirectSpell("Power Word Heal","律令医疗","1动作 · 60尺可见生物 · 声音。恢复全部HP，解除魅惑、恐慌、麻痹、中毒与震慑；即使满血或治疗受阻仍解除状态。倒地目标可消耗反应免费起身，但速度为0时不能起身。",9,60,0),
        new DirectSpell("Heal","医疗术","1动作 · 60尺 · 声音、姿势。一个可见生物恢复70生命，同时解除目盲、耳聋、中毒与摧心术；每升一环治疗增加10。不加属性调整值，不复活死者。",6,60,0),
        new DirectSpell("Find Steed","寻获坐骑","1动作 · 30尺 · 声音、姿势。召唤大型天界／妖精／邪魔坐骑，AC=10+环阶、HP=5+10×环阶、步行60尺。无需专注，重施替换旧坐骑，归零或施法者死亡时消失。上／下马消耗半速移动；骑乘时双方按完整坐骑占地判定，体型不再合法时正常变化并强制下马。",2,30,8,duration:"非专注，即时召唤；坐骑无固定持续时间。"),
        new DirectSpell("Stoneskin","石肤术","动作 · 接触 · 声音、姿势 · 专注1小时。一个自愿生物获得钝击、穿刺和挥砍抗性。",4,5,0,duration:"专注，至多1小时。"),
        new DirectSpell("Water Breathing","水下呼吸","动作 · 30尺 · 声音、姿势 · 24小时。自愿目标获得水下呼吸能力，保留原呼吸方式。",3,30,0,duration:"非专注，持续24小时。"),
        new DirectSpell("Sleep","睡眠术","动作 · 60尺 · 声音、姿势 · 专注1分钟。范围内所选目标首次感知豁免失败后失能，再次失败则昏迷；受伤或被摇醒时解除。",1,60,0,control:true),
        new DirectSpell("Spike Growth","荆棘丛生","1动作 · 150尺 · 声音、姿势 · 专注至多10分钟。20尺半径地面区域成为困难地形，水面与潜水均受影响；每实际经过5尺分别受到2d4穿刺伤害。空中跳跃与传送不计算地面路程，出现或静止不受伤。地面伪装成自然环境；施法时看不见区域者须用搜索动作，以感知（察觉或求生）检定对施法DC识别危险。",2,150,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Grease","油腻术","1动作 · 60尺 · 声音、姿势 · 非专注1分钟。指定10尺方形地面形成不易燃油脂和困难地形，仅陆地生效。油脂出现时、进入区域及回合末敏捷豁免失败倒地；无每回合一次限制。玩家移动中倒地停在触发格，仅扣已走路程；木桩若移动足够则花半速起身继续追击。",1,60,0,duration:"非专注，持续1分钟。"),
        new DirectSpell("Entangle","纠缠术","1动作 · 90尺 · 声音、姿势 · 专注至多1分钟。指定20尺方形地面形成困难地形，水域也生效。初始区域内除施法者外的生物力量豁免，失败束缚至法术结束；可用动作进行力量（运动）检定对施法DC，成功脱困。后来进入区域不会再次束缚。完整占地进入困难地形才增加移动消耗；已束缚目标离开区域不会自动解除。",1,90,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Enlarge/Reduce","变巨／缩小术","1动作 · 30尺 · 声音、姿势 · 专注1分钟。可见目标体型增减一级，不自愿目标体质豁免成功无效。变巨使力量检定与力量豁免优势，武器或徒手命中额外1d4；缩小使这些检定劣势，武器或徒手命中减1d4，不将伤害降至1以下。体型边界或占地不合法则施法前阻止。装备重量不变，超载按搬运规则限制移动。物件环境效果暂缓。",2,30,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Ray of Enfeeblement","衰弱射线","1动作 · 60尺 · 声音、姿势 · 专注至多1分钟。体质豁免成功：下次攻击劣势，至施法者下回合开始。失败：力量类D20检定劣势，伤害掷骰减1d8，回合末重复体质豁免成功结束。整次命中合并伤害只抵扣一次，由玩家分类分配；分类最低0，抗性与免疫前结算，暴击不翻倍减值骰。",2,60,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Protection from Poison","防护毒素","1动作 · 接触（5尺） · 声音、姿势。解除目标中毒状态，持续1小时获得毒素抗性，对避免或结束中毒状态的豁免具有优势；不会免疫中毒，重复抗性不叠加。",2,5,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Jump","跳跃术","附赠动作 · 接触（5尺） · 声音、姿势。自愿目标每回合一次，可花10尺移动力跳至30尺内合法落点。平面跳跃可越过生物及水域；普通跳跃仍引发借机，战术跳跃继承免借机，两种移动池共用次数。潜水须先切换水面，拖行须先放下或改为肩扛。",1,5,0,bonus:true,duration:"非专注，持续1分钟。"),
        new DirectSpell("Lesser Restoration","次级复原术","附赠动作 · 接触（5尺） · 声音、姿势。解除目标一种状态：目盲、耳聋、麻痹或中毒。清除该状态全部施法来源（含暂被压制的旧施法），保留其他状态。持续区域条件仍按所在位置重新判定；不恢复HP。",2,5,0,bonus:true),
        new DirectSpell("Blindness/Deafness","目盲／耳聋","1动作 · 120尺 · 声音。可见生物体质豁免失败，施法者选择使其目盲或耳聋。目标每回合结束重复豁免，成功结束本次施法；每升一环增加一个目标。非专注至多1分钟；同名效果最高DC优先、同DC取最新，所有施法独立计时与豁免。",2,120,0,duration:"非专注，持续至多1分钟；目标回合末重复体质豁免。"),
        new DirectSpell("Silence","沉默术","1动作 · 120尺 · 声音、姿势 · 专注至多10分钟。指定点20尺半径内不能产生声音，声音不能穿过。按单位中心禁止声音施法；完整占地在内时失聪且免疫雷鸣伤害。固定范围，不随生物移动。",2,120,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Arcane Vigor","活力奥法","附赠动作 · 自身 · 声音、姿势。消耗并投掷1～2颗未使用的生命骰，恢复骰值之和加一次施法属性调整值的HP，不加体质调整值。每升一环可多用1颗生命骰；多职业可自行分配，和短休共用同一资源。",2,0,0,bonus:true),
        new DirectSpell("Thorn Whip","荆棘之鞭","1动作 · 30尺 · 声音、姿势。近战法术攻击，命中造成1d6穿刺伤害，总等级5/11/17时增至2d6/3d6/4d6。大型或更小的目标可向施法者拉近至多10尺；施法前选择距离，遇阻停下，不消耗移动力或触发借机攻击。",0,30,6,attack:true,damageType:"穿刺",melee:true),
        new DirectSpell("Detect Evil and Good","侦测善恶","1动作 · 自身 · 声音、姿势 · 专注至多10分钟。感知30尺内异怪、天界、元素、妖精、邪魔或亡灵的位置，不判断阵营、不赋予视觉。圣居术区域与遮挡材质按环境系统暂缓，现有无墙壁训练场以金色边框提示符合条件的存活木桩。",1,0,0,duration:"专注，至多10分钟。"),
        new DirectSpell("Mage Armor","法师护甲","1动作 · 接触（5尺） · 声音、姿势 · 非专注8小时。自愿且未穿甲的生物获得13+敏捷调整值的基础AC计算方式，不与其他基础AC公式相加；穿上护甲时结束，持盾不结束。",1,5,0,duration:"非专注，持续8小时。"),
        new DirectSpell("Shillelagh","橡棍术","附赠动作 · 自身 · 声音、姿势 · 非专注1分钟。附魔持有的短棒或长棍，伤害骰变为1d8，总等级5/11/17时为1d10/1d12/2d6；可改用施法属性作命中与伤害，并选择原类型或力场伤害。再次施法替换旧效果；切换武器或装备融入形态视为放手并结束，不立即攻击。",0,0,0,bonus:true,duration:"非专注，持续1分钟。"),
        new DirectSpell("Mind Spike","心灵尖刺","1动作 · 120尺 · 姿势。可见生物感知豁免，失败受到3d8心灵伤害，成功减半；每升一环+1d8。失败时在同一位面内持续知晓其位置，目标不能对施法者隐藏或从隐形获益；专注至多1小时。同一场景内持续知道目标位置，躲藏不向施法者隐藏其位置；分处不同位面时不提供跨位面定位。",2,120,8,save:3,damageType:"心灵",baseDice:3,upcastDice:1,halfSave:true,duration:"专注，至多1小时。"),
        new DirectSpell("Harm","伤害术","1动作 · 60尺 · 声音、姿势。可见生物体质豁免，失败受到14d6死灵伤害，并按实际承受的死灵伤害削减生命上限，最低1；成功仅伤害减半。不因升环增加伤害，完成长休恢复被削减的上限。",6,60,6,save:2,damageType:"死灵",baseDice:14,halfSave:true),
        new DirectSpell("Sorcerous Burst","术法迸发","1动作 · 120尺 · 声音、姿势。远程法术攻击，命中1d8所选类型伤害，总等级5/11/17时为2/3/4d8。每个8可追加d8，追加总数最多为施法调整值；项目暴击裁定：基础骰、每次追加骰及追加上限均翻倍。",0,120,8,attack:true),
        new DirectSpell("Polymorph","变形术","1动作 · 60尺 · 声音、姿势 · 专注至多1小时。可见生物感知豁免失败后变为CR不高于目标CR或等级的野兽。保留实际生命、生命骰和生物类型，获得野兽生命值对应临时生命。临时生命耗尽时结束。当前开放已有完整攻击与移动能力的地面形态，更多野兽待接入。",4,60,0,duration:"专注，至多1小时。"),
        new DirectSpell("Remove Curse","移除诅咒","1动作 · 接触（5尺） · 声音、姿势。解除目标现有诅咒，当前接入脆弱诅咒；不移除猎人印记。物件诅咒、同调与其他未建模诅咒等待对应系统。",3,5,0),
        new DirectSpell("Mass Cure Wounds","群体疗伤术","1动作 · 60尺内可见点 · 声音、姿势。在该点30尺半径内选择至多6名生物，各恢复5d8+施法属性调整值生命；每升一环+1d8。目标本身不要求可见，不能复活死者。",5,60,8,healing:true,baseDice:5,upcastDice:1),
        new DirectSpell("Invisibility","隐形术","1动作 · 接触（5尺） · 声音、姿势。目标隐形；攻击检定、造成伤害或施法后立即结束该目标隐形。每升一环增加一个目标，其他目标独立保留。",2,5,4,duration:"专注，至多1小时。"),
        new DirectSpell("Blur","朦胧术","1动作 · 自身 · 声音。对你的攻击具有劣势；能用盲视或真实视觉感知你的攻击者不受影响。",2,0,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Greater Invisibility","高等隐形术","1动作 · 接触（5尺） · 声音、姿势。目标隐形；攻击、伤害或施法不会自动结束本法术。已知位置仍显示棋子。",4,5,4,duration:"专注，至多1分钟。"),
        new DirectSpell("See Invisibility","识破隐形","1动作 · 自身 · 声音、姿势。能看见隐形生物和物件，仍受光照与云雾遮挡；以太位面观察保留说明，当前无位面实体。",2,0,4,duration:"非专注，持续1小时。"),
        new DirectSpell("True Seeing","真知术","1动作 · 接触（5尺） · 声音、姿势。自愿目标获得120尺真实视觉，可识破隐形、魔法黑暗、朦胧与镜像；实体云雾仍遮挡。当前未建模的变形原貌、以太位面效果保留说明。",6,5,4,duration:"非专注，持续1小时。"),
        new DirectSpell("Resurrection","复生术","战后或外部救援 · 1小时 · 接触 · 声音、姿势。死亡100年内、非老死且死亡时非亡灵的自愿目标以满HP复活，解除毒素，恢复身体；复活者D20检定减4，每次长休减轻1。若目标死亡满365天，施法者直到完成长休前不能施法，且所有D20检定劣势。",7,5,0),
        new DirectSpell("True Resurrection","完全复生术","战后或外部救援 · 1小时 · 接触 · 声音、姿势。死亡200年以内、非老死的自愿目标满HP复活，解除毒素、魔法疾病及诅咒；亡灵恢复完整生前形态，原位置必须容纳其占地。",9,5,0),
        new DirectSpell("Revivify","回生术","战后或外部救援 · 1动作 · 接触 · 声音、姿势。死亡不超过1分钟的自愿目标复活为1HP，不修复缺失器官，也不能复活老死者。计入施法6秒。",3,5,0),
        new DirectSpell("Raise Dead","死者复活","战后或外部救援 · 1小时 · 接触 · 声音、姿势。死亡不超过10天、死亡时非亡灵且尸体完整的自愿目标复活为1HP，并解除毒素。d20检定减4，每次完成长休减轻1。",5,5,0),
        new DirectSpell("Gentle Repose","遗体防腐","战后或外部施法 · 1动作 · 接触 · 声音、姿势。尸体10天内不会腐败或变成亡灵，这段时间不计入复活法术的死亡时限。",2,5,0,duration:"非专注，持续10天。"),
        new DirectSpell("Ice Knife","冰刃","1动作 · 60尺 · 姿势。远程法术攻击命中1d10穿刺；无论命中与否，目标及其5尺内生物敏捷豁免，失败2d6寒冷、成功0。升环每环仅爆炸伤害+1d6，暴击仅翻倍穿刺骰。",1,60,6,baseDice:2,upcastDice:1),
        new DirectSpell("Fireball","火球术","1动作 · 150尺 · 声音、姿势。指定点20尺半径内所有生物敏捷豁免，失败8d6火焰，成功减半；每升一环+1d6。点燃物件等环境效果暂缓。",3,150,6,save:1,damageType:"火焰",baseDice:8,upcastDice:1,halfSave:true),
        new DirectSpell("Shatter","粉碎音波","1动作 · 60尺 · 声音、姿势。指定点10尺半径内所有生物体质豁免，失败3d8雷鸣，成功减半；构装生物此豁免劣势。每升一环+1d8；物件破坏暂缓。",2,60,8,save:2,damageType:"雷鸣",baseDice:3,upcastDice:1,halfSave:true),
        new DirectSpell("Sunburst","阳炎爆","1动作 · 150尺 · 声音、姿势。指定点60尺半径内所有生物进行体质豁免，失败受到12d6光耀并目盲至多1分钟，每回合末可重试。成功只受半伤。驱散范围内的魔法黑暗。",8,150,6,save:2,damageType:"光耀",baseDice:12,halfSave:true),
        new DirectSpell("Circle of Death","死亡法阵","1动作 · 150尺 · 声音、姿势。指定点60尺半径内所有生物体质豁免，失败8d8死灵，成功减半；每升一环+2d8。",6,150,8,save:2,damageType:"死灵",baseDice:8,upcastDice:2,halfSave:true),
        new DirectSpell("Arms of Hadar","哈达之臂","1动作 · 自身10尺光环 · 声音、姿势。力量豁免失败受2d6死灵并无法进行反应，至目标下回合开始；成功伤害减半。每升一环+1d6。",1,0,6,save:0,damageType:"死灵",baseDice:2,upcastDice:1,halfSave:true),
        new DirectSpell("Hold Monster","怪物定身术","1动作 · 90尺 · 声音、姿势。可见生物感知豁免失败则麻痹，目标每个回合结束再次豁免。五环1目标，每升一环增加1目标；2024条文不排除亡灵。",5,90,0,save:3,control:true),
        new DirectSpell("Eldritch Blast","魔能爆","1动作 · 120尺 · 声音、姿势。每束独立远程法术攻击，命中1d10力场。总等级5/11/17时变为2/3/4束，分别选择目标。",0,120,10,attack:true),
        new DirectSpell("Ray of Sickness","致病射线","1动作 · 60尺 · 声音、姿势。远程法术攻击，命中2d8毒素并中毒至施法者下一回合结束，无额外豁免；每升一环伤害+1d8。",1,60,8,attack:true,damageType:"毒素",baseDice:2,upcastDice:1),
        new DirectSpell("Mirror Image","镜像术","1动作 · 自身 · 声音、姿势。三个替身；攻击命中时每个剩余替身各掷1d6，任一骰值至少3则一个替身承受攻击并消失。盲视或无法看见本体的攻击者不受影响。",2,0,6,duration:"非专注，持续1分钟。"),
        new DirectSpell("Death Ward","防死结界","1动作 · 接触（5尺） · 声音、姿势。首次将降至0生命时改为1生命（包括伤害或临时生命上限效果结束）；或抵消一次不造成伤害的直接死亡效果，然后法术结束。不会阻止已经倒地后的死亡豁免失败。",4,5,4,duration:"非专注，持续8小时。"),
        new DirectSpell("Misty Step","迷踪步","附赠动作 · 自身 · 声音。传送至30尺内可见且未被占据的地面位置，不消耗移动力、不引发借机攻击；仍须容纳完整占地。",2,0,4,bonus:true),
        new DirectSpell("Reincarnate","转生术","1小时 · 接触死亡不超过10天的类人生物 · 声音、姿势。投1d10确定新种族，填写种族选择，在旧遗体旁5尺内生成新身体；沿用体重并回满新HP，旧体与装备保留。个别种族特性仍按待接入状态处理。",5,5,0),
        new DirectSpell("Burning Hands","燃烧之手","1魔法动作 · 自身15尺锥形 · 声音、姿势。范围内每名生物进行敏捷豁免，失败受到3d6火焰伤害，成功减半向下取整。每升1环增加1d6；共享伤害骰，不附加属性调整值，不进行攻击检定。环境可燃物点燃保留说明，暂缓环境结算。",1,15,6,save:1,damageType:"火焰",baseDice:3,upcastDice:1,halfSave:true),
        new DirectSpell("Cloud of Daggers","匕首之云","1魔法动作 · 60尺 · 声音、姿势。创造5尺立方匕首区域，专注至多1分钟。出现、进入、回合末或区域传送入体时造成4d4挥砍，每名生物每回合最多一次；每升环+2d4。后续自己的回合可用魔法动作将区域传送30尺，只结算落点；包括自身与盟友，无豁免或攻击检定。",2,60,4,damageType:"挥砍",baseDice:4,upcastDice:2,duration:"专注，至多1分钟。"),
        new DirectSpell("Web","蛛网术","1魔法动作 · 60尺 · 声音、姿势。20尺立方区域在平面地图仅陆地格铺网，形成困难地形及轻度遮蔽，专注至多1小时。每回合首次进入或自己回合开始时敏捷豁免，失败在蛛网内束缚；动作力量（运动）对施法DC脱困。蛛网遇火1回合烧毁，火中回合开始受到2d4火焰伤害。",2,60,0,duration:"专注，至多1小时。"),
        new DirectSpell("Color Spray","七彩喷射","1动作 · 自身15尺锥形 · 声音、姿势。范围内每名生物进行体质豁免，失败后目盲至施法者下个回合结束；不造成伤害，无需专注，无后续重复豁免。包括自身与盟友，使用格心范围判定。升环不增强效果。",1,0,0),
        new DirectSpell("Starry Wisp","点点星芒","1动作 · 60尺 · 声音、姿势。远程法术攻击命中造成1d8光耀，角色总等级5／11／17时为2／3／4d8。命中者发出10尺微光，至施法者下个回合结束不能获得隐形收益；不主动终止原隐形法术。物件攻击等待环境物件受损系统。",0,60,8,attack:true,damageType:"光耀"),
        new DirectSpell("Feign Death","假死术","1魔法动作 · 接触 · 声音、姿势。自愿生物外观与检测生死时视为已死，实际仍存活；目盲、失能、速度0，除心灵外所有伤害抗性，中毒状态免疫。木桩忽略假死目标，无其他敌人时跳过行动；战后可搬运。非专注1小时，不获得麻痹、昏迷或自动暴击效果。",3,5,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Light","光亮术","1魔法动作 · 接触（5尺） · 声音。触碰大型或更小、未由其他角色穿戴或携带的物件。本阶段支持场内武器、护甲与盾牌，光源随装备移动：20尺明亮，外围再20尺微光。颜色可选；不透明遮盖阻光，再次施放结束原效果。装备融入期间暂时阻光，复原后恢复剩余效果。",0,5,0,duration:"非专注，持续1小时。"),
        new DirectSpell("Dancing Lights","舞光术","1魔法动作 · 120尺 · 声音、姿势。创造1～4个光球、火把或灯笼光影，或将四光点合成一个中型人形；每个光源提供10尺微光。附赠动作可各移动至多60尺，仍须在施法者120尺内；多个独立光点各须有20尺内邻点，单个可独立存在。光影不占格，不作为生物。",0,120,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Faerie Fire","妖火","动作 · 60尺 · 声音。20尺立方内所有生物敏捷豁免，失败者发出10尺微光、不能获得隐形收益；看见被勾勒目标的攻击者具有优势。离开初始区域不结束效果。环境物件效果暂缓。",1,60,0,duration:"专注，至多1分钟。"),
        new DirectSpell("Expeditious Retreat","脚底抹油","附赠动作 · 自身 · 声音、姿势。立即疾走一次，持续期间可使用附赠动作疾走。疾走增加相当于当前速度的本回合移动距离。",1,0,4,bonus:true,duration:"专注，至多10分钟。"),
        new DirectSpell("Fog Cloud","云雾术","1动作 · 120尺 · 声音、姿势。指定点产生20尺半径重度遮蔽云雾，每升1环半径+20尺。普通视觉与黑暗视觉不能穿透；造风术与云雾相交时整团消散。",1,120,4,duration:"专注，至多1小时。"),
        new DirectSpell("Darkvision","黑暗视觉","1动作 · 接触（5尺） · 声音、姿势。自愿生物获得150尺黑暗视觉，持续8小时；不能看穿黑暗术。",2,5,4,duration:"无需专注。"),
        new DirectSpell("Darkness","黑暗术","1动作 · 60尺 · 声音。固定点产生15尺半径魔法黑暗，普通黑暗视觉无法穿透，非魔法光不能照亮；与二环以下光照法术重叠时驱散后者。物件承载与遮盖的环境用法暂缓。",2,60,4,duration:"专注，至多10分钟。"),
        new DirectSpell("Daylight","昼明术","1动作 · 60尺 · 声音、姿势。固定点产生60尺半径明亮阳光，外围再60尺微光，持续1小时；驱散重叠的三环以下黑暗法术。物件承载与遮盖暂缓。",3,60,4,duration:"无需专注。"),
        new DirectSpell("True Strike","克敌机先","1施法动作 · 自身 · 姿势。用当前武器攻击一次，命中与伤害改用施法属性；可选武器原伤害或光耀。总等级5/11/17额外1d6/2d6/3d6光耀，暴击伤害骰翻倍，不触发额外攻击。",0,0,6),
        new DirectSpell("Guidance","指引术","1动作 · 接触（5尺） · 声音、姿势。自愿生物所选一项技能的每次属性检定加1d4，使用后不消失。",0,5,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Enhance Ability","强化属性","1动作 · 接触（5尺） · 声音、姿势。目标所选力量/敏捷/智力/感知/魅力属性的检定具有优势；每升一环增加一目标，各目标可选不同属性。",2,5,4,duration:"专注，至多1小时。"),
        new DirectSpell("Cure Wounds","疗伤术","1动作 · 接触（5尺） · 声音、姿势。治疗2d8+施法属性调整值，每提升1环增加2d8。",1,5,8,healing:true),
        new DirectSpell("Healing Word","治愈真言","附赠动作 · 60尺 · 声音。治疗2d4+施法属性调整值，每提升1环增加2d4。",1,60,4,bonus:true,healing:true),
        new DirectSpell("Spare the Dying","维生术","1动作 · 15尺 · 声音、姿势。稳定生命为0且未死亡的生物。总等级5/11/17时射程为30/60/120尺。",0,15,0,stable:true),
        new DirectSpell("Fire Bolt","火焰箭","1动作 · 120尺 · 声音、姿势。远程法术攻击，命中造成1d10火焰伤害。总等级5/11/17时增加1d10；自然20伤害骰翻倍。",0,120,10,attack:true,damageType:"火焰"),
        new DirectSpell("Sacred Flame","圣火术","1动作 · 60尺 · 声音、姿势。敏捷豁免失败受1d8光耀伤害，成功无伤害。总等级5/11/17时增加1d8；豁免不受半身或四分之三掩护影响。",0,60,8,save:1,damageType:"光耀"),
        new DirectSpell("Hold Person","人类定身术","1动作 · 60尺 · 声音、姿势。仅类人生物：感知豁免失败则麻痹，每个目标回合结束可再次豁免。二环1目标，提升环阶可增加目标。",2,60,0,save:3,control:true),
        new DirectSpell("Inflict Wounds","致伤术","1动作 · 接触（5尺） · 声音、姿势。体质豁免失败受2d10死灵伤害，成功减半向下取整。每提升1环增加1d10。",1,5,10,save:2,damageType:"死灵",baseDice:2,upcastDice:1,halfSave:true),
        new DirectSpell("Power Word Kill","律令死亡","1动作 · 60尺 · 声音。当前生命不超过100的目标直接死亡，否则受到12d12心灵伤害。无需命中或豁免。",9,60,12,damageType:"心灵",baseDice:12),
        new DirectSpell("Bane","灾祸术","1动作 · 30尺 · 声音、姿势。至多3名生物魅力豁免失败后，攻击与豁免每次减1d4；专注1分钟。",1,30,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Hex","脆弱诅咒","附赠动作 · 90尺 · 声音、姿势。攻击检定命中目标额外1d6死灵伤害；选择一项属性，使目标该属性检定具有劣势（非豁免）。专注1小时；二环4小时、三四环8小时、五环以上24小时。",1,90,6,bonus:true,duration:"专注，持续时间由环阶决定。"),
        new DirectSpell("Hunter's Mark","猎人印记","附赠动作 · 90尺 · 声音。攻击检定命中目标额外1d6力场伤害，寻找目标的察觉/求生具有优势。专注1小时；三四环8小时、五环以上24小时。",1,90,6,bonus:true,duration:"专注，持续时间由环阶决定。"),
        new DirectSpell("Mind Sliver","心灵之楔","1动作 · 60尺 · 声音。智力豁免失败受1d6心灵伤害，并在施法者下一回合结束前的下一次豁免减1d4；伤害随总等级强化。",0,60,6,save:4,damageType:"心灵",duration:"非专注，持续1轮。"),
        new DirectSpell("Bless","祝福术","1动作 · 30尺 · 声音、姿势。至多3名生物每次攻击与豁免加1d4，专注至多1分钟；升环可增加目标。",1,30,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Armor of Agathys","黯冰狱铠","附赠动作 · 自身 · 声音、姿势。获得5临时生命，被近战攻击命中时对攻击者造成5寒冷伤害；每升环两者各+5。持续1小时，无临时生命时提前结束，无需专注。",1,0,4,bonus:true,duration:"无需专注。"),
        new DirectSpell("Mass Healing Word","群体治愈真言","附赠动作 · 60尺 · 声音。至多6名可见目标共享2d4+施法属性调整值的治疗；每升1环增加1d4。",3,60,4,bonus:true,healing:true,baseDice:2,upcastDice:1),
        new DirectSpell("Power Word Fortify","律令巩固","1动作 · 60尺 · 声音。为至多6名可见生物分配共计120点临时生命值；不叠加已有临时生命，不视为治疗。",7,60,4),
        new DirectSpell("Aid","援助术","1动作 · 30尺 · 声音、姿势。至多3名目标的当前HP与上限各+5，持续8小时；每升1环额外+5，不叠加同名效果。到期扣回增加的当前HP，最低0。",2,30,4,duration:"非专注，持续8小时。"),
        new DirectSpell("Shield of Faith","虔诚护盾","附赠动作 · 60尺 · 声音、姿势。目标护甲等级+2，专注，至多10分钟。",1,60,4,bonus:true,duration:"专注，至多10分钟。"),
        new DirectSpell("Barkskin","树肤术","附赠动作 · 接触（5尺） · 声音、姿势。自愿目标的最终AC至少为17，持续1小时，无需专注。",2,5,4,bonus:true,duration:"无需专注。"),
        new DirectSpell("Blade Ward","剑刃防护","1动作 · 自身 · 声音、姿势。持续期间，任何生物对你的每次攻击检定都减去独立1d4。专注，至多1分钟。",0,0,4,duration:"专注，至多1分钟。"),
        new DirectSpell("Protection from Energy","防护能量","1动作 · 接触（5尺） · 声音、姿势。自愿生物获得一种能量抗性：强酸、寒冷、火焰、闪电或雷鸣。专注，至多1小时。",3,5,4,duration:"专注，至多1小时。"),
        new DirectSpell("Divine Favor","神恩","附赠动作 · 自身 · 声音、姿势。持续1分钟，武器攻击命中额外1d4光耀伤害；无需专注。",1,0,4,bonus:true,duration:"无需专注。"),
        new DirectSpell("Magic Weapon","魔化武器","附赠动作 · 接触 · 声音、姿势。当前非魔法武器命中与伤害+1，持续1小时；三至五环+2，六环以上+3。再施放时原效果结束，无需专注。",2,0,4,bonus:true,duration:"无需专注。"),
        new DirectSpell("Longstrider","大步奔行","1动作 · 接触（5尺） · 声音、姿势。目标速度+10尺，持续1小时，无需专注；每升1环可额外指定一个目标。",1,5,4,duration:"无需专注。"),
        new DirectSpell("Blight","枯萎术","1动作 · 30尺 · 声音、姿势。体质豁免失败8d8死灵伤害，成功减半；植物生物自动失败。每升1环增加1d8；非生物植物的环境用法暂缓。",4,30,8,save:2,damageType:"死灵",baseDice:8,upcastDice:1,halfSave:true),
        new DirectSpell("Guiding Bolt","光导箭","1动作 · 120尺 · 声音、姿势。远程法术攻击，命中4d6光耀伤害；至施法者下一回合结束，对目标的下一次攻击具有优势。每升1环增加1d6。",1,120,6,attack:true,damageType:"光耀",baseDice:4,upcastDice:1,duration:"非专注，持续1轮。"),
        new DirectSpell("Scorching Ray","灼热射线","1动作 · 120尺 · 声音、姿势。三道射线分别选择目标并进行远程法术攻击，每道命中2d6火焰伤害；每升1环增加一道。",2,120,6,attack:true,damageType:"火焰",baseDice:2),
        new DirectSpell("Thunderclap","鸣雷破","1动作 · 自身5尺光环 · 姿势。范围内生物体质豁免失败受1d6雷鸣伤害，随总等级强化；巨大声响可传至100尺。",0,0,6,save:2,damageType:"雷鸣"),
        new DirectSpell("Word of Radiance","光耀祷词","1动作 · 自身5尺光环 · 声音。选择范围内可见生物，体质豁免失败受1d6光耀伤害，随总等级强化。",0,0,6,save:2,damageType:"光耀"),
        new DirectSpell("Thunderwave","雷鸣波","1动作 · 自身15尺立方 · 声音、姿势。体质豁免失败受2d8雷鸣并被推离10尺，成功伤害减半；每升1环增加1d8。",1,0,8,save:2,damageType:"雷鸣",baseDice:2,upcastDice:1,halfSave:true),
        new DirectSpell("Ray of Frost","冷冻射线","1动作 · 60尺 · 声音、姿势。远程法术攻击，命中1d8寒冷伤害，目标速度降低10尺至施法者下一回合开始；伤害随总等级强化。",0,60,8,attack:true,damageType:"寒冷"),
        new DirectSpell("Shocking Grasp","电爪","1动作 · 接触（5尺） · 声音、姿势。近战法术攻击，命中1d8闪电伤害，目标至其下一回合开始不能借机攻击；伤害随总等级强化。",0,5,8,attack:true,damageType:"闪电",melee:true),
        new DirectSpell("Magic Missile","魔法飞弹","1动作 · 120尺 · 声音、姿势。三枚飞弹自动命中，分别选择目标，每枚独立1d4+1力场伤害并同时结算；每升1环增加一枚，不进行攻击或豁免检定。",1,120,4,damageType:"力场",baseDice:3),
        new DirectSpell("False Life","虚假生命","1动作 · 自身 · 声音、姿势。获得2d4+4临时生命，每升1环增加5点；临时生命不叠加，不计为治疗。",1,0,4,baseDice:2),
        new DirectSpell("Vicious Mockery","恶言相加","1动作 · 60尺 · 声音。选择能看见或听见的生物，目标感知豁免失败受到1d6心灵伤害，且目标在其下一回合结束前的下一次攻击具有劣势。总等级5/11/17时增加1d6。",0,60,6,save:3,damageType:"心灵"),
        new DirectSpell("Chill Touch","颤栗之触","1动作 · 接触（5尺） · 声音、姿势。近战法术攻击，命中造成1d10死灵伤害，目标直至施法者下一回合结束不能恢复生命。总等级5/11/17时增加1d10。",0,5,10,attack:true,damageType:"死灵",melee:true),
        new DirectSpell("Toll the Dead","亡者丧钟","1动作 · 60尺 · 声音、姿势。感知豁免失败受到1d8死灵伤害；目标已损失生命时改用1d12。总等级5/11/17时增加一枚伤害骰。",0,60,8,save:3,damageType:"死灵"),
        new DirectSpell("Poison Spray","毒气喷溅","1动作 · 30尺 · 声音、姿势。远程法术攻击，命中造成1d12毒素伤害。总等级5/11/17时增加1d12；自然20伤害骰翻倍。",0,30,12,attack:true,damageType:"毒素")
    };
    static readonly Dictionary<string, DirectSpell> Index = BuildIndex();

    static Dictionary<string, DirectSpell> BuildIndex()
    {
        var index = new Dictionary<string, DirectSpell>(Available.Length, StringComparer.Ordinal);
        foreach (var spell in Available) index.Add(spell.Name, spell);
        return index;
    }

    public static DirectSpell Find(string name) =>
        name != null && Index.TryGetValue(name, out var spell) ? spell : null;
}
[Serializable] public sealed class SpellMetadata
{
    public string name,chineseName,school,castingTime,range,duration,source,implementation;
    public string[] classes,components;
    public int level;
    public bool concentration;
}
[Serializable] public sealed class SpellMetadataSet
{
    public SpellMetadata[] spells;
    public int count;
    [NonSerialized] Dictionary<string, SpellMetadata> index;

    public SpellMetadata Find(string name)
    {
        if (name == null) return null;
        if (index == null)
        {
            var entries = new Dictionary<string, SpellMetadata>(spells.Length, StringComparer.Ordinal);
            foreach (var spell in spells) entries.Add(spell.name, spell);
            index = entries;
        }
        return index.TryGetValue(name, out var result) ? result : null;
    }
}
