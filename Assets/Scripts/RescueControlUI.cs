using System.Collections;
using UnityEngine;
public sealed partial class TrainingGame
{
    readonly RescueCarrier rescueCarrier=new RescueCarrier();
    string rescueStrength="10",rescueDexterity="10",rescueMaxHp="10",rescueSpeed="30",rescueBody="150",rescueEquipment="0",rescueMessage="选择地图边缘的合法空位入场。";
    bool rescueDropMode;int rescueSize=2;Vector2 rescueScroll;
    readonly string[] rescueOtherAbilities={"10","10","10","10"};
    string rescueProficiency="0";SpeciesProfile rescueSpeciesDraft=new SpeciesProfile();
    int[] RescueAbilityScores(){var values=new int[6];if(!int.TryParse(rescueStrength,out values[0])||!int.TryParse(rescueDexterity,out values[1]))return null;for(int i=0;i<4;i++)if(!int.TryParse(rescueOtherAbilities[i],out values[i+2]))return null;return values;}
    bool RescueConfiguration(out int strength,out int speed,out int body,out int gear)
    {
        strength=speed=body=gear=0;int dexterity,maxHp,proficiency,hitCount;var scores=RescueAbilityScores();if(!ValidHitDiceInput(rescueHitDiceInput,rescueHitDieFace,out hitCount)||scores==null||System.Array.Exists(scores,v=>v<3||v>20)||!ValidateSpeciesDraft(rescueSpeciesDraft)||!int.TryParse(rescueProficiency,out proficiency))return false;
        return int.TryParse(rescueMaxHp,out maxHp)&&maxHp>=1&&int.TryParse(rescueDexterity,out dexterity)&&dexterity>=3&&dexterity<=20&&int.TryParse(rescueStrength,out strength)&&strength>=3&&strength<=20&&int.TryParse(rescueSpeed,out speed)&&speed>=0
            &&int.TryParse(rescueBody,out body)&&body>0&&int.TryParse(rescueEquipment,out gear)&&gear>=0&&EquipmentLoadRules.Allowed(strength,rescueSpeciesDraft.CapacitySize(rescueSize),gear,0);
    }
    void DrawRescueMarker(Rect board)
    {
        if(!map.OnScene(BattleMap.RescueId)||!map.RescuePosition.HasValue)return;DrawRescueStoneSense(board);
        var rect=BodyRect(board,map.RescuePosition.Value,map.RescueSpaces);Fill(rect,new Color(.12f,.5f,.31f,.9f));
        GUI.Label(rect,"援",new GUIStyle(centered){fontSize=Mathf.Max(12,(int)(rect.width*.6f)),normal={textColor=Color.white}});
    }
    void DrawRescueControl()
    {
        Surface(new Rect(350,110,900,745),paperTexture);if(Btn(new Rect(1140,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,185,390,630));rescueScroll=GUILayout.BeginScrollView(rescueScroll);
        if(RescueTurnAllowed&&map.RescuePosition.HasValue){DrawOrbControl(BattleMap.RescueId);DrawDiskOrders(BattleMap.RescueId);DrawPhantomOrders(BattleMap.RescueId);}
        GUILayout.Label("救援搬运者",heading);if(Laughing(BattleMap.RescueId))GUILayout.Label("狂笑：倒地／失能，不能自行起身，仍可爬行。",small);if(ResistanceStatus(BattleMap.RescueId)!="")GUILayout.Label(ResistanceStatus(BattleMap.RescueId),small);if(Nauseated(BattleMap.RescueId))GUILayout.Label("臭云中毒：不能动作或附赠动作，仍可移动和反应。",small);DrawAftermathPhaseControls();GUILayout.Label("从地图边缘入场；点击地图中的合法目标格移动。资源属于救援者。",small);
        bool old=GUI.enabled;GUI.enabled=!rolling&&combat.Aftermath&&PlayerTurnAllowed&&!map.RescuePosition.HasValue;
        GUILayout.Label("具体种类（可选）",small);rescueKind=GUILayout.TextField(rescueKind,40);
        rescueCarrier.NativeToTraining=GUILayout.Toggle(rescueCarrier.NativeToTraining,"原生于训练场位面",label);
        GUILayout.Label("力量（3～20整数）",small);rescueStrength=IntegerField(rescueStrength,false);
        GUILayout.Label("敏捷（3～20整数，豁免无熟练）",small);rescueDexterity=IntegerField(rescueDexterity,false);
        for(int i=0;i<4;i++){GUILayout.Label(PlayerAttributes.Names[i+2]+"（3～20整数）",small);rescueOtherAbilities[i]=IntegerField(rescueOtherAbilities[i],false);}
        GUILayout.Label("熟练加值（整数，允许负数；特性次数最低0）",small);rescueProficiency=IntegerField(rescueProficiency,true);
        DrawSpeciesConfiguration(rescueSpeciesDraft,false,false);
        if(rescueSpeciesDraft.Kind!=Species2024.None){rescueSize=rescueSpeciesDraft.BodySize;rescueSpeed=rescueSpeciesDraft.Speed.ToString();}
        DrawHitDiceFields(ref rescueHitDiceInput,ref rescueHitDieFace);
        GUILayout.Label("基础最大HP（至少1的整数，另加种族HP）",small);rescueMaxHp=IntegerField(rescueMaxHp,false);
        bool customBody=rescueSpeciesDraft.Kind==Species2024.None;GUI.enabled=GUI.enabled&&customBody;
        GUILayout.Label("体型",small);rescueSize=GUILayout.SelectionGrid(rescueSize,CreatureProfile.SizeNames,3,new GUIStyle(button){fontSize=15,fixedHeight=32});
        GUILayout.Label("移动力（非负整数尺）",small);rescueSpeed=IntegerField(rescueSpeed,false);GUI.enabled=old&&!rolling&&combat.Aftermath&&PlayerTurnAllowed&&!map.RescuePosition.HasValue;
        GUILayout.Label("体重（正整数磅）",small);rescueBody=IntegerField(rescueBody,false);
        GUILayout.Label("装备总重（非负整数磅）",small);rescueEquipment=IntegerField(rescueEquipment,false);
        GUI.enabled=old;
        if(map.RescuePosition.HasValue){
            DrawBottles(BattleMap.RescueId);DrawGraves(BattleMap.RescueId);DrawFortReport(BattleMap.RescueId);DrawPrisonStatus(BattleMap.RescueId);DrawJarInteraction(BattleMap.RescueId);
            DrawAnimalExitControl(BattleMap.RescueId,rescueCarrier.Conscious&&rescueCarrier.TurnActive&&rescueCarrier.BonusActionAvailable,rescueCarrier.TryUseBonusAction);
            DrawNativeLeapControl(BattleMap.RescueId);
            DrawEnsnaringHelpButton(BattleMap.RescueId);DrawDragonBreathActionButton(BattleMap.RescueId,"rescue");DrawRescueLifeControls();DrawRescueCargoControls();DrawRescueSpeciesActions();DrawRescueWaterLayer();
            if(LifeAuraBenefits(BattleMap.RescueId))GUILayout.Label("生命灵光 · 死灵抗性／保护生命上限",small);
            DrawAuxiliaryHiding(BattleMap.RescueId);
            DrawActorRestDice(BattleMap.RescueId);GUILayout.Label("HP "+rescueCarrier.Hp+" / "+rescueCarrier.MaxHp, label);
            GUILayout.Label("动作 "+rescueCarrier.ActionsRemaining+" · 剩余移动 "+rescueCarrier.MovementRemaining+"尺 · 当前速度 "+rescueCarrier.EffectiveSpeed+"尺",label);
            GUI.enabled=!rolling&&combat.Aftermath&&rescueCarrier.TurnActive&&rescueCarrier.ActionsRemaining>0;
            if(GUILayout.Button("疾走（1动作）",button))rescueCarrier.Dash();
            GUI.enabled=!rolling&&combat.Aftermath&&rescueCarrier.TurnActive&&rescueCarrier.Prone&&!rescueCarrier.ConditionProne;
            if(GUILayout.Button("起身（半速移动）",button))rescueCarrier.Stand();
            GUI.enabled=!rolling&&combat.Aftermath;

            GUI.enabled=old;
        }
        GUILayout.Label(rescueMessage,small);GUILayout.EndScrollView();GUILayout.EndArea();
        var board=new Rect(800,250,400,400);Surface(new Rect(795,245,410,410),paperTexture);
        float size=board.width/map.Size;int strength,speed,body,gear;bool config=RescueConfiguration(out strength,out speed,out body,out gear);
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){
            var cell=new Vector2Int(x,y);var rect=CellRect(board,cell);
            Fill(rect,map.IsWater(cell)?new Color(.06f,.38f,.62f,.58f):new Color(.5f,.35f,.12f,.12f));
            bool legal=map.RescuePosition.HasValue?RescueTurnAllowed&&(rescueDropMode?map.CanDropRescueCorpse(cell):map.CanMoveRescue(cell)&&rescueCarrier.CanMove(map.RescueMovementCost(cell))):PlayerTurnAllowed&&config&&map.CanDeployRescue(cell,CreatureProfile.SpacesForSize(rescueSize),true);
            if(legal)Fill(rect,new Color(.1f,.65f,.25f,.25f));
        }
        for(int i=0;i<=map.Size;i++){Fill(new Rect(board.x+i*size,board.y,1,board.height),new Color(.3f,.2f,.1f,.5f));Fill(new Rect(board.x,board.y+i*size,board.width,1),new Color(.3f,.2f,.1f,.5f));}
        if(map.BodyPresent(0)&&!map.IsContained(true)&&!map.IsCarried(true))Token(BodyRect(board,map.Player,map.PlayerSpaces),true);
        if(map.BodyPresent(-1)&&!map.IsContained(false)&&!map.IsCarried(false))Token(BodyRect(board,map.Monster,map.MonsterSpaces),false);
        DrawFlamingSphereMap(board);DrawCloudDaggersArea(board);DrawWebArea(board);DrawRetainedRemains(board);DrawRescueMarker(board);DrawSharedPositions(board);
        var e=Event.current;var point=BoardPointer();
        if(!rolling&&combat.Aftermath&&e.type==EventType.MouseDown&&e.button==0&&board.Contains(point)){
            var cell=new Vector2Int((int)((point.x-board.x)/size),(int)((point.y-board.y)/size));
            if(!map.RescuePosition.HasValue){
                if(PlayerTurnAllowed&&config&&map.CanDeployRescue(cell,CreatureProfile.SpacesForSize(rescueSize),true)&&rescueCarrier.ConfigureProfile(RescueAbilityScores(),rescueSpeciesDraft,int.Parse(rescueProficiency),rescueSize,speed,body,gear,int.Parse(rescueMaxHp))&&map.DeployRescue(cell,CreatureProfile.SpacesForSize(rescueSize),true)){
                    rescueHitDice.Configure(int.Parse(rescueHitDiceInput),HitDicePool.Faces[rescueHitDieFace]);
                    rescueMessage="救援者已入场，结束玩家回合后开始救援者回合。";
                    history.Insert(0,"救援搬运者从地图边缘入场，力量"+strength+"，敏捷"+rescueCarrier.Dexterity+"，移动力"+speed+"尺。");
                }else rescueMessage="不能入场：请检查配置，选择边缘且能容纳完整占地的空位。";
            }else if(!RescueTurnAllowed){rescueMessage="请先结束玩家回合。";}else if(rescueDropMode){if(rescueCarrier.Drop(()=>map.DropRescueCorpse(cell))){rescueDropMode=false;rescueMessage="对象已放在所选合法占地，未消耗动作。";}else rescueMessage="此处无法放下完整占地，请另选绿色位置。";}
            else if(map.CanMoveRescue(cell)&&rescueCarrier.CanMove(map.RescueMovementCost(cell)))StartCoroutine(MoveRescueThroughGrease(cell));
            else rescueMessage="移动失败：距离超出额度、占地冲突或路径被阻挡。";
            e.Use();
        }
        GUI.Label(new Rect(800,665,400,60),"绿色格可入场或移动；绿色“援”为救援者。",small);
    }
    void DrawRescueCargoControls()
    {
        bool old=GUI.enabled;
        if(rescueCarrier.Load.Loaded){
            GUILayout.Label((rescueCarrier.Load.Dragging?"拖行":"肩扛")+"："+(rescueCarrier.Load.TargetId==0?"玩家":rescueCarrier.Load.TargetId==-1?"木桩":map.Remains.Find(rescueCarrier.Load.TargetId.Value)?.Name??"旧躯体")+"，总重 "+WeightUnits.Format(rescueCarrier.Load.WeightOunces),small);
            GUI.enabled=!rolling&&rescueCarrier.TurnActive;
            if(GUILayout.Button(rescueDropMode?"取消放置选择":"放下搬运对象（免费）",button))rescueDropMode=!rescueDropMode;
        }else foreach(bool player in new[]{true,false}){
            var weight=player?PlayerTransportWeight():monsterWeight.Weight;bool dead=(player?combat.PlayerDead:combat.Hp==0)||Feigning(player?0:-1);
            foreach(bool drag in new[]{false,true}){
                bool fits=CarryingRules.CanCarryOunces(rescueCarrier.Strength,rescueCarrier.CarryingSize,rescueCarrier.EquipmentOunces,0)&&weight.Known&&(drag?CarryingRules.CanDragOunces(rescueCarrier.Strength,rescueCarrier.CarryingSize,weight.TotalOunces):CarryingRules.CanCarryOunces(rescueCarrier.Strength,rescueCarrier.CarryingSize,rescueCarrier.EquipmentOunces,weight.TotalOunces));
                GUI.enabled=!rolling&&dead&&map.CanAttachRescueCorpse(player,drag)&&rescueCarrier.ActionsRemaining>0&&fits;
                if(GUILayout.Button((drag?"拖行":"肩扛")+(player?"玩家":"木桩")+"（遗体／假死者，1动作）",button)){
                    if(rescueCarrier.PickUp(player?0:-1,dead,weight,drag)&&map.AttachRescueCorpse(player,drag)){
                        rescueMessage="已开始"+(drag?"拖行":"肩扛")+"，消耗救援者1个动作。";history.Insert(0,rescueMessage);
                    }
                }
            }
        }
        GUI.enabled=old;DrawRescueRetainedCargo();
    }
    IEnumerator NextRescueTurn(){if(RescueTurnAllowed)yield return EndAftermathTurn();}
}
