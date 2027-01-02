using UnityEngine;

public sealed partial class TrainingGame
{
    readonly BattleMap map=new BattleMap();
    int draggingToken=-1,dragControl;
    Vector2 dragOffset;
    string deploymentMessage="拖动蓝色玩家与红色木桩，选择不同格子。";
    void BeginDeployment() {ResetSubclassUses();ResetUndeadFollowers();ResetRestResources();lightAttacksThisTurn.Clear();map.Unlock();thunderwaveTargeting=false;spellTargeting=false;spellCenterChosen=false;tacticalMovement=false;reactionPending=false;page="deployment";panel="";draggingToken=-1;}
    Vector2 BoardPointer() {return GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(Input.mousePosition.x,Screen.height-Input.mousePosition.y,0));}
    Rect CellRect(Rect board,Vector2Int cell) {float size=board.width/map.Size;return new Rect(board.x+cell.x*size,board.y+cell.y*size,size,size);}
    Rect BodyRect(Rect board,Vector2Int anchor,int spaces){var rect=CellRect(board,anchor);rect.width*=spaces;rect.height*=spaces;return rect;}
    void Token(Rect rect,bool player,bool preview=false)
    {
        Fill(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),player?new Color(.12f,.34f,.46f,.95f):new Color(.55f,.13f,.07f,.95f));
        if(rect.width>=30)GUI.DrawTexture(rect,player?miniatures.Player:miniatures.Monster,ScaleMode.ScaleToFit);
        else GUI.Label(rect,player?"人":"桩",new GUIStyle(centered){fontSize=Mathf.Max(10,(int)(rect.width*.65f)),normal={textColor=Color.white}});
    }
    string movementMessage="拖动玩家棋子移动。";
    int terrainBrush;
    void DrawMap(Rect board,bool allowDrag)
    {
        if(StoneInside&&map.SceneOf(0)==map.Scene){
            Fill(board,new Color(.17f,.14f,.12f));
            GUI.Label(board,"融身入石中\n无法看见外界\n可在法术面板选择离开",centered);
            return;
        }
        bool moving=page=="battle" && map.Locked;
        Surface(new Rect(board.x-5,board.y-5,board.width+10,board.height+10),paperTexture);
        float size=board.width/map.Size;
        for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++) {
            var rect=new Rect(board.x+x*size,board.y+y*size,size,size);
            if((x+y)%2==0)Fill(rect,new Color(.32f,.21f,.09f,.10f));
            if(map.IsWater(new Vector2Int(x,y)))Fill(rect,new Color(.06f,.38f,.62f,.58f));
            if(moving && allowDrag && map.CanMoveTo(new Vector2Int(x,y),tacticalMovement))Fill(rect,new Color(.12f,.40f,.26f,.16f));
        }
        for(int i=0;i<=map.Size;i++) {
            Fill(new Rect(board.x+i*size,board.y,1,board.height),new Color(.32f,.21f,.09f,.45f));
            Fill(new Rect(board.x,board.y+i*size,board.width,1),new Color(.32f,.21f,.09f,.45f));
        }
        DrawTreeTerrain(board);
        DrawVisionMap(board);DrawInscriptionMap(board);DrawVessels(board);DrawSupplyMarkers(board);DrawFeastMap(board);DrawCraftMap(board);DrawPotMap(board);DrawShellMap(board);
        DrawDetectionMap(board);
        DrawMonsterArea(board);
        DrawSilenceMap(board);
        if(page=="deployment"&&terrainBrush>0&&panel==""&&!rolling){
            var paintEvent=Event.current;var pointer=BoardPointer();
            if(board.Contains(pointer)&&(paintEvent.type==EventType.MouseDown||paintEvent.type==EventType.MouseDrag)&&paintEvent.button==0){
                var cell=new Vector2Int((int)((pointer.x-board.x)/size),(int)((pointer.y-board.y)/size));
                if(terrainBrush>=3)
                    deploymentMessage=PaintTree(cell)?terrainBrush==4?"已移除树木标记。":"已标记"+treeMarkers[(map.Selected,cell)].Label:"请填写树种，在陆地格标记。";
                else if(map.SetWater(cell,terrainBrush==1))
                {
                    if(terrainBrush==1)treeMarkers.Remove((map.Selected,cell));
                    deploymentMessage=terrainBrush==1?"已涂绘水域格。":"已恢复陆地格。";
                }
                paintEvent.Use();
            }
        }
        DrawAnimalShapesPreview(board);DrawFireStormPreview(board);DrawMeteorPreview(board);DrawFlameStrikePreview(board);DrawVolleyPreview(board);DrawIceStormArea(board);DrawSlowArea(board);DrawConfusionArea(board);DrawProjectedImages(board);DrawWonderMarkers(board);DrawWave(board);DrawStormWeather(board);DrawQuake(board);DrawHut(board);DrawFixedGlobe(board);DrawAntimagic(board);DrawGateMarkers(board);DrawLooseGear(board);DrawForceMarkers(board);DrawHandMarker(board);DrawGlobeAreas(board);DrawPathOnMap(board);DrawWardMap(board);DrawForbidMap(board);DrawHallowMap(board);DrawGroundOverlay(board);DrawFortMap(board);DrawPrisonMap(board);if(soulJar!=null&&!soulJar.Position.Holder.HasValue&&soulJar.Position.Scene==map.Scene)GUI.Label(CellRect(board,soulJar.Position.Cell),"壶",centered);DrawPhantasmMarker(board);DrawVitriolicSpherePreview(board);DrawAuraVitalityArea(board);DrawSpikeGrowthArea(board);DrawEntangleArea(board);DrawGreaseArea(board);
        if(breathResolving)DrawBreathArea(board,activeBreath,activeBreathCaster);
        if(burningPreview)DrawBreathArea(board,burningTemplate,burningSource);
        var playerRect=BodyRect(board,map.Player,map.PlayerSpaces);var monsterRect=BodyRect(board,map.Monster,map.MonsterSpaces);
        if(monsterMoving)monsterRect=new Rect(board.x+monsterVisualCell.x*size,board.y+monsterVisualCell.y*size,size*map.MonsterSpaces,size*map.MonsterSpaces);
        if(map.OnScene(0)&&draggingToken!=0&&!map.IsContained(true)&&!map.IsCarried(true))Token(playerRect,true);
        if(LocationKnown(0,-1)&&map.OnScene(-1)&&draggingToken!=1&&!map.IsContained(false)&&!map.IsCarried(false))Token(monsterRect,false);
        if(map.HasContainedCreature)GUI.Label(new Rect(board.x,board.y+board.height+4,board.width,30),map.IsContained(true)?"玩家被吞咽 · 随木桩移动":"木桩被吞咽 · 随玩家移动",centered);
        DrawHypnoticArea(board);DrawBlackTentaclesArea(board);DrawCalmArea(board);DrawHadarArea(board);DrawFeyShadows(board);DrawCordonMap(board);DrawSummonBeastPreview(board);DrawSpiritProfilePreview(board);DrawAnimationPreview(board);DrawMoonbeamArea(board);if(VineActive&&vine.Scene==map.Scene)GUI.Label(CellRect(board,vine.Cell),"藤",small);DrawMindAreas(board);DrawRadianceStorm(board);DrawPillarMap(board);DrawElementMap(board);DrawMinorAura(board);DrawHounds(board);DrawFaithGuards(board);DrawWalls(board);DrawWoodlandArea(board);DrawInsectArea(board);DrawCloudkillArea(board);DrawGustArea(board);DrawStinkingCloudArea(board);DrawGuardianArea(board);DrawSleetStormArea(board);DrawCallLightningMap(board);DrawAnimalPackMap(board);DrawSpiritualWeaponMap(board);DrawFlamingSphereMap(board);DrawCloudDaggersArea(board);DrawWebArea(board);DrawSpeciesSenseMap(board);DrawFaerieFireMap(board);
        DrawRetainedRemains(board);DrawGroundWeapons(board);DrawRescueMarker(board);
        DrawSummonMarkers(board);DrawDancingLightsMap(board);DrawObjectLightMap(board);DrawSensorMap(board);DrawContinualFlames(board);DrawFeignStatus(board);DrawStarryMap(board);DrawSharedPositions(board);DrawFrozenRemainsMap(board);
        if(!allowDrag || (map.Locked&&!moving)||(page=="deployment"&&terrainBrush>0))return;
        int id=GUIUtility.GetControlID(23891,FocusType.Passive);
        var e=Event.current;Vector2 point=BoardPointer();
        bool playerCanDrag=map.OnScene(0)&&!combat.PlayerBanished&&!map.IsContained(true)&&!map.IsCarried(true)&&playerRect.Contains(point)&&(!moving||map.MovementBudget(tacticalMovement)>0);
        if(e.type==EventType.MouseDown && e.button==0 && (playerCanDrag||(!moving&&monsterRect.Contains(point)))) {
            draggingToken=playerCanDrag?0:1;var grabbed=playerCanDrag?playerRect:monsterRect;dragOffset=new Vector2((point.x-grabbed.x)/size,(point.y-grabbed.y)/size);dragControl=id;GUIUtility.hotControl=id;e.Use();
        }
        if(draggingToken>=0) {
            var cell=new Vector2Int(Mathf.RoundToInt((point.x-board.x)/size-dragOffset.x),Mathf.RoundToInt((point.y-board.y)/size-dragOffset.y));
            int spaces=draggingToken==0?map.PlayerSpaces:map.MonsterSpaces;
            bool inside=board.Contains(point);
            bool legal=moving?inside&&map.CanMoveTo(cell,tacticalMovement):inside&&map.CanPlace(draggingToken==0,cell);
            if(inside)Fill(BodyRect(board,cell,spaces),legal?new Color(.1f,.55f,.2f,.4f):new Color(.8f,.05f,.02f,.4f));
            Token(new Rect(point.x-dragOffset.x*size,point.y-dragOffset.y*size,size*spaces,size*spaces),draggingToken==0,true);
            if(moving) {
                int cost=map.PlayerMovementCost(cell);
                movementMessage=cost==int.MaxValue?"不可移动：完整占地超出地图。":"本次消耗 "+cost+" 尺移动力\n距回合起点 "+BattleMap.FeetBetween(map.RoundStartPlayer,cell)+" 尺\n移动后剩余 "+(map.MovementBudget(tacticalMovement)-cost)+" 尺\n"+(legal?"松手对齐占地网格":"不可移动到此位置");
            }
            if(e.type==EventType.MouseDrag)e.Use();
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape) {draggingToken=-1;GUIUtility.hotControl=0;movementMessage="已取消本次移动。";e.Use();return;}
            if(e.type==EventType.MouseUp && e.button==0) {
                bool valid=inside&&(moving?map.CanMoveTo(cell,tacticalMovement):map.Place(draggingToken==0,cell));
                if(moving) {
                    movementMessage=valid?"确认移动……":"移动取消：超出当前额度、越界或目标格被占据。";
                    if(valid)RequestPlayerMove(cell,tacticalMovement);
                }else deploymentMessage=valid?"位置已更新，可以继续拖动或开始战斗。":"该位置不可用：必须在地图内，且双方占地不能重叠。";
                draggingToken=-1;if(GUIUtility.hotControl==dragControl)GUIUtility.hotControl=0;e.Use();
            }
        }
    }
    void DrawDeployment()
    {
        GUI.Label(new Rect(500,22,600,50),"选择地图与初始位置",lightTitle);
        if(Btn(new Rect(35,25,250,48),"← 酒馆桌面",!rolling&&draggingToken<0))page="home";
        DrawCard(true);DrawCard(false);
        Surface(new Rect(365,105,870,750),paperTexture);
        for(int i=0;i<3;i++)if(Btn(new Rect(390+i*275,125,255,46),(map.Selected==i?"✓ ":"")+BattleMap.Names[i]+" · "+BattleMap.Sizes[i]+"×"+BattleMap.Sizes[i],!rolling&&panel==""&&draggingToken<0))map.Select(i);
        GUI.Label(new Rect(390,180,820,40),"每格 5 尺 · 距离 "+map.DistanceFeet+" 尺 · 玩家占地 "+map.PlayerSpaces+"×"+map.PlayerSpaces+"，木桩 "+map.MonsterSpaces+"×"+map.MonsterSpaces+"格",centered);
        DrawMap(new Rect(550,225,500,500),!rolling&&panel=="");
        bool editTerrain=!rolling&&panel==""&&draggingToken<0;
        if(Btn(new Rect(390,245,140,48),(terrainBrush==0?"✓ ":"")+"移动棋子",editTerrain))terrainBrush=0;
        if(Btn(new Rect(390,305,140,48),(terrainBrush==1?"✓ ":"")+"涂绘水域",editTerrain))terrainBrush=1;
        if(Btn(new Rect(390,365,140,48),(terrainBrush==2?"✓ ":"")+"涂绘陆地",editTerrain))terrainBrush=2;
        if(Btn(new Rect(390,425,140,48),"清空水域",editTerrain))map.ClearWater();
        DrawTreeBrush(editTerrain);
        GUI.Label(new Rect(390,735,820,35),deploymentMessage,centered);
        if(Btn(new Rect(590,787,420,48),"开始战斗 · 锁定位置",!rolling&&panel==""&&draggingToken<0)) {
            if(map.Lock()){PrepareSurvey();map.StartMonsterMovementTurn(combat.MonsterSpeed);page="battle";history.Insert(0,"部署完成："+BattleMap.Names[map.Selected]+"，玩家占地左上格("+(map.Player.x+1)+","+(map.Player.y+1)+")，木桩占地左上格("+(map.Monster.x+1)+","+(map.Monster.y+1)+")，距离 "+map.DistanceFeet+" 尺。");}
        }
        if(panel!="")DrawPanel();
    }
}
