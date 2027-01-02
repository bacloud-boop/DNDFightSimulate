using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    Transform transform=>throw new NotSupportedException();
    GameObject gameObject=>throw new NotSupportedException();
    Coroutine StartCoroutine(IEnumerator flow)=>throw new NotSupportedException();
    readonly Queue<int> results = new Queue<int>();
    static readonly Queue<int> packetTests=new Queue<int>();
    internal static int PacketTestDie(int min,int max)
    {
        int value=packetTests.Dequeue();
        AssertHide(value>=min&&value<max,"packet die out of range");
        return value;
    }
    int TestDie(int min,int max)
    {
        int result=results.Dequeue();
        AssertHide(result>=min && result<max,"invalid test roll");
        return result;
    }
    static void AssertHide(bool value,string message){if(!value)throw new Exception(message);}
    void RunHide(IEnumerator flow)
    {
        if(flow is WaitForSecondsRealtime||flow.GetType().Name.Contains("<PresentRoll>")||flow.GetType().Name.Contains("<AnimateMonsterMovement>"))return;
        int steps=0;
        while(flow.MoveNext()){
            AssertHide(++steps<100000,"unhandled prompt: "+flow.GetType().Name);
            if(flow.Current is IEnumerator nested)RunHide(nested);
        }
    }
    static void CheckThoughts()
    {
        var g=MindGame();
        g.vision.BaseLight=2;
        AssertHide(!g.CanReadThought(-1),"unseen thoughts require initial detection");
        g.CastThoughts(5,g.CaptureThoughts(0));
        AssertHide(g.CanReadThought(-1)&&!g.CanReadThought(-1,false)&&g.ThoughtError(1,true)!="","sensing, no double use or new cast carryover");
        g.worldRounds++;
        g.surfaceThought="北门";
        g.RunHide(g.ContinueThoughts(1));
        AssertHide(g.FocusedOn(-1)&&!g.CanResistProbe(-1)&&!g.combat.ActionAvailable&&
            g.reading.Report.Contains("北门"),"study surface of unseen target");
        g.combat.EndRound(false);g.worldRounds++;
        g.deepThought="守门";
        g.results.Enqueue(1);
        g.RunHide(g.ContinueThoughts(2));
        AssertHide(g.CanResistProbe(-1)&&g.reading.Report.Contains("守门"),"failed wisdom save allows insight");
        g.results.Enqueue(20);
        g.RunHide(g.ResistThoughtProbe(-1));
        AssertHide(!g.IsConcentrating&&!g.combat.MonsterActionAvailable,"arcana ends focus");
        g=MindGame();
        g.CastThoughts(5,g.CaptureThoughts(1));
        g.worldRounds++;
        g.results.Enqueue(20);
        g.RunHide(g.ContinueThoughts(2));
        AssertHide(!g.IsConcentrating&&!g.combat.ActionAvailable,"deep save success");
        g=MindGame();
        g.CastThoughts(5,g.CaptureThoughts(1));
        g.worldRounds+=2;
        AssertHide(g.ThoughtError(2,true)!=""&&g.combat.ActionAvailable,"missed probe window");
        g.thinkingActors[-1]=(g.FriendsIdentity(-1),false);
        g.RunHide(g.ContinueThoughts(0));
        AssertHide(g.reading.Detected.Count==0&&!g.FocusedOn(-1),"no eligible mind");
        g.thinkingActors.Clear();
        g.mindWards[-1]=(g.FriendsIdentity(-1),600);
        AssertHide(!g.CanReadThought(-1),"mind blank");
        g=WallGame();
        AssertHide(!g.ThoughtInRange(-1),"thought range");
    }
    static void CheckInterview()
    {
        var g=MindGame();
        AssertHide(!g.InterviewRange(-1),"living target");
        g.combat.ApplyDamage(g.combat.MaxHp);
        g.monsterCorpse.Observe(true,9,0);
        long generation=g.monsterCorpse.Generation;
        AssertHide(g.DeadSpeechError()=="","reachable corpse");
        g.CastDeadSpeech(-1,false,generation);
        AssertHide(!g.RecentInterview(-1),"no mouth");
        g.CastDeadSpeech(-1,true,generation);
        var talk=g.interviews[-1];
        talk.SharedLanguage=false;talk.Question="姓名";
        AssertHide(!g.CanAskCorpse(talk),"no common language");
        g.CastLanguage(false,0);
        AssertHide(g.CanAskCorpse(talk),"tongues supports interview");
        for(int i=0;i<6;i++){talk.Question="问题";g.AskCorpse(talk);}
        AssertHide(talk.Questions==5&&!g.InterviewActive(talk),"at most five questions");
        g.worldRounds=DeadSpeechLock-1;
        g.CastDeadSpeech(-1,true,generation);
        AssertHide(g.interviews[-1]==talk,"locked for ten days");
        g.worldRounds++;
        g.CastDeadSpeech(-1,true,generation);
        talk=g.interviews[-1];
        AssertHide(g.InterviewActive(talk)&&talk.Questions==0,"exact ten day boundary");
        g.worldRounds+=100;
        AssertHide(!g.InterviewActive(talk),"ten minutes");
        g.monsterCorpse.Clear();
        g.monsterCorpse.Observe(true,13,g.worldRounds);
        g.CastDeadSpeech(-1,true,g.monsterCorpse.Generation);
        AssertHide(!g.RecentInterview(-1),"new corpse and undead immunity");
        g=WallGame();g.monsterCorpse.Observe(true,9,0);
        AssertHide(!g.InterviewRange(-1),"out of reach");
        Console.WriteLine("PASS: Speak with Dead eligibility, language, question count, duration and lockout");
    }
    static void CheckLanguages()
    {
        var g=MindGame();
        AssertHide(g.TonguesTarget(-1)&&g.TonguesTarget(0)&&!g.UnderstandsSpeech(0,-1,false,true,false),"no shared language");
        g.CastLanguage(false,0);
        AssertHide(g.UnderstandsSpeech(0,-1,false,true,false)&&g.UnderstandsSpeech(-1,0,false,true,false),"translation in both directions");
        AssertHide(!g.UnderstandsSpeech(0,-1,false,false,false),"audience has no languages");
        g.silence.Begin(0,0,0);
        AssertHide(!g.UnderstandsSpeech(0,-1,false,true,false)&&g.UnderstandsSpeech(0,-1,true,true,false),"signs work through silence");
        g.worldRounds=600;
        AssertHide(!g.TonguesActive(0)&&!g.UnderstandsSpeech(-1,0,true,true,false),"tongues timeout");
        g=WallGame();
        AssertHide(!g.TonguesTarget(-1),"touch range");
        g.monsterProfile.TryApply(1,2);
        g.CastLanguage(true,0);
        AssertHide(g.AnimalConversation(-1)&&g.UnderstandsSpeech(0,-1,false,false,false)&&
            !g.UnderstandsSpeech(0,-1,true,false,false),"speak with animals is verbal");
        g.steedRules=new OtherworldlySteedRules(2,(SteedKind)0);
        var ally=g.steed=g.steedRules.CreateUnit(7);
        AssertHide(g.map.AddSummon(ally,new Vector2Int(5,0)),"witnessed mount");
        g.ObserveBeasts();
        AssertHide(g.sightings.Exists(s=>s.Observer==-1&&s.Subject==7),"beast observation");
        g.AskAnimal(-1);
        AssertHide(g.history[0].Contains("异界坐骑")&&g.combat.ActionAvailable,"last sighting");
        g.results.Enqueue(17);g.results.Enqueue(18);
        g.RunHide(g.InfluenceAnimal(-1,17,1,10));
        AssertHide(!g.combat.ActionAvailable&&g.results.Count==0&&g.history[0].Contains("成功"),"friendly influence consumes action");
        g.worldRounds=100;
        AssertHide(!g.AnimalConversation(-1),"animal speech expires");
        g.map.SetActorScene(7,1);g.worldRounds=14400;g.ObserveBeasts();
        AssertHide(!g.sightings.Exists(s=>s.Observer==-1&&s.Subject==7),"one day memory");
        Console.WriteLine("PASS: language, gestures, speech, perception history and animal influence");
    }
    static void CheckLinks()
    {
        var g=WallGame();
        g.messageText="守住北门";g.replyText="收到";
        AssertHide(g.CommunicationError(WhisperSpell)=="","whisper range");
        var draft=g.CaptureCommunication(WhisperSpell);
        g.messageText="第二条";
        g.RunHide(g.CastCommunication(draft));
        AssertHide(g.history[0].Contains("收到")&&g.history[1].Contains("守住北门"),"snapshot and immediate whisper");
        g.silence.Begin(4,0,0);
        AssertHide(g.CommunicationError(WhisperSpell)!="","silence blocks whisper");
        AssertHide(g.CommunicationError(SendingSpell)!="","unknown target");
        g.metContact=true;
        g.messageText=new string('甲',26);
        AssertHide(g.CommunicationError(SendingSpell)!=""&&SendingWords("go now! 城门")==4,"25 word cap");
        g.messageText="前往南门";g.blockSending=true;
        AssertHide(g.CommunicationError(SendingSpell)=="","described target");
        g.map.SetActorScene(-1,1);
        g.results.Enqueue(1);
        g.RunHide(g.CastCommunication(g.CaptureCommunication(SendingSpell)));
        AssertHide(!g.SendingBlocked(-1)&&g.history[0].Contains("未能"),"failed delivery cannot block");
        g.results.Enqueue(2);
        g.RunHide(g.CastCommunication(g.CaptureCommunication(SendingSpell)));
        AssertHide(g.SendingBlocked(-1)&&g.results.Count==0,"5 percent failure boundary");
        g.RunHide(g.CastCommunication(g.CaptureCommunication(SendingSpell)));
        AssertHide(g.history[0].Contains("屏蔽"),"block before cross plane roll");
        g.worldRounds+=4800;
        AssertHide(!g.SendingBlocked(-1),"block expires");
        g.map.SetActorScene(-1,0);
        g.bondGroup.Add(-1);
        AssertHide(g.CommunicationError(GroupLinkSpell)!="","bond limited to 30 feet");
        g=MindGame();
        g.bondGroup.Add(-1);
        AssertHide(g.CommunicationError(GroupLinkSpell)=="","bond valid");
        g.RunHide(g.CastCommunication(g.CaptureCommunication(GroupLinkSpell)));
        g.consentLink=true;
        AssertHide(g.CommunicationError(MindLinkSpell)!="","pair requires familiarity");
        g.knownMonster=true;
        AssertHide(g.CommunicationError(MindLinkSpell)=="","familiar and willing");
        g.RunHide(g.CastCommunication(g.CaptureCommunication(MindLinkSpell)));
        var bond=g.channels[0];var pair=g.channels[1];
        AssertHide(pair.Until==14400&&bond.Until==600&&g.BodyAura(-1).Contains("预言"),"duration and school");
        g.silence.Begin(0,0,0);
        pair.Draft="图像";pair.Mode=1;
        g.Transmit(pair);
        AssertHide(pair.Draft==""&&g.history[0].Contains("图像")&&g.combat.ActionAvailable,"telepathy ignores silence");
        g.map.SetActorScene(-1,1);g.RefreshChannels();
        bond.Draft="位置";
        AssertHide(g.channels.Count==1&&!g.CanTransmit(bond),"plane separation ends pair, suspends bond");
        g.map.SetActorScene(-1,0);
        AssertHide(g.CanTransmit(bond),"bond resumes");
        g.worldRounds=600;g.RefreshChannels();
        AssertHide(g.channels.Count==0&&!g.CanTransmit(bond),"expiry");
        Console.WriteLine("PASS: whisper, sending, interplanar delivery, blocks and telepathic channels");
    }
    static void CheckLandscape()
    {
        var g=WallGame(true);
        g.visionColumn="6";g.visionRow="1";g.terrainLook=1;
        AssertHide(g.LandscapeError()=="","valid terrain origin");
        var image=g.CaptureLandscape();
        g.RunHide(g.CastLandscape(image,5));
        AssertHide(image.Land.Cells.Count==300&&image.Land.Covers(g.map.Monster,1)&&!image.Land.Covers(g.map.Player,1)&&
            g.map.IsWater(new Vector2Int(4,1))&&!g.map.IsWater(g.map.Monster),"terrain bounded and no real water edits");
        AssertHide(!g.RecognizesImage(-1,image)&&g.CanStudyImage(-1,image)&&!g.IsConcentrating,"no auto reveal on subtle contact");
        g.results.Enqueue(20);
        g.RunHide(g.StudyImage(-1,image));
        AssertHide(g.RecognizesImage(-1,image)&&!g.combat.MonsterActionAvailable&&!g.MoveImage(image,g.map.Player,""),"study reveals fixed landscape");
        g.worldRounds=14400;g.RefreshImages();
        AssertHide(g.projections.Count==0,"landscape expires in one day");
        g.terrainObvious=true;g.terrainCorner=1;
        image=g.CaptureLandscape();g.RunHide(g.CastLandscape(image,5));
        AssertHide(image.Land.Cells.Count==120&&!g.RecognizesImage(-1,image),"opposite direction");
        g.ObserveImageContact(-1,g.map.Monster,new Vector2Int(5,0),1,false);
        AssertHide(g.RecognizesImage(-1,image),"obvious tactile mismatch");
    }
    static void CheckWritingAndLore()
    {
        var g=OrderGame();
        g.scriptBody="渡口";g.substituteText=true;g.scriptDecoy="山谷";g.scriptLanguage="通用语";
        AssertHide(g.LetterError()!="","decoy requires known language");
        g.knownScriptLanguage=true;g.scriptHand="圆体";
        AssertHide(g.LetterError()=="","valid script");
        var letter=g.CaptureLetter();
        g.designatedReaders.Add(-1);
        var authorized=g.CaptureLetter();
        g.RunHide(g.WriteLetter(letter));g.RunHide(g.WriteLetter(authorized));
        AssertHide(g.ReadLetter(letter,0)=="渡口"&&g.ReadLetter(authorized,-1)=="渡口"&&
            g.ReadLetter(letter,-1).Contains("山谷"),"recipient list captured separately");
        g.senses.TrueSeeing(false,0);
        AssertHide(g.ReadLetter(letter,-1)=="渡口","true sight reads original");
        g.worldRounds=144000;
        AssertHide(g.ReadLetter(letter,-1)=="渡口","original remains after natural expiry");
        g.ResetLetters();
        AssertHide(g.letters.Count==0,"letters reset");
        g=OrderGame();
        g.StartMinuteCasting(LegendName,()=>g.ResolveLegend("ancient archive",true),minutes:10);
        var clock=g.minuteCast.Clock;
        AssertHide(clock.Finish==100&&g.minuteCast.Required==100,"ten minutes");
        for(int i=1;i<100;i++)AssertHide(clock.Continue(i+1,i),"maintain Legend Lore");
        g.worldRounds=99;g.RunHide(g.FinishMinuteCasting());
        AssertHide(g.oracleSessions.Count==0,"early completion prevented");
        g.worldRounds=100;g.RunHide(g.FinishMinuteCasting());
        AssertHide(!g.IsConcentrating&&g.oracleSessions.Count==1&&g.RecordOracleAnswer(g.oracleSessions[0],"archive history"),"one lore result");
        g.RunHide(g.ResolveLegend("unknown",false));
        AssertHide(g.oracleSessions.Count==0&&g.history[0].Contains("长号"),"no lore for unknown subject");
    }
    static void CheckPerformances()
    {
        var g=WallGame();
        g.imageSize=6;g.visionColumn="1";g.visionRow="1";g.imageDescription="石门";g.imageSound="隆隆声";
        g.cueRounds="51";
        AssertHide(g.PerformanceError(false)!="","program time cap");
        g.cueRounds="50";
        AssertHide(g.PerformanceError(false)=="","maximum program");
        var effect=g.CapturePerformance(false);
        g.PlaceProgram(effect,5);
        AssertHide(g.projections.Count==0&&!g.IsConcentrating,"dormant until triggered");
        AssertHide(!g.CueReaches(effect,Cue.Movement,1,new Vector2Int(4,0),1)&&
            !g.CueReaches(effect,Cue.Movement,0,new Vector2Int(12,0),1)&&
            g.CueReaches(effect,Cue.Movement,0,new Vector2Int(11,0),1),"30 feet from edge and same scene");
        AssertHide(g.map.MoveMonster(new Vector2Int(7,0))&&g.projections.Count==1&&effect.Ends==50,"movement starts performance");
        AssertHide(!g.MoveImage(effect.Image,g.map.Player,"other")&&g.combat.ActionAvailable,"cannot rewrite a script");
        g.worldRounds=50;g.RefreshImages();
        AssertHide(g.projections.Count==0&&effect.Ready==150,"disappears for 10 minutes");
        g.worldRounds=149;
        AssertHide(!g.StartPerformance(effect,Cue.Movement,0,g.map.Monster,1),"still dormant");
        g.worldRounds++;
        AssertHide(g.StartPerformance(effect,Cue.Movement,0,g.map.Monster,1)&&g.projections.Count==1,"re-armed");
        g.ResetImages();
        AssertHide(g.performances.Count==0&&g.projections.Count==0,"reset clears triggers");
        g=OrderGame();g.PrepareSurvey();
        var gear=g.observations.Find(t=>t.Item);
        AssertHide(gear!=null,"real equipment for Magic Mouth");
        g.mouthItem=gear.Id;g.cueMode=1;g.cueRounds="100";g.imageSound=new string('声',26);
        AssertHide(g.PerformanceError(true)!="","mouth word limit");
        g.imageSound="请止步";
        AssertHide(g.PerformanceError(true)=="","visible mouth item");
        var mouth=g.CapturePerformance(true);
        g.RunHide(g.PlaceMouth(mouth));
        g.silence.Begin(0,0,0);g.CueSpeech(-1);
        AssertHide(mouth.Ends==0&&g.ObjectAura(mouth.Object).Contains("幻术"),"silence prevents sound trigger");
        g.silence.Clear();g.HiddenVoice(-1,GeasName);
        AssertHide(mouth.Ends==100&&g.history[0].Contains("请止步"),"voice starts message");
        g.worldRounds=100;g.RefreshImages();
        AssertHide(g.performances.Count==0&&!g.ObjectAura(mouth.Object).Contains("幻术"),"one-shot expires");
        g.mouthRepeats=true;g.cueRounds="1";g.cueMode=3;g.cueCondition="银铃响起";
        mouth=g.CapturePerformance(true);
        g.RunHide(g.PlaceMouth(mouth));
        AssertHide(g.StartPerformance(mouth,Cue.Sound,0,g.map.Monster,1)&&!g.StartPerformance(mouth,Cue.Sound,0,g.map.Monster,1),"no overlapping playback");
        g.worldRounds++;g.RefreshImages();
        AssertHide(g.performances.Count==1&&g.StartPerformance(mouth,Cue.Sound,0,g.map.Monster,1),"repeating mouth");
    }
    static void CheckDoubles()
    {
        var g=WallGame();
        g.InitializeInvisibilityEvents();
        var image=g.CaptureDouble(true);
        g.CastDouble(image,5);
        AssertHide(g.senses.Invisible(true,0)&&g.SensorHears(-1)&&g.sensor.Double==image&&
            image.Cell==g.map.Player&&!g.DamageProjection(image),"Mislead creates an invulnerable double");
        g.BreakOrdinaryInvisibility(true,"施法",0);
        AssertHide(g.senses.Invisible(true,0),"casting Mislead does not immediately reveal its caster");
        g.combat.ApplyDamage(1);
        AssertHide(!g.senses.Invisible(true,0)&&g.focusedImage==image&&g.IsConcentrating,"damage ends only invisibility");
        g.map.SetPlayerSpeed(20);
        AssertHide(!g.ActThroughDouble(image,new Vector2Int(9,0),"","")&&g.combat.MagicActionAvailable,"double respects twice speed");
        AssertHide(g.ActThroughDouble(image,new Vector2Int(8,0),"挥手","停")&&!g.combat.MagicActionAvailable&&
            g.sensor.Cell==image.Cell&&g.map.Player==Vector2Int.zero,"double moves without moving caster");
        g.EndConcentration("test");
        AssertHide(g.sensor==null&&g.projections.Count==0,"stop double and senses");
        g=WallGame();
        var wall=new WallGeometry("Wall of Ice"){Expires=500};
        wall.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,4));g.walls.Add(wall);
        g.visionColumn="6";g.visionRow="1";
        AssertHide(g.DoubleError(false)!="","unseen Project Image point");
        g.walls.Clear();g.ObservePlaces();g.walls.Add(wall);
        AssertHide(g.DoubleError(false)==""&&!g.PlayerSeesMonster,"remembered point behind wall");
        image=g.CaptureDouble(false);
        g.CastDouble(image,5);
        AssertHide(g.SensorHears(-1)&&g.PlayerSeesMonster&&g.WallAttackBlocked(0,-1,spell:true)&&
            image.Expires==14400,"projection grants senses but not a clear path");
        AssertHide(!g.ActThroughDouble(image,new Vector2Int(18,0),"","")&&
            g.ActThroughDouble(image,new Vector2Int(17,0),"",""),"projected movement capped at 60");
        AssertHide(g.RecognizesImage(-1,image)&&g.IsConcentrating,"contact reveals without ending");
        AssertHide(g.DamageProjection(image)&&!g.SensorReady&&g.projections.Count==0&&!g.IsConcentrating,"damage ends Project Image");
    }
    static void CheckImages()
    {
        var g=WallGame();
        g.visionColumn="5";g.visionRow="1";g.imageDescription="石壁";g.imageOpaque=true;
        AssertHide(g.ImageError(MinorImage,0)==""&&g.MonsterSeesPlayer,"legal projection");
        var first=g.ImageDraft(MinorImage);
        g.CastImage(first,5,0);
        AssertHide(!g.MonsterSeesPlayer&&g.PlayerSeesMonster&&!g.IsConcentrating,"opaque illusion observer");
        AssertHide(!g.ImageBlocksSight(-1,0,2.5,40,2.5)&&!g.WallAttackBlocked(-1,0),"grazing ray and no solid cover");
        g.results.Enqueue(20);g.RunHide(g.StudyImage(-1,first));
        AssertHide(g.MonsterSeesPlayer&&!g.combat.MonsterActionAvailable&&g.results.Count==0,"study reveals without ending");
        g.minorMode=1;g.imageSound="钟声";
        var audio=g.ImageDraft(MinorImage);
        g.CastImage(audio,5,0);
        AssertHide(g.projections.Count==1&&g.HearsImage(-1,audio)&&g.MonsterSeesPlayer,"recast replaces old projection");
        g.silence.Begin(5,0,0);
        AssertHide(!g.HearsImage(-1,audio),"silence blocks projected sound");
        g.worldRounds=10;g.RefreshImages();
        AssertHide(g.projections.Count==0,"minor illusion expires");
        g.imageSize=3;
        var silent=g.ImageDraft(SilentImage);
        g.CastImage(silent,5,1);
        AssertHide(g.IsConcentrating&&silent.Size==3&&!g.MonsterSeesPlayer,"silent image");
        AssertHide(!g.MoveImage(silent,new Vector2Int(19,19),"")&&g.combat.ActionAvailable,"invalid move costs nothing");
        AssertHide(g.MoveImage(silent,new Vector2Int(3,0),"木门")&&!g.combat.ActionAvailable&&silent.Description=="木门","magic action move");
        g.ObserveImageContact(-1,new Vector2Int(8,0),new Vector2Int(2,0),1,false);
        AssertHide(g.RecognizesImage(-1,silent)&&g.MonsterSeesPlayer,"physical contact along path");
        g.imageSize=4;g.visionColumn="8";g.visionRow="2";
        var major=g.ImageDraft(MajorImage);
        g.CastImage(major,5,4);
        AssertHide(g.focusedImage==silent&&major.Size==4&&major.Expires==long.MaxValue,"upcast needs no concentration");
        g.EndConcentration("test");g.worldRounds=1000;g.RefreshImages();
        AssertHide(g.projections.Count==1&&g.projections[0]==major&&ImageFocus(MajorImage,3)&&!ImageFocus(MajorImage,4),"permanent survives");
        g.ResetImages();
        AssertHide(g.projections.Count==0,"battle reset");
        Console.WriteLine("PASS: projections, perception, investigation, sound, movement, duration and concentration");
    }
    static void CheckConfusion()
    {
        var g=MindGame();
        var point=new Vector2Int(4,0);
        AssertHide(!g.ConfusionTargets(point,4).Contains(-1)&&g.ConfusionTargets(point,5).Contains(-1)&&
            !g.ConfusionTargets(point,5).Contains(0)&&g.ConfusionTargets(point,6).Contains(0),"confusion radius");
        g.results.Enqueue(1);g.results.Enqueue(1);
        g.RunHide(g.CastConfusion(point,5,6));
        AssertHide(g.Confused(-1)&&g.Confused(0)&&!g.combat.PlayerReactionAvailable&&!g.combat.MonsterReactionAvailable&&
            !g.combat.BonusActionAvailable&&!g.combat.MonsterBonusActionAvailable,"confusion resource locks");
        g.results.Enqueue(9);
        var turn=new CommandResolution();
        g.RunHide(g.FollowCommand(-1,turn));
        AssertHide(!turn.Consumed&&g.combat.MonsterActionAvailable&&!g.combat.MonsterBonusActionAvailable,"free turn still lacks bonus");
        g.RunHide(g.FollowConfusion(-1,turn));
        AssertHide(g.results.Count==0,"one roll per turn");
        g.results.Enqueue(20);
        g.RunHide(g.EndDaggersTurn(0));
        AssertHide(!g.Confused(0)&&g.Confused(-1)&&g.combat.PlayerReactionAvailable&&g.IsConcentrating,"only one recovers");
        g.terrainTurn++;
        g.combat.BlockOpportunity(true);
        g.map.StartMonsterMovementTurn(10);
        g.results.Enqueue(1);g.results.Enqueue(2);
        turn=new CommandResolution();
        g.RunHide(g.FollowCommand(-1,turn));
        AssertHide(turn.Consumed&&g.map.Monster==new Vector2Int(3,0)&&g.map.MonsterMovementRemaining==0,"random east movement");
        g.terrainTurn++;g.results.Enqueue(3);
        turn=new CommandResolution();
        g.RunHide(g.FollowCommand(-1,turn));
        AssertHide(turn.Consumed&&g.map.Monster==new Vector2Int(3,0),"confused does nothing");
        g.terrainTurn++;g.results.Enqueue(7);
        turn=new CommandResolution();
        g.RunHide(g.FollowCommand(-1,turn));
        AssertHide(turn.Consumed&&g.map.Monster==new Vector2Int(3,0),"no random target in reach");
        g.results.Enqueue(20);
        g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(!g.Confused(-1)&&!g.IsConcentrating&&g.combat.MonsterBonusActionAvailable,"last confusion save ends focus");
        g=MindGame();
        g.steedRules=new OtherworldlySteedRules(2,(SteedKind)0);
        var unit=g.steed=g.steedRules.CreateUnit(8);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(2,0)),"confusion random victim");
        g.results.Enqueue(1);
        g.RunHide(g.CastConfusion(point,5,4));
        AssertHide(g.Confused(8)&&!unit.ReactionAvailable,"confused summon");
        AssertHide(g.ConfusionVictim(-1,0)&&g.ConfusionVictim(-1,8)&&!g.ConfusionVictim(-1,-1),"random victims include allies but not self");
        g.EndConcentration("test");
        AssertHide(!g.Confused(8),"confusion cleanup");
        g=WallGame();
        g.steedRules=new OtherworldlySteedRules(2,(SteedKind)0);
        unit=g.steed=g.steedRules.CreateUnit(8);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(0,1))&&g.ConfusionVictim(0,8),"ally is the only melee victim");
        int hp=unit.Hp,monsterHp=g.combat.Hp;
        unit.IntrinsicResistance=type=>true;
        g.results.Enqueue(2);
        g.RunHide(g.StrikeAlliedSummon(unit));
        AssertHide(unit.Hp==hp&&g.results.Count==0,"summon AC");
        g.results.Enqueue(20);g.results.Enqueue(3);g.results.Enqueue(5);
        g.RunHide(g.ConfusionStrike(0));
        AssertHide(unit.Hp==hp-4&&g.combat.Hp==monsterHp&&!g.combat.ActionAvailable&&g.results.Count==0,
            "one action and critical damage halved by actual target resistance");
        Console.WriteLine("PASS: Confusion area, constraints, turn rolls, friendly fire, AC, resistance and expiry");
    }
    static void CheckAppearances()
    {
        var g=MindGame();
        g.selfAppearance.Description="蓝袍学者";
        AssertHide(g.AppearanceError(true)!="","confirm limb arrangement");
        g.selfAppearance.Anatomy=true;
        var snapshot=g.CaptureLooks(true);
        g.selfAppearance.Description="changed";
        int spaces=g.map.PlayerSpaces;
        g.RunHide(g.CastAppearance(true,5,snapshot));
        var effect=g.VisibleLook(0);
        AssertHide(effect.Look.Description=="蓝袍学者"&&effect.Expires==600&&!g.IsConcentrating&&
            g.map.PlayerSpaces==spaces&&g.BodyAura(0).Contains("幻术"),"self disguise snapshot and aura");
        g.investigateLooks=true;
        g.results.Enqueue(20);
        g.RunHide(g.MonsterExamineLook());
        AssertHide(!g.combat.MonsterActionAvailable&&g.RecognizesLook(-1,effect)&&g.VisibleLook(0)==effect,"investigate without dispelling");
        g.seemingChoices[0]=new IllusionChoice{Actor=0,Willing=true,Anatomy=true,Height=2,Description="高个佣兵"};
        g.seemingChoices[-1]=new IllusionChoice{Actor=-1,Willing=false,Anatomy=true,Description="旅者"};
        AssertHide(g.AppearanceError(false)=="","valid seeming");
        g.results.Enqueue(20);
        g.RunHide(g.CastAppearance(false,5,g.CaptureLooks(false)));
        AssertHide(g.VisibleLook(-1)==null&&g.VisibleLook(0).Expires==4800&&!g.RecognizesLook(-1,g.VisibleLook(0)),"willing target, successful resistance and new illusion");
        g.senses.TrueSeeing(false,g.worldRounds);
        AssertHide(g.RecognizesLook(-1,g.VisibleLook(0)),"truesight");
        g.seemingChoices.Remove(0);
        g.results.Enqueue(1);
        g.RunHide(g.CastAppearance(false,5,g.CaptureLooks(false)));
        AssertHide(g.VisibleLook(-1)!=null&&g.results.Count==0,"failed charisma save");
        g.worldRounds=600;g.RefreshAppearances();
        AssertHide(g.appearances.Count==2&&!g.RecognizesLook(-1,g.VisibleLook(0)),"shorter illusion and truesight expire");
        g.worldRounds=4800;g.RefreshAppearances();
        AssertHide(g.appearances.Count==0&&g.AppearanceStatus(0)=="","seeming expires");
    }
    static void CheckCrown()
    {
        var g=MindGame();
        g.results.Enqueue(1);
        g.RunHide(g.CastCrown(-1,5));
        AssertHide(g.CrownActive(-1)&&!g.CrownNeedsAction&&g.MonsterAvoidsTarget(0),"crown first turn");
        g.NoteCharmDamage(-1,0,1);
        AssertHide(g.CrownActive(-1)&&!g.PendingDamageEffects,"crown persists through damage");
        g.RunHide(g.FollowCrown(-1));
        AssertHide(g.combat.MonsterActionAvailable&&!g.crownPrompt,"no target permits normal action");
        var ally=new SummonedUnit(8,"ally",20,10,30,1,1);
        AssertHide(g.map.AddSummon(ally,new Vector2Int(2,0)),"adjacent melee target");
        var attack=g.FollowCrown(-1);
        AssertHide(attack.MoveNext()&&g.crownPrompt&&g.crownChoices.Count==1&&g.crownChoices[0]==8,"choose only legal victim");
        g.crownChoice=0;
        g.RunHide(attack);
        AssertHide(g.combat.MonsterActionAvailable&&!g.crownPrompt,"decline forced attack");
        attack=g.FollowCrown(-1);
        AssertHide(attack.MoveNext(),"another prompt");
        g.crownChoice=1;
        AssertHide(attack.MoveNext()&&!g.combat.MonsterActionAvailable&&attack.Current is IEnumerator,"forced strike spends action");
        g.results.Enqueue(1);
        g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(g.results.Count==0&&g.CrownActive(-1)&&!g.CrownSaveAvailable(-1),"single crown end save");
        long expiration=g.crown.Expires;
        g.worldRounds++;
        AssertHide(g.CanMaintainCrown,"subsequent turn maintenance");
        g.MaintainCrown();
        AssertHide(!g.CrownNeedsAction&&!g.combat.MagicActionAvailable&&g.crown.Expires==expiration,"maintain consumes action without refreshing duration");
        g.FinishCrownMaintenance();
        g.terrainTurn++;
        g.results.Enqueue(20);
        g.RunHide(g.EndDaggersTurn(-1));
        AssertHide(g.crown==null&&!g.IsConcentrating,"successful crown repeat");
        g.results.Enqueue(1);
        g.RunHide(g.CastCrown(-1,5));
        g.worldRounds++;
        g.FinishCrownMaintenance();
        AssertHide(g.crown==null&&!g.IsConcentrating,"skipped maintenance");
    }
    static void CheckDomination()
    {
        var beast=DominationRules[0];var person=DominationRules[1];var monster=DominationRules[2];
        AssertHide(beast.Rounds(4)==10&&beast.Rounds(5)==100&&beast.Rounds(6)==600&&beast.Rounds(7)==4800&&
            person.Rounds(5)==10&&person.Rounds(6)==100&&person.Rounds(7)==600&&person.Rounds(9)==4800&&
            monster.Rounds(8)==600&&monster.Rounds(9)==4800,"domination scaling");
        var g=MindGame();
        AssertHide(!g.DominationTarget(beast,-1)&&g.DominationTarget(person,-1)&&g.DominationTarget(monster,-1),"domination types");
        g.results.Enqueue(1);g.results.Enqueue(20);
        g.RunHide(g.CastDomination(person,-1,5,5,true));
        AssertHide(!g.IsConcentrating&&g.results.Count==0,"fighting grants advantage");
        g.results.Enqueue(1);
        g.RunHide(g.CastDomination(person,-1,5,5,false));
        AssertHide(g.Dominated(-1)&&g.MonsterAvoidsTarget(0)&&!g.MindVictimAllowed(-1,0),"dominated target cannot attack caster");
        var turn=new CommandResolution();
        g.RunHide(g.FollowCommand(-1,turn));
        AssertHide(turn.Consumed&&g.combat.MonsterDodging,"protect self without instructions");
        g.SendOrder(MindOrder.Move,cell:new Vector2Int(5,0));
        AssertHide(g.dominationOrder==MindOrder.Move&&g.combat.BonusActionAvailable,"free mind order");
        g.combat.BlockOpportunity(true);
        for(int i=0;i<2;i++){
            g.combat.StartMonsterTurn(false);g.map.StartMonsterMovementTurn(10);
            turn=new CommandResolution();
            g.RunHide(g.FollowCommand(-1,turn));
            AssertHide(turn.Consumed&&g.map.Monster==new Vector2Int(3+i*2,0),"multi-turn order");
        }
        AssertHide(g.dominationOrder==MindOrder.Defend,"order complete");
        AssertHide(g.SpendOrderReaction(-1)&&!g.combat.PlayerReactionAvailable&&!g.CanOrderReaction(-1),"commander reaction cost");
        g.NoteCharmDamage(-1,0,0);
        AssertHide(g.dominationSaves.Count==0,"zero damage");
        g.NoteCharmDamage(-1,0,3);g.NoteCharmDamage(-1,null,1);g.NoteCharmDamage(-1,0,1);
        AssertHide(g.Dominated(-1)&&g.dominationSaves.Count==3,"one save per damaging event");
        g.results.Enqueue(1);g.results.Enqueue(1);g.results.Enqueue(20);g.results.Enqueue(1);
        g.RunHide(g.DrainDamageEffects());
        AssertHide(g.results.Count==0&&!g.IsConcentrating&&!g.Dominated(-1)&&!g.PendingDamageEffects,"repeat save and stale queue");
        g.results.Enqueue(1);
        g.RunHide(g.CastDomination(monster,-1,5,9,false));
        g.worldRounds+=4800;
        g.RefreshDomination();
        AssertHide(!g.IsConcentrating&&!g.CharmedBy(-1,0),"domination expires");
    }
    static void CheckCompulsion()
    {
        var detour=FearRoute.Plan(4,0,3,(a,b)=>a==0&&b!=4?int.MaxValue:1,
            c=>10*(c%4)-c/4,(a,b)=>0,c=>true,c=>c%4);
        AssertHide(detour.Count==3&&detour[0]==4&&detour[2]==2,"compulsion can sidestep an obstruction");
        var g=MindGame();
        AssertHide(g.CompulsionError()=="","compulsion target");
        g.results.Enqueue(1);
        g.RunHide(g.CastCompulsion(5,new List<int>{-1}));
        AssertHide(g.CompelledNow(-1)&&!g.CompulsionPending(-1)&&g.combat.BonusActionAvailable,"charm without direction");
        g.NoteCharmDamage(-1,0,4);
        AssertHide(g.CharmedBy(-1,0)&&!g.CharmFriendly(-1,0),"damage does not break compulsion");
        g.DirectCompulsion(4);
        g.DirectCompulsion(6);
        AssertHide(!g.combat.BonusActionAvailable&&g.compelledMoves[-1]==new Vector2Int(1,0),"one direction per bonus action");
        g.combat.BlockOpportunity(true);
        g.combat.StartMonsterTurn(false);
        g.map.StartMonsterMovementTurn(15);
        g.results.Enqueue(20);
        var turn=new CommandResolution();
        g.RunHide(g.FollowCommand(-1,turn));
        AssertHide(g.map.Monster==new Vector2Int(4,0)&&g.map.MonsterMovementRemaining==0,"compelled movement");
        AssertHide(!turn.Consumed&&g.combat.MonsterActionAvailable&&g.combat.MonsterBonusActionAvailable,"compulsion preserves actions");
        AssertHide(!g.CompelledNow(-1)&&!g.IsConcentrating&&g.results.Count==0,"success ends the last effect");

        g=MindGame();
        g.results.Enqueue(1);g.results.Enqueue(1);
        g.RunHide(g.CastCompulsion(5,new List<int>{-1,0}));
        AssertHide(g.compelled.Count==2,"independent compulsion saves");
        g.DirectCompulsion(6);
        g.combat.BlockOpportunity(true);
        g.map.StartMonsterMovementTurn(10);
        g.results.Enqueue(20);
        g.RunHide(g.FollowCompulsion(-1));
        AssertHide(g.CompulsionPending(0)&&!g.CompelledNow(-1)&&g.IsConcentrating,"successful save only releases that target");
        g.worldRounds+=10;
        g.RefreshCompulsion();
        AssertHide(!g.IsConcentrating&&g.compelledMoves.Count==0&&!g.CharmedBy(0,0),"compulsion expires");
    }
    static void CheckOracles()
    {
        var g=OrderGame();
        g.oracleText="向前探索";g.oracleMinutes="30";
        AssertHide(g.OracleError(AuguryName)=="","Augury 30 minutes");
        var q=g.CaptureOracle();
        g.oracleMinutes="31";
        AssertHide(g.OracleError(AuguryName)!=""&&g.OracleError(DivinationName)=="","Augury time window");
        g.oracleMinutes="10080";
        AssertHide(g.OracleError(DivinationName)=="","Divination seven days");
        g.oracleMinutes="10081";
        AssertHide(g.OracleError(DivinationName)!="","Divination outside seven days");
        g.BeginOracle(AuguryName,q);
        g.EndConcentration("test");
        AssertHide(g.minuteCast==null&&g.SilenceQuarters(AuguryName)==0,"interruption not counted");
        g.RunHide(g.ResolveOracle(AuguryName,q));
        var reply=g.oracleSessions[0];
        AssertHide(g.RecordOracleAnswer(reply,"吉")&&!g.RecordOracleAnswer(reply,"凶"),"one omen");
        g.results.Enqueue(1);
        g.RunHide(g.ResolveOracle(AuguryName,q));
        AssertHide(g.oracleSessions.Count==0&&g.SilenceQuarters(AuguryName)==2,"25 percent no answer");
        g.results.Enqueue(3);
        g.RunHide(g.ResolveOracle(AuguryName,q));
        AssertHide(g.oracleSessions.Count==1,"50 percent answered");
        g.results.Enqueue(3);
        g.RunHide(g.ResolveOracle(AuguryName,q));g.RunHide(g.ResolveOracle(AuguryName,q));
        AssertHide(g.oracleSessions.Count==1&&g.SilenceQuarters(AuguryName)==4&&g.results.Count==0,"75 then 100 percent silence");
        g.RunHide(g.ResolveOracle(DivinationName,q));
        AssertHide(g.oracleSessions.Count==2&&g.SilenceQuarters(DivinationName)==1,"separate counters");
        g.RunHide(g.ResolveOracle(CommuneName,null));
        var session=g.oracleSessions[2];
        for(int i=0;i<3;i++){
            session.Question="第"+i+"问";
            AssertHide(g.RecordOracleAnswer(session,"是"),"Commune question");
        }
        AssertHide(!g.oracleSessions.Contains(session),"three answers");
        g.results.Enqueue(20);
        g.RunHide(g.ResolveOracle(ContactName,null));
        session=g.oracleSessions[2];session.Question="test";
        AssertHide(session.Remaining==5&&g.RecordOracleAnswer(session,"yes"),"five questions");
        g.worldRounds=10;session.Question="late";
        AssertHide(!g.RecordOracleAnswer(session,"yes"),"contact timeout");
        for(int i=0;i<2;i++){
            g.combat.GrantPlayerTemporaryHp(6);
            g.results.Enqueue(1);
            for(int die=0;die<6;die++)g.results.Enqueue(1);
            g.RunHide(g.ResolveOracle(ContactName,null));
            AssertHide(g.combat.PlayerTemporaryHp==0&&g.combat.ConditionIncapacitated(true)&&
                !g.combat.MagicActionAvailable&&!g.combat.PlayerReactionAvailable&&g.results.Count==0,"contact 6d6 and incapacitation");
            if(i==0)g.ApplyGreaterRestoration(0,RestorationChoice.Contact);else g.RestoreOracleUses();
            AssertHide(g.combat.MagicActionAvailable&&g.combat.PlayerReactionAvailable,"restoration or rest ends contact penalty");
        }
        AssertHide(g.SilenceQuarters(AuguryName)==0&&g.SilenceQuarters(DivinationName)==0,"rest resets all counters");
    }
    static TrainingGame OrderGame()
    {
        var g=MindGame();
        g.spellMetadata=new SpellMetadataSet{spells=new[]{new SpellMetadata{name=GeasName,components=new[]{"声音"}}}};
        g.orderText="守在原地";
        g.orderAchievable=true;
        return g;
    }
    static void CastGeasRounds(TrainingGame g,int slot)
    {
        AssertHide(g.OrderError(GeasName,slot)==""&&g.combat.TryUseMagicAction(),"Geas prerequisites");
        g.BeginGeas(g.CaptureOrder(GeasName),5,slot);
        for(int i=1;i<=10;i++){
            AssertHide(g.minuteCast!=null&&g.minuteCast.Clock.Actions==i&&!g.CanContinueMinute()&&
                !g.combat.MagicActionAvailable,"Geas payment "+i);
            g.EndMinuteCastingTurn();
            g.combat.EndRound();g.worldRounds++;
            if(i<10)g.RunHide(g.ContinueMinute());
        }
        g.RunHide(g.FinishMinuteCasting());
        AssertHide(!g.IsConcentrating&&g.minuteCast==null&&!g.rolling,"Geas channel complete");
    }
    static void CheckOrders()
    {
        var g=OrderGame();
        g.BeginGeas(g.CaptureOrder(GeasName),5,5);
        g.combat.EndRound();g.worldRounds++;
        g.EndMinuteCastingTurn();
        AssertHide(!g.IsConcentrating&&g.minuteCast==null,"missed magic action cancels");
        g=OrderGame();g.orderLanguage[-1]=1;
        AssertHide(g.OrderError(SingleSuggestion,2)!="","language barrier");
        CastGeasRounds(g,5);
        AssertHide(g.spokenOrders.Count==0,"unintelligible Geas auto save");
        g=OrderGame();g.orderFatal=true;
        CastGeasRounds(g,5);
        AssertHide(!g.CharmedBy(-1,0),"fatal Geas ends");
        g=OrderGame();g.results.Enqueue(20);
        CastGeasRounds(g,5);
        AssertHide(!g.CharmedBy(-1,0)&&g.results.Count==0,"Geas wisdom success");
        g=OrderGame();g.results.Enqueue(1);
        CastGeasRounds(g,7);
        AssertHide(g.CharmedBy(-1,0)&&g.spokenOrders.Count==1&&!g.CharmFriendly(-1,0),"Geas charm");
        var order=g.spokenOrders[0];
        AssertHide(order.Charm.Expires-g.worldRounds==OrderDay*365&&
            OrderDuration(GeasName,6,0)==30*OrderDay&&OrderDuration(GeasName,9,5)==long.MaxValue-5,"Geas duration");
        int hp=g.combat.Hp;
        for(int i=1;i<=5;i++)g.results.Enqueue(i);
        g.RunHide(g.ViolateGeas(order));g.RunHide(g.ViolateGeas(order));
        AssertHide(g.combat.Hp==hp-15&&g.CharmedBy(-1,0)&&!g.GeasDamageReady(order)&&
            g.combat.MagicActionAvailable&&g.results.Count==0,"5d10 once, no action, damage retains Geas");
        g.worldRounds+=OrderDay-1;
        AssertHide(!g.GeasDamageReady(order),"not before 24 hours");
        g.worldRounds++;
        AssertHide(g.GeasDamageReady(order),"daily limit resets");
        g.RemoveCreatureCurses(-1);
        AssertHide(!g.CharmedBy(-1,0)&&g.spokenOrders.Count==0,"remove curse ends Geas");
        g.RememberOrder(-1,GeasTitle,"stay",12,100);
        g.mark.Cast(true,false,0);
        g.ApplyGreaterRestoration(-1,RestorationChoice.Geas);
        AssertHide(!g.CharmedBy(-1,0)&&g.mark.Active,"greater restoration selects Geas independently of Hex");
        g=OrderGame();
        g.orderText=new string('停',26);
        AssertHide(g.OrderError(SingleSuggestion,2)!="","25 word limit");
        g.orderText="停止战斗";g.orderLanguage[-1]=1;g.CastLanguage(false,0);
        AssertHide(g.OrderError(SingleSuggestion,2)=="","Tongues supplies understanding");
        var request=g.CaptureOrder(SingleSuggestion);
        g.orderText="wrong";g.results.Enqueue(1);
        g.RunHide(g.CastSuggestion(SingleSuggestion,request,5,2));
        AssertHide(g.CharmedBy(-1,0)&&g.IsConcentrating&&g.spokenOrders[0].Text=="停止战斗"&&
            g.concentrationExpiresWorld==4800,"captured single suggestion");
        g.NoteCharmDamage(-1,null,1);
        AssertHide(g.IsConcentrating,"unrelated damage keeps suggestion");
        g.NoteCharmDamage(-1,0,1);
        AssertHide(!g.IsConcentrating&&!g.CharmedBy(-1,0),"caster damage ends suggestion");
        g.results.Enqueue(1);g.RunHide(g.CastSuggestion(SingleSuggestion,request,5,2));
        g.EndConcentration("test");
        AssertHide(g.spokenOrders.Count==0&&!g.CharmedBy(-1,0),"concentration clears single suggestion");
        g=OrderGame();
        var rules=new BestialSpiritRules(2,3);
        var unit=rules.CreateLandUnit(1);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(2,2))&&g.bestialSpirit.Begin(unit,rules,0,600),"second mass target");
        g.massListeners.Add(-1);g.massListeners.Add(1);
        AssertHide(g.OrderError(MassSuggestion,9)=="","mass legal");
        g.results.Enqueue(1);g.results.Enqueue(1);
        g.RunHide(g.CastSuggestion(MassSuggestion,g.CaptureOrder(MassSuggestion),5,9));
        AssertHide(g.CharmedBy(-1,0)&&g.CharmedBy(1,0)&&!g.IsConcentrating&&g.results.Count==0,"independent mass saves");
        g.NoteCharmDamage(-1,0,1);
        AssertHide(!g.CharmedBy(-1,0)&&g.CharmedBy(1,0),"end only damaged target");
        g.worldRounds=366*OrderDay;g.RefreshCharms();
        AssertHide(!g.CharmedBy(1,0)&&g.spokenOrders.Count==0&&OrderDuration(MassSuggestion,7,0)==10*OrderDay&&
            OrderDuration(MassSuggestion,8,0)==30*OrderDay,"mass expiry");
        Console.WriteLine("PASS: spoken orders, ten magic actions, language, interruption, damage, removal, independent expiry");
    }
    static TrainingGame ClassGame(int job,int path,int level)
    {
        var g=MindGame();
        g.spellMetadata=new SpellMetadataSet{spells=new[]{
            new SpellMetadata{name="Cure Wounds",level=1,classes=new[]{"Cleric"},components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Mass Healing Word",level=3,classes=new[]{"Cleric"},components=new[]{"声音"}}}};
        var levels=Array.ConvertAll(PlayerClasses.Names,n=>"0");levels[job]=level.ToString();
        var paths=new int[levels.Length];paths[job]=path;
        AssertHide(g.classes.TryApply(levels,job)&&g.classes.TryApplySubclasses(paths),"apply subclass");
        g.combat.UpdatePlayerMaxHp(10,g.classes);
        return g;
    }
    static void CheckDevotionAndFiend()
    {
        var g=ClassGame(9,0,7);g.InitializeDevotion();g.InitializeLaughter();
        g.attributes.TryApply(new[]{"10","10","10","10","10","16"});
        var sword=Weapon.Available[1];g.sacredArmed=true;
        g.BeginSacredWeapon(Weapon.Available[29]);
        AssertHide(g.sacredArmed&&g.PaladinChannels==2,"ranged weapon cannot activate");
        g.BeginSacredWeapon(sword);
        AssertHide(g.PaladinChannels==1&&g.SacredBonus(Weapon.Available[0])==3&&g.SacredBonus(Weapon.Available[2])==0,"sacred longsword uses one item");
        g.vision.BaseLight=2;
        AssertHide(g.vision.Light(20,0,0)==0&&g.vision.Light(40,0,0)==1&&g.vision.Light(45,0,0)==2,"sacred light radii");
        g.carriedWeapons.BeginBattle();
        AssertHide(g.carriedWeapons.Drop(sword.Name,0,0)&&g.carriedWeapons.PickUp(sword.Name,n=>true,()=>true)&&!g.SacredCarried,"dropping ends effect even after pickup");
        g.sacredArmed=true;g.BeginSacredWeapon(sword);g.worldRounds=100;
        AssertHide(!g.SacredCarried&&g.PaladinChannels==0,"duration and pool");
        g.RenewSubclassUses(false);AssertHide(g.PaladinChannels==1,"short rest one channel");
        g.RenewSubclassUses(true);AssertHide(g.PaladinChannels==2,"long rest all channels");
        AssertHide(g.CharmConditionImmune(0)&&!g.CharmConditionImmune(-1),"devotion ignores enemy");
        g.combat.PlayerParalyzed=true;
        AssertHide(!g.CharmConditionImmune(0),"devotion suspended while incapacitated");
        g=ClassGame(9,0,15);g.InitializeDevotion();g.StartProtectionSmite();
        AssertHide(g.PaladinChannels==3&&g.map.CreatureCoverBonus(-1,0)==2&&g.map.CreatureCoverFromPoint(g.map.Monster,0)==2,"smite protects attacks and dex saves");
        g.map.BladeCover=(a,b)=>true;AssertHide(g.map.CreatureCoverBonus(-1,0)==5,"greater cover wins");
        var unit=new SummonedUnit(63,"ally",40,12,30,2,1);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(0,3))&&!g.DevotionAura(63),"outside 10 feet");
        g.map.BladeCover=null;g.combat.EndRound(false);
        AssertHide(!g.ProtectionSmiteCovers(0),"smite expires");
        g=ClassGame(9,0,18);g.InitializeDevotion();
        unit=new SummonedUnit(63,"ally",40,12,30,2,1);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(0,6))&&g.DevotionAura(63),"expanded 30 feet");
        g=ClassGame(9,0,20);g.InitializeDevotion();g.vision.BaseLight=2;
        AssertHide(g.StartNimbus()&&!g.combat.BonusActionAvailable&&g.combat.ActionAvailable&&g.NimbusActive,"nimbus costs bonus");
        AssertHide(g.vision.Light(30,0,0)==0&&g.vision.Light(35,0,0)==2,"nimbus light boundary");
        AssertHide(!g.NimbusAdvantage(0,-1)&&g.monsterProfile.TryApply(13,2)&&g.NimbusAdvantage(0,-1),"holy ward source");
        g.QueueNimbus(-1);g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==994,"nimbus at enemy turn start");
        g.QueueNimbus(-1);g.worldRounds=100;g.RunHide(g.ResolveStartStatus());
        AssertHide(g.combat.Hp==994&&!g.NimbusActive,"no expired nimbus damage");
        g.combat.EndRound(false);g.RenewSubclassUses(false);
        AssertHide(!g.CanStartNimbus,"no recovery after short rest");
        g.RenewSubclassUses(true);AssertHide(g.CanStartNimbus,"nimbus long rest");
        g=ClassGame(4,2,3);g.combat.MonsterReducedToZero=g.DarkOnesBlessing;
        g.combat.DeathWardGuard=p=>true;g.combat.ApplyDamage(1000);
        AssertHide(g.combat.Hp==1&&g.combat.PlayerTemporaryHp==0,"death ward prevents reward");
        g.combat.DeathWardGuard=null;g.combat.ApplyDamage(1,sourceActor:7);
        AssertHide(g.combat.PlayerTemporaryHp==3,"nearby ally reduces target to zero");
        g=ClassGame(4,2,3);g.combat.MonsterReducedToZero=g.DarkOnesBlessing;
        g.map.Unlock();g.map.Place(false,new Vector2Int(4,0));g.map.Lock();
        g.combat.ApplyDamage(1000,sourceActor:7);g.combat.ApplyDamage(1);
        AssertHide(g.combat.PlayerTemporaryHp==0,"distant ally and later damage do not grant temp HP");
        g.combat.ResetBattle();g.attributes.TryApply(new[]{"10","10","10","10","10","3"});g.combat.KillMonster(0);
        AssertHide(g.combat.PlayerTemporaryHp==1,"direct kill, no distance limit, minimum one");
        Console.WriteLine("PASS: New Subclass sacred weapon, light, loss of possession, devotion, smite and fiend");
    }
    static void CheckHunter()
    {
        var g=ClassGame(2,3,7);
        g.combat.DamageImmunity=(p,t)=>!p&&t==5;
        g.combat.DamageResistance=(p,t)=>!p&&t==1;
        g.combat.DamageVulnerability=(p,t)=>!p&&t==4;
        g.mark.Cast(true,false,0);AssertHide(g.HunterLore()=="","hex does not identify prey");
        g.mark.Cast(false,false,0);string lore=g.HunterLore();
        AssertHide(lore.Contains("免疫 火焰")&&lore.Contains("抗性 穿刺")&&lore.Contains("易伤 寒冷"),"lore reads active damage traits");
        g.mark.Clear();
        AssertHide(!g.SlayerReady&&g.HunterAttackPenalty(-1,true)&&!g.HunterAttackPenalty(-1),"unhurt target and opportunity");
        var sword=Weapon.Available[1];
        AssertHide(g.combat.TryUseBonusAction(),"skip optional strike spell");
        g.results.Enqueue(15);g.results.Enqueue(3);
        g.RunHide(g.Roll(sword,0,3,"力量",false));
        AssertHide(g.combat.Hp==997&&g.SlayerReady,"initial damage does not trigger slayer");
        g.results.Enqueue(15);g.results.Enqueue(2);g.results.Enqueue(6);
        g.RunHide(g.Roll(sword,0,3,"力量",false));
        AssertHide(g.combat.Hp==989&&!g.SlayerReady&&g.wishRolls.Count==2&&g.wishRolls[1].Groups.Length==2,"wounded target, typed rider and replay");
        g.results.Enqueue(15);g.results.Enqueue(3);
        g.RunHide(g.Roll(sword,0,3,"力量",false));
        AssertHide(g.combat.Hp==986,"no second bonus same turn");
        g.terrainTurn++;g.results.Enqueue(20);g.results.Enqueue(1);g.results.Enqueue(2);g.results.Enqueue(3);g.results.Enqueue(4);
        g.RunHide(g.Roll(sword,0,3,"力量",false,"借机攻击",true));
        AssertHide(g.combat.Hp==976&&!g.SlayerReady&&g.results.Count==0,"reaction on next turn, both dice double");
        g.nextHunterDefense=1;g.RenewSubclassUses(false);
        AssertHide(!g.HunterAttackPenalty(-1,true),"short rest replaces defense");
        g.HunterHitBy(-1);
        AssertHide(g.HunterAttackPenalty(-1)&&!g.HunterAttackPenalty(2),"only repeat attacker penalized");
        g.terrainTurn++;
        AssertHide(!g.HunterAttackPenalty(-1),"expires next turn");
        g=ClassGame(2,3,6);AssertHide(!g.HunterAttackPenalty(-1,true),"defense level gate");
        g.combat.ApplyDamage(1);g.autoSlayer=false;AssertHide(!g.SlayerReady,"opt out");
        Console.WriteLine("PASS: New Hunter lore, wounded prey, critical reaction attacks, replay, per-attacker defense and rests");
    }
    static TrainingGame EvokerGame(int level)
    {
        var g=ClassGame(1,2,level);
        g.spellMetadata=new SpellMetadataSet{spells=new[]{
            new SpellMetadata{name="Ray of Frost",level=0,school="塑能",classes=new[]{"Wizard"},components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Sacred Flame",level=0,school="塑能",classes=new[]{"Cleric"},components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Acid Splash",level=0,school="塑能",classes=new[]{"Wizard"},components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Magic Missile",level=1,school="塑能",classes=new[]{"Wizard"},components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Scorching Ray",level=2,school="Evocation",classes=new[]{"Wizard"},components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Fireball",level=3,school="Evocation",classes=new[]{"Wizard"},components=new[]{"声音","姿势"}}}};
        return g;
    }
    static void CheckEvoker()
    {
        var g=EvokerGame(3);
        g.results.Enqueue(1);g.results.Enqueue(1);g.results.Enqueue(7);
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Ray of Frost"),false,1,1));
        AssertHide(g.results.Count==0&&g.combat.Hp==997&&!g.combat.MonsterSlowed,"missed ray half damage, no rider");
        g=EvokerGame(2);g.results.Enqueue(1);g.results.Enqueue(1);
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Ray of Frost"),false,1,1));
        AssertHide(g.combat.Hp==1000,"no potent cantrip below level three");
        g=EvokerGame(3);g.results.Enqueue(20);g.results.Enqueue(7);
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Sacred Flame"),false,6,1));
        AssertHide(g.combat.Hp==997,"save against cantrip");
        g=EvokerGame(3);g.results.Enqueue(20);g.results.Enqueue(5);
        g.RunHide(g.ResolveAcidSplashCore(true,false,10,1));
        AssertHide(g.combat.Hp==998&&g.combat.PlayerHp==g.combat.PlayerMaxHp,"shared damage only hits affected targets");
        g=EvokerGame(6);var ids=new List<int>{0,-1};
        var flow=g.SculptArea("Acid Splash",0,ids);
        AssertHide(flow.MoveNext()&&g.sculpt.Limit==1&&!g.sculpt.Select(0)&&g.sculpt.Select(-1),"can sculpt visible other");
        g.sculpt.Done=true;
        AssertHide(!flow.MoveNext()&&g.sculpt==null&&ids.Count==1&&ids[0]==0,"sculpt excludes only selected");
        g=EvokerGame(10);
        AssertHide(g.classes.TryApply(new[]{"0","10","0","6","0","0","0","0","0","0","0","0"},1)&&
            g.classes.TryApplySubclasses(new[]{0,2,0,2,0,0,0,0,0,0,0,0}),"wizard sorcerer");
        g.attributes.TryApply(new[]{"10","10","10","10","18","16"});g.dragonElement=2;
        AssertHide(g.SubclassSpellDamage("Fireball",1,"火焰",10)==17&&g.SubclassSpellDamage("Fireball",3,"火焰",10)==13,"caster eligibility");
        AssertHide(g.SubclassSpellDamage("Scorching Ray Beam",1,"火焰",10)==17&&g.SubclassSpellDamage("Scorching Ray Beam",1,"火焰",10)==10,"one bonus per ray cast");
        g.spellCastSequence++;g.useAffinity=false;
        AssertHide(g.SubclassSpellDamage("Scorching Ray Beam",1,"火焰",10)==14,"new cast and option");
        g.results.Enqueue(1);g.results.Enqueue(1);g.results.Enqueue(1);g.RunHide(g.ResolveMagicMissile(3,1));
        AssertHide(g.combat.Hp==990,"only one missile receives intelligence");
        Console.WriteLine("PASS: New Evoker and dragon spell bonuses, cantrip misses, saves, sculpt, missiles and rays");
    }
    static void CheckLifeDomain()
    {
        var g=ClassGame(6,0,6);
        g.combat.ApplyPlayerDamage(g.combat.PlayerMaxHp-2);g.combat.ApplyDamage(900);
        int hp=g.combat.PlayerHp;
        g.preserveAllocation[0]="1.5";
        AssertHide(!g.PreserveLife()&&g.clericChannelsSpent==0&&g.combat.ActionAvailable,"no channel for decimals");
        g.preserveAllocation[0]="10";g.preserveAllocation[-1]="21";
        AssertHide(!g.PreserveLife()&&g.combat.PlayerHp==hp,"overallocated channel");
        g.preserveAllocation[-1]="20";
        AssertHide(g.PreserveLife()&&g.combat.PlayerHp==12&&g.combat.Hp==120&&g.ClericChannels==2&&!g.combat.ActionAvailable,"preserve multiple, no spell riders");
        g.RenewSubclassUses(false);AssertHide(g.ClericChannels==3,"channel short rest");
        g=ClassGame(6,0,17);g.combat.ApplyPlayerDamage(50);g.combat.ApplyDamage(100);
        hp=g.combat.PlayerHp;
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Cure Wounds"),false,6,2));
        AssertHide(g.results.Count==0&&g.combat.Hp==936&&g.combat.PlayerHp==hp+4,"upcast healing maximized, disciple and blessed healer");
        g=ClassGame(6,0,17);g.combat.ApplyPlayerDamage(50);g.combat.ApplyDamage(100);
        hp=g.combat.PlayerHp;g.directBothTargets=true;
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Mass Healing Word"),true,6,3));
        AssertHide(g.combat.Hp==913&&g.combat.PlayerHp==hp+18,"maximized group heal, one blessed healer bonus");
        AssertHide(g.LifeHealingAmount(0,8,8,0)==8,"later healing is not a new cast");
        Console.WriteLine("PASS: New Subclass life domain allocations, actual casts, shared dice, slot scaling and rest");
    }
    static void CheckSubclasses()
    {
        AssertHide(ClassGame(0,1,2).CriticalThreshold==20&&ClassGame(0,1,3).CriticalThreshold==19&&
            ClassGame(0,0,20).CriticalThreshold==20&&ClassGame(0,1,15).CriticalThreshold==18,"champion threshold");
        var g=ClassGame(0,1,3);
        g.combat.ApplyDamage(10);
        g.CaptureWeaponAttack(Weapon.Available[2],19,20,30,1000,10,1,true,new[]{4,5});
        AssertHide(g.wishRolls.Count==1&&g.wishRolls[0].Hits(19)&&!g.wishRolls[0].Hits(18),"champion replay retains expanded critical");
        g=ClassGame(0,1,18);
        int half=g.combat.PlayerMaxHp/2;
        g.combat.ApplyPlayerDamage(g.combat.PlayerMaxHp-half);g.ChampionRally();
        AssertHide(g.combat.PlayerHp==half+5,"rally at half");
        g.combat.ApplyPlayerDamage(g.combat.PlayerHp);g.ChampionRally();
        AssertHide(g.combat.NeedsDeathSave,"rally cannot revive");
        g.results.Enqueue(1);g.results.Enqueue(18);g.RunHide(g.PlayerDeathSaveCore());
        AssertHide(g.results.Count==0&&g.combat.PlayerHp==1,"survivor roll with advantage and special 18");
        g=ClassGame(3,2,6);
        g.attributes.TryApply(new[]{"10","16","10","10","10","18"});
        g.draftDragon=2;g.ApplySubclassChoices();g.InitializeLifeAura();
        AssertHide(g.combat.PlayerMaxHp==32&&g.combat.PlayerArmorClass==17&&g.combat.AdjustIncomingTypedDamage(true,9,5)==4,"draconic AC HP fire resistance");
        g.playerArmor.Apply(1,false,false);g.SyncArmorEquipment();
        AssertHide(g.combat.PlayerArmorClass!=17,"wearing armor disables scales");
        g=ClassGame(11,0,10);
        g.InitializeLifeAura();g.draftLand=3;g.ApplySubclassChoices();g.combat.ApplyPoison(true);
        AssertHide(!g.combat.PlayerPoisoned&&g.CanCastAcid&&g.SubclassResistance(9),"tropical land");
        g.nextLand=1;g.RenewSubclassUses(false);
        AssertHide(g.CanCastAcid&&!g.SubclassResistance(4),"short rest preserves land");
        g.RenewSubclassUses(true);
        AssertHide(!g.CanCastAcid&&g.SubclassSpell(11,"Cone of Cold")&&g.SubclassResistance(4),"long rest changes land and repertoire");
        g=ClassGame(4,2,10);g.nextFiend=1;g.RenewSubclassUses(false);
        AssertHide(g.SubclassResistance(1)&&!g.SubclassResistance(6),"fiend resistance after short rest");
        g=ClassGame(6,0,3);
        AssertHide(g.SubclassSpell(6,"Aid")&&!g.SubclassSpell(6,"Revivify"),"level gate");
        g=ClassGame(5,2,3);
        AssertHide(SkillCreationRules.BaseGrants(g.classes,0).FindAll(x=>x.Id.StartsWith("lore-")).Count==3,"lore skills");
        g=ClassGame(8,3,6);g.combat.ApplyPlayerDamage(10);int before=g.combat.PlayerHp;
        g.results.Enqueue(6);g.RunHide(g.UseWholeness());
        AssertHide(!g.combat.BonusActionAvailable&&g.combat.ActionAvailable&&g.WholenessRemaining==0&&g.combat.PlayerHp==before+6,"wholeness uses only bonus");
        g.RenewSubclassUses(false);AssertHide(g.WholenessRemaining==0,"short rest");
        g.RenewSubclassUses(true);AssertHide(g.WholenessRemaining==1,"long rest");
        Console.WriteLine("PASS: New Subclass gates, champion, dragon, fiend, land, lore, open hand and prepared spells");
    }
    static void CheckWishAreas()
    {
        var g=MindGame();
        var wards=g.wishImmunity[-1]=new Dictionary<string,long>();
        foreach(string name in new[]{"Spike Growth","Moonbeam","Cloud of Daggers","Insect Plague","Cloudkill","Incendiary Cloud","Hunger of Hadar","Evard’s Black Tentacles","Entangle"})
            wards[name]=1;
        var origin=new Vector2Int(0,0);
        g.spikeGrowth.Begin(0,0,12,0);
        AssertHide(!g.FullDifficultTerrain(0,0,1,-1)&&g.FullDifficultTerrain(0,0,1,0),"spike terrain per actor");
        AssertHide(!g.map.EnemyTerrain(-1,1,1)&&g.map.EnemyTerrain(0,1,1),"movement callback keeps actor");
        g.ObserveSpikeMovement(-1,origin,g.map.Monster,1,false);
        AssertHide(g.spikeEntries.Count==0,"spikes should not accumulate immune movement");
        g.spikeGrowth.Clear();g.hadar.Begin(0,0,0,3,15,true,0);
        AssertHide(g.InHadar(0)&&!g.InHadar(-1)&&!g.HadarBlind(-1),"Hadar damage and blindness");
        g.hadar.Clear();
        g.moonbeam.Begin(0,0,0,2,14,0,1);
        AssertHide(g.InMoonbeam(0)&&!g.InMoonbeam(-1),"moonbeam entry");
        g.cloudDaggers.Begin(1,0,2,1,0);
        g.QueueDaggers(new[]{-1},"test");
        AssertHide(!g.InDaggers(-1)&&g.daggerEntries.Count==0,"dagger movement queue");
        foreach(SurfaceKind kind in Enum.GetValues(typeof(SurfaceKind))){
            g.surfaceHazard=new SurfaceHazard{Kind=kind,Scene=0,Expires=10};
            AssertHide(!g.SurfaceExposed(-1)&&g.SurfaceExposed(0),"surface immunity "+kind);
            g.RunHide(g.ResolveSurfaceDamage(g.surfaceHazard,new List<int>{-1}));
        }
        g.blackTentacles.Begin(0,0,65535,12,0);
        AssertHide(!g.InTentacles(-1)&&g.InTentacles(0),"tentacle entry");
        var wall=new WallGeometry("Wall of Thorns"){Scene=0,Slot=6,Dc=12,Expires=10};
        wall.Line(new WallGeometry.Point(.5,0),new WallGeometry.Point(.5,4));g.walls.Add(wall);
        wards[wall.Name]=1;
        AssertHide(!g.map.QuadrupleStep(-1,origin,g.map.Monster,1)&&g.map.QuadrupleStep(0,origin,g.map.Monster,1),"thorns movement only affects unprotected actors");
        g.RunHide(g.WallDamage(wall,new List<int>{-1},true));
        g.blackTentacles.Clear();g.entangle.Begin(0,0,12,0);g.entangle.Bind(-1,0);
        AssertHide(!g.MagicalRestraint(-1)&&!g.FullDifficultTerrain(1,0,1,-1),"entangle suppression");
        g.worldRounds=1;
        AssertHide(g.MagicalRestraint(-1)&&g.InMoonbeam(-1)&&g.InDaggers(-1)&&g.SurfaceExposed(-1)&&g.FullDifficultTerrain(1,0,1,-1),"expiry restores each effect");
        Console.WriteLine("PASS: New Wish area immunity across terrain, movement, damage, restraint, senses and expiry");
    }
    static void CheckWishGroups()
    {
        var g=MindGame();
        g.combat.ApplyDamage(6);g.CaptureWeaponAttack(Weapon.Available[2],12,15,10,1000,6,1,false,new[]{5});
        g.combat.ApplyDamage(5);g.CaptureWeaponAttack(Weapon.Available[2],13,16,10,994,5,1,false,new[]{4});
        AssertHide(g.wishRolls.Count==2&&g.Replayable(g.wishRolls[0]),"earlier hits preserved");
        g.selectedReplay=g.wishRolls[0];g.redoIndex=-1;g.results.Enqueue(1);
        g.AcceptReplay();
        AssertHide(g.combat.Hp==995&&g.wishRolls.Count==0,"first misses, second retains 5");
        var packet=new MonsterDamage();
        int fire=DamageTypes.Index("火焰"),cold=DamageTypes.Index("寒冷");
        packet.Counts[0]=3;packet.Types[0]=fire;packet.Counts[1]=1;packet.Types[1]=cold;
        packet.Bonus=-2;packet.Types[5]=cold;
        foreach(int die in new[]{1,1,1,1,1,1,3,1})packetTests.Enqueue(die);
        string details;int preview=0;
        packet.Roll(out details,true,(s,v,c)=>preview+=v.Length);
        AssertHide(preview==4&&packet.LastRolls.Length==8&&packetTests.Count==0,"previews stay bounded, replay keeps hidden dice");
        g.combat.DamageImmunity=(victim,type)=>victim&&type==fire;
        g.combat.ApplyPlayerDamage(2);g.CaptureMonsterAttack(20,21,10,10,2,packet,true);
        g.combat.DamageImmunity=null;
        g.selectedReplay=g.wishRolls[0];
        AssertHide(g.selectedReplay.Die(6).Type==cold&&g.selectedReplay.Die(5).Type==fire,"each roll retains its type");
        g.redoIndex=-1;g.results.Enqueue(15);g.AcceptReplay();
        AssertHide(g.combat.PlayerHp==9,"critical to normal keeps first cold die and original fire immunity");
        g.CaptureMonsterAttack(1,2,10,9,0,packet,false,true);
        g.selectedReplay=g.wishRolls[0];g.results.Enqueue(20);
        foreach(int die in new[]{1,1,1,1,1,1,1,2})g.results.Enqueue(die);
        g.AcceptReplay();
        AssertHide(g.combat.PlayerHp==2&&g.results.Count==0,"miss to critical creates both doubled groups without doubling the negative bonus");
        g=MindGame();g.mark.Cast(false,false,0);g.timedBuffs.DivineFavor(0);
        g.CaptureWeaponAttack(Weapon.Available[2],1,5,10,1000,0,1);
        g.selectedReplay=g.wishRolls[0];g.redoIndex=-1;
        foreach(int die in new[]{13,6,4,5})g.results.Enqueue(die);
        g.AcceptReplay();
        AssertHide(g.combat.Hp==984&&g.results.Count==0,"miss to hit uses weapon, favor and mark once");
        g.combat.ApplyDamage(16);g.CaptureWeaponAttack(Weapon.Available[2],13,17,10,984,16,1,false,new[]{6},new[]{4},new[]{5});
        g.selectedReplay=g.wishRolls[0];g.redoIndex=1;g.results.Enqueue(1);g.AcceptReplay();
        AssertHide(g.combat.Hp==971,"redo only radiant die, preserve weapon and hunter mark");
        Console.WriteLine("PASS: New Wish grouped dice, multiple attacks, immunity, miss and critical transitions");
    }
    void AcceptReplay()
    {
        var replay=ReplayWish();
        while(replay.MoveNext()){if(replay.Current is IEnumerator nested)RunHide(nested);if(wishPrompt)wishDecision=2;}
    }
    static void CheckWish()
    {
        var g=MindGame();
        g.InitializeLifeAura();
        g.wishMode=WishMode.Resistance;g.wishType=5;g.wishTargets.Add(-1);
        var w=g.PickWish();
        AssertHide(g.WishError(w)=="","wish target "+g.WishError(w));
        g.results.Enqueue(1);g.results.Enqueue(4);g.results.Enqueue(34);g.RunHide(g.GrantWish(w));
        AssertHide(g.wishStress&&!g.wishLost&&g.wishWeakUntil==72000&&g.EffectivePlayerAbility(0)==3,"wish price");
        AssertHide(g.combat.AdjustIncomingTypedDamage(false,7,5)==3,"resistance");
        int hp=g.combat.PlayerHp;g.results.Enqueue(3);g.results.Enqueue(2);
        g.RunHide(g.WishBacklash(2,new SpellInterruption()));
        AssertHide(g.combat.PlayerHp==hp-5,"damage by spell level");
        g.wishMode=WishMode.Immunity;g.results.Enqueue(2);g.results.Enqueue(1);g.results.Enqueue(33);g.RunHide(g.GrantWish(g.PickWish()));
        AssertHide(g.wishLost&&g.WishError(g.PickWish())!="","wish lost on 33");
        using(g.BeginSpellImpact(0,3,name:"Fireball"))AssertHide(g.ExcludedTarget(-1)&&!g.ExcludedTarget(0),"named immunity");
        using(g.BeginSpellImpact(0,3,name:"Lightning Bolt"))AssertHide(!g.ExcludedTarget(-1),"other spells still work");
        g.worldRounds=4800;AssertHide(!g.WishImmune(-1,"Fireball"),"immunity expires");
        g.ResetWish();AssertHide(!g.wishLost&&!g.WishWeak&&!g.wishStress&&!g.WishResists(-1,5),"wish reset");
        foreach(var weapon in Weapon.Available)AssertHide(weaponPrices.ContainsKey(weapon.InventoryKey),"weapon price "+weapon.InventoryKey);
        g.wishMode=WishMode.Object;g.craftKind=EquipmentObjectKind.Generic;g.craftMass="16";g.craftForm="测试物件";g.craftThreshold="0";
        g.craftPoint.Set(new Vector2Int(0,1));g.wishPrice="25001";AssertHide(g.WishError(g.PickWish())!="","value too high");
        g.wishPrice="25000";var plan=g.PickWish();
        AssertHide(g.WishError(plan)=="","value ceiling "+g.WishError(plan));
        g.RunHide(g.FinishProduct(plan.Craft));AssertHide(g.looseArmor.Count==1,"wish product needs no stock");
        g=MindGame();
        g.combat.ApplyDamage(7);g.CaptureWeaponAttack(new Weapon("巨剑",6,diceCount:2),14,17,12,1000,7,1,false,new[]{4,2});
        g.selectedReplay=g.wishRolls[0];g.redoIndex=1;g.redoMode=1;
        g.results.Enqueue(3);g.results.Enqueue(6);var replay=g.ReplayWish();
        while(replay.MoveNext()){if(replay.Current is IEnumerator nested)g.RunHide(nested);if(g.wishPrompt)g.wishDecision=2;}
        AssertHide(g.combat.Hp==989&&g.wishRolls.Count==0,"redo one die, retain the other");
        g.CaptureMonsterAttack(4,5,10,10,0,new MonsterDamage(),false,true);
        g.selectedReplay=g.wishRolls[0];g.worldRounds=2;AssertHide(g.WishReplayError()!="","stale rolls excluded");
        AssertHide(CopySupported(DirectSpell.Find("Healing Word"))&&!CopySupported(DirectSpell.Find("Wish")),"copy candidates");
        g=MindGame();
        g.classes.TryApply(new[]{"0","17","0","0","0","0","0","0","0","0","0","0"},1);
        var verbal=new[]{"声音"};
        g.spellMetadata=new SpellMetadataSet{spells=new[]{
            new SpellMetadata{name=WishName,chineseName="祈愿术",components=verbal,classes=new[]{"Wizard","Sorcerer"},level=9},
            new SpellMetadata{name="Healing Word",components=verbal,classes=new[]{"Cleric"},level=1},
            new SpellMetadata{name="Clairvoyance",components=verbal,classes=new[]{"Wizard"},level=3}}};
        g.combat.ApplyPlayerDamage(7);g.wishCopy=g.selectedSpellName="Healing Word";
        g.directSlotLevel=1;g.directCastingClass=1;g.directTargetPlayer=true;
        g.results.Enqueue(3);g.results.Enqueue(2);
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Healing Word"),true,1,1));
        AssertHide(g.combat.PlayerHp==8&&g.combat.ActionsRemaining==0&&g.combat.BonusActionAvailable&&!g.wishStress&&!g.wishCasting,"wish duplicates off-class bonus spell as single action");
        g.wishCasting=true;g.StartSensor(new Vector2Int(1,1),true,false);
        AssertHide(g.sensor.Casting==null&&g.concentrationExpiresWorld==100,"clairvoyance immediate");
        g.BeginRegenerate(0);AssertHide(g.instantMinute!=null&&g.regenerateChannel==null,"wish skips regenerate channel");
        g=MindGame();g.combat.ApplyPlayerDamage(5);g.combat.ApplyDamage(10);
        g.WishHealth(0);g.WishHealth(-1);AssertHide(g.combat.PlayerHp==g.combat.PlayerMaxHp&&g.combat.Hp==g.combat.MaxHp,"wish heals");
        g.wishMode=WishMode.Feat;g.results.Enqueue(1);g.results.Enqueue(1);g.results.Enqueue(56);
        g.RunHide(g.GrantWish(g.PickWish()));AssertHide(g.playerSpecies.OriginFeat==9&&g.combat.PlayerMaxHp==12,"tough feat");
        g.ResetWish();AssertHide(g.playerSpecies.OriginFeat==7&&g.combat.PlayerMaxHp==10,"original feat restored");
        Console.WriteLine("PASS: New Wish stress, loss, costs, immunity, timed expiration, snapshot replay and reset");
    }
    static void CheckTrueExchange()
    {
        var g=MindGame();
        g.greaterDraft.Kind=ExchangeKind.ToItem;g.greaterDraft.Player=false;g.greaterDraft.Willing=true;
        var p=g.PickGreater(false);
        int hp=g.combat.Hp;
        AssertHide(g.GreaterError(p)=="","to object "+g.GreaterError(p));
        g.RunHide(g.ApplyGreater(p,1));var e=g.focusedExchange;
        AssertHide(g.ReturningObject(-1)&&!g.combat.MonsterCanAct&&!g.map.OnScene(-1),"temporary object");
        AssertHide(g.TakeExchange(e,0)&&g.HeldMorph(0)&&g.HeldGlobes(0)==1,"carry transformed object");
        e.Item.Integrity.ApplySection(0,e.Item.Integrity.Hp+3);g.TickExchanges();
        AssertHide(!g.ReturningObject(-1)&&!g.HeldMorph(0)&&g.map.OnScene(-1)&&g.combat.Hp==hp-3&&!g.IsConcentrating,"restore before overflow");
        g=MindGame();
        var item=g.equipmentObjects.CreateProduct(EquipmentObjectKind.Generic,"木椅",0,2,64,new ObjectIntegrity(2,ObjectMaterial.Wood));
        var ground=new GroundWeaponState(0);ground.Drop(0,1,1);g.looseArmor.Add(item,ground);
        g.greaterDraft.Kind=ExchangeKind.FromItem;g.exchangeItem=item.Id;g.greaterDraft.Cell=new Vector2Int(0,1);
        p=g.PickGreater(false);
        AssertHide(g.GreaterError(p)=="","from object "+g.GreaterError(p));
        g.RunHide(g.ApplyGreater(p,1));e=g.focusedExchange;
        AssertHide(ground.Unavailable&&e.Unit.Hp==11&&g.SummonBaseAbility(e.Unit,0)==13&&g.SummonNaturalAttack(e.Unit).Form=="Guard","controlled creature stats");
        g.worldRounds=600;g.TickExchanges();
        AssertHide(g.NeutralUnit(e.Actor)&&!g.IsConcentrating&&!e.Enemy.HasValue,"independent creature");
        e.Unit.Damage(3,0,sourceActor:-1);AssertHide(e.Enemy==-1,"self defense");
        e.Unit.Damage(50,0);AssertHide(!item.AnimatedActor.HasValue&&!ground.Unavailable&&ground.Dropped&&g.exchanges.Count==0,"object restored");
        Console.WriteLine("PASS: New True Polymorph object carrying, damage overflow, autonomy, self defense and reversion");
    }
    static void CheckGreaterForms()
    {
        var g=MindGame();
        g.attributes.TryApply(new[]{"11","10","10","14","18","12"});
        g.classes.TryApply(new[]{"0","17","0","0","0","0","0","0","0","0","0","0"},1);
        var p=g.PickGreater(true);p.Cell=g.map.Player;
        AssertHide(g.GreaterError(p)!="","unseen form");
        g.preparedBodies.Add("Guard");g.preparedBodies.Add("Ogre");
        AssertHide(g.GreaterError(p)=="","guard "+g.GreaterError(p));
        int hp=g.combat.PlayerHp;
        g.RunHide(g.ApplyGreater(p,1));
        AssertHide(g.Shapechanging&&g.CanCastInCurrentForm&&g.EffectivePlayerAbility(0)==13&&g.EffectivePlayerAbility(4)==18&&
            g.combat.PlayerHp==hp&&g.combat.PlayerTemporaryHp==11&&g.RealType(0)==9,"retained mind and base HP");
        g.worldRounds=27;p.Again=true;p.Name="Ogre";
        AssertHide(g.GreaterError(p)!="","occupied form rejected");
        g.map.ForceWindStep(-1,new Vector2Int(2,0));
        AssertHide(g.GreaterError(p)=="","ogre "+g.GreaterError(p));
        g.combat.ClearPlayerTemporaryHp();
        g.RunHide(g.ApplyGreater(p,1));
        AssertHide(g.polymorph.Expires==600&&g.combat.PlayerTemporaryHp==68&&g.map.PlayerSpaces==2&&g.RealType(0)==9,"shape switch expiry");
        g.EndConcentration("test");AssertHide(!g.Shapechanging&&g.map.PlayerSpaces==1,"restore original body");
        p=g.PickGreater(false);p.Cell=g.map.Player;p.Willing=true;p.Name="Ogre";
        AssertHide(g.GreaterError(p)=="","true form "+g.GreaterError(p));
        g.RunHide(g.ApplyGreater(p,1));
        AssertHide(!g.CanCastInCurrentForm&&g.EffectivePlayerAbility(4)==5&&g.RealType(0)==8,"true creature type");
        g.worldRounds+=600;g.RefreshPolymorph();
        AssertHide(!g.IsConcentrating&&g.polymorph.Permanent&&g.PlayerPolymorphed,"full hour retained");
        g.concentrationSpell="test";g.EndConcentration("test");
        AssertHide(g.PlayerPolymorphed,"independent lifetime");
        g.combat.ClearPlayerTemporaryHp();g.RefreshPolymorph();
        AssertHide(!g.PlayerPolymorphed&&g.map.PlayerSpaces==1&&g.combat.PlayerHp==hp,"permanent form loses temporary HP");
        Console.WriteLine("PASS: New Shapechange and True Polymorph, placement, retained mind, duration and restoration");
    }
    static void CheckJar()
    {
        var g=MindGame();
        g.RunHide(g.BeginSoul(0,6));var j=g.soulJar;
        AssertHide(j!=null&&!g.combat.PlayerCanAct&&!g.combat.PlayerCanMove&&!g.combat.PlayerReactionAvailable,"catatonic body");
        AssertHide(g.SoulClaimError(-1)=="","jar selection "+g.SoulClaimError(-1));
        j.Dc=10;g.results.Enqueue(18);g.RunHide(g.Possess(-1));
        AssertHide(!j.Host.HasValue&&g.SoulClaimError(-1)!=""&&g.combat.ActionsRemaining==0,"resist possession");
        g.worldRounds=14400;g.combat.EndRound(false);
        g.results.Enqueue(1);g.RunHide(g.Possess(-1));
        AssertHide(g.OccupiedSoul(-1)&&!g.combat.MonsterReactionAvailable&&!g.RecallSoul(),"host uses player action budget");
        g.combat.EndRound(false);g.RefreshSoul();
        g.RunHide(g.HostStep(-1,new Vector2Int(2,0)));
        AssertHide(j.Moved==5&&g.map.Monster.x==2,"host step");
        g.HandleSoulJar(-1,-1);AssertHide(!j.Position.Holder.HasValue,"cannot reach jar 10 ft away");
        g.RunHide(g.HostStep(-1,new Vector2Int(1,0)));g.HandleSoulJar(-1,-1);
        AssertHide(g.SoulInside(-1)&&g.HeldGlobes(-1)==1,"host carries vessel");
        AssertHide(g.RecallSoul()&&!j.Host.HasValue&&!g.RecallSoul(),"one transition per action");
        g.combat.EndRound(false);
        AssertHide(g.RecallSoul()&&g.soulJar==null&&j.Item.Destroyed&&!g.combat.SoulAway,"return to body");
        g.RunHide(g.BeginSoul(0,6));g.soulJar.Position.Scene++;
        g.BreakJar();AssertHide(g.combat.PlayerDead,"vessel broken on other plane");
        Console.WriteLine("PASS: New Magic Jar save immunity, single action budget, vessel, return and death");
    }
    static void CheckImprisonment()
    {
        var g=MindGame();
        g.InitializeLaughter();g.map.PrisonLock=g.PrisonRooted;
        g.eventLikely=true;g.eventText="open";g.cellKind=PrisonKind.Chains;
        var p=g.ChoosePrison();p.Dc=10;
        AssertHide(g.PrisonError(p)=="","target: "+g.PrisonError(p));
        g.results.Enqueue(16);g.RunHide(g.FinishPrison(p));
        AssertHide(!g.Confined(-1)&&g.PrisonError(p)!="","pass grants immunity");
        g.worldRounds=14400;AssertHide(g.PrisonError(p)=="","grace ends");
        g.results.Enqueue(1);g.RunHide(g.FinishPrison(p));
        AssertHide(g.Entangled(false)&&g.Nondetected(-1)&&!g.ScreenTeleportAllowed(-1,new Vector2Int(3,3),1),"chains and divination");
        AssertHide(!g.map.ForceWindStep(-1,new Vector2Int(2,0)),"chain blocks force");
        var dispel=g.FieldDispels().Find(d=>d.NinthOnly);
        g.directSlotLevel=8;AssertHide(g.DispelError(dispel)!="","eighth slot rejected");
        g.directSlotLevel=9;AssertHide(g.DispelError(dispel)=="","ninth slot allowed");
        dispel.Remove();AssertHide(!g.Confined(-1),"dispel prison");
        foreach(var kind in new[]{PrisonKind.Hedge,PrisonKind.Burial,PrisonKind.Gem,PrisonKind.Sleep}){
            g.cellKind=kind;p=g.ChoosePrison();p.Dc=20;
            g.results.Enqueue(1);g.RunHide(g.FinishPrison(p));
            AssertHide(g.Confined(-1)&&g.WaterBreathingAllowed(false),"held "+kind);
            if(kind==PrisonKind.Sleep)AssertHide(g.PrisonSleep(-1)&&g.combat.MonsterProne,"slumber");
            else AssertHide(!g.map.SameScene(0,-1)&&g.PrisonClosed(-1,0),"private scene");
            if(kind==PrisonKind.Gem){
                g.HandleGem(p,0,0);AssertHide(g.HeldPrisons(0)==1,"carry gem");
                g.RefreshPrisons();AssertHide(p.Gem.Cell==g.map.Player,"gem follows holder");
            }
            AssertHide(g.ReleasePrison(p)&&!g.Confined(-1)&&g.map.SameScene(0,-1)&&g.map.Monster!=g.map.Player,"return "+kind);
        }
        Console.WriteLine("PASS: New Imprisonment modes, save immunity, ninth-only dispel and gem return");
    }
    static void CheckFort()
    {
        var g=MindGame();
        var f=new Fort{Slot=6,Dc=18,Password="oak",Magic=FortMagic.Mouth,Text="hello"};
        var stair=new Vector2Int(1,0);var gate=new Vector2Int(1,1);
        var hall=new Vector2Int(0,1);var fork=new Vector2Int(0,2);
        f.Cells[stair]=FloorMark.Stair;f.Cells[gate]=FloorMark.Door;f.Secret.Add(gate);
        f.Cells[hall]=FloorMark.Corridor;f.Cells[fork]=FloorMark.Fork;
        f.Points.Add(hall);f.Points.Add(fork);
        var far=new Vector2Int(8,8);f.Cells[far]=FloorMark.Room;
        AssertHide(g.FortError(f)!="","disconnected fort invalid");f.Cells.Remove(far);
        AssertHide(g.FortError(f)=="","valid connected ward "+g.FortError(f));
        g.RunHide(g.FinishFort(f));
        AssertHide(g.FortDoor(-1,gate)&&g.FortSight(0,0,0,0,10,false)&&g.WardWebFloor(-1,stair,1),"locked, fogged, webbed");
        AssertHide(g.FieldDispels().FindAll(d=>d.Key.StartsWith("fort:")).Count==4,"four dispellable parts");
        g.FortStart(-1);g.FortStart(-1);
        AssertHide(g.startStatuses.Count==1,"once per turn");
        g.results.Enqueue(1);g.RunHide(g.ResolveFort(g.startStatuses[0]));g.startStatuses.Clear();
        AssertHide(g.Webbed(-1)&&g.WebEscapeDc(-1)==18,"failed stair save");
        g.BurnStairs((x,y)=>x==1&&y==0);
        AssertHide(!g.Webbed(-1)&&!f.Web(stair,99)&&f.Web(stair,100),"stair regrowth");
        AssertHide(!g.SayFortPass(f,-1,"bad")&&g.SayFortPass(f,-1,"oak")&&!g.FortDoor(-1,gate),"password exemption");
        g.RemovePart(f,0);AssertHide(!g.FortSight(0,0,0,0,10,false)&&g.FortDoor(0,gate),"separate dispel");
        g.RemovePart(f,1);g.RemovePart(f,2);g.RemovePart(f,3);
        AssertHide(g.forts.Count==0,"fourth dispel ends fort");
        f.Magic=FortMagic.Wind;f.Points.RemoveAt(1);f.Mask=15;
        AssertHide(g.FortError(f)==""&&f.Gust.Valid,"fixed wind line");
        f.Magic=FortMagic.Cloud;f.Points.Add(fork);g.RunHide(g.FinishFort(f));
        g.outdoors=true;g.weather.Wind=2;g.RefreshForts();
        AssertHide(!f.Vapor(hall,g.worldRounds)&&f.Vapor(hall,g.worldRounds+100),"ventilation and regrowth");
        g.worldRounds=f.Until;g.RefreshForts();AssertHide(g.forts.Count==0,"24h expiry");
        Console.WriteLine("PASS: New Guards and Wards area, fog, door, web, passphrase, regrowth, dispel and expiry");
    }
    static void CheckTactileLandscape()
    {
        var g=MindGame();var cell=new Vector2Int(0,1);
        g.landOrigin.Set(cell);g.landMode=Relief.Rough;g.landWidth="2";
        var p=g.CaptureLandPlan(false);
        AssertHide(g.LandError(p)!=""&&g.map.StoneContact(cell,1),"natural rock excluded");
        g.map.SetSoil(cell,2);
        AssertHide(g.LandError(p)==""&&!g.map.StoneContact(cell,1),"sand supports work");
        g.StartEarth(p);g.worldRounds=99;g.TickLandscape();
        AssertHide(!g.FullDifficultTerrain(0,1,1),"wait ten minutes");
        g.worldRounds=100;g.TickLandscape();
        AssertHide(g.FullDifficultTerrain(0,1,1)&&!g.FullDifficultTerrain(1,1,1),"earth excludes natural stone");
        g.EndConcentration("done");AssertHide(g.FullDifficultTerrain(0,1,1),"finished work remains");
        g.landMode=Relief.Flat;
        g.RunHide(g.CastMirage(g.CaptureLandPlan(true)));
        AssertHide(!g.FullDifficultTerrain(0,1,1)&&g.map.SoftGround(cell),"illusion makes rough ground smooth");
        g.worldRounds+=144000;g.TickLandscape();
        AssertHide(g.FullDifficultTerrain(0,1,1),"underlying ground after ten days");
        g.landMode=Relief.Barrier;g.RunHide(g.CastMirage(g.CaptureLandPlan(true)));
        var beyond=new Vector2Int(0,2);
        AssertHide(g.PhysicalWall(g.map.Player,beyond,1)&&g.WallBetween(g.map.Player,1,beyond,1),"tangible mirage barrier");
        AssertHide(g.ImageBlocksSight(0,0,0,0,10)&&!g.ImageBlocksSight(0,0,0,0,10,true),"truesight");
        g.mirages.Clear();g.StartEarth(g.CaptureLandPlan(false));g.EndConcentration("interrupted");g.worldRounds+=100;g.TickLandscape();
        AssertHide(!g.WallAt(cell,1)&&g.FullDifficultTerrain(0,1,1),"interrupted work not applied");
        Console.WriteLine("PASS: New terrain, delayed earthwork and tactile mirage");
    }
    static void CheckHallow()
    {
        var g=MindGame();
        g.InitializeLifeAura();
        g.holyRadius="4";g.holyPoint.Set(new Vector2Int(0,0));g.rite=Consecration.Interference;
        var site=g.PickHallow();site.Slot=5;site.Excluded=1<<9;
        g.RunHide(g.FinishHallow(site));
        AssertHide(g.sacredSites.Count==1&&g.HallowError(site)!="","overlap blocked");
        AssertHide(!g.CircleWalkAllowed(-1,new Vector2Int(0,0))&&!g.ScreenTeleportAllowed(0,new Vector2Int(0,2),1)&&g.PlanarWard(0),"ward crossing");
        AssertHide(site.Covers(new Vector2Int(-1,-1),2)&&!site.Covers(new Vector2Int(1,0),2),"any occupied cell center");
        site.Rite=Consecration.Vulnerability;site.Damage=4;
        var packet=new long[13];packet[4]=7;
        AssertHide(g.combat.ResolveIncomingPacket(true,packet)[4]==14&&g.combat.ResolveIncomingPacket(false,packet)[4]==7,"vulnerability");
        site.Rite=Consecration.Resistance;
        AssertHide(g.combat.ResolveIncomingPacket(true,packet)[4]==3,"resistance");
        site.Rite=Consecration.Silence;
        AssertHide(g.SilenceCentre(true)&&!g.SilenceCentre(false)&&g.silence.BlocksSound(1,0,0,0,0),"silence endpoints");
        site.Rite=Consecration.Fear;AssertHide(g.ActorFrightened(0),"sacred fear");
        g.sacredSites.Clear();g.rite=Consecration.Darkness;
        site=g.PickHallow();site.Slot=5;
        g.RunHide(g.FinishHallow(site));
        AssertHide(g.vision.Light(0,0,0)==2&&g.vision.Quality(5,0,0,0,120,0)==2,"magical darkness");
        g.DispelSunburstDarkness(0,g.map.Player);
        AssertHide(g.vision.Light(0,0,0)==0,"sunburst cuts hallow darkness");
        g.sacredSites.Clear();g.rite=Consecration.Rest;g.holyRadius="10";
        g.RunHide(g.FinishHallow(g.PickHallow()));
        g.combat.KillMonster();g.combat.Aftermath=true;g.EnsureAftermathTurns();g.ObserveDeaths();
        AssertHide(!g.PeacefulRest(-1)&&g.TendGrave(0,-1)&&g.PeacefulRest(-1),"burial gates peaceful rest");
        AssertHide(g.AnimatePlanError(false,new[]{-1},3)!=""&&!g.TendGrave(0,-1),"no free exhumation");
        g.combat.EndRound(false);
        AssertHide(g.TendGrave(0,-1)&&!g.PeacefulRest(-1),"exhumation removes protection");
        Console.WriteLine("PASS: New Hallow movement, sunlight, damage, silence, planar travel and burial");
    }
    static void CheckElixirs()
    {
        var g=MindGame();
        g.InitializeLifeAura();
        g.potInput.Set(new Vector2Int(0,1));g.attributes.TryApply(new[]{"10","10","10","10","14","10"});
        g.brewKind=Elixir.Resistance;
        var pot=g.PickPot();
        AssertHide(g.PotError(pot)=="","pot placement "+g.PotError(pot));
        g.Brew(pot,1,6);
        AssertHide(g.GuardAt(pot.Position.Cell,1)&&pot.Left==2,"fixed cauldron and caster yield");
        AssertHide(g.FillVial(0)&&!g.FillVial(0)&&pot.Left==1&&g.HeldGlobes(0)==1,"bonus to draw");
        var bottle=g.bottles[0];
        AssertHide(g.MoveVial(bottle,0,null)&&g.HeldGlobes(0)==0,"put bottle down");
        g.combat.EndRound(false);
        AssertHide(g.MoveVial(bottle,0,0),"retrieve bottle");
        g.worldRounds=100;g.RefreshVials();
        AssertHide(!g.PotPresent&&g.bottles.Count==1&&!g.GuardAt(pot.Position.Cell,1),"vial outlives cauldron");
        g.results.Enqueue(3);g.RunHide(g.DrinkPotion(bottle,0,0));
        var packet=new long[13];packet[5]=9;
        AssertHide(g.bottles.Count==0&&g.combat.ResolveIncomingPacket(true,packet)[5]==4,"drink and resist fire");
        g.worldRounds=700;
        AssertHide(g.combat.ResolveIncomingPacket(true,packet)[5]==9,"resistance expiry");
        g.combat.EndRound(false);g.attributes.TryApply(new[]{"10","10","10","10","6","10"});g.brewKind=Elixir.Water;g.Brew(g.PickPot(),1,6);
        AssertHide(g.FillVial(0)&&!g.PotPresent,"minimum one and last bottle");
        g.Brew(g.PickPot(),1,6);AssertHide(g.bottles.Count==0,"recast destroys unused bottles");
        g.combat.EndRound(false);g.FillVial(0);g.combat.EndRound(false);
        g.RunHide(g.DrinkPotion(g.bottles[0],0,0));
        AssertHide(g.PotionWater(0),"water breathing dose");
        g.worldRounds+=14400;AssertHide(!g.PotionWater(0),"water dose ends after 24h");
        g.combat.EndRound(false);g.brewKind=Elixir.Growth;g.Brew(g.PickPot(),1,6);
        g.FillVial(0);g.combat.EndRound(false);g.RunHide(g.DrinkPotion(g.bottles[0],0,-1));
        AssertHide(g.sizeChange.FromPotion&&!g.IsConcentrating,"growth without concentration");
        g.worldRounds+=100;g.RefreshVials();AssertHide(!g.sizeChange.Present,"growth expires independently");
        Console.WriteLine("PASS: New cauldron placement, draw, pickup, recast, resistance, breathing and growth");
    }
    static void CheckCrafts()
    {
        var g=MindGame();
        var at=new Vector2Int(0,1);
        g.craftPoint.Set(at);
        var plan=g.PlanProduct("Creation",5);
        AssertHide(g.ProductError(plan)!="","unfamiliar shadow object");
        g.familiarCrafts.Add(plan.Signature);
        AssertHide(g.ProductError(plan)=="","known product "+g.ProductError(plan));
        g.RunHide(g.FinishProduct(plan));
        var item=g.shadowProducts[0].Item;
        AssertHide(g.looseArmor.ContainsKey(item)&&g.RecallOunces(item)==160&&item.Integrity.Hp>0,"real durable product");
        g.worldRounds=14399;g.TickProducts();AssertHide(g.shadowProducts.Count==1,"still present");
        g.worldRounds++;g.TickProducts();
        AssertHide(!g.EquipmentObjectPose(item,out _)&&g.looseArmor.Count==0,"24h expiry");
        g.craftPile=new RawPile{Cell=at,Stock=CraftStock.Wood,Ounces=159,Scene=g.map.Scene};
        g.rawPiles.Add(g.craftPile);plan=g.PlanProduct("Fabricate",4);
        g.RunHide(g.FinishProduct(plan));
        AssertHide(g.craftPile.Ounces==159&&g.looseArmor.Count==0,"atomic stock on failure");
        g.craftPile.Ounces=200;g.RunHide(g.FinishProduct(plan));
        AssertHide(g.craftPile.Ounces==40&&g.looseArmor.Count==1&&g.shadowProducts.Count==0,"exact fabrication cost");
        g.craftSkilled=true;g.craftPile.Ounces=200;
        AssertHide(g.ProductError(g.PlanProduct("Fabricate",4))!="","tool proficiency");
        g.craftSize=3;plan=g.PlanProduct("Creation",5);
        AssertHide(g.ProductError(plan)!="","oversize");plan.Slot=6;
        AssertHide(g.ProductError(plan)=="","upcast size");
        g.craftKind=EquipmentObjectKind.Weapon;
        g.craftWeapon=Array.FindIndex(Weapon.Available,w=>w.Name=="匕首");
        g.craftStock=CraftStock.Mithral;plan=g.PlanProduct("Creation",5);
        g.familiarCrafts.Add(plan.Signature);g.RunHide(g.FinishProduct(plan));
        var dagger=g.carriedWeapons.Find("匕首");
        AssertHide(dagger.Ground.Dropped&&dagger.Location==WeaponLocation.Ground&&g.ProductError(plan)!="","one real weapon");
        g.worldRounds+=10;g.TickProducts();
        AssertHide(dagger.Location==WeaponLocation.Stored&&!dagger.Ground.Dropped,"mithral returns to storage");
        Console.WriteLine("PASS: New Creation and Fabricate stock, knowledge, proficiency, slots, weapon identity and expiry");
    }
    static void CheckFeast()
    {
        var g=MindGame();g.feastPoint.Set(new Vector2Int(0,1));g.feastGuests.Add(-1);
        var meal=g.PlanFeast();int before=g.combat.PlayerMaxHp,monster=g.combat.MaxHp;
        AssertHide(g.FeastError(meal)=="","feast placement: "+g.FeastError(meal));
        g.RunHide(g.ServeFeast(meal));g.worldRounds=599;g.RunHide(g.AdvanceFeasts());
        AssertHide(g.combat.PlayerMaxHp==before,"feast waits full hour");
        foreach(int roll in new[]{3,4,6,7})g.results.Enqueue(roll);
        g.worldRounds=600;g.RunHide(g.AdvanceFeasts());
        AssertHide(g.combat.PlayerMaxHp==before+7&&g.combat.MaxHp==monster+13&&g.combat.PlayerHp==before+7,"independent 2d10");
        g.combat.ApplyPoison(true);AssertHide(!g.combat.PlayerPoisoned&&g.FearConditionImmune(-1),"feast immunities");
        var packet=new long[13];packet[9]=9;
        AssertHide(g.combat.ResolveIncomingPacket(true,packet)[9]==4,"poison resistance");
        g.worldRounds=15000;g.RunHide(g.AdvanceFeasts());
        AssertHide(g.combat.PlayerMaxHp==before&&g.combat.PlayerHp==before&&!g.FearConditionImmune(-1),"24h expiry");
        g.RunHide(g.ServeFeast(g.PlanFeast()));g.combat.KillMonster();g.CheckDiners();
        AssertHide(g.suppers[0].Guests.Count==1&&g.suppers[0].Guests.ContainsKey(0),"individual interruption");
        Console.WriteLine("PASS: New Heroes Feast timing, dice, resistance, immunity and individual interruption");
    }
    static void CheckProvisions()
    {
        var g=MindGame();
        var cell=new Vector2Int(0,1);
        g.supplyPoint.Set(cell);
        g.ApplySupply(g.PickSupply(ProvisionsName,3));
        var food=g.supplies[0];
        AssertHide(food.Food==45&&food.Water==30&&!food.Spoiled(14399)&&food.Spoiled(14400),"food spoil time");
        food.PoisonWater=true;g.worldRounds=14400;
        var bin=new Supplies{At=new Vector2Int(4,1),Space=45,Capacity=60,PoisonWater=true,Water=5};
        g.supplies.Add(bin);g.ApplySupply(g.PickSupply(PurifyName,1));
        AssertHide(!food.Spoiled(g.worldRounds)&&!food.PoisonWater&&bin.PoisonWater,"only purify selected radius");
        g.chosenBin=bin;g.waterMode=0;g.waterVolume="20";
        AssertHide(g.SupplyError(g.PickSupply(WaterName,1))!="","no excess water at level 1");
        g.ApplySupply(g.PickSupply(WaterName,2));
        AssertHide(bin.Water==25,"level 2 water volume");
        g.waterMode=1;g.ApplySupply(g.PickSupply(WaterName,2));
        AssertHide(bin.Water==5,"remove water");
        g.vision.AddFog(15,10,1,g.worldRounds);
        g.waterMode=3;g.ApplySupply(g.PickSupply(WaterName,1));
        AssertHide(!g.vision.FogAt(15,10,g.worldRounds)&&g.vision.FogAt(30,10,g.worldRounds)&&
            !VisionState.BlocksSegment(g.vision.Zones[0],0,10,20,10)&&VisionState.BlocksSegment(g.vision.Zones[0],0,10,33,10),"partial fog and exact line clipping");
        bin.Fire=true;g.waterMode=2;g.ApplySupply(g.PickSupply(WaterName,1));
        AssertHide(!bin.Fire,"rain extinguishes exposed flames");
        Console.WriteLine("PASS: New supplies, spoilage, purifying, water, rain and fog");
    }
    static void CheckAnimalDispel()
    {
        var g=MindGame();
        var spell=DirectSpell.Find(AnimalShapesName);
        AssertHide(spell!=null&&spell.Level==8&&spell.Range==30,"Animal Shapes catalog");
        var form=new BeastRecord{name="Wolf",size="Medium",hp=11,walk=40,armor=13,challenge=.25f,abilities=new[]{12,15,12,12,3,6},saves=new int[6]};
        g.beastRecords=new BeastRecords{entries=new[]{form}};
        var session=new AnimalShapesSession();
        session.Begin(new[]{new AnimalShapesSession.Target(0,g.FriendsIdentity(0),"Wolf",11),
            new AnimalShapesSession.Target(-1,g.FriendsIdentity(-1),"Wolf",11)},0);
        var cast=g.RegisterAnimalShapesCast(session);
        cast.Slot=9;
        session.TakeInitialGrant(0,g.FriendsIdentity(0),0,out _);
        var effects=new List<Dispelling>();
        g.BodyDispels(-1,effects);
        AssertHide(effects.Exists(e=>e.Level==9)&&g.AnimalShapeVisible(-1),"upcast dispel level");
        g.dispelActor=-1;g.dispelTab=0;
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,9));
        AssertHide(g.AnimalShapeVisible(0)&&!g.AnimalShapeVisible(-1)&&cast.Targets.Count==1&&
            session.Find(-1,g.FriendsIdentity(-1),0)==null&&g.endedAnimalShapeCasts.Count==0,"dispel removes only one animal shape");
        Console.WriteLine("PASS: New Animal Shapes catalog and per-target dispelling");
    }
    static void CheckAntimagic()
    {
        var g=MindGame();
        g.visionColumn="1";g.visionRow="2";g.directSlotLevel=7;
        g.RunHide(g.FinishSnow(g.PickSnow()));
        var copy=g.snow.Unit;
        var undead=new SummonedUnit(42,"即时亡灵",15,12,30,2,1){CreatureType=13};
        AssertHide(g.map.AddSummon(undead,new Vector2Int(2,0)),"instantaneous follower present");
        g.timedBuffs.Longstrider(false,0);g.timedBuffs.DivineFavor(0);
        g.StartAntimagic();
        AssertHide(g.AntiCell(0,new Vector2Int(2,0),1)&&!g.AntiCell(0,new Vector2Int(2,0),2)&&
            !g.AntiCell(1,new Vector2Int(0,0),1),"center boundary and scene");
        AssertHide(!g.SpellVoiceAllowed(true,"Fire Bolt")&&!g.SpellVoiceAllowed(false,"Shield")&&
            g.ExcludedTarget(-1)&&!g.ScreenTeleportAllowed(-1,new Vector2Int(8,8),1)&&g.PlanarWard(0),"casting, protection and planar movement");
        AssertHide(copy.MagicAbsent&&!copy.OccupiesSpace&&!copy.ControllerReady&&g.map.OnScene(42),"sustained copy vanishes while instantaneous undead remains");
        AssertHide(g.timedBuffs.SpeedBonus(false,0)==0&&!g.timedBuffs.DivineActive(0),"buffs suppressed");
        var occupant=new SummonedUnit(43,"占位",10,10,30,2,1);
        AssertHide(g.map.AddSummon(occupant,new Vector2Int(0,1)),"space freed");
        g.worldRounds=12;g.EndConcentration("测试");
        AssertHide(!copy.MagicAbsent&&g.map.OnScene(copy.Id)&&copy.OccupiesSpace&&
            (copy.X!=0||copy.Y!=1)&&g.timedBuffs.SpeedBonus(false,12)==10&&!g.timedBuffs.DivineActive(12),"return to nearest open cell and continue timers");
        g=MindGame();
        g.wildForm=new BeastRecord{name="Wolf",size="Medium",walk=40,armor=13,abilities=new[]{12,15,12,12,3,6},saves=new int[6]};
        g.beastRecords=new BeastRecords{entries=new[]{g.wildForm}};
        g.wildShapeAppliedOrder=1;g.wildShapeEndsAt=25;
        AssertHide(g.PlayerBeast==g.wildForm,"active beast");
        g.StartAntimagic();
        AssertHide(g.PlayerBeast==null&&g.wildForm!=null,"temporary reversion");
        g.EndConcentration("测试");
        AssertHide(g.PlayerBeast==g.wildForm,"unexpired form restored");
        Console.WriteLine("PASS: New Antimagic Field visibility, placement, transformations and expiry");
    }
    static void CheckSnowCopy()
    {
        var g=MindGame();
        g.visionColumn="1";g.visionRow="2";g.directSlotLevel=7;
        var p=g.PickSnow();
        AssertHide(g.SnowError(p)=="","touching snow pile: "+g.SnowError(p));
        g.RunHide(g.FinishSnow(p));
        var copy=g.snow;var unit=copy.Unit;
        AssertHide(unit.CreatureType==3&&unit.MaxHp==g.combat.PlayerMaxHp/2&&unit.TurnActive&&
            g.SummonAbility(unit,0)==g.attributes[0]&&copy.Gear.Equipped==null,"construct snapshot and shared player turn");
        AssertHide(g.SnowError(p)!=""&&g.snow==copy,"occupied pile cannot replace copy");
        unit.Damage(2);int hurt=unit.Hp;
        AssertHide(unit.Heal(5)==0&&unit.Hp==hurt&&!g.HitDiceActorAlive(unit.Id),"no normal healing or resting");
        g.RepairSnow(copy,1);
        AssertHide(unit.Hp==hurt+1,"nearby long rest repair");
        unit.ReceiveVerbalOrders(SummonCommand.AssistCombat,out _);
        AssertHide(g.SnowOrdered&&g.SummonDamageType(unit)==0,"orders and unarmed type");
        g.carriedWeapons.BeginBattle();
        var weapon=System.Linq.Enumerable.First(g.carriedWeapons.Items,i=>i.Location==WeaponLocation.Carried);
        var definition=System.Linq.Enumerable.First(Weapon.Available,w=>w.InventoryKey==weapon.Key);
        AssertHide(g.carriedWeapons.Drop(weapon.Key,0,1)&&g.ArmSnow(definition)&&weapon.FollowerId==unit.Id,"transfer actual weapon");
        g.RemoveSnow(copy);
        AssertHide(g.snow==null&&weapon.Location==WeaponLocation.Ground&&weapon.FollowerId==0&&g.FindSummon(unit.Id)==null,"equipment survives dispel");
        Console.WriteLine("PASS: New Simulacrum snapshot, orders, repair and equipment");
    }
    static void CheckCloneVessels()
    {
        var g=MindGame();
        g.CurrentBodyWeight(-1).TryApply("150","13");
        g.cloneSource=-1;g.visionColumn="1";g.visionRow="2";
        var v=g.CaptureVessel();
        AssertHide(g.VesselError(v)=="","legal vessel: "+g.VesselError(v));
        g.RunHide(g.GrowClone(v));
        AssertHide(!g.map.CanPlaceSummon(v.Cell,1)&&v.Ready==CloneGrowth,"solid vessel and 120 days");
        g.worldRounds=v.Ready-1;g.combat.KillMonster();g.ObserveDeaths();
        g.worldRounds=v.Ready;
        AssertHide(!g.PendingClone().HasValue,"no retroactive transfer");
        g.combat.Revive(false,1,false);g.ObserveDeaths();
        var second=new Vessel{Owner=-1,Cell=new Vector2Int(10,10),Spaces=1,Ready=v.Ready};
        g.vessels.Add(second);g.combat.KillMonster();g.ObserveDeaths();
        AssertHide(g.PendingClone()==-1&&g.EnterVessel(second),"choose mature clone outside reincarnation range");
        AssertHide(g.map.Monster==second.Cell&&g.combat.Hp==g.combat.MaxHp&&g.vessels.Count==1&&g.vessels[0]==v&&
            g.map.Remains.Bodies.Count==1&&!g.PendingClone().HasValue,"one vessel consumed, inert body retained");
        g.combat.KillMonster();g.ObserveDeaths();
        g.cloneDecisions[-1]=g.monsterCorpse.Generation;
        AssertHide(!g.PendingClone().HasValue,"declining affects this death only");
        Console.WriteLine("PASS: New Clone maturation, decision and archived body");
    }
    static void CheckRaiseNight()
    {
        var g=MindGame();g.initialHour=18;
        AssertHide(g.NightAt(0)&&g.TimeOfDay(3600)==0&&g.FullNightMinute(7189)&&!g.FullNightMinute(7190)&&!g.NightAt(7200),"entire casting must fit between dusk and dawn");
        g.initialHour=12;
        AssertHide(g.RaiseError(g.CaptureRaise(6)).Contains("夜间"),"creation unavailable at noon");
    }
    static void CheckInscriptionEvents()
    {
        var g=MindGame();
        var metadata=new SpellMetadata{name="Haste",castingTime="动作",level=3,concentration=true};
        var info=new InscriptionPlan{Slot=6,Scene=0,Name=ContingencyName,Condition="倒地",Event=2,
            Stored=new StoredMagic(metadata,3,1,StoredMagic.Aim.Self,id=>g.ReleaseStoredSpell(id,"Haste",1,3,true,true))};
        g.RunHide(g.FinishInscription(info));
        g.combat.PlayerProne=true;
        g.ObserveContingency();g.ObserveContingency();
        AssertHide(g.startStatuses.Count==1,"contingency queues only once");
        g.RunHide(g.ResolveStartStatus());
        AssertHide(g.contingency==null&&g.haste.Active(0)&&g.IsConcentrating,"contingency transfers focus");
        g=MindGame();
        var trap=new InscriptionPlan{Name=SymbolName,Slot=7,Scene=0,Effect=MagicGlyph.Effect.Pain,Filter=-1,Cell=g.map.Player,
            Password="回声",Caster=1};
        g.RunHide(g.FinishInscription(trap));
        var glyph=g.glyphs[0];
        AssertHide(g.SpeakGlyphPassword(glyph,-1,"回声"),"say glyph password");
        g.ObserveInscriptionMove(-1,g.map.Monster,g.map.Player,1,1,true);
        AssertHide(g.startStatuses.Count==0,"password exempts one passage");
        g.ObserveInscriptionMove(-1,g.map.Player,g.map.Monster,1,1,true);
        g.ObserveInscriptionMove(-1,g.map.Monster,g.map.Player,1,1,true);
        AssertHide(g.startStatuses.Count==1,"password expired on exit");
        g.results.Enqueue(20);g.results.Enqueue(20);g.RunHide(g.ResolveStartStatus());
        AssertHide(!glyph.Armed&&glyph.LightGroup!=0&&g.results.Count==0,"entry activates symbol and saves once");
        g.QueueInscriptionEnd(-1);g.RunHide(g.ResolveStartStatus());
        g.worldRounds=100;g.RefreshInscriptions();
        AssertHide(g.glyphs.Count==0&&g.inscriptions.Count==0,"symbol expires with its light");
        AssertHide(RuneBurstTouches(new Vector2Int(0,0),2,new Vector2Int(2,0),1,10)&&
            !RuneBurstTouches(new Vector2Int(0,0),2,new Vector2Int(3,0),1,10),"geometric center, not selected corner");
        Console.WriteLine("PASS: New contingency and inscription event integration");
    }
    static void CheckStoredMagic()
    {
        var g=MindGame();
        int target=100,casts=0;
        IEnumerator Release(int id){target=id;casts++;yield break;}
        var info=new SpellMetadata{name="Mage Armor",castingTime="动作",level=1};
        var buff=new StoredMagic(info,5,1,StoredMagic.Aim.Self,Release);
        g.contingency=new ContingentSpell(6,0,"生效",buff);
        var first=ContingentSpell.Fire(ref g.contingency,1);
        AssertHide(g.contingency==null&&ContingentSpell.Fire(ref g.contingency,1)==null,"consume before release");
        g.RunHide(first);
        AssertHide(casts==1&&target==0&&!buff.FitsGlyph(6),"contingency targets caster only");
        g.contingency=new ContingentSpell(6,0,"到期",buff);
        AssertHide(ContingentSpell.Fire(ref g.contingency,144000)==null,"ten day boundary");
        info.castingTime="附赠动作";
        AssertHide(!new StoredMagic(info,2,1,StoredMagic.Aim.Self,Release).FitsContingency,"must cost an action");
        var stored=new StoredMagic(info,5,1,StoredMagic.Aim.Creature,Release);
        AssertHide(!stored.FitsGlyph(4)&&stored.FitsGlyph(5)&&!stored.FitsContingency,"stored spell level and target");
        var glyph=new MagicGlyph(MagicGlyph.Effect.Stored,5,15,0,g.map.Player,0,spell:stored);
        g.glyphs.Add(glyph);
        AssertHide(!glyph.Detect(14,0)&&glyph.Detect(15,0)&&g.TrapReport().Contains("储存"),"discovery threshold and anonymous warning");
        g.RunHide(g.ActivateGlyph(glyph,-1));
        g.RunHide(g.ActivateGlyph(glyph,0));
        AssertHide(casts==2&&target==-1&&g.glyphs.Count==0,"store releases once against triggering creature");
        var rune=new MagicGlyph(MagicGlyph.Effect.Explosion,6,12,0,new Vector2Int(5,0),0,5);
        g.glyphs.Add(rune);
        AssertHide(rune.Dice==8&&rune.Sides==8&&rune.Radius==20,"upcast explosive rune");
        g.results.Enqueue(20);
        for(int i=0;i<8;i++)g.results.Enqueue(3);
        int hp=g.combat.Hp;
        g.RunHide(g.ActivateGlyph(rune,-1));
        AssertHide(g.combat.Hp==hp-12&&g.results.Count==0,"explosion at 20 feet, successful save halves shared roll");
        var symbol=new MagicGlyph(MagicGlyph.Effect.Sleep,7,15,0,g.map.Player,0);
        AssertHide(symbol.Activate(5)&&!symbol.Activate(5)&&symbol.Claim(-1,1,5)&&!symbol.Claim(-1,1,5)&&
            symbol.Claim(0,1,5)&&symbol.Claim(-1,2,5)&&symbol.Active(104)&&!symbol.Active(105)&&!symbol.Claim(-1,3,105),
            "one symbol trigger per actor per turn, ten minutes from activation");
        var pain=new MagicGlyph(MagicGlyph.Effect.Pain,7,15,0,g.map.Player,0);
        g.glyphs.Add(pain);g.dispelTab=2;g.dispelKey="glyph:"+pain.GetHashCode();
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,7));
        AssertHide(!pain.Armed&&!g.glyphs.Contains(pain),"disarm before trigger");
        g.InitializeLaughter();
        g.ApplySymbolCondition(pain,0);
        AssertHide(g.combat.ConditionIncapacitated(true)&&!g.combat.PlayerHelpless,"pain incapacitates without unconsciousness");
        g.ApplySymbolCondition(symbol,0);
        AssertHide(g.combat.PlayerHelpless&&!g.combat.PlayerMovementReady&&g.combat.PlayerProne,"symbol sleep is unconsciousness");
        g.combat.ApplyPlayerDamage(1);
        AssertHide(!g.combat.PlayerHelpless&&g.combat.ConditionIncapacitated(true),"damage wakes but preserves pain");
        g.worldRounds=10;
        AssertHide(!g.combat.ConditionIncapacitated(true),"symbol pain expires after one minute");
        Console.WriteLine("PASS: New stored spells, contingency expiry, runes, symbol timing, trap sense and dispelling");
    }
    static void CheckDispelMagic()
    {
        var g=MindGame();
        g.combat.MarkBattleStarted();
        g.dispelActor=0;
        g.timedBuffs.Barkskin(true,0);
        g.timedBuffs.Barkskin(false,0);
        g.deathWard.Cast(true,0);
        g.aidEffects.Add(true,5,0);
        g.RefreshAidEffects();
        g.results.Enqueue(1);
        g.results.Enqueue(15);
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,3));
        AssertHide(g.timedBuffs.ArmorFloor(true,0)==0&&g.timedBuffs.ArmorFloor(false,0)==17,"automatic dispel stays on chosen body");
        AssertHide(g.deathWard.Active(true,0)&&g.aidEffects.ActiveBonus(true,0)==0&&g.results.Count==0,"independent checks, equal DC succeeds");
        g.combat.PlayerBlessed=g.combat.MonsterBlessed=true;
        g.concentrationSpell="祝福术";g.concentrationExpiresWorld=10;g.concentrationExpiresRound=int.MaxValue;
        g.directBothTargets=true;
        g.RecordNewFocus(DirectSpell.Find("Bless"),true,4);
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,4));
        AssertHide(!g.deathWard.Active(true,0)&&!g.combat.PlayerBlessed&&g.combat.MonsterBlessed&&g.IsConcentrating,"upcast, shared spell continues");
        g.dispelActor=-1;
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,4));
        AssertHide(!g.combat.MonsterBlessed&&!g.IsConcentrating,"last dispelled target ends focus");
        var field=g.grease.Add(3,3,15,12,0);
        g.grease.Add(5,5,15,12,0);
        g.dispelTab=2;g.dispelKey="grease:"+field.Id;
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,3));
        AssertHide(!g.grease.Cell(3,3,0)&&g.grease.Cell(5,5,0)&&g.CurrentDispelTarget()==null,"remove one effect, invalidate stale choice");
        g.combat.MonsterWeaponIsHeld=true;
        var item=g.equipmentObjects.Weapon(-1,"custom","手持武器",2,true);
        item.PermanentMagic=true;
        g.continualFlame.Cast(item.Id,2,out _);
        g.dispelTab=1;g.dispelItem=item;
        g.RunHide(g.CastDispel(g.CurrentDispelTarget(),1,3));
        AssertHide(item.PermanentMagic&&g.continualFlame.All.Length==0,"only active spells removed from equipment");
        g=MindGame();
        g.spellMetadata=new SpellMetadataSet{spells=new[]{
            new SpellMetadata{name=DispelName,components=new[]{"声音","姿势"}},
            new SpellMetadata{name="Mage Armor",components=new[]{"声音","姿势"}}}};
        g.dispelTab=2;
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find(DispelName),false,1,3));
        AssertHide(g.combat.ActionAvailable,"missing choice rejected before paying");
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find("Mage Armor"),true,1,6,true));
        AssertHide(g.mageArmor.BaseArmor(true,10,0)==13&&g.AppliedLevel("Mage Armor",0)==6,"record actual upcast target");
        g.dispelActor=0;g.dispelTab=0;
        g.results.Enqueue(15);
        g.RunHide(g.ResolveDirectSpell(DirectSpell.Find(DispelName),false,1,3));
        AssertHide(!g.combat.ActionAvailable&&!g.rolling&&g.results.Count==0&&g.mageArmor.BaseArmor(true,10,0)==13,"route spends action, DC16 fails on 15");
        g=MindGame();
        g.concentrationSpell="力场墙";
        g.RecordNewFocus(DirectSpell.Find("Wall of Force"),false,5);
        AssertHide(g.FieldDispels().Count==0,"undispellable wall is excluded");
        Console.WriteLine("PASS: New Dispel Magic independent checks, upcasts, shared targets, fields and equipment");
    }
    static void CheckInfluences()
    {
        var g=MindGame();
        g.map.VoluntaryMovement=(actor,cell)=>g.FearAllowsMovement(actor,cell);
        g.monsterProfile.KindTag="地精";
        AssertHide(g.CurrentMonsterForm().Copy().KindTag=="地精","independent former kind");
        g.polarityMode=1;g.polarityFilter=1;g.polarityKind="地精";
        var e=g.ChosenInfluence();e.Dc=12;
        AssertHide(g.InfluenceError(e)==""&&g.InfluenceMatches(e,-1)&&!g.InfluenceMatches(e,0),"specific tag and caster");
        g.map.StartMonsterMovementTurn(30);
        AssertHide(g.map.MoveMonster(new Vector2Int(5,0)),"separate the source");
        g.results.Enqueue(1);g.RunHide(g.FinishInfluence(e));
        AssertHide(g.CharmedBy(-1,0)&&g.MonsterAvoidsTarget(0)&&g.HasInfluence(-1),"instant initial sympathy");
        g.combat.StartMonsterTurn();g.map.StartMonsterMovementTurn(30);
        g.RunHide(g.FollowInfluence(-1));
        AssertHide(g.map.DistanceFeet==5&&g.combat.MonsterActionAvailable&&g.map.MonsterMovementRemaining==10,"approach spends only ordinary movement");
        AssertHide(!g.InfluenceMoveAllowed(-1,new Vector2Int(2,0)),"no voluntary departure");
        g.NoteCharmDamage(-1,0,1);
        AssertHide(g.CharmedBy(-1,0)&&g.PendingTerrainCount==1,"harm queues save instead of auto-ending");
        g.results.Enqueue(20);g.RunHide(g.DrainGreaseEntries());
        AssertHide(!g.CharmedBy(-1,0)&&!g.HasInfluence(-1),"damage save ends charm");
        g.worldRounds=9;g.ScanInfluences();AssertHide(g.PendingTerrainCount==0,"ten rounds of immunity");
        g.worldRounds=10;g.ScanInfluences();g.ScanInfluences();
        AssertHide(g.PendingTerrainCount==1,"immunity ending triggers once");
        g.results.Enqueue(1);g.RunHide(g.DrainGreaseEntries());
        AssertHide(g.HasInfluence(-1),"inside area after immunity ends");
        g.worldRounds=144000;g.ScanInfluences();
        AssertHide(!g.HasInfluence(-1)&&!g.CharmedBy(-1,0)&&g.influences.Count==0,"ten day expiry");
        g=MindGame();g.combat.TryUseReaction(true);
        g.map.VoluntaryMovement=(actor,cell)=>g.FearAllowsMovement(actor,cell);
        e=g.ChosenInfluence();e.Dc=12;
        g.results.Enqueue(1);g.RunHide(g.FinishInfluence(e));
        AssertHide(g.RepulsionVisible(-1),"frightened in sight of source");
        g.map.StartMonsterMovementTurn(30);g.RunHide(g.FollowInfluence(-1));
        AssertHide(g.map.DistanceFeet>5&&g.combat.MonsterActionAvailable&&g.map.MonsterMovementRemaining<5,"flee without dash");
        g.EndRepulsion(-1);AssertHide(!g.HasInfluence(-1),"cure fright");
        g=MindGame();g.combat.MonsterWeaponIsHeld=true;
        g.polarityItem=g.equipmentObjects.Weapon(-1,"custom","手持武器",2,true);
        g.polarityFilter=1;g.playerKind=g.polarityKind="测试对象";
        e=g.ChosenInfluence();e.Dc=12;g.results.Enqueue(1);
        g.RunHide(g.FinishInfluence(e));
        AssertHide(g.HasInfluence(0)&&!g.HasInfluence(-1),"object source targets player by tag");
        AssertHide(g.InfluenceOrigin(e,out var p,out _,out _)&&p==g.map.Monster,"carried item follows wearer");
        g.combat.TryUseReaction(false);g.RunHide(g.FollowInfluence(0));
        AssertHide(g.map.DistanceFeet>5&&g.combat.ActionsRemaining==1&&g.combat.BonusActionAvailable,"caster retains actions");
        Console.WriteLine("PASS: New Antipathy and Sympathy, kind, movement, charm, fear, damage save, immunity, expiry");
    }
    static void CheckStoneMeld()
    {
        var g=MindGame();var origin=g.map.Player;
        AssertHide(g.StoneError()=="","stone surface");
        g.MeldStone();
        AssertHide(g.StoneInside&&!g.map.SameScene(0,-1)&&!g.PlayerSeesMonster&&!g.MonsterSeesPlayer,"mutual separation");
        AssertHide(!g.map.CanMoveTo(new Vector2Int(0,1))&&g.StoneSpellAllowed(DirectSpell.Find("Cure Wounds"),true)&&!g.StoneSpellAllowed(DirectSpell.Find("Fireball"),false),"self magic only");
        g.map.ViewActorScene(-1);g.map.StartMonsterMovementTurn(30);
        AssertHide(g.map.MoveMonster(origin),"freed entry cell");
        g.map.ViewActorScene(0);int feet=g.map.MovementRemaining;
        AssertHide(!g.LeaveStone(true)&&g.map.MovementRemaining==feet,"occupied voluntary exit costs nothing");
        g.worldRounds=4800;g.RunHide(g.AdvanceGlobes());
        AssertHide(!g.StoneInside&&g.map.DistanceFeet==5&&!g.combat.PlayerProne&&g.map.MovementRemaining==feet,"expiry nearest free cell");
        g=MindGame();g.MeldStone();g.map.PlaneEntryAllowed=(actor,scene)=>false;
        AssertHide(g.LeaveStone(true)&&g.map.Player==origin&&g.map.MovementRemaining==feet-5,"exit is not planar travel");
        g.MeldStone();for(int i=0;i<6;i++)g.results.Enqueue(1);
        int hp=g.combat.PlayerHp;g.RunHide(g.BreakStone(false));
        AssertHide(!g.StoneInside&&g.combat.PlayerProne&&g.combat.PlayerHp==hp-6,"stone destruction force damage");
        g=MindGame();g.map.Unlock();g.map.SetWater(origin,true);g.map.Lock();
        AssertHide(g.StoneError()!="","water cannot host stone meld");
        Console.WriteLine("PASS: New Meld into Stone visibility, actions, occupancy, voluntary exit, expiry and ejection");
    }
    static void CheckWeather()
    {
        var g=MindGame();
        g.initialWeather=new Weather{Rain=3,Heat=2,Wind=1};g.ResetWeather();
        var next=new Weather{Rain=4,Heat=1,Wind=2,Direction=3};
        g.outdoors=false;
        AssertHide(g.WeatherError(next)!=""&&!g.outdoorStorm,"indoors");
        g.outdoors=true;
        AssertHide(g.WeatherError(next)==""&&g.WeatherError(new Weather{Rain=1,Heat=2,Wind=1})!="","one step at a time");
        g.results.Enqueue(1);g.RunHide(g.ChangeWeather(next,true));g.worldRounds=99;
        g.RunHide(g.AdvanceWeather());
        AssertHide(!g.outdoorStorm&&!g.WindPenalty(-1)&&g.weatherControlled,"weather delayed");
        g.vision.AddFog(0,0,1,99);g.worldRounds=100;g.RunHide(g.AdvanceWeather());
        AssertHide(g.outdoorStorm&&g.WindPenalty(-1)&&g.HeavyRain(0)&&g.weather.Direction==3&&g.vision.Zones.Count==0,"storm and wind dispersal");
        AssertHide(g.Visibility(true,false)==1&&g.HidePerceptionDisadvantage(-1),"light obscuration and perception");
        next.Wind=3;
        g.results.Enqueue(4);g.RunHide(g.ChangeWeather(next,false));g.worldRounds=500;g.RunHide(g.AdvanceWeather());
        g.results.Enqueue(1);g.results.Enqueue(2);g.EndConcentration("测试");
        g.worldRounds=600;g.RunHide(g.AdvanceWeather());
        AssertHide(!g.weatherControlled&&g.weather.Wind==2&&!g.outdoorStorm&&g.changeWeatherAt==800,"one recovery stage");
        g.worldRounds=800;g.RunHide(g.AdvanceWeather());
        AssertHide(g.weather.Same(g.initialWeather)&&g.changeWeatherAt<0&&!g.WindPenalty(0),"fully recovered");
        Console.WriteLine("PASS: New control weather, timing, direction, sight, wind and recovery");
    }
    static void CheckStoppedTime()
    {
        var g=MindGame();
        var c=g.combat;
        int round=c.Round;
        long world=g.worldRounds;
        c.ApplyPoison(true);c.ApplyPoison(false);
        c.ActivateShield();
        AssertHide(c.TryUseMagicAction()&&c.TryUseBonusAction()&&c.TryUseReaction(true),"spent caster resources");
        g.results.Enqueue(1);g.RunHide(g.CastTimeStop());
        AssertHide(c.OthersFrozen&&!c.MonsterReactionAvailable&&g.stoppedTime.Remaining==2,"minimum stop and reaction freeze");
        g.ObserveStoppedSpell(DirectSpell.Find("Mirror Image"),true,2);
        g.RunHide(g.CompletePlayerTurnWithSummons());
        AssertHide(g.stoppedTime.Remaining==1&&c.ActionsRemaining==1&&c.BonusActionAvailable&&c.PlayerReactionAvailable&&!c.ShieldActive,"fresh actor only");
        AssertHide(c.Round==round&&c.PlayerRound==round+1&&g.worldRounds==world&&g.terrainActor==0&&!g.rolling,"independent player clock");
        c.ExpirePlayerTurnEffects();
        AssertHide(!c.PlayerPoisoned&&c.MonsterPoisoned,"do not expire monster deadlines during stopped time");
        g.RunHide(g.CompletePlayerTurnWithSummons());
        AssertHide(g.stoppedTime.Remaining==0&&!g.TakeStoppedTurn()&&c.MonsterReactionAvailable&&g.worldRounds==world,"all extra turns exhausted");
        g.results.Enqueue(4);g.RunHide(g.CastTimeStop());
        AssertHide(g.stoppedTime.Remaining==5,"maximum stop");
        g.ObserveStoppedTarget(0,0);
        AssertHide(c.OthersFrozen,"self target");
        g.NoteSanctuaryAttack(0,-1);
        AssertHide(!c.OthersFrozen&&g.stoppedTime==null&&c.PlayerRound==round+2,"weapon attack ends remaining turns");
        g.results.Enqueue(1);g.RunHide(g.CastTimeStop());
        g.ObserveStoppedMovement(0,new Vector2Int(200,0),1);
        AssertHide(c.OthersFrozen,"exactly 1000 feet");
        g.ObserveStoppedMovement(0,new Vector2Int(201,0),1);
        AssertHide(!c.OthersFrozen,"beyond 1000 feet");
        g=MindGame();g.combat.Aftermath=true;g.EnsureAftermathTurns();
        g.results.Enqueue(2);g.RunHide(g.CastTimeStop());
        g.RunHide(g.EndAftermathTurn());
        AssertHide(g.stoppedTime.Remaining==2&&g.worldRounds==0&&g.aftermathTurns.PlayerTurn&&g.combat.AftermathMagicActionAvailable,"extra turn before rescue and world clock");
        g.combat.MonsterWeaponIsHeld=true;
        var item=g.equipmentObjects.Weapon(-1,"custom","木桩手持武器",2,true);
        g.lightObjectId=item.Id;
        g.ObserveStoppedSpell(DirectSpell.Find("Light"),true,0);
        AssertHide(!g.combat.OthersFrozen,"light on another creature's held item");
        g.results.Enqueue(2);g.RunHide(g.CastTimeStop());
        int before=g.combat.Hp;
        g.ApplyMappedAreaDamage(-1,0,3,0,"测试");
        AssertHide(!g.combat.OthersFrozen&&g.combat.Hp==before-3,"triggering effect still resolves");
        var minute=new AnimateDeadCasting(1,0);
        var prayer=new PrayerCasting(new[]{0},2,1,0);
        AssertHide(minute.Continue(2,0)&&prayer.Continue(2,0)&&minute.Actions==1&&prayer.Actions==1,"extra action sustains casting without advancing world duration");
        for(int i=1;i<10;i++)AssertHide(minute.Continue(i+2,i),"channel survives stop");
        AssertHide(minute.Ready(10)&&!minute.Ready(9),"long cast respects world clock");
        Console.WriteLine("PASS: New Time Stop extra turns, caster clocks, targeting, distance and reactions");
    }
    static void CheckWave()
    {
        var g=MindGame();
        var plan=new Wave{Scene=0,Rear=g.map.Monster,Length=1,Forward=new Vector2Int(1,0)};
        int before=g.combat.Hp;
        g.results.Enqueue(1);for(int i=0;i<6;i++)g.results.Enqueue(1);
        g.RunHide(g.FinishTsunami(plan,6));
        AssertHide(g.WaveHere&&g.combat.Hp==before-6&&g.map.MonsterAquatic.Submerged&&!g.map.PlayerAquatic.Submerged,"initial impact and immersion");
        AssertHide(!g.map.SwitchWaterState(false,false)&&!g.map.IsWater(g.map.Monster)&&g.map.MonsterMovementCost(new Vector2Int(2,0))==10,"forced diving, swim cost, no terrain mutation");
        g.wave.Dc=100;int movement=g.map.MonsterMovementRemaining;
        g.results.Enqueue(1);g.RunHide(g.TryWaveSwim(-1));g.RunHide(g.TryWaveSwim(-1));
        AssertHide(g.SwimFailed(-1)&&g.combat.MonsterActionAvailable&&g.map.MonsterMovementRemaining==movement&&g.results.Count==0,"one free swim check");
        g.wave.Dc=1;g.terrainTurn++;g.results.Enqueue(20);g.RunHide(g.TryWaveSwim(-1));
        AssertHide(!g.SwimFailed(-1),"reset swim check");
        g.wave.Dc=100;g.worldRounds++;
        g.results.Enqueue(1);for(int i=0;i<5;i++)g.results.Enqueue(1);
        g.RunHide(g.AdvanceWave());g.RunHide(g.AdvanceWave());
        AssertHide(g.map.Monster==new Vector2Int(11,0)&&g.combat.Hp==before-11&&g.results.Count==0,"50 feet and once per round");
        g.worldRounds++;g.results.Enqueue(1);for(int i=0;i<4;i++)g.results.Enqueue(1);
        g.RunHide(g.AdvanceWave());
        AssertHide(g.map.Monster.x==19&&!g.map.MonsterAquatic.Submerged&&g.combat.Hp==before-15,"map edge landing without collision damage");
        g.EndConcentration("测试");AssertHide(!g.WaveHere,"wave cleanup");
        g=MindGame();g.wave=new Wave{Scene=0,Rear=g.map.Player,Forward=new Vector2Int(1,0),Length=1,Dc=5,Until=6};
        g.SyncWave();g.results.Enqueue(16);g.RunHide(g.TryWaveSwim(0));
        AssertHide(g.combat.ActionAvailable&&!g.SwimFailed(0)&&g.map.PlayerAquatic.Submerged,"free player swim");
        g.ClearWave();AssertHide(!g.map.PlayerAquatic.Submerged,"land after concentration");
        Console.WriteLine("PASS: New tsunami, immersion, swimming checks, carry, damage decay and boundary");
    }
    static void CheckVengeance()
    {
        var g=MindGame();
        g.StartMotionFocus("复仇风暴",10);
        g.tempest=new VengeanceStorm{Scene=0,Until=10,Origin=g.map.Player,Dc=10};
        int before=g.combat.Hp;
        foreach(int v in new[]{19,1,3,4})g.results.Enqueue(v);
        g.RunHide(g.StormPulse(g.tempest));
        AssertHide(g.ActorDeafened(-1)&&!g.ActorDeafened(0)&&g.combat.Hp==before-7,"thunder and deafness on failed save");
        g.EndAuxiliaryCondition(-1,1,0);
        AssertHide(!g.ActorDeafened(-1),"clear tempest deafness");
        g.map.PlayerAquatic.TrySetSubmerged(true,1,1);
        g.combat.MonsterWeaponIsHeld=true;g.SyncEquipmentObjects();
        var exposed=g.equipmentObjects.Weapon(-1,"custom","木桩武器",2,false);
        int prior=exposed.Integrity.Hp;
        g.terrainTurn++;for(int i=0;i<4;i++)g.results.Enqueue(1);
        g.RunHide(g.NextStormRound());
        AssertHide(g.combat.Hp==before-11&&g.tempest.Stage==2&&!g.InTempest(0),"acid skips submerged");
        AssertHide(exposed.Integrity.Hp==prior-4,"held weapon takes acid damage");
        g.RunHide(g.NextStormRound());AssertHide(g.tempest.Stage==2,"no duplicate pulse");
        g.terrainTurn++;var lightning=g.NextStormRound();
        AssertHide(lightning.MoveNext()&&g.InTempest(0),"lightning reaches submerged");
        var selection=new BoltChoice();
        for(int i=0;i<7;i++)selection.Toggle(selection.Actors,i);
        selection.Toggle(selection.Items,7);AssertHide(selection.Count==6,"bolt limit");
        selection.Toggle(selection.Actors,0);selection.Toggle(selection.Items,7);AssertHide(selection.Count==6&&selection.Items.Contains(7),"replace with one item");
        var ids=new List<int>{0,-1};var gear=new List<EquipmentObjectRecord>();
        var picker=g.ChooseStormBolts(ids,gear);AssertHide(picker.MoveNext(),"player picks");
        g.bolts.Done=true;g.RunHide(picker);AssertHide(ids.Count==0&&g.bolts==null,"skip all bolts");
        g.terrainTurn++;g.results.Enqueue(1);g.results.Enqueue(1);g.RunHide(g.NextStormRound());
        AssertHide(g.combat.Hp==before-13&&g.tempest.Stage==4,"hail");
        g.terrainTurn++;g.results.Enqueue(2);g.RunHide(g.NextStormRound());
        AssertHide(g.TempestWind(-1)&&!g.TempestWind(0)&&g.InsectTerrain(-1,1,0)&&g.combat.Hp==before-15,"cold and wind");
        g.EndConcentration("测试");AssertHide(!g.TempestWind(-1)&&!g.HurricaneHere,"weather expires");
        Console.WriteLine("PASS: New vengeance storm phases, underwater exposure, status removal, shared six-target cap and wind");
    }
    static void CheckQuake()
    {
        var g=MindGame();
        g.earthquake=new EarthquakeArea{Center=g.map.Monster,Dc=100,Until=10};
        g.StartMotionFocus("地震术",10);
        AssertHide(g.FullDifficultTerrain(1,0,1)&&g.OnQuakingGround(0),"earthquake terrain includes caster");
        g.results.Enqueue(1);g.results.Enqueue(1);
        g.RunHide(g.Tremor(false));
        AssertHide(g.combat.PlayerProne&&g.combat.MonsterProne&&!g.QuakeHere,"caster loss still resolves simultaneous failures");
        g=new TrainingGame();g.page="battle";g.InitializeGrease();g.InitializeEntangle();g.InitializeWalls();
        g.map.Select(2);var lake=new Vector2Int(1,0);
        AssertHide(g.map.SetWater(lake,true)&&g.map.Place(false,lake)&&g.map.Lock(),"lake");
        g.earthquake=new EarthquakeArea{Center=g.map.Player,Dc=0,Until=10};
        AssertHide(!g.OnQuakingGround(-1)&&!g.QuakeCell(1,0)&&!g.FullDifficultTerrain(0,0,2),"water and incomplete terrain excluded");
        var sheet=new IceSheet{Until=5};sheet.Cells.Add(lake);g.iceSheets.Add(sheet);
        AssertHide(!g.OnQuakingGround(-1)&&!g.QuakeCell(1,0),"ice is not ground");
        g.results.Enqueue(19);g.RunHide(g.Tremor(true));g.earthquake.Dc=100;
        g.RunHide(g.Tremor(true));AssertHide(!g.combat.PlayerProne,"one end pulse per turn");
        g.terrainTurn++;g.results.Enqueue(1);g.RunHide(g.Tremor(true));
        AssertHide(g.combat.PlayerProne,"next turn pulses");
        Console.WriteLine("PASS: New earthquake, ground-only coverage, simultaneous saves and caster concentration");
    }
    static void CheckHut()
    {
        var g=MindGame();g.InitializeAntilifeShell();
        g.spellMetadata=new SpellMetadataSet{spells=new[]{new SpellMetadata{name=HutName,components=new[]{"声音","姿势"}}}};
        g.hutLighting=2;
        var q=new SpellInput(true,1,3);
        var route=g.SpellRoutes.Find(HutName);
        AssertHide(route.StartFocus&&route.Aftermath&&g.combat.TryUseMagicAction(),"hut requires paid channel");
        route.Prepare(q)(q);
        g.hutLighting=1;
        for(int i=1;i<=10;i++){
            AssertHide(!g.HutHere&&g.minuteCast?.Clock.Actions==i,"shelter only after ten actions");
            g.EndMinuteCastingTurn();g.combat.EndRound();g.worldRounds++;
            if(i<10)g.RunHide(g.ContinueMinute());
        }
        g.RunHide(g.FinishMinuteCasting());
        AssertHide(!g.IsConcentrating&&g.HutHere&&g.hut.Until==4810,"no focus after completion");
        AssertHide(g.HutHere&&g.HutAdmits(-1)&&g.HutAdmits(0),"original guests");
        AssertHide(g.vision.Light(5,0,0)==2&&g.vision.Light(15,0,0)==0,"lighting remains local");
        var edge=new Vector2Int(2,0);var far=new Vector2Int(3,0);
        AssertHide(g.HutTravel(-1,edge,far,1)&&g.HutTravel(-1,far,edge,1),"guest may return");
        AssertHide(g.map.MoveMonster(edge)&&g.map.MoveMonster(far),"guest exits");
        AssertHide(!g.WallSight(0,0,15,0)&&g.WallSight(15,0,0,0),"one-way visibility");
        AssertHide(g.HutCastError(DirectSpell.Find("Fire Bolt"),false,1)!=""&&
            g.HutCastError(DirectSpell.Find("Inflict Wounds"),false,4)=="","cast validation by slot");
        using(g.BeginSpellImpact(0,3))AssertHide(g.ExcludedTarget(-1)&&!g.ExcludedTarget(0)&&g.ExcludedCell(far),"outbound low spell");
        using(g.BeginSpellImpact(-1,3))AssertHide(g.ExcludedTarget(0)&&!g.ExcludedCell(far),"inbound low spell");
        using(g.BeginSpellImpact(-1,4))AssertHide(!g.ExcludedTarget(0)&&!g.ExcludedCell(edge),"upcast passes");
        AssertHide(g.MonsterSpellTarget(DirectSpell.Find("Fire Bolt"))==-2,"no illegal cast");
        AssertHide(g.map.MoveMonster(edge),"guest re-entry");
        AssertHide(g.map.TeleportPlayer(new Vector2Int(5,0),100)&&!g.HutHere,"caster exit ends hut");
        g=MindGame();g.InitializeAntilifeShell();
        AssertHide(g.map.TeleportPlayer(new Vector2Int(4,0),100),"move before casting");
        g.RunHide(g.FinishHut(1,1));
        AssertHide(!g.HutAdmits(-1)&&!g.map.CanMoveMonsterTo(edge)&&!g.MonsterShellAttackAllowed(0),"new arrival denied");
        AssertHide(!g.HutTravel(-1,g.map.Monster,new Vector2Int(7,0),1),"cannot leap across dome");
        g.worldRounds=4800;
        AssertHide(!g.HutHere&&g.map.CanMoveMonsterTo(edge)&&g.vision.Light(20,0,4800)==0,"8 hour expiry");
        g=MindGame();
        AssertHide(g.map.TransformAt(false,2,new Vector2Int(1,0),1),"partial coverage fixture");
        g.RunHide(g.FinishHut(0,1));AssertHide(!g.HutHere,"partial coverage fails");
        g=MindGame();g.RunHide(g.FinishHut(0,1));g.map.SetActorScene(0,5);g.map.SetActorScene(0,0);
        AssertHide(!g.HutHere,"plane departure ends shelter permanently");
        Console.WriteLine("PASS: New tiny hut footprint, guests, sight, ambient light, spells, expiry and exit");
    }
    static void CheckInvulnerability()
    {
        var g=MindGame();
        g.StartInvulnerability(6);
        using(g.BeginSpellImpact(-1,0))AssertHide(!g.ExcludedTarget(0),"inside caster can cast freely");
        AssertHide(g.map.TeleportPlayer(new Vector2Int(4,0),100),"leave the stationary globe");
        AssertHide(g.InFixedGlobe(-1)&&!g.InFixedGlobe(0),"stationary origin");
        using(g.BeginSpellImpact(0,5)){
            AssertHide(g.ExcludedTarget(-1)&&!g.ExcludedTarget(0),"5th level excluded");
            AssertHide(g.ExcludedCell(new Vector2Int(2,0))&&!g.ExcludedCell(new Vector2Int(2,1)),"10 foot boundary");
            AssertHide(!g.BurstReaches(g.map.Monster,false,20)&&g.BurstReaches(g.map.Monster,true,20),"partial fireball");
            using(g.BeginSpellImpact(0,6))AssertHide(!g.ExcludedTarget(-1),"equal slot passes");
            using(g.BeginSpellImpact(0,1,true))AssertHide(g.ExcludedTarget(-1),"embedded spell inherits slot");
            AssertHide(g.ExcludedDirectSpell(DirectSpell.Find("Fire Bolt"),false,false),"direct fire bolt");
            var selected=new System.Collections.Generic.List<int>{-1,0};
            AssertHide(g.ImpactTargets(selected).Count==1&&selected[0]==0,"exclude only protected member");
            g.ApplyAid(false,2,true);
            AssertHide(g.combat.PlayerAidBonus==5&&g.combat.MonsterAidBonus==0,"protection applies to helpful spells too");
            g.GrowPlants(g.map.Player,new System.Collections.Generic.HashSet<Vector2Int>());
            AssertHide(!g.PlantOvergrowth(g.map.Monster,1)&&g.PlantOvergrowth(g.map.Player,1),"exclude protected terrain");
            g.EndConcentration("测试");
            AssertHide(g.ExcludedTarget(-1),"simultaneous impact retains protection");
        }
        AssertHide(!g.ExcludedTarget(-1)&&!g.GlobeHere,"effect cleanup");
        g.StartInvulnerability(9);
        AssertHide(g.MonsterSpellTarget(DirectSpell.Find("Fire Bolt"))==0,"protected creature remains targetable");
        using(g.BeginSpellImpact(-1,8)){
            AssertHide(g.MonsterAreaTargets(g.map.Player,20).Count==0,"protected player excluded from monster AoE");
            AssertHide(!g.IceStormTargets(-1,g.map.Player).Contains(0),"ice storm excludes globe");
        }
        g.spellMetadata=new SpellMetadataSet{spells=new[]{new SpellMetadata{name="Fire Bolt",components=new[]{"声音"}}}};
        g.monsterSpells.Configure(4,1,false,new[]{new MonsterSpellEntry("Fire Bolt",0)});
        var turn=new MonsterSpellTurn();int hp=g.combat.PlayerHp;
        g.RunHide(g.TryMonsterTurnSpell(turn));
        AssertHide(turn.Cast&&!g.combat.MonsterActionAvailable&&hp==g.combat.PlayerHp&&!g.ExcludedTarget(0),"protected target spends enemy action without damage");
        g.worldRounds+=10;
        using(g.BeginSpellImpact(-1,0))AssertHide(!g.ExcludedTarget(0),"duration limit");
        Console.WriteLine("PASS: New fixed globe, upcasting, monster turn, partial bursts, nested spells, cleanup");
    }
    static void CheckGate()
    {
        var g=MindGame();g.map.PermitGateStep=g.GateStepAllowed;g.map.MovementObserved+=g.ObserveGate;
        var a=new Portal{Anchor=new Vector2Int(0,1),Direction=0};
        var b=new Portal{Anchor=new Vector2Int(10,1),Direction=2};
        var pair=new GatePair{A=a,B=b};
        AssertHide(g.GateError(pair)=="","near and far gate placement");
        g.OpenGates(pair);
        var approach=new Vector2Int(0,1);var through=new Vector2Int(0,2);var exit=new Vector2Int(10,2);
        AssertHide(g.CrossPortal(approach,through,1,out var target)&&target==exit&&!g.CrossPortal(through,approach,1,out _),"gate front only");
        AssertHide(g.WallSight(0,0,0,15)&&g.WallSight(0,15,0,0),"mist blocks sight either way");
        var shot=g.PlanGateShot(new Vector2Int(10,5),true);
        AssertHide(shot!=null&&shot.Range==26&&g.PlanGateShot(new Vector2Int(10,0),true)==null,"gate shot segments and direction");
        int before=g.map.MovementRemaining;
        AssertHide(g.map.MovePlayer(approach)&&g.map.MovePlayer(through)&&g.map.Player==exit&&g.map.MovementRemaining==before-10,"transit costs walked cells only");
        AssertHide(g.map.MovePlayer(new Vector2Int(10,1))&&g.map.Player==approach,"return through second gate");
        AssertHide(g.map.DeployRescue(exit,1,false)&&!g.map.MovePlayer(through)&&g.map.MovementRemaining==before-15,"blocked exit costs nothing");
        AssertHide(g.RotateGate(1,3)&&!g.combat.BonusActionAvailable&&!g.CrossPortal(approach,through,1,out _),"rotation spends bonus");
        g=MindGame();a.Direction=0;b.Direction=2;g.OpenGates(pair);
        AssertHide(g.map.TeleportPlayer(new Vector2Int(10,5),100),"distant enemy fixture");
        var path=g.GatePursuit(5,false);
        AssertHide(path.Exists(step=>step.Walk!=step.End)&&path.Count<7,"monster chooses shortcut");
        g.EndConcentration("测试");
        AssertHide(!g.GateActive&&!g.WallSight(0,0,0,15),"gates and mist expire together");
        g=new TrainingGame();g.page="battle";g.InitializeGrease();g.InitializeWalls();g.map.Select(2);
        AssertHide(g.map.SetWater(a.Anchor,true)&&g.map.Lock()&&g.GateError(pair)!="","water cannot support a gate");
        var sheet=new IceSheet{Until=5};sheet.Cells.Add(a.Anchor);g.iceSheets.Add(sheet);
        AssertHide(g.GateError(pair)=="","intact ice supports a gate");
        g.OpenGates(pair);g.worldRounds=5;g.RefreshGates();
        AssertHide(!g.GateActive&&!g.IsConcentrating,"melting either footprint ends both portals");
        Console.WriteLine("PASS: Gate orientation, mist, range, blocked exit, cost, pursuit and cleanup");
    }
    static void CheckSphere()
    {
        var g=MindGame();g.map.MovementObserved+=g.ObserveOrb;
        g.RunHide(g.CastOrb(new OrbPlan{Actor=0,Willing=true},1));
        int before=g.map.MovementRemaining,hp=g.combat.PlayerHp;
        AssertHide(g.InOrb(0)&&g.WaterBreathingAllowed(true)&&g.WallAttackBlocked(-1,0),"sphere isolates player");
        var packet=new long[13];packet[0]=75;
        AssertHide(g.ApplyMappedDamagePacket(0,-1,packet)==0&&g.combat.PlayerHp==hp,"intercept damage");
        g.RunHide(g.RollOrb(0,new Vector2Int(0,4)));
        AssertHide(g.combat.ActionAvailable,"no charge above half speed");
        g.RunHide(g.RollOrb(0,new Vector2Int(0,3)));
        AssertHide(g.map.Player==new Vector2Int(0,3)&&g.orb.Cell==g.map.Player&&!g.combat.ActionAvailable&&g.map.MovementRemaining==before,"roll only spends action");
        g=MindGame();g.map.MovementObserved+=g.ObserveOrb;
        g.results.Enqueue(20);g.RunHide(g.CastOrb(new OrbPlan{Actor=-1},1));
        AssertHide(g.orb==null,"unwilling save");
        g.RunHide(g.CastOrb(new OrbPlan{Actor=-1,Willing=true},1));
        AssertHide(g.LiftOrb(0)&&g.map.Monster==g.map.Player&&!g.combat.ActionAvailable,"pick up sphere");
        AssertHide(g.map.MovePlayer(new Vector2Int(0,2))&&g.map.Player==g.map.Monster,"weightless shared move");
        AssertHide(g.DropOrb()&&g.map.Monster!=g.map.Player&&g.map.OrbPassenger==null,"free drop");
        g.EndForce(g.orb,"解离术");
        AssertHide(g.orb==null&&!g.IsConcentrating&&g.combat.Hp==1000,"destroy sphere only");
        Console.WriteLine("PASS: Sphere save, immunity, rolling, sharing, release and disintegration");
    }
    static void CheckKinesis()
    {
        var g=MindGame();var to=new Vector2Int(7,0);
        var q=new KinesisOrder{Actor=-1,To=to};
        AssertHide(g.KineticError(q,true)=="","kinesis 30ft");
        g.results.Enqueue(1);g.RunHide(g.UseKinesis(q,true,1));
        AssertHide(g.map.Monster==to&&g.Entangled(false),"kinesis movement and restraint");
        g.EndKineticTurn();AssertHide(g.KineticBound(-1),"keep through casting turn");
        g.combat.EndRound();g.EndKineticTurn();AssertHide(!g.Entangled(false),"release at next turn end");
        g=MindGame();g.playerArmor.Apply(1,true,false);g.SyncEquipmentObjects();g.SyncArmorEquipment();
        var shield=System.Linq.Enumerable.First(g.equipmentObjects.Objects,i=>i.Owner==0&&i.Kind==EquipmentObjectKind.Shield);
        long load=g.PlayerEquipmentWeight;
        var order=new KinesisOrder{Item=shield,To=new Vector2Int(0,1)};
        AssertHide(g.KineticError(order,true)=="","visible shield");
        g.results.Enqueue(1);g.RunHide(g.UseKinesis(order,true,1));
        AssertHide(!g.playerArmor.HasPhysicalShield&&g.playerArmor.WearingArmor&&g.PlayerEquipmentWeight==load-96,"shield loss only");
        AssertHide(g.PickLooseArmor(shield,0)&&g.PlayerEquipmentWeight==load&&!g.playerArmor.HasPhysicalShield,"pickup to pack");
        g.ResetDisarmedGear();AssertHide(g.playerArmor.HasPhysicalShield,"restore preparation");
        Console.WriteLine("PASS: Kinesis range, restraint lifetime, shield drop, pickup and reset");
    }
    static void CheckPalm()
    {
        var g=MindGame();
        var p=new Vector2Int(1,1);
        var order=new PalmOrder{Origin=p,To=p,Mode=PalmMode.Guard};
        AssertHide(g.PalmError(order,true)=="","hand legal origin");
        g.RunHide(g.OrderPalm(order,true,1,6));
        AssertHide(g.PalmActive&&g.map.CanPlaceSummon(p,2)&&g.PalmTerrain(-1,1,1)&&!g.PalmTerrain(0,1,1),"hand nonblocking terrain");
        AssertHide(g.PalmCover(new CreatureCover.Body(2,2,1),new CreatureCover.Body(0,0,1)),"interposition");
        AssertHide(g.PalmDice(PalmMode.Fist,6,true)==14&&g.PalmDice(PalmMode.Crush,7,false)==8,"hand scaling");
        AssertHide(g.PalmError(order,false)!="","only once on casting turn");
        g.terrainTurn++;order.Mode=PalmMode.Grab;order.Actor=-1;g.results.Enqueue(1);
        g.RunHide(g.OrderPalm(order,false));
        AssertHide(g.PalmGrip()==-1&&!g.combat.BonusActionAvailable,"hold after dexterity failure");
        g.terrainTurn++;g.combat.EndRound();order.Mode=PalmMode.Move;order.Carry=true;order.To=new Vector2Int(8,1);
        AssertHide(g.PalmError(order,false)!="","drag consumes extra distance");
        order.To=new Vector2Int(3,1);g.RunHide(g.OrderPalm(order,false));
        AssertHide(g.map.Monster==new Vector2Int(3,0)&&g.palm.Cell==order.To,"grasped target follows hand");
        var packet=new long[13];packet[0]=g.combat.PlayerMaxHp;
        g.DamagePalm(packet);
        AssertHide(!g.PalmActive&&!g.IsConcentrating&&!g.VineHeld(-1)&&g.forceCarriers.Count==0,"destruction ends hold");
        Console.WriteLine("PASS: Palm coverage, grasp, carry, damage scaling and destruction");
    }
    static void CheckBlink()
    {
        var g=MindGame();
        g.CastBlink();g.results.Enqueue(3);g.RunHide(g.BlinkAtTurnEnd());
        AssertHide(g.blinkTrip==null&&g.map.SameScene(0,-1),"blink 3 stays");
        g.results.Enqueue(4);g.RunHide(g.BlinkAtTurnEnd());
        AssertHide(g.OnEtherealPlane&&!g.MonsterLocatedEnemy(0)&&g.map.DistanceFeet==int.MaxValue,"blink 4 departs");
        g.map.ViewActorScene(-1);
        AssertHide(!g.MonsterAreaTargets(Vector2Int.zero,20).Contains(0),"no area spill across planes");
        AssertHide(g.map.CanPlaceSummon(Vector2Int.zero,1),"original cell free");
        AssertHide(g.map.DeployRescue(Vector2Int.zero,1,true),"occupy origin");
        g.CollectBlinkLandings();g.BuildBlinkView();
        AssertHide(!g.blinkChoices.Contains(Vector2Int.zero)&&g.blinkChoices.Contains(new Vector2Int(0,2))&&
            !g.blinkChoices.Contains(new Vector2Int(0,3))&&!g.blinkView.ContainsKey(new Vector2Int(13,0)),"blink range and visibility");
        AssertHide(!g.CloseBlink(Vector2Int.zero)&&g.CloseBlink(new Vector2Int(0,2))&&g.map.SameScene(0,-1),"player picks legal return");
        g.worldRounds=9;AssertHide(g.OpenBlink(6),"last valid turn");
        g.worldRounds=10;g.map.PlaneLandingAllowed=(p,n)=>p.x>=4;
        g.RunHide(g.ReturnFromBlink());
        AssertHide(g.map.Player==new Vector2Int(4,2)&&!g.OpenBlink(6),"nearest fallback at expiry");
        g=MindGame();g.CastBlink();g.OpenBlink(5);g.ResetBanishment();g.ResetBlink();
        AssertHide(!g.OnEtherealPlane&&g.blinkUntil==0&&g.map.SceneOf(0)==0,"reset while away");
        Console.WriteLine("PASS: Blink d6, scene isolation, occupied origin, choice, fallback and reset");
    }
    static void CheckPhantom()
    {
        var g=MindGame();
        var plan=new PhantomPlan{Rider=0,Appearance="雾",Cell=new Vector2Int(0,1)};
        AssertHide(g.PhantomError(plan)=="","legal steed position");
        g.RunHide(g.FinishPhantom(plan));
        var p=g.phantoms[0];var h=p.Horse;
        AssertHide(h.Dodging&&!h.ReactionAvailable&&h.EffectiveSpeed==100&&g.SummonAbility(h,0)==16,"waiting horse");
        AssertHide(!g.CanSeatPhantom(p,-1)&&g.PhantomError(plan)!="","exclusive rider and occupied placement");
        int before=g.map.MovementRemaining;
        AssertHide(g.TogglePhantom(p,0)&&g.map.Riding&&g.map.PlayerSpaces==2&&g.map.MovementRemaining==before-15,"player seat");
        AssertHide(!h.Dodging&&h.Disengage(),"mount action");
        g.RunHide(g.RidePhantom(p,new Vector2Int(0,3)));
        AssertHide(p.Cell==new Vector2Int(0,3)&&p.Cell==g.map.Player&&h.MovementRemaining==90,"shared ride");
        h.Damage(1);
        AssertHide(!h.Alive&&h.PhantomFading&&g.map.Riding&&h.OccupiesSpace,"damage begins fade");
        g.worldRounds=9;g.RefreshPhantoms();
        AssertHide(g.map.Riding&&g.TogglePhantom(p,0)&&!g.map.Riding&&!g.map.CanPlaceSummon(p.Cell,2),"dismount during fade");
        g.worldRounds=10;g.RefreshPhantoms();
        AssertHide(g.phantoms.Count==0&&g.map.CanPlaceSummon(p.Cell,2),"fade releases footprint");
        g=MindGame();plan.Rider=-1;plan.Cell=new Vector2Int(1,1);
        g.RunHide(g.FinishPhantom(plan));p=g.phantoms[0];p.MonsterOrder=true;
        g.map.StartMonsterMovementTurn(30);g.PhantomMonsterTurn();
        AssertHide(p.Seated&&g.map.MonsterSpaces==2&&!g.MonsterHostileTo(p.Horse.Id),"monster mounts without self targeting");
        p.Horse.Damage(200);
        AssertHide(p.Horse.PhantomFading&&g.map.MonsterSpaces==2,"lethal damage still allows dismount");
        g.worldRounds=10;g.RefreshPhantoms();
        AssertHide(g.map.MonsterSpaces==1&&g.phantoms.Count==0&&!g.PhantomRiding(-1),"forced monster dismount");
        g=MindGame();
        var u=new SummonedUnit(40,"乘客",8,12,30,2,1);
        AssertHide(g.map.AddSummon(u,new Vector2Int(2,0))&&u.BeginTurn(1),"summon rider setup");
        plan.Rider=u.Id;g.RunHide(g.FinishPhantom(plan));p=g.phantoms[0];
        g.transportPounds[u.Id]="481";
        AssertHide(!g.TogglePhantom(p,u.Id)&&u.MovementRemaining==30,"overweight rider rejected");
        g.transportPounds[u.Id]="480";
        AssertHide(g.TogglePhantom(p,u.Id)&&u.Spaces==2&&u.MovementRemaining==15,"summon at weight limit");
        g.worldRounds=610;g.RefreshPhantoms();
        AssertHide(u.Spaces==1&&g.phantoms.Count==0,"time skip includes fade");
        g=MindGame();plan.Rider=BattleMap.RescueId;
        g.combat.Aftermath=true;g.EnsureAftermathTurns();g.aftermathTurns.Finish(true);
        AssertHide(g.rescueCarrier.Configure(10,2,30,150,0)&&g.rescueCarrier.BeginTurn(1)&&g.map.DeployRescue(new Vector2Int(2,0),1,true),"rescuer setup");
        g.RunHide(g.FinishPhantom(plan));p=g.phantoms[0];
        AssertHide(g.TogglePhantom(p,plan.Rider)&&g.map.RescueSpaces==2&&g.TogglePhantom(p,plan.Rider)&&g.map.RescueSpaces==1,"rescuer mount and dismount");
        Console.WriteLine("PASS: Phantom steed, four riders, footprint, load, movement and fade");
    }
    static void CheckDisk()
    {
        var g=MindGame();
        g.map.MovementObserved+=g.DiskMovement;
        g.map.OnFloatingPlatform=id=>g.PlatformOf(id)!=null;
        var start=new Vector2Int(0,1);
        g.CastDisk(start);
        var disk=(Disk)g.forceCarriers[0];
        AssertHide(g.map.CanPlaceSummon(start,1)&&g.DiskWeight(disk)==0,"empty disk has no footprint");
        int move=g.map.MovementRemaining;
        AssertHide(!g.BoardDisk(disk,0)&&g.map.MovementRemaining==move,"boarding requires consent");
        disk.Consent.Add(0);
        AssertHide(g.BoardDisk(disk,0)&&g.map.MovementRemaining==move-5&&g.combat.ActionAvailable,"boarding costs movement only");
        AssertHide(g.UnboardDisk(disk,0)&&g.map.MovementRemaining==move-10,"leaving costs five");
        var old=g.map.Remains.Add(0,0,1,1,"遗体",new BodyWeight(150,0),0,false);
        AssertHide(g.BoardDisk(disk,old.Id)&&!g.combat.ActionAvailable&&g.DiskWeight(disk)==2400,"corpse loads one action");
        AssertHide(g.map.TeleportPlayer(new Vector2Int(0,5),50)&&disk.Cell==start,"stationary at 20 feet");
        AssertHide(g.map.TeleportPlayer(new Vector2Int(0,7),50)&&disk.Cell.y==3&&old.Y==3,"cargo follows to 20 feet");
        AssertHide(g.map.TeleportPlayer(new Vector2Int(0,4),50)&&g.UnboardDisk(disk,old.Id),"free corpse unload");
        g=MindGame();g.CastDisk(start);disk=(Disk)g.forceCarriers[0];
        var exact=g.map.Remains.Add(-1,0,1,1,"遗体",new BodyWeight(500,0),0,false);
        AssertHide(g.BoardDisk(disk,exact.Id)&&g.forceCarriers.Count==1,"500 pounds permitted");
        g.combat.MonsterWeaponIsHeld=true;g.combat.MonsterWeaponOunces=1;g.SyncEquipmentObjects();
        var item=g.equipmentObjects.Weapon(-1,"custom","木桩武器",2,false);
        AssertHide(g.monsterGroundWeapon.Drop(0,1,1)&&g.DiskEquipment(disk,item,true)&&g.forceCarriers.Count==0&&
            g.monsterGroundWeapon.AccessibleFrom(null)&&g.PlatformOf(exact.Id)==null,"single ounce overload releases everything");
        g=WallGame(true);g.CastDisk(new Vector2Int(4,1));disk=(Disk)g.forceCarriers[0];
        AssertHide(g.map.IsWater(disk.Cell),"disk allowed over water");
        g.FollowDisk(disk,new Vector2Int(19,19),1);
        AssertHide(g.forceCarriers.Count==0,"over 100 feet ends");
        Console.WriteLine("PASS: Disk weight boundary, consent, movement, cargo, water, range and release");
    }
    static void CheckServant()
    {
        var g=new TrainingGame();
        g.page="battle";g.InitializeGrease();g.InitializeWalls();g.map.Select(2);
        var start=new Vector2Int(1,0);var lake=new Vector2Int(3,0);
        AssertHide(g.map.SetWater(lake,true)&&g.map.Lock(),"servant lake");
        AssertHide(g.ForcePlacement(lake,true)!=""&&g.ForcePlacement(g.map.Player,true)!=""&&g.ForcePlacement(start,true)=="","land empty only");
        g.CastServant(start);
        var s=(InvisibleServant)g.forceCarriers[0];
        AssertHide(g.map.CanPlaceSummon(start,1)&&g.map.Summons.Count==0&&s.Hp==1,"not a creature or obstacle");
        g.combat.MonsterWeaponIsHeld=true;g.SyncEquipmentObjects();
        var item=g.equipmentObjects.Weapon(-1,"custom","木桩武器",2,false);
        AssertHide(g.monsterGroundWeapon.Drop(3,0,1,true),"dropped underwater");
        var cmd=new HandPlan{Mode=1,Cell=lake,Item=item};
        AssertHide(!g.GiveServantOrder(s,cmd)&&g.combat.BonusActionAvailable,"cannot fetch from surface");
        cmd.Dive=true;g.combat.MonsterWeaponOunces=481;
        AssertHide(!g.GiveServantOrder(s,cmd),"strength 2 maximum");
        g.combat.MonsterWeaponOunces=480;
        AssertHide(g.GiveServantOrder(s,cmd)&&!g.combat.BonusActionAvailable&&g.combat.ActionAvailable&&
            g.monsterGroundWeapon.Unavailable&&s.Hand.Underwater&&!g.map.PlayerAquatic.Submerged,"10 + 5 submerged retrieval");
        g.combat.EndRound();g.terrainTurn++;
        cmd=new HandPlan{Cell=new Vector2Int(8,0),Mode=2};
        AssertHide(g.GiveServantOrder(s,cmd)&&s.Cell.x==5&&s.Task!=null&&!s.Hand.Underwater,"5 + 10 surfacing");
        g.ContinueServants();AssertHide(s.Cell.x==5,"no duplicate movement");
        g.combat.EndRound();g.terrainTurn++;g.ContinueServants();
        AssertHide(s.Task==null&&s.Cell.x==8&&g.monsterGroundWeapon.AccessibleFrom(null)&&g.combat.BonusActionAvailable,"autonomous completion no double charge");
        g.combat.EndRound();g.terrainTurn++;
        AssertHide(g.GiveServantOrder(s,new HandPlan{Cell=new Vector2Int(13,0)})&&g.forceCarriers.Count==0,"out of range ends");
        g.CastServant(start);s=(InvisibleServant)g.forceCarriers[0];g.DamageServant(s,0);
        AssertHide(s.Hp==1&&!g.CanDisintegrateForce(s),"invisible to ordinary sight");
        g.senses.SeeInvisible(g.worldRounds);
        g.RunHide(g.CastDisintegration(new DustChoice{Force=s},5,6));
        AssertHide(s.Hp==0&&g.forceCarriers.Count==0,"visible creation of force disintegrated");
        Console.WriteLine("PASS: Servant occupancy, load, underwater fetch, autonomous continuation, dismissal and disintegration");
    }
    static void CheckMageHand()
    {
        var g=new TrainingGame();
        g.page="battle";g.InitializeGrease();g.InitializeWalls();g.map.Select(2);
        var lake=new Vector2Int(2,0);
        AssertHide(g.map.SetWater(lake,true)&&g.map.Lock(),"hand lake");
        g.SyncEquipmentObjects();
        var monster=g.equipmentObjects.Weapon(-1,"custom","木桩武器",2,false);
        g.combat.MonsterWeaponIsHeld=true;
        AssertHide(g.monsterGroundWeapon.Drop(2,0,1,true),"enemy drop");
        var pick=new HandPlan{Mode=1,Cell=lake,Item=monster};
        AssertHide(!g.UseMageHand(pick,true),"cannot lift a sunken weapon from the surface");
        pick.Dive=true;
        g.combat.MonsterWeaponOunces=161;
        AssertHide(!g.UseMageHand(pick,true),"hand weight cap");
        g.combat.MonsterWeaponOunces=160;
        AssertHide(g.UseMageHand(pick,true)&&!g.map.PlayerAquatic.Submerged&&g.monsterGroundWeapon.Unavailable,"independent dive and lift");
        AssertHide(!g.monsterGroundWeapon.WithinReach(2,0,1)&&!g.AnimationObjectReady(monster),"no duplicate pickup or animation");
        var put=new HandPlan{Mode=2,Cell=new Vector2Int(0,0)};
        AssertHide(!g.UseMageHand(put,false)&&g.HandCost(put)==15,"no repeat during turn of creation");
        g.terrainActor=0;g.terrainTurn++;
        AssertHide(g.UseMageHand(put,false)&&!g.combat.ActionAvailable,"later action includes surface and move");
        AssertHide(!g.monsterGroundWeapon.Submerged&&g.monsterGroundWeapon.Owner==-1&&g.monsterGroundWeapon.WithinReach(0,0,1),"released in owner's name");
        pick.Cell=put.Cell;pick.Dive=false;
        AssertHide(g.UseMageHand(pick,true),"recast");
        g.ObserveHandRange(0,put.Cell,new Vector2Int(7,0),1,1,true);
        AssertHide(g.spectralHand==null&&g.monsterGroundWeapon.AccessibleFrom(null),"beyond 30 feet force release");
        g.monsterGroundWeapon.Reset();
        AssertHide(g.monsterGroundWeapon.Drop(2,0,1,true),"repeat enemy drop");
        pick.Cell=lake;pick.Dive=true;
        AssertHide(g.UseMageHand(pick,true),"lift at lake");
        g.worldRounds=10;g.RefreshMageHand();
        AssertHide(g.spectralHand==null&&g.monsterGroundWeapon.Submerged&&!g.monsterGroundWeapon.Unavailable,"expire and sink");
    }
    static void CheckTreeStride()
    {
        var g=WallGame();
        g.map.Unlock();g.map.Select(2);g.terrainBrush=3;
        var source=new Vector2Int(1,0);
        var goal=new Vector2Int(9,3);
        AssertHide(g.map.SetWater(new Vector2Int(7,0),true)&&!g.PaintTree(new Vector2Int(7,0)),"no underwater trunk");
        AssertHide(g.PaintTree(source)&&g.PaintTree(goal),"place trees");
        g.brushSize=0;g.PaintTree(new Vector2Int(5,0));
        g.brushKind="松树";g.brushSize=3;g.PaintTree(new Vector2Int(3,3));
        AssertHide(g.map.Lock()&&!g.PaintTree(source),"tree placement locked");
        var entry=g.treeMarkers[(2,source)];
        var route=g.SpellRoutes.Find("Tree Stride");var q=new SpellInput(true,1,5);
        AssertHide(route.StartFocus&&route.Aftermath&&route.Prepare(q)!=null,"concentration registration");
        route.Prepare(q)(q);
        AssertHide(g.TreeEntryError()==""&&g.EntryTree(entry)&&g.TreeStrideActive,"can enter: "+g.TreeEntryError());
        var flow=g.UseTreeStride(entry);
        AssertHide(flow.MoveNext()&&g.treeChoosing&&g.map.MovementRemaining==25&&g.treeSensed.Count==3,"enter and sense same-kind trees");
        var exit=new Vector2Int(9,2);
        AssertHide(g.treeLandings.Contains(exit)&&!g.treeLandings.Contains(new Vector2Int(5,1))&&
            !g.treeLandings.Contains(new Vector2Int(3,2))&&!g.treeLandings.Contains(new Vector2Int(8,2)),"size, kind, diagonal and 5 feet");
        g.treeLanding=exit;g.RunHide(flow);
        AssertHide(g.map.Player==exit&&g.map.MovementRemaining==20&&!g.rolling&&g.combat.ActionAvailable&&
            g.combat.BonusActionAvailable&&g.TreeEntryError()!="","move 10 feet cost, free actions and once per turn");
        g.BeginTreeStride();AssertHide(g.TreeEntryError()!="","no second stride on recast");
        g.terrainTurn++;
        g.map.SpendPlayerMovement(15);
        var other=g.treeMarkers[(2,goal)];
        flow=g.UseTreeStride(other);
        AssertHide(flow.MoveNext()&&g.treeFreeExit&&!g.treeLandings.Contains(source)&&g.treeLandings.Contains(exit),"insufficient exit movement");
        g.treeLanding=exit;g.RunHide(flow);
        AssertHide(g.map.Player==exit&&g.map.MovementRemaining==0&&!g.rolling,"safe local emergence");
        g.terrainTurn++;g.map.GrantTacticalMovement();g.tacticalMovement=true;
        g.map.TeleportBoundaryAllowed=(actor,dest,n)=>dest.x>4;
        flow=g.UseTreeStride(other);
        AssertHide(flow.MoveNext()&&!g.treeLandings.Contains(source)&&g.treeLandings.Contains(goal),"respect teleport wards");
        g.treeLanding=goal;g.RunHide(flow);
        AssertHide(g.map.Player==goal&&g.map.TacticalMovementRemaining==5&&g.map.MovementRemaining==0,"tactical pool");
        g.worldRounds=10;g.RefreshConcentration();
        AssertHide(!g.TreeStrideActive&&!g.IsConcentrating,"tree concentration expires");
        Console.WriteLine("PASS: Tree Stride travel, senses, terrain, sizes, movement cost, wards, concentration and turn limits");
    }
    static void CheckAwaken()
    {
        var g=OrderGame();
        var route=g.SpellRoutes.Find(AwakenName);
        var q=new SpellInput(false,1,5);
        AssertHide(route.Prepare(q)==null&&route.Aftermath&&route.StartFocus,"humanoid rejected");
        g.monsterProfile.TryApply(1,2);
        AssertHide(route.Prepare(q)==null,"Int 10 rejected");
        AssertHide(g.monsterAttributes.TryApply(new[]{"10","10","10","10","3","10"}),"Int 3");
        var cast=route.Prepare(q);
        AssertHide(cast!=null,"eligible beast");
        g.awakenLanguage="test";g.awakenActor=0;cast(q);
        AssertHide(g.minuteCast.Required==4800,"eight hours");
        for(int i=1;i<4800;i++)AssertHide(g.minuteCast.Clock.Continue(i+1,i),"continuity");
        g.worldRounds=4800;g.RunHide(g.FinishMinuteCasting());
        AssertHide(g.Awakened(-1)?.Language=="通用语"&&g.EffectiveMonsterAbility(4)==10&&g.monsterAttributes[4]==10&&
            g.CharmedBy(-1,0)&&g.UnderstandsSpeech(0,-1,false,false,false),"independent awakening, language and charm");
        g.NoteCharmDamage(-1,0,0);
        AssertHide(g.CharmedBy(-1,0),"no early removal at zero damage");
        g.NoteCharmDamage(-1,0,1);
        AssertHide(!g.CharmedBy(-1,0)&&g.EffectiveMonsterAbility(4)==10&&g.AnimalConversation(-1),"damage ends charm only");
        g.ResetAwakening();
        AssertHide(g.EffectiveMonsterAbility(4)==3,"preparation score preserved");
        g=WallGame(true);
        var choice=new AwakeningChoice{Cell=new Vector2Int(4,1),Kind=1,Language="通用语"};
        AssertHide(g.AwakeningError(choice)!="","natural plant cannot be summoned on water");
        choice.Cell=new Vector2Int(2,0);
        AssertHide(g.AwakeningError(choice)==""&&g.AwakeningError(choice,true)!="","touch only at completion");
        choice.Cell=new Vector2Int(1,0);
        g.RunHide(g.FinishAwakening(choice));
        var shrub=g.FindSummon(1);
        AssertHide(shrub!=null&&shrub.CreatureType==12&&shrub.MaxHp==10&&shrub.Armor==9&&shrub.Spaces==1&&
            shrub.IsDamageVulnerable(5)&&shrub.ResistsType(1)&&!shrub.ResistsType(0)&&g.NeutralUnit(1)&&
            g.SummonNaturalAttack(shrub).Fixed==1&&!g.MonsterHostileTo(1)&&!g.CalmAllies(0,1),"shrub statistics and neutrality");
        AssertHide(g.AwakeningError(choice)!="","cannot reuse plant");
        choice.Cell=new Vector2Int(0,1);choice.Kind=2;
        g.RunHide(g.FinishAwakening(choice));
        var tree=g.FindSummon(2);
        AssertHide(tree!=null&&tree.Spaces==3&&tree.MaxHp==59&&tree.Armor==13&&g.SummonAbility(tree,0)==19&&
            g.SummonAttackBonus(tree)==6&&g.MindReach(2)==10&&tree.ResistsType(0)&&tree.ResistsType(1)&&
            g.ActorHitDice(2).Sides==12&&g.ActorHitDice(2).Count==7,"tree placement and profile");
        g.worldRounds=30L*DayRounds;g.RefreshCharms();
        AssertHide(!g.CharmedBy(1,0)&&g.Awakened(1)!=null&&g.SummonAbility(shrub,4)==10,"thirty day expiry");
        g=MindGame();
        choice.Cell=new Vector2Int(0,1);choice.Kind=1;
        g.RunHide(g.FinishAwakening(choice));
        shrub=g.FindSummon(1);
        g.map.StartMonsterMovementTurn(10);
        AssertHide(g.map.MoveMonster(new Vector2Int(1,1)),"move beside plant");
        g.results.Enqueue(20);g.RunHide(g.ResolveSpiritAttack(shrub,-1,true));
        AssertHide(g.combat.Hp==999&&g.results.Count==0,"plant natural attack, fixed damage remains one on a critical");
        Console.WriteLine("PASS: Awaken targets, intelligence, language, charm, plant statistics, occupancy and neutrality");
    }
    static TrainingGame DreamGame(bool nightmare)
    {
        var g=OrderGame();
        g.InitializeLaughter();
        g.spellMetadata.spells[0].name=DreamName;
        var route=g.SpellRoutes.Find(DreamName);
        var q=new SpellInput(false,5,5);
        g.dreamMessenger=-1;g.dreamTarget=0;
        AssertHide(route.Aftermath&&route.StartFocus&&route.Prepare(q)==null,"messenger must consent");
        g.dreamTarget=-1;g.dreamMessenger=0;g.dreamFamiliar=true;
        g.dreamText="一二三四五六七八九十多";g.dreamScare=true;
        AssertHide(route.Prepare(q)==null,"ten words max");
        g.dreamText="一二三四五六七八九十";g.dreamScare=nightmare;
        var plan=route.Prepare(q);
        AssertHide(plan!=null&&g.combat.TryUseMagicAction(),"dream prerequisites "+route.Error(q));
        plan(q);
        for(int i=1;i<=10;i++){
            AssertHide(g.minuteCast!=null&&g.minuteCast.Clock.Actions==i,"ten paid magic actions");
            g.EndMinuteCastingTurn();g.combat.EndRound();g.worldRounds++;
            if(i<10)g.RunHide(g.ContinueMinute());
        }
        g.RunHide(g.FinishMinuteCasting());
        AssertHide(!g.IsConcentrating&&g.dreams.Count==1&&g.DreamingMessenger(0)&&!g.combat.PlayerCanAct&&
            g.TimeSpellSpeed(0,30)==0&&!g.dreams[0].Entered,"trance waits without concentration");
        return g;
    }
    static void CheckDream()
    {
        var g=DreamGame(false);
        g.LeaveDream(g.dreams[0],"abort");
        AssertHide(g.dreams.Count==0&&g.combat.PlayerCanAct&&g.TimeSpellSpeed(0,30)==30,"voluntary exit");
        g=DreamGame(false);
        g.combat.MonsterSleepStage=2;g.RunHide(g.ResolveDreams());
        AssertHide(g.dreams[0].Entered,"normal dream");
        g.combat.MonsterSleepStage=0;g.RunHide(g.ResolveDreams());
        AssertHide(g.dreams.Count==0&&g.combat.Hp==1000,"conversation leaves no injury");
        g=DreamGame(true);g.results.Enqueue(1);
        g.combat.MonsterSleepStage=2;g.RunHide(g.ResolveDreams());
        AssertHide(g.dreams[0].Failed&&g.combat.Hp==1000&&g.results.Count==0,"failed nightmare waits for wake");
        g.LeaveDream(g.dreams[0],"exit after message");
        AssertHide(g.combat.PlayerCanAct&&g.dreams.Count==1,"release trance, keep pending damage");
        g.combat.MonsterSleepStage=0;
        foreach(int roll in new[]{1,2,6})g.results.Enqueue(roll);
        g.RunHide(g.ResolveDreams());g.RunHide(g.ResolveDreams());
        AssertHide(g.combat.Hp==991&&g.dreams.Count==0&&g.results.Count==0,"exactly 3d6 on wake once");
        g=DreamGame(false);g.dreams[0].Interactive=true;g.sleepingInRest=-1;
        var talk=g.ResolveDreams();
        AssertHide(talk.MoveNext()&&g.dreamPrompt==g.dreams[0],"optional manual dream conversation");
        g.LeaveDream(g.dreamPrompt,"exit");
        AssertHide(!talk.MoveNext()&&!g.rolling&&!g.DreamingMessenger(0),"manual conversation leaves no busy lock");
        g=DreamGame(true);g.results.Enqueue(20);
        g.RunHide(g.AdvanceRestWithDreams(-1,true,4800,()=>true));
        AssertHide(g.aftermathAdvanceCompleted&&g.combat.Hp==1000&&g.dreams.Count==0&&g.results.Count==0,"successful save grants rest");
        g=DreamGame(true);
        foreach(int roll in new[]{1,3,3,3})g.results.Enqueue(roll);
        g.RunHide(g.AdvanceRestWithDreams(-1,true,4800,()=>true));
        AssertHide(!g.aftermathAdvanceCompleted&&g.combat.Hp==991&&g.results.Count==0&&!g.DreamingMessenger(0),"failed save denies rest past expiry");
        g=DreamGame(true);g.worldRounds+=4800;g.RunHide(g.ResolveDreams());
        AssertHide(!g.DreamingMessenger(0)&&g.dreams.Count==0,"awake target times out");
        Console.WriteLine("PASS: Dream casting, ten words, trance and exit, delayed nightmare, waking, long rest and expiry");
    }
    static TrainingGame MemoryGame(int slot=5)
    {
        var g=OrderGame();
        g.InitializeLaughter();
        var route=g.SpellRoutes.Find(MemoryName);
        var q=new SpellInput(false,5,slot);
        g.memoryTarget=0;
        AssertHide(route.Prepare(q)==null,"may not target self");
        g.memoryTarget=-1;
        var plan=route.Prepare(q);
        AssertHide(route.StartFocus&&plan!=null,"valid visible target "+route.Error(q));
        g.combat.MarkBattleStarted();
        g.results.Enqueue(1);
        g.RunHide(plan(q));
        AssertHide(g.MemoryFixated(-1)&&g.CharmedBy(-1,0)&&!g.combat.MonsterCanAct&&
            !g.MonsterSeesPlayer&&g.HidingCanHear(-1,0)&&g.results.Count==0,"first action no combat advantage, trance can hear caster only");
        g.memoryEvent="巡逻";g.memoryLength="600";
        return g;
    }
    static void CheckMemory()
    {
        foreach(int slot in new[]{5,6,7,8,9}){
            var g=MemoryGame(slot);
            long limit=slot==9?long.MaxValue:MemoryDays(slot)*1440;
            if(slot<9){g.memoryAge=(limit+1).ToString();AssertHide(g.NarrationError()!="","reject old event");}
            g.memoryAge=limit.ToString();
            g.memoryLength="601";
            AssertHide(g.NarrationError()!="","ten minutes");
            g.memoryLength="600";g.orderLanguage[-1]=1;
            AssertHide(g.NarrationError()!="","must understand voice");
            g.orderLanguage[-1]=2;g.memoryMode=(slot-5)%4;
            if(g.memoryMode>=2){AssertHide(g.NarrationError()!="","missing replacement");g.memoryDescription="遇见旅人";}
            AssertHide(g.NarrationError()=="","legal narration "+g.NarrationError());
            g.CompleteNarration();
            AssertHide(g.narration.Finished&&g.alteredMemories.Count==0,"effect deferred until spell ends");
            g.worldRounds+=10;
            g.RefreshCharms();g.RefreshConcentration();
            AssertHide(!g.IsConcentrating&&!g.MemoryFixated(-1)&&g.alteredMemories.Count==1&&g.combat.MonsterCanAct,"effect persists after charm");
            if(slot%2==0)g.ApplyGreaterRestoration(-1,RestorationChoice.Charm);else g.RemoveCreatureCurses(-1);
            AssertHide(g.alteredMemories.Count==0,"true memory restored");
        }
        var a=MemoryGame();a.EndConcentration("interruption");
        AssertHide(!a.MemoryFixated(-1)&&a.alteredMemories.Count==0,"no change without narration");
        a=MemoryGame();a.CompleteNarration();
        a.combat.GrantMonsterTemporaryHp(3);a.combat.ApplyDamage(1);
        AssertHide(!a.IsConcentrating&&a.alteredMemories.Count==0,"damage cancels even completed narration");
        a=MemoryGame();a.CompleteNarration();
        a.NoteMemoryTarget(DirectSpell.Find("Mirror Image"),false,2);
        a.NoteMemoryTarget(DirectSpell.Find("Cure Wounds"),true,1);
        AssertHide(a.MemoryFixated(-1),"unrelated spell");
        a.NoteMemoryTarget(DirectSpell.Find("Cure Wounds"),false,1);
        AssertHide(!a.IsConcentrating&&a.alteredMemories.Count==0,"beneficial targeting interrupts");
        a=OrderGame();a.combat.MarkBattleStarted();
        a.results.Enqueue(1);a.results.Enqueue(20);
        a.RunHide(a.BeginMemory(new SpellInput(false,5,5),a.CaptureMemory()));
        AssertHide(a.results.Count==0&&a.narration==null,"engaged save rolls with advantage");
        Console.WriteLine("PASS: Modify Memory trance, consent-independent saves, voice, timings, interruptions and restoration");
    }
    static void CheckSeclusion()
    {
        var g=OrderGame();
        g.InitializeLaughter();
        var route=g.SpellRoutes.Find(SequesterName);
        var q=new SpellInput(false,1,7);
        g.seclusionActor=-1;
        AssertHide(route.Aftermath&&!route.StartFocus&&route.Prepare(q)==null,"willing target only");
        g.seclusionWilling=true;g.seclusionEvent="dawn";
        var cast=route.Prepare(q);
        AssertHide(cast!=null,"valid adjacent monster "+route.Error(q));
        g.seclusionActor=0;
        cast(q);
        AssertHide(g.combat.MonsterHelpless&&g.combat.MonsterProne&&!g.combat.MonsterCanMove&&
            !g.combat.MonsterCanAct&&!g.combat.MonsterReactionAvailable&&g.IntrinsicInvisible(-1)&&
            !g.PlayerSeesMonster&&!g.MonsterSeesPlayer&&g.WaterBreathingAllowed(false)&&g.Nondetected(-1)&&
            g.HiddenFromRemoteView(-1)&&g.BodyAura(-1)=="","suspended, invisible, untargetable by divination");
        g.senses.SeeInvisible(g.worldRounds);
        AssertHide(!g.PlayerSeesMonster,"magic cannot reveal a sequestered creature");
        var first=g.seclusions[0];
        g.seclusionActor=-1;g.seclusionWilling=true;
        g.CastSeclusion(g.CaptureSeclusion());
        g.EndSeclusion(first,"dawn");
        g.combat.ApplyDamage(0);
        AssertHide(g.Sequestered(-1)&&g.seclusions.Count==1,"independent conditions and zero damage");
        g.combat.MonsterSleepStage=2;g.combat.GrantMonsterTemporaryHp(5);
        g.combat.ApplyDamage(1);
        AssertHide(!g.Sequestered(-1)&&g.combat.MonsterProne&&g.combat.MonsterSleepStage==2&&
            g.combat.MonsterTemporaryHp==4&&!g.Nondetected(-1),"positive damage into temp hp, prone and independent sleep");
        g.seclusionActor=0;g.seclusionWilling=true;
        g.CastSeclusion(g.CaptureSeclusion());
        AssertHide(g.combat.PlayerHelpless&&g.combat.PlayerProne&&!g.combat.PlayerMovementReady&&
            !g.combat.PlayerCanAct&&!g.combat.PlayerReactionAvailable&&g.weaponGrip.Stowed,"self drops held weapon");
        g.combat.ApplyPlayerDamage(1);
        AssertHide(!g.combat.PlayerSuspended&&g.combat.PlayerCanAct,"self wakes");
        g.steedRules=new OtherworldlySteedRules(2,SteedKind.Fey);
        var ally=g.steed=g.steedRules.CreateUnit(8);
        AssertHide(g.map.AddSummon(ally,new Vector2Int(0,1)),"ally placement");
        g.HookLaughterSummon(ally);
        g.seclusionActor=8;g.seclusionWilling=true;
        g.CastSeclusion(g.CaptureSeclusion());
        AssertHide(ally.Helpless&&ally.EffectiveSpeed==0&&!ally.ControllerReady,"ally suspension");
        ally.Damage(1);
        AssertHide(!ally.Suspended&&ally.Prone,"ally damage ends suspension");

        g=OrderGame();g.SyncEquipmentObjects();
        var item=g.equipmentObjects.Weapon(0,g.selectedWeapon.InventoryKey,g.selectedWeapon.InventoryKey,2,false);
        g.seclusionMode=1;g.seclusionItem=item;
        g.CastSeclusion(g.CaptureSeclusion());
        AssertHide(g.Sequestered(item)&&!g.Sequestered(0)&&g.ObjectAura(item)=="","independent equipment protection");
        item.Integrity.ApplySection(0,0);
        AssertHide(g.Sequestered(item),"zero section loss");
        item.Integrity.ApplySection(0,1);
        item.Integrity.Mend(item.Integrity.Breaks[0]);
        AssertHide(!g.Sequestered(item),"mending does not reinstate spell");
        g.RefreshSeclusions();
        AssertHide(g.seclusions.Count==0,"clean invalid links");
        Console.WriteLine("PASS: Sequester consent, suspension, visibility, wards, damage, independent endings and equipment");
    }
    static void CheckInstantSummons()
    {
        var g=OrderGame();
        g.combat.MonsterWeaponIsHeld=true;
        g.SyncEquipmentObjects();
        var own=g.equipmentObjects.Weapon(0,g.selectedWeapon.InventoryKey,g.selectedWeapon.InventoryKey,2,false);
        var other=g.equipmentObjects.Weapon(-1,"custom","木桩手持武器",2,false);
        var route=g.SpellRoutes.Find(InstantName);
        var q=new SpellInput(false,1,6);
        g.instantTarget=own;
        AssertHide(!route.StartFocus&&route.Aftermath&&route.Prepare(q)==null,"confirm dimensions first");
        g.instantLength=true;
        var mark=route.Prepare(q);
        AssertHide(mark!=null,"mark weapon "+route.Error(q));
        g.instantTarget=other;
        g.combat.MonsterWeaponOunces=161;
        AssertHide(route.Prepare(q)==null,"ten pound item limit");
        mark(q);
        AssertHide(g.sapphires.Count==1&&g.MarkedForRecall(own)&&g.ObjectAura(own).Contains("咒法")&&!g.MarkedForRecall(other),"linked by identity");
        var names=new HashSet<string>();g.IdentifyEquipment(own,names);
        AssertHide(names.Contains(InstantTitle),"identify mark");
        var gem=g.sapphires[0];
        g.carriedWeapons.BeginBattle();
        AssertHide(g.carriedWeapons.Drop(own.InventoryKey,6,6,1,true),"remote drop");
        var inv=g.carriedWeapons.Find(own.InventoryKey);
        inv.Ground.Scene=22;g.weaponGrip.DropHeld();
        AssertHide(g.RecallError(gem)=="","ready: "+g.RecallError(gem));
        g.CrushSapphire(gem);
        AssertHide(g.sapphires.Count==0&&!g.MarkedForRecall(own)&&!g.combat.ActionAvailable&&
            !g.weaponGrip.Stowed&&!inv.Ground.Dropped&&g.carriedWeapons.Carried(own.InventoryKey),"cross-plane retrieval and magic action");
        g.combat.EndRound();g.CrushSapphire(gem);
        AssertHide(g.combat.ActionAvailable,"used sapphire cannot spend twice");
        g.combat.MonsterWeaponOunces=160;
        g.MarkForRecall(other);g.MarkForRecall(other);
        AssertHide(g.sapphires.Count==2&&g.sapphires[0].Serial!=g.sapphires[1].Serial,"separate sapphires");
        g.CrushSapphire(g.sapphires[0]);
        AssertHide(g.instantResult.Contains("正在携带")&&g.instantResult.Contains("木桩")&&g.MarkedForRecall(other)&&
            !g.monsterGroundWeapon.Dropped,"holder and location only");
        g.combat.EndRound();g.monsterGroundWeapon.Drop(8,2,1,true);
        g.monsterGroundWeapon.Scene=4;
        g.CrushSapphire(g.sapphires[0]);
        AssertHide(g.monsterGroundWeapon.WithinReach(0,0,1)&&g.monsterGroundWeapon.Scene==0&&
            !g.monsterGroundWeapon.Submerged&&!g.MarkedForRecall(other),"return foreign weapon without inventory theft");
        g=OrderGame();
        g.monsterArmor.Apply(1,true,false);g.SyncEquipmentObjects();
        var shield=g.equipmentObjects.Slot(-1,EquipmentObjectKind.Shield,0,"盾牌",true,2,false);
        g.MarkForRecall(shield);
        var mass=new BodyWeight(150,0);mass.SetArmorWeight(14);
        var old=g.map.Remains.Add(-1,5,4,1,"旧躯体",mass,1,true);
        g.equipmentObjects.Archive(-1,old.Id);g.monsterArmor.Apply(0,false,false);
        g.CrushSapphire(g.sapphires[0]);
        AssertHide(!old.Shield&&old.ArmorIndex==1&&old.Weight.ArmorPounds==8&&g.playerWeight.Weight.StoredGearOunces==96&&
            shield.Place==EquipmentObjectPlace.Carried&&shield.Carrier==0&&!g.PlayerHasShield,"recall one shield, conserve weight");
        g.ResetInstantSummons();
        AssertHide(g.sapphires.Count==0&&g.instantTarget==null,"reset links");
        Console.WriteLine("PASS: Instant Summons dimensions, eligibility, magic actions, single-use links, location, weapon ownership and armor mass");
    }
    static void CheckPlanarAlly()
    {
        var g=WallGame();
        var route=g.SpellRoutes.Find(AllyName);var q=new SpellInput(false,6,9);
        AssertHide(route.Aftermath&&route.StartFocus&&route.Prepare(q)==null,"patron required");
        var offer=g.allyDraft;
        offer.Patron="测试";offer.Template=4;offer.Accepted=true;
        g.visionColumn="8";g.visionRow="1";
        offer.TimeUnit=2;offer.Quantity="11";
        AssertHide(route.Prepare(q)==null,"ten day limit");
        offer.Quantity="10";offer.Discount=1;
        AssertHide(offer.Duration==10*DayRounds&&offer.Fee==50000,"daily fee");
        offer.Quantity="1";offer.TimeUnit=1;
        AssertHide(offer.Duration==600&&offer.Fee==500,"hourly fee");
        offer.TimeUnit=0;offer.Discount=0;
        AssertHide(offer.Duration==10&&offer.Fee==100,"minute fee");
        var cast=route.Prepare(q);
        AssertHide(cast!=null,"available site: "+route.Error(q));
        offer.Template=2;offer.Accepted=false;g.visionColumn="1";
        cast(q);AssertHide(g.minuteCast.Required==100,"channel ten minutes");
        for(int i=1;i<100;i++)AssertHide(g.minuteCast.Clock.Continue(i+1,i),"ally uninterrupted");
        g.worldRounds=100;g.RunHide(g.FinishMinuteCasting());
        var earth=g.FindSummon(1);
        AssertHide(earth!=null&&earth.CreatureType==5&&earth.MaxHp==70&&earth.Armor==17&&
            g.AllyFor(earth).Until==110&&g.SummonAbility(earth,0)==18&&earth.Orders.Kind==SummonCommandKind.AssistCombat&&
            !g.IsConcentrating&&!g.bestialSpirit.Active,"snapshotted independent elemental");
        g.results.Enqueue(20);g.results.Enqueue(1);g.results.Enqueue(1);
        g.RunHide(g.ResolveSpiritAttack(earth,-1,true));
        AssertHide(g.combat.Hp==988&&g.results.Count==0,"elemental attack uses its own dice");
        g.visionColumn="3";g.visionRow="5";
        g.RunHide(g.ReceiveEnvoy(g.CaptureAlly(),6));
        AssertHide(g.FindSummon(2)==null&&g.alliesById.Count==1,"no agreement");
        offer.Accepted=true;offer.Language=1;
        g.RunHide(g.ReceiveEnvoy(g.CaptureAlly(),6));
        AssertHide(g.FindSummon(3)==null&&g.alliesById.Count==1,"no shared language");
        offer.Language=2;offer.Quantity="2";offer.Assist=false;
        g.RunHide(g.ReceiveEnvoy(g.CaptureAlly(),6));
        var devil=g.FindSummon(4);
        AssertHide(devil!=null&&g.HasDevilSight(devil)&&devil.Orders.Kind==SummonCommandKind.Dodge&&
            g.SummonDamageBonus(earth)==10&&g.SummonDamageType(devil)==5,"different rules per envoy");
        AssertHide(!g.IssueSummonVerbalCommand(devil,SummonCommand.AssistCombat)&&
            devil.Orders.Kind==SummonCommandKind.Dodge,"respect agreement");
        AssertHide(route.Prepare(q)==null,"occupied site");
        g.worldRounds=109;g.RunHide(g.RefreshPlanarAllies());
        AssertHide(g.alliesById.Count==2,"no early expiry");
        g.worldRounds=110;g.RunHide(g.RefreshPlanarAllies());
        AssertHide(g.FindSummon(1)==null&&g.FindSummon(4)==devil,"independent durations");
        g.RunHide(g.FinishAllyTask(g.AllyFor(devil)));
        AssertHide(g.FindSummon(4)==null&&!g.rolling&&g.alliesById.Count==0,"early completion");
        offer.Template=0;
        g.RunHide(g.ReceiveEnvoy(g.CaptureAlly(),6));
        var archer=g.FindSummon(5);
        AssertHide(archer!=null&&g.ProfileFor(archer).Celestial&&g.SpiritAttackRange(archer)==600,"celestial profile");
        archer.Damage(200);g.RunHide(g.RefreshPlanarAllies());
        AssertHide(g.alliesById.Count==0,"death clears contract");
        g.map.PlaneLandingAllowed=(p,n)=>false;
        AssertHide(route.Prepare(q)==null,"arrival ward");
        Console.WriteLine("PASS: Planar Ally casting, communication, fees, agreements, independent attacks, returns and wards");
    }
    static void CheckPlanarBinding()
    {
        var g=OrderGame();
        var q=new SpellInput(false,1,5);
        var route=g.SpellRoutes.Find(BindingName);
        AssertHide(route.Aftermath&&route.StartFocus&&route.Prepare(q)==null,"humanoid excluded");
        int[] days={1,10,30,180,366};
        for(int i=0;i<5;i++)AssertHide(ServiceDuration(i+5)==days[i]*DayRounds,"planar binding duration");
        g.monsterProfile.TryApply(7,2);
        var cast=route.Prepare(q);
        AssertHide(cast!=null,"fiend is eligible: "+route.Error(q));
        g.bindingChoice=0;cast(q);
        AssertHide(!g.CanAdvanceMinute()&&g.minuteCast.Required==600,"no combat automation");
        for(int i=1;i<600;i++)AssertHide(g.minuteCast.Clock.Continue(i+1,i),"full hour");
        g.worldRounds=600;g.results.Enqueue(1);g.RunHide(g.FinishMinuteCasting());
        var bound=g.ActiveService(-1);
        AssertHide(bound!=null&&bound.Until==600+DayRounds&&!g.CharmedBy(-1,0)&&!g.IsConcentrating,"bound without charm");
        g.GiveServiceOrder(bound,ServiceOrder.Move,new Vector2Int(3,0));
        AssertHide(g.MonsterAvoidsTarget(0)&&bound.Order==ServiceOrder.Move,"spoken order");
        g.combat.BlockOpportunity(true);
        for(int i=0;i<2;i++){
            g.combat.StartMonsterTurn(false);g.map.StartMonsterMovementTurn(10);
            var turn=new CommandResolution();
            g.RunHide(g.FollowCommand(-1,turn));
            AssertHide(turn.Consumed&&g.combat.MonsterDodging,"service consumes turn");
            AssertHide(i==0?g.map.Monster==new Vector2Int(3,0)&&bound.Order==ServiceOrder.Report:
                g.map.Monster==new Vector2Int(1,0)&&bound.Order==ServiceOrder.Wait,"complete and return");
        }
        g.silence.Begin(0,0,g.worldRounds);
        g.GiveServiceOrder(bound,ServiceOrder.Defend);
        AssertHide(bound.Order==ServiceOrder.Wait,"silence blocks new spoken order");
        g.worldRounds=bound.Until;g.RefreshServices();
        AssertHide(!g.FollowingService(-1)&&g.services.Count==0&&!g.MonsterAvoidsTarget(0),"expired service");
        g=WallGame();g.monsterProfile.TryApply(6,2);
        g.BeginBinding(-1,g.FriendsIdentity(-1),6,1);
        g.map.StartMonsterMovementTurn(30);
        AssertHide(g.map.MoveMonster(new Vector2Int(13,0))&&!g.IsConcentrating&&g.minuteCast==null,"sixty foot limit");
        g=OrderGame();g.monsterProfile.TryApply(2,2);
        g.combat.Aftermath=true;g.EnsureAftermathTurns();
        AssertHide(g.combat.TryUseAftermathMagicAction(),"first action");
        g.BeginBinding(-1,g.FriendsIdentity(-1),9,1);
        AssertHide(g.CanAdvanceMinute(),"auto channel available");
        g.results.Enqueue(20);g.RunHide(g.AdvanceMinuteCasting());
        AssertHide(g.worldRounds==600&&g.combat.Round==601&&g.minuteCast==null&&!g.rolling&&!g.advancingMinute&&
            g.services.Count==0&&g.results.Count==0,"six hundred actual rounds and successful save");
        Console.WriteLine("PASS: Planar Binding, spell duration, spoken orders, return and automatic post-battle casting");
    }
    void FinishIdentifyTest()
    {
        AssertHide(minuteCast!=null&&minuteCast.Required==10&&minuteCast.ContactError()=="","ten rounds in contact");
        for(int i=1;i<10;i++)AssertHide(minuteCast.Clock.Continue(i+1,i),"continue identification");
        worldRounds=10;RunHide(FinishMinuteCasting());
        AssertHide(!IsConcentrating&&minuteCast==null&&identifyReport!="","identify finished");
    }
    static void CheckIdentify()
    {
        var g=MindGame();
        var q=new SpellInput(false,1,1);
        var route=g.SpellRoutes.Find(IdentifyName);
        AssertHide(route.StartFocus&&route.Aftermath&&route.Prepare(q)==null,"must choose a target");
        g.identifyChoice=g.IdentifyBody(-1);
        g.mageArmor.Grant(false,0);g.jumpEffect.Grant(false,0);
        g.deathWard.Cast(true,0);
        var cast=route.Prepare(q);
        AssertHide(cast!=null,"identify adjacent actor: "+route.Error(q));
        g.identifyChoice=g.IdentifyBody(0);cast(q);
        g.timedBuffs.Longstrider(false,1);
        g.FinishIdentifyTest();
        AssertHide(g.identifyReport.Contains("法师护甲")&&g.identifyReport.Contains("大步奔行")&&
            !g.identifyReport.Contains("防死结界")&&!g.identifyReport.Contains("跳跃术"),"read current effects of original body");
        g=MindGame();
        g.identifyChoice=g.IdentifyBody(-1);
        g.BeginIdentify(g.identifyChoice);
        g.map.StartMonsterMovementTurn(30);
        AssertHide(g.map.MoveMonster(new Vector2Int(2,0))&&g.minuteCast==null&&!g.IsConcentrating,"broken touch");
        AssertHide(g.map.MoveMonster(new Vector2Int(1,0))&&g.identifyReport==""&&g.minuteCast==null,"no revival of interrupted cast");
        g.Signature(-1,false,true).ProtectedUntil=55;
        AssertHide(g.IdentifyError()!="","nondetection");
        g=OrderGame();g.PrepareSurvey();
        var item=g.equipmentObjects.Find(g.observations.Find(t=>t.Item).Id);
        g.identifyChoice=g.IdentifyGear(item);
        g.Signature(item.Id,true,true).Cast(0,0);
        g.equipmentObjects.SetMagic(item.Id,true);
        g.timedBuffs.MagicWeapon(item.Name,3,0,item.Id);
        AssertHide(g.objectLight.Cast(item.Id,255,255,255,0)&&g.ObjectAura(item)=="","false aura hides from survey");
        var gear=g.SpellRoutes.Find(IdentifyName).Prepare(q);
        AssertHide(gear!=null,"identify gear: "+g.IdentifyError());
        gear(q);g.FinishIdentifyTest();
        AssertHide(g.identifyReport.Contains("魔化武器")&&g.identifyReport.Contains("各+2")&&
            g.identifyReport.Contains("光亮术")&&g.identifyReport.Contains("涅斯图魔法灵光")&&
            g.identifyReport.Contains("永久魔法装备"),"identify spells, not apparent aura");
        g.Signature(item.Id,true,true).ProtectedUntil=20;
        AssertHide(g.IdentifyError()!="","warded equipment blocked");
        g.ResetIdentify();
        AssertHide(g.identifyChoice==null&&g.identifyReport=="","reset identify");
        g=MindGame();
        var letter=new Letter{Original="secret",Until=100};
        g.letters.Add(letter);
        g.BeginIdentify(new IdentifySubject{Manuscript=letter,Name="手稿"});
        g.FinishIdentifyTest();
        AssertHide(g.identifyReport.Contains("迷幻手稿")&&!g.identifyReport.Contains("secret"),"identify does not reveal contents");
        Console.WriteLine("PASS: Identify continuous contact, live body effects, wards, equipment and letters");
    }
    static void CheckMending()
    {
        var g=OrderGame();g.PrepareSurvey();
        var item=g.equipmentObjects.Find(g.observations.Find(t=>t.Item).Id);
        var hp=item.Integrity;
        int max=hp.MaxHp;
        hp.ApplySection(0,1);
        hp.ApplySection(0,int.MaxValue);
        hp.ApplySection(0,5);
        AssertHide(hp.Destroyed&&hp.Breaks.Count==2&&hp.Breaks[1].LostHp==max-1,"actual loss only");
        g.mendObject=item;g.mendBreak=hp.Breaks[0];
        AssertHide(g.MendingError()!="","confirm crack size first");
        g.mendConfirmed=true;
        AssertHide(g.MendingError()=="","can mend a fragment");
        var q=new SpellInput(false,5,0);
        var cast=g.SpellRoutes.Find(MendingName).Prepare(q);
        g.mendBreak=hp.Breaks[1];
        cast(q);
        AssertHide(g.minuteCast.Required==10&&hp.Hp==0,"one minute cast");
        for(int i=1;i<10;i++)AssertHide(g.minuteCast.Clock.Continue(i+1,i),"continue mending");
        g.worldRounds=10;g.RunHide(g.FinishMinuteCasting());
        AssertHide(!hp.Destroyed&&hp.Hp==1&&hp.Breaks.Count==1,"frozen damage record and restored usability");
        var last=hp.Breaks[0];
        hp.Disintegrate(0);
        AssertHide(hp.Destroyed&&!hp.Mend(last)&&hp.Breaks.Count==0,"ash cannot be repaired");
        var large=new ObjectIntegrity(5,ObjectMaterial.Iron);
        large.ApplySection(0,3);large.ApplySection(1,4);
        var retained=large.Breaks[1];
        large.Disintegrate(0);
        AssertHide(large.Mend(retained)&&!large.Mend(retained)&&large.Sections[0].Hp==0,"independent sections, no double repair");
    }
    static void CheckPlantSpeech()
    {
        var g=MindGame();
        AssertHide(g.monsterProfile.TryApply(12,2)&&!g.UnderstandsSpeech(0,-1,false,false,false),"plant speech starts inactive");
        g.plantRequest=2;
        var hole=new Vector2Int(2,1);
        g.barrenCells.Add(hole);
        var area=g.PlanPlantSpeech();
        AssertHide(area.Area.Contains(new Vector2Int(6,0))&&!area.Area.Contains(new Vector2Int(7,0))&&
            area.Area.Contains(hole)&&!area.Vegetation.Contains(hole),"plant speech range and exclusions");
        g.StartPlantSpeech(area);
        AssertHide(g.UnderstandsSpeech(0,-1,false,false,false)&&g.UnderstandsSpeech(-1,0,false,false,false),"speak with a Plant");
        AssertHide(g.FullDifficultTerrain(1,0,1)&&!g.FullDifficultTerrain(1,0,2),"all footprint must be difficult");
        g.silence.Begin(0,0,0);
        AssertHide(!g.PlantsHear(area)&&!g.UnderstandsSpeech(-1,0,false,false,false),"speech blocked by silence");
        g.silence.Clear();
        g.AskPlants(area,false);
        AssertHide(g.history[0].Contains("木桩")&&g.combat.ActionAvailable,"plant sightings");
        g.plantRequest=1;
        g.entangle.Begin(0,0,18,g.worldRounds);g.entangle.Bind(-1,g.worldRounds);
        g.StartPlantSpeech(g.PlanPlantSpeech());
        AssertHide(!g.FullDifficultTerrain(1,0,1)&&g.entangle.Restrained(-1,0),"remove plant terrain without ending restraint");
        g.grease.Add(1,0,15,18,0);
        AssertHide(g.FullDifficultTerrain(1,0,1),"independent grease terrain");
        g.worldRounds=100;
        AssertHide(!g.InPlantAudience(-1)&&!g.FullDifficultTerrain(1,0,1),"ten minute expiry");
        g.ResetLanguage();
        AssertHide(g.audiences.Count==0&&g.plantVisits.Count==0&&g.barrenCells.Count==0,"clear plant speech");
        g=WallGame();
        g.monsterProfile.TryApply(12,2);
        g.RecordPlantTravel(-1,new Vector2Int(6,0),new Vector2Int(8,0),1,1,false);
        g.worldRounds=14399;
        area=g.PlanPlantSpeech();g.StartPlantSpeech(area);
        AssertHide(!g.InPlantAudience(-1),"no speech to plants outside area");
        g.AskPlants(area,false);
        AssertHide(g.history[0].Contains("木桩"),"past visitor in fixed area");
        g.worldRounds++;
        g.AskPlants(area,false);
        AssertHide(!g.history[0].Contains("木桩"),"one day boundary");
        g.map.SetActorScene(-1,1);
        AssertHide(!g.InPlantAudience(-1),"different scene");
    }
    static void CheckMinorWonders()
    {
        var g=MindGame();
        const string miracle="Thaumaturgy",trick="Prestidigitation",nature="Druidcraft",elements="Elementalism";
        var q=new SpellInput(false,5,0);
        foreach(string name in new[]{miracle,trick,nature,elements}){
            var route=g.SpellRoutes.Find(name);
            AssertHide(route!=null&&route.Aftermath&&!route.StartFocus&&route.Error(q)=="","wonder route "+name);
        }
        g.ChooseWonder(miracle,1);
        var prepared=g.SpellRoutes.Find(miracle).Prepare(q);
        g.ChooseWonder(miracle,0);
        prepared(q);
        AssertHide(g.BoomingVoice&&g.BodyAura(0).Contains("变化"),"captured booming voice");
        g.results.Enqueue(1);g.results.Enqueue(19);
        bool pass=false;
        g.RunHide(g.RollSkillCheck(15,forcedSkill:15,resolved:value=>pass=value));
        AssertHide(pass&&g.results.Count==0,"Intimidation with advantage");
        g.CastWonder(g.CaptureWonder(miracle));
        g.ChooseWonder(miracle,5);g.CastWonder(g.CaptureWonder(miracle));
        AssertHide(g.activeWonders.Count==3&&g.WonderError(g.CaptureWonder(miracle))!="","three spell limit");
        g.ChooseWonder(miracle,4);
        AssertHide(g.WonderError(g.CaptureWonder(miracle))=="","instantaneous effects do not count");
        g.ChooseWonder(miracle,5);g.wonderReplace=g.activeWonders[0];g.CastWonder(g.CaptureWonder(miracle));
        AssertHide(g.activeWonders.Count==3&&!g.BoomingVoice,"choose replaced effect");
        g.ChooseWonder(trick,6);
        g.visionColumn="4";
        AssertHide(g.WonderError(g.CaptureWonder(trick))!="","ten foot limit");
        g.visionColumn="3";g.CastWonder(g.CaptureWonder(trick));
        AssertHide(g.activeWonders.Count==4,"separate spell limits");
        g.ApplySharedTurnEnd(0);g.ApplySharedTurnEnd(-1);
        AssertHide(g.activeWonders.Count==4,"trinket survives other turns");
        g.ApplySharedTurnEnd(0);
        AssertHide(g.activeWonders.Count==3,"trinket expires on second player turn end");
        g.ChooseWonder(elements,4);g.CastWonder(g.CaptureWonder(elements));
        g.ChooseWonder(elements,5);g.CastWonder(g.CaptureWonder(elements));
        g.ChooseWonder(nature,0);g.CastWonder(g.CaptureWonder(nature));
        AssertHide(g.activeWonders.Count==6,"water, sculpt and forecast");
        g.worldRounds=1;g.RefreshWonders();
        AssertHide(g.activeWonders.Count==5,"forecast expires after one round");
        g.worldRounds=10;g.RefreshWonders();
        AssertHide(g.activeWonders.Count==1,"minute effects expire");
        g.worldRounds=600;g.RefreshWonders();
        AssertHide(g.activeWonders.Count==0,"sculpt expires");
        g=OrderGame();g.PrepareSurvey();
        var gear=g.observations.Find(t=>t.Item);
        g.ChooseWonder(trick,5);
        g.wonderItem=g.equipmentObjects.Find(gear.Id);
        g.CastWonder(g.CaptureWonder(trick));
        AssertHide(g.ObjectAura(g.wonderItem).Contains("变化"),"detect mark on equipment");
        g.mouthItem=gear.Id;g.cueMode=3;g.cueCondition="鸣钟";g.cueRounds="1";g.imageSound="开门";
        var mouth=g.CapturePerformance(true);
        g.RunHide(g.PlaceMouth(mouth));
        g.ChooseWonder(miracle,4);g.wonderText="鸣钟";
        g.silence.Begin(0,0,0);g.CastWonder(g.CaptureWonder(miracle));
        AssertHide(mouth.Ends==0&&g.history[0].Contains("无人听见"),"silence prevents phantom sound trigger");
        g.silence.Clear();g.CastWonder(g.CaptureWonder(miracle));
        AssertHide(mouth.Ends==1,"phantom sound triggers mouth");
        g.ResetWonders();
        AssertHide(g.activeWonders.Count==0&&g.wonderItem==null,"reset minor wonders");
    }
    static void CheckEyebite()
    {
        var g=MindGame();
        g.InitializeStinkingCloud();
        g.combat.MonsterDamaged=g.WakeSleepMonster;
        g.vision.BaseLight=2;
        AssertHide(g.GazeError(-1,false)!="","gaze must see target");
        g.vision.BaseLight=0;
        g.results.Enqueue(20);
        g.RunHide(g.CastEyebite(-1,1,5));
        AssertHide(g.GazeActive&&g.GazeError(-1,true)!=""&&g.GazeError(-1,false)=="","gaze resistance per casting");
        g.RunHide(g.RepeatGaze(-1,0));
        AssertHide(g.combat.MagicActionAvailable,"resisted gaze does not spend action");
        g.EndConcentration("test");
        g.results.Enqueue(1);
        g.RunHide(g.CastEyebite(-1,0,5));
        AssertHide(g.combat.MonsterSleepStage==2&&g.combat.MonsterProne,"gaze immediate sleep");
        g.combat.ApplyDamage(0);
        AssertHide(g.combat.MonsterSleepStage==2,"zero damage");
        g.combat.ApplyDamage(1);
        AssertHide(g.combat.MonsterSleepStage==0&&g.combat.MonsterProne&&g.GazeActive,"damage wakes, gaze remains");
        g.terrainActor=0;
        g.results.Enqueue(1);
        g.RunHide(g.RepeatGaze(-1,2));
        AssertHide(g.combat.MonsterPoisoned&&!g.combat.MagicActionAvailable&&g.gazeTurn==g.terrainTurn,"poison gaze costs magic action");
        g.combat.ClearPoison(false);
        AssertHide(!g.combat.MonsterPoisoned&&g.GazeActive,"cure leaves focus");
        g.results.Enqueue(1);g.RunHide(g.ResolveGaze(-1,2));
        g.turnConditions.Add(0,-1,3,g.worldRounds);
        g.EndConcentration("test");
        AssertHide(g.combat.MonsterPoisoned,"other poison survives");
        g.worldRounds+=2;
        AssertHide(!g.combat.MonsterPoisoned,"no lingering gaze poison");
        g.results.Enqueue(1);
        g.RunHide(g.CastEyebite(-1,1,5));
        g.vision.BaseLight=2;
        AssertHide(g.FearSpellActive(-1)&&!g.FearEndAvailable(-1),"panic does not use Fear end save");
        g.ObservePanicEscape(-1,new Vector2Int(10,0),new Vector2Int(11,0),1,1,false);
        AssertHide(g.FearSpellActive(-1),"panic persists at 55 feet");
        g.ObservePanicEscape(-1,new Vector2Int(11,0),new Vector2Int(12,0),1,1,false);
        AssertHide(!g.FearSpellActive(-1)&&g.GazeActive,"panic ends at 60 feet out of sight");
        g.EndConcentration("test");
        AssertHide(!g.fearSpell.Panic&&g.gazeSaved.Count==0,"end gaze");
    }
    static void CheckPathGuidance()
    {
        foreach(var name in new[]{"Demiplane","Leomund’s Secret Chest","Mordenkainen’s Magnificent Mansion","Rope Trick","Knock","Arcane Lock"})
            AssertHide(LearningOnly.Contains(name)&&DirectSpell.Find(name)==null&&LearningScopeSummary(name).Length>46,"study scope "+name);
        var g=WallGame();
        var route=g.SpellRoutes.Find(FindPathName);
        var q=new SpellInput(true,1,6);
        g.visionColumn="9";g.visionRow="1";
        AssertHide(route.Aftermath&&route.StartFocus&&route.Prepare(q)==null,"require known place");
        g.pathFamiliar=true;g.pathPlace="Bridge";
        var start=route.Prepare(q);
        g.visionColumn="2";g.pathPlace="changed";start(q);
        AssertHide(g.minuteCast.Required==10&&!g.Guiding,"one minute before guidance");
        for(int i=1;i<10;i++)AssertHide(g.minuteCast.Clock.Continue(i+1,i),"maintain path casting");
        g.worldRounds=10;g.RunHide(g.FinishMinuteCasting());
        AssertHide(g.Guiding&&g.guidingTo.Name=="Bridge"&&g.pathDistance==40&&g.pathCells.Count==8&&
            g.pathCells[7]==new Vector2Int(8,0)&&g.concentrationExpiresWorld==14410,"fixed destination and full route");
        var wall=new WallGeometry("Wall of Force"){Scene=0,Slot=5,Dc=12,Expires=100};
        wall.Line(new WallGeometry.Point(4.5,.5),new WallGeometry.Point(4.5,4.5));
        g.walls.Add(wall);g.ComputeGuidancePath();
        AssertHide(g.pathDistance>40&&g.pathCells.Exists(p=>p.y>=5)&&g.map.Player==Vector2Int.zero,"non-mutating physical detour");
        g.walls.Clear();wall=new WallGeometry("Wall of Force"){Scene=0,Slot=5,Expires=100};
        wall.Line(new WallGeometry.Point(4,0),new WallGeometry.Point(4,20));
        g.walls.Add(wall);g.ComputeGuidancePath();
        AssertHide(g.pathCells.Count==0&&g.Guiding,"no false route to unreachable place");
        g.map.SetActorScene(0,1);g.map.ViewScene(1);g.ComputeGuidancePath();
        AssertHide(!g.SamePathScene&&g.Guiding,"different plane suspends guidance");
        g.map.SetActorScene(0,0);g.map.ViewScene(0);g.worldRounds=100;g.ComputeGuidancePath();
        AssertHide(g.pathDistance==40&&g.Guiding,"return and wall expiry");
        g.worldRounds=14410;g.RefreshConcentration();
        AssertHide(!g.Guiding&&g.guidingTo==null&&!g.IsConcentrating,"one day expires");
    }
    public static void Main()
    {
        foreach(string name in new[]{"Astral Projection","Etherealness","Teleportation Circle","Transport via Plants","Word of Recall","Teleport","Plane Shift","Gate"})
            AssertHide(LearningOnly.Contains(name)&&DirectSpell.Find(name)==null&&LearningScopeSummary(name).Contains("位面旅行"),"learning-only travel "+name);
        CheckSiteWards();
        CheckPathGuidance();
        CheckBestowCurse();
        CheckGlobes();
        CheckMageHand();
        CheckServant();
        CheckDisk();
        CheckPhantom();
        CheckBlink();
        CheckPalm();
        CheckKinesis();
        CheckSphere();
        CheckStoredMagic();
        CheckDevotionAndFiend();
        CheckHunter();
        CheckEvoker();
        CheckLifeDomain();
        CheckSubclasses();
        CheckWishAreas();
        CheckWishGroups();
        CheckWish();
        CheckTrueExchange();
        CheckGreaterForms();
        CheckJar();
        CheckImprisonment();
        CheckFort();
        CheckTactileLandscape();
        CheckHallow();
        CheckElixirs();
        CheckCrafts();
        CheckFeast();
        CheckProvisions();
        CheckAnimalDispel();
        CheckAntimagic();
        CheckSnowCopy();
        CheckCloneVessels();
        CheckRaiseNight();
        CheckInscriptionEvents();
        CheckDispelMagic();
        CheckInfluences();
        CheckStoneMeld();
        CheckWeather();
        CheckStoppedTime();
        CheckWave();
        CheckVengeance();
        CheckQuake();
        CheckHut();
        CheckInvulnerability();
        CheckGate();
        CheckMending();
        CheckIdentify();
        CheckPlanarBinding();
        CheckPlanarAlly();
        CheckInstantSummons();
        CheckSeclusion();
        CheckMemory();
        CheckDream();
        CheckAwaken();
        CheckTreeStride();
        CheckPlantSpeech();
        CheckMinorWonders();
        CheckEyebite();
        CheckThoughts();
        CheckInterview();
        CheckLanguages();
        CheckLinks();
        CheckLandscape();
        CheckWritingAndLore();
        CheckPerformances();
        CheckDoubles();
        CheckImages();
        CheckConfusion();
        CheckAppearances();
        CheckCrown();
        CheckDomination();
        CheckCompulsion();
        CheckMindAndRays();
        CheckPrisms();
        CheckDoors();
        CheckSpiritEffects();
        CheckWalls();
        CheckHaste();
        CheckSlow();
        CheckMeteors();
        CheckSunbeam();
        CheckInsects();
        CheckCloudkill();
        CheckWoodland();
        CheckSunburst();
        CheckOracles();
        CheckOrders();
        CheckPhantasm();
        CheckKiller();
        CheckLifeAura();
        CheckRestoration();
        var g=new TrainingGame();
        g.map.EnemyEligible=g.MonsterLocatedEnemy;
        AssertHide(g.map.Lock(),"lock");
        g.vision.BaseLight=2;
        g.skillDirty=false;
        g.skillSignature=SkillCreationRules.Signature(g.classes);
        g.playerSkillTiers[3]=1;
        g.results.Enqueue(13);
        g.RunHide(g.RollSkillCheck(15,hidingCheck:true));
        AssertHide(g.hiding.Dc(0)==15 && !g.combat.ActionAvailable,"stored DC and action");
        AssertHide(!g.MonsterLocatedEnemy(0)&&g.LocationKnown(0,0),"enemy loses player only");
        AssertHide(g.map.NearestEnemyInReach(true,int.MaxValue)<0,"no target");
        AssertHide(!g.MonsterAreaTargets(g.map.Player,5,planning:true).Contains(0)
                   &&g.MonsterAreaTargets(g.map.Player,5).Contains(0),"area planning vs incidental hit");
        var start=g.map.Monster;
        g.results.Enqueue(14);
        g.RunHide(g.MonsterSearchHidden());
        AssertHide(g.hiding.Hidden(0)&&!g.combat.MonsterActionAvailable&&g.map.Monster==start,"failed search paid, no pursuit");
        g.combat.StartMonsterTurn();
        g.results.Enqueue(15);
        g.RunHide(g.MonsterSearchHidden());
        AssertHide(!g.hiding.Hidden(0)&&!g.combat.MonsterActionAvailable&&g.map.Monster==start,"equal active perception reveals");
        g.combat.StartMonsterTurn();
        g.hiding.Begin(0,15);
        g.monsterSkillTiers[12]=1;
        g.combat.MonsterProficiencyBonus=5;
        g.silence.Begin(0,0,0);
        g.RefreshHiding();
        AssertHide(g.hiding.Hidden(0),"no usable sense");
        g.silence.Clear();
        g.RefreshHiding();
        AssertHide(!g.hiding.Hidden(0)&&g.combat.MonsterActionAvailable,"passive equality free");
        g.combat.MonsterProficiencyBonus=0;
        g.hiding.Begin(0,21);
        g.results.Enqueue(20);
        g.RunHide(g.MonsterSearchHidden());
        AssertHide(g.hiding.Hidden(0),"natural twenty does not bypass skill DC");
        g.map.SetActorScene(-1,1);
        g.vision.BaseLight=0;
        g.RefreshHiding();
        AssertHide(g.hiding.Hidden(0),"other plane");
        g.map.SetActorScene(-1,0);
        g.RefreshHiding();
        AssertHide(!g.hiding.Hidden(0)&&g.HideError(0)!="","exposed");
        g.vision.BaseLight=2;
        g.combat.EndRound();
        g.passTrace.Begin(new[]{0},0);
        g.results.Enqueue(4);
        int paid=0;
        g.RunHide(g.RollSkillCheck(15,hidingCheck:true,payment:()=>++paid==1));
        AssertHide(g.hiding.Dc(0)==16&&g.combat.ActionAvailable&&paid==1,"trace bonus and independent resource");
        g.senses.NormalInvisibility(true,0);
        g.vision.BaseLight=0;
        g.RefreshHiding();
        AssertHide(g.hiding.Hidden(0),"independent magical source blocks sight");
        g.NoteSanctuaryAttack(0,-1);
        AssertHide(!g.hiding.Hidden(0)&&g.senses.Invisible(true,0)&&g.MonsterLocatedEnemy(0),"only hiding ends");
        g.spellMetadata=new SpellMetadataSet{spells=new[]{new SpellMetadata{name="S",components=new[]{"姿势"}},new SpellMetadata{name="V",components=new[]{"声音"}}}};
        g.hiding.Begin(0,25);
        g.HiddenVoice(0,"S");
        AssertHide(g.hiding.Hidden(0),"silent casting");
        g.HiddenVoice(0,"V");
        AssertHide(!g.hiding.Hidden(0),"verbal casting");
        g.vision.BaseLight=2;
        g.hiding.Begin(0,25);
        var unit=new SummonedUnit(1,"Spirit",10,12,30,2,1);
        AssertHide(g.map.AddSummon(unit,new Vector2Int(2,2))&&g.map.NearestEnemyInReach(true,100)==1,"other known enemy");
        g.hiding.Begin(-1,26);
        g.mindSpike.Cast(false,0);
        AssertHide(g.LocationKnown(0,-1)&&!g.PlayerSeesMonster,"tracking is not sight");
        g.hiding.Clear();
        AssertHide(!g.hiding.Any&&g.results.Count==0,"clear");
        Console.WriteLine("PASS: formal Hide, action cost, trace, active/passive discovery, sound, planes, targeting, separate invisibility");
    }
}
