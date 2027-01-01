using UnityEngine;
public sealed partial class TrainingGame
{
    Vector2 summonScroll;
    void DrawSummonMarkers(Rect board)
    {
        foreach(var unit in map.SceneSummons)if(unit.OccupiesSpace){var rect=BodyRect(board,new Vector2Int(unit.X,unit.Y),unit.Spaces);Fill(rect,new Color(.22f,.48f,.25f,.95f));GUI.Label(rect,unit.IsPhantom?(unit.PhantomFading?"散":PhantomFor(unit)?.Seated==true?"骑":"驹"):IsSteed(unit)?(map.RiderMountId==unit.Id?"骑手／驹":"驹"):Undead(unit)!=null?(Undead(unit).Rules.Skeleton?"骷":"尸"):Animated(unit)!=null?"物":unit.CreatureType==12?"植":unit.CreatureType==0?"异":unit.CreatureType==2?"天":unit.CreatureType==3?"构":unit.CreatureType==13?"亡":unit.CreatureType==7?"魔":unit.CreatureType==4?"龙":unit.CreatureType==5?"元":unit.CreatureType==6?"妖":"兽",new GUIStyle(centered){fontSize=Mathf.Max(12,(int)(rect.width*.6f)),normal={textColor=Color.white}});}
    }
    void DrawSummonControl()
    {
        if(combat.Aftermath){panel="aftermath";DrawAftermath();return;}
        if(summonActing||greaseResolving)return;
        bool phase=summonTurns.Active;Surface(new Rect(350,110,900,745),paperTexture);
        if(!phase&&Btn(new Rect(1140,125,90,46),"关闭")){panel="";return;}
        GUILayout.BeginArea(new Rect(375,180,380,650));summonScroll=GUILayout.BeginScrollView(summonScroll);
        GUILayout.Label(phase?"召唤物回合":"召唤物指令",heading);
        GUILayout.Label("协助战斗指令跨回合保留；骑乘时在玩家回合操控坐骑移动、疾走、撤离或闪避。坐骑以心灵感应接受指挥，不需开口。",small);
        if(!FormAllowsVerbalCommands(0))GUILayout.Label("当前形态不能发出口头指令；既有指令继续有效，心灵指令不受影响。",small);
        DrawRidingControls();
        DrawPhantomOrders(phase&&summonTurns.Current!=null?summonTurns.Current.Id:0);
        if(phase&&summonTurns.Current!=null){DrawDiskOrders(summonTurns.Current.Id);DrawOrbControl(summonTurns.Current.Id);}
        foreach(var unit in map.SceneSummons)if(unit.Alive){
            GUILayout.Label(unit.Name+(NativePlant(unit)!=null?" · 中立植物":NeutralUnit(unit.Id)?" · 中立失控":"")+(PassTraceBenefit(unit.Id)?" · 无踪步":"")+(BeaconHope(unit.Id)?" · 希望信标":"")+(MovementFreedom(unit.Id)?" · 行动自如":"")+ForesightStatus(unit.Id)+DuelStatus(unit.Id)+SanctuaryStatus(unit.Id)+EvilGoodStatus(unit.Id)+HypnoticStatus(unit.Id)+EnthrallStatus(unit.Id)+CharmStatus(unit.Id)+AppearanceStatus(unit.Id)+CalmStatus(unit.Id)+(ActorBlinded(unit.Id)?" · 目盲":"")+(unit.Suspended?" · 隔离昏迷":unit.Paralyzed?" · 麻痹":unit.SleepStage==2?" · 昏迷":unit.SleepStage==1?" · 失能":"")+(unit.Prone?" · 倒地":"")+(unit.Restrained?" · 束缚":"")+(ActorFrightened(unit.Id)?" · 恐慌":"")+" · HP "+unit.Hp+" / "+unit.MaxHp+" · 临时生命 "+unit.TemporaryHp+" · AC "+unit.Armor,heading);
            if(unit.IsPhantom)continue;
            var contract=AllyFor(unit);
            if(contract!=null)GUILayout.Label(AllySummary(contract),small);
            if(!phase&&unit.SleepStage>0){bool enabled=GUI.enabled;GUI.enabled=!rolling&&combat.PlayerCanAct&&BattleMap.BodyDistance(map.Player,map.PlayerSpaces,new Vector2Int(unit.X,unit.Y),unit.Spaces)<=5;if(GUILayout.Button("摇醒 "+unit.Name+"（动作）",button)&&combat.TryUseAction()){unit.SleepStage=0;RefreshSleepConcentration();}GUI.enabled=enabled;}
            if(!phase&&unit!=steed){bool old=GUI.enabled;GUI.enabled=!rolling&&combat.PlayerCanAct&&!NeutralUnit(unit.Id)&&(FormAllowsVerbalCommands(0)||Animated(unit)!=null||Undead(unit)!=null&&!Undead(unit).Verbal);
                if(Animated(unit)!=null)GUILayout.Label("更改指令消耗附赠动作，精神传达至500尺内全部活化物件。",small);
                if(Undead(unit)!=null)GUILayout.Label(Undead(unit).Verbal?"更改指令需要口头传达，不消耗动作；旧指令持续有效。":"精神指令距离"+undeadControl.CommandRange(unit.Id)+"尺，更改指令消耗附赠动作。",small);
                bool canCommand=GUI.enabled;
                if(contract!=null&&!contract.Terms.Assist)GUILayout.Label("当前协议未包含协助战斗。",small);
                GUI.enabled=canCommand&&ContractAllowsOrder(unit,SummonCommand.AssistCombat);
                if(GUILayout.Button(unit.Orders.Kind==SummonCommandKind.AssistCombat?"✓ 协助战斗（持续）":"下令：协助战斗",button))IssueSummonVerbalCommand(unit,SummonCommand.AssistCombat);
                GUI.enabled=canCommand&&ContractAllowsOrder(unit,SummonCommand.Dodge);
                if(GUILayout.Button(unit.Orders.Kind==SummonCommandKind.Dodge?"✓ 闪避（持续）":"下令：闪避",button))IssueSummonVerbalCommand(unit,SummonCommand.Dodge);
                GUI.enabled=old;
            }
            if(SnowUnit(unit)&&SnowOrdered)DrawSnowGear();
            if(SnowUnit(unit)&&SnowOrdered||summonTurns.Current==unit||!phase&&!combat.OthersFrozen&&ControlledSteed&&unit==steed){
                DrawBottles(unit.Id);DrawFortReport(unit.Id);DrawPrisonStatus(unit.Id);DrawJarInteraction(unit.Id);
                DrawAnimalExitControl(unit.Id,unit.BonusAvailable&&unit.TurnActive,unit.TryUseBonus);
                DrawNativeLeapControl(unit.Id);
                DrawGlobeControls(unit.Id);
                if(!IsSteed(unit)||!ControlledSteed)DrawSummonWakeOptions(unit);
                if(Undead(unit)!=null&&CurrentBeastBody(unit.Id)==null)DrawUndeadEquipment(Undead(unit));
                DrawVineEscape(unit.Id);
                DrawMazeEscape(unit.Id);
                DrawLookInvestigation(unit.Id);
                DrawMentalCounter(unit.Id);
                DrawDanceEscape(unit.Id);
                if(Laughing(unit.Id))GUILayout.Label("狂笑：倒地／失能，仍可爬行；回合末及受伤重复感知豁免。",small);
                var hitPool=ActorHitDice(unit.Id);GUILayout.Label("生命骰："+hitPool.Remaining+" / "+hitPool.Count+" d"+hitPool.Sides,small);
                if(ResistanceStatus(unit.Id)!="")GUILayout.Label(ResistanceStatus(unit.Id),small);
                if(Befuddled(unit.Id))GUILayout.Label("摧心术 · 不能施法或使用魔法动作",small);
                if(LifeAuraBenefits(unit.Id))GUILayout.Label("生命灵光 · 死灵抗性／保护生命上限",small);
                if(KillerPenalty(unit.Id))GUILayout.Label("魅影杀手 · 攻击及属性检定劣势",small);
                if(Nauseated(unit.Id))GUILayout.Label("臭云中毒：本回合不能动作或附赠动作，仍可移动和反应。",small);
                if(unit.Stunned)GUILayout.Label(StunStatusText(unit.Id),small);else if(PowerStunSpeedZero(unit.Id))GUILayout.Label("律令震慑 · 速度0至施法者下回合",small);
                GUILayout.Label("移动剩余 "+unit.MovementRemaining+"尺 · 动作 "+(unit.ActionAvailable?1:0)+" · 连击剩余 "+unit.AttacksRemaining,small);
                bool old=GUI.enabled;GUI.enabled=!summonActing;
                if(GUILayout.Button((summonTarget==-1?"✓ ":"")+"攻击目标：木桩",button))summonTarget=-1;
                if(GUILayout.Button((summonTarget==0?"✓ ":"")+"攻击目标：玩家",button))summonTarget=0;
                if(IsSteed(unit)&&GUILayout.Button((summonTarget==unit.Id?"✓ ":"")+"能力目标：坐骑自身",button))summonTarget=unit.Id;
                foreach(var other in map.SceneSummons)if(other.Alive&&other.Id!=unit.Id&&GUILayout.Button((summonTarget==other.Id?"✓ ":"")+"目标："+other.Name,button))summonTarget=other.Id;
                DrawFeySpiritStep(unit);
                DrawProfileControl(unit);
                var natural=SummonNaturalAttack(unit);Vector2Int target;int spaces;string name;bool legal=SummonTarget(summonTarget,out target,out spaces,out name)&&BattleMap.BodyDistance(new Vector2Int(unit.X,unit.Y),unit.Spaces,target,spaces)<=(natural!=null?natural.Reach:SnowUnit(unit)?UndeadReach(snow.Gear):Undead(unit)==null?SpiritAttackRange(unit):UndeadReach(Undead(unit)));
                bool attackLegal=!summonActing&&(CurrentBeastBody(unit.Id)==null||natural!=null)&&summonTarget!=unit.Id&&legal&&(!IsSteed(unit)||OtherworldlySteedRules.CanAttack(map.RiderMountId==unit.Id,combat.PlayerHelpless));
                GUI.enabled=attackLegal&&HasteReady(unit.Id);
                if(haste.Active(unit.Id)&&GUILayout.Button("加速 · 攻击一次",button))StartCoroutine(ResolveSpiritAttack(unit,summonTarget,hasteAttack:true));
                GUI.enabled=attackLegal&&(unit.ActionAvailable||unit.AttacksRemaining>0);
                if(GUILayout.Button(legal?(natural!=null?natural.Chinese+natural.AttackName+" · 逐次结算":SnowUnit(unit)?(snow.Gear.Equipped?.Definition.Name??"徒手")+" · 逐次结算":IsSteed(unit)?"异界猛击 · 逐次结算":Undead(unit)!=null?"亡灵攻击 · 逐次结算":Animated(unit)!=null?"活化猛击 · 逐次结算":(SpiritRulesFor(unit)?.StrikeName??"攻击")+" · 逐次结算"):"无法攻击 · 目标不合法或超出触及距离",button))StartCoroutine(ResolveSpiritAttack(unit,summonTarget));
                GUI.enabled=!summonActing&&unit.Prone;if(GUILayout.Button("起身（半速移动）",button))unit.Stand();
                GUI.enabled=!summonActing&&unit.ActionAvailable;if(CanEscapeRestraint(unit.Id)&&(!IsSteed(unit)||!ControlledSteed)&&GUILayout.Button("挣脱束缚（动作）",button))StartCoroutine(EscapeSpiritEntangle(unit));
                if(GUILayout.Button("疾走（动作）",button))unit.Dash();
                if(GUILayout.Button("闪避（动作）",button))unit.Dodge();
                if(GUILayout.Button("撤离（动作）",button))unit.Disengage();
                GUI.enabled=!summonActing;
                DrawAuxiliaryHiding(unit.Id);
                GUI.enabled=!summonActing&&unit.ActionAvailable;
                DrawEnsnaringHelpButton(unit.Id);if(CurrentBeastBody(unit.Id)==null)DrawSteedSpecial(unit);DrawDragonBreathActionButton(unit.Id,"summons");
                GUI.enabled=!summonActing;
                int water=map.WaterCells(new Vector2Int(unit.X,unit.Y),unit.Spaces);
                if(water>0&&UnderIce(unit.Id))GUILayout.Label("冰层阻止升降",small);
                else if(water>0&&GUILayout.Button((unit.Aquatic.Submerged?"浮出水面 · ":"潜入水下 · ")+WaterLayerCost(unit.Id),button)){map.SwitchSummonWaterState(unit.Id,!unit.Aquatic.Submerged);ObserveWaterBreathing();}
                if(phase&&GUILayout.Button("结束召唤物回合",button))summonEndRequested=true;
                GUI.enabled=old;
            }
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
        Rect board=new Rect(800,230,400,400);DrawMap(board,false);
        GUI.Label(new Rect(800,650,400,80),phase||SnowOrdered?"点击绿色格移动；每次确认累计消耗移动力。":"玩家回合发令，结束玩家回合后手动操控。",small);
        var current=phase?summonTurns.Current:SnowOrdered&&(moveSnow||!ControlledSteed)?snow.Unit:!combat.OthersFrozen&&ControlledSteed?steed:null;if(summonActing||current==null)return;
        float size=board.width/map.Size;for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++){var cell=new Vector2Int(x,y);if(map.CanMoveSummon(current.Id,cell))Fill(CellRect(board,cell),new Color(.1f,.6f,.2f,.2f));}
        var e=Event.current;Vector2 pointer=BoardPointer();if(e.type==EventType.MouseDown&&e.button==0&&board.Contains(pointer)){
            var cell=new Vector2Int((int)((pointer.x-board.x)/size),(int)((pointer.y-board.y)/size));
            if(map.CanMoveSummon(current.Id,cell))StartCoroutine(MoveSpiritWithReactions(current,cell));e.Use();
        }
    }
}
