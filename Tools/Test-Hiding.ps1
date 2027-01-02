param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$engine="$UnityData/Managed/UnityEngine"
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP "DNDFight_Hiding_$PID.exe"
$oldPath=$env:MONO_PATH
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $dir=Join-Path (Get-Location) 'Temp/HidingChecks'
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    $options=@('-nologo','-nostdlib+','-main:TrainingGame',('-out:"'+$out+'"'))
    Get-ChildItem $engine,"$UnityData/NetStandard/ref/2.1.0" -Filter '*.dll' | ForEach-Object {$options+='-r:"'+$_.FullName+'"'}
    $diceSources=@('HailThornsSpell','ElementalWeaponSpell','MagicMissile','Spellcasting','RaisedUndeadActions','StoredSpellRelease','GlyphRuntime','MeldIntoStoneSpell','ControlWeatherSpell','TimeStopSpell','TsunamiSpell','VengeanceStormSpell','BigbyHandSpell','BlinkSpell','DeathAndDying','ForbiddanceSpell','BestowDamage','SpellGlobes','OracleSpells','MentalCommunication','ConfusionSpell','ConfusionMelee','UndeadSpirit','FiendSpirit','DragonBreathSpell','ConstructSpirit','SpiritProfileActions','CrusaderMantleSpell','SummonActions','MarksAndBane','MonsterAreaSpells','FaithfulHoundSpell','FountOfMoonlightSpell','RadianceStormSpell','SynapticStaticSpell','ContagionSpell','GraspingVineSpell','MazeSpell','SteelWindStrikeSpell','ConjureCelestialSpell','MinorElementalsSpell','ConjureElementalSpell','PrismaticSpraySpell','PrismaticWallSpell','DisintegrateSpell','DimensionDoorSpell','WallRuntime','WallAttacks','ResurrectionRuntime','WoodlandBeingsSpell','SurfaceHazardSpell','SunbeamSpell','MeteorSwarmSpell','SlowSpell','SunburstSpell','PhantasmalKillerSpell','BefuddlementSpell','RescueLifeRuntime','SavingThrowEffects','EnfeeblementSpell')
    foreach($file in Get-ChildItem Assets/Scripts -Filter '*.cs'){
        $path=$file.FullName
        if($file.BaseName -in @('TrainingGame','EnsnaringStrikeSpell','SearingSmiteSpell','SizeChangeSpell','StarryWispSpell','HunterRuntime','SubclassRuntime','WishSpell','WishReplay','MagicJarSpell','FortSpell','BubblingCauldronSpell','HeroesFeastSpell','SpellLibrary','RangedSpellAttack','HidingRuntime','SkillUI','HidingAuxiliaryActions','BlackTentaclesEscape','PrayerOfHealingSpell','MonsterDamage') -or $file.BaseName -in $diceSources){
            # Keep real field initializers and rules, bypass the native scene constructor and feed deterministic dice.
            $source=Get-Content $path -Raw -Encoding utf8
            if($file.BaseName -eq 'TrainingGame'){$source=$source.Replace('TrainingGame : MonoBehaviour','TrainingGame : UnityEngine.Object').Replace('Random.Range(1,','TestDie(1,')}
            elseif($file.BaseName -eq 'MonsterDamage'){$source=$source.Replace('UnityEngine.Random.Range(', 'TrainingGame.PacketTestDie(')}
            elseif($file.BaseName -in $diceSources){$source=$source.Replace('Random.Range(', 'TestDie(')}
            else {$source=$source.Replace('UnityEngine.Random.Range(', 'TestDie(')}
            $path=Join-Path $dir $file.Name
            [IO.File]::WriteAllText($path,$source)
        }
        $options+='"'+$path+'"'
    }
    $response=Join-Path $dir 'compile.rsp'
    [IO.File]::WriteAllLines($response,[string[]]$options,[Text.UTF8Encoding]::new($true))
    & $mono $csc -noconfig "@$response" Tools/Tests/HidingChecks.cs Tools/Tests/WallChecks.cs Tools/Tests/SpiritChecks.cs Tools/Tests/DoorChecks.cs Tools/Tests/PrismChecks.cs Tools/Tests/MindAndRayChecks.cs Tools/Tests/WoodlandChecks.cs Tools/Tests/CloudkillChecks.cs Tools/Tests/InsectPlagueChecks.cs Tools/Tests/SunbeamChecks.cs Tools/Tests/MeteorSwarmChecks.cs Tools/Tests/HasteChecks.cs Tools/Tests/SlowSpellChecks.cs Tools/Tests/SunburstChecks.cs Tools/Tests/KillerChecks.cs Tools/Tests/LifeAuraChecks.cs Tools/Tests/BefuddlementChecks.cs Tools/Tests/GlobeChecks.cs Tools/Tests/BestowCurseChecks.cs Tools/Tests/SiteWardChecks.cs
    if($LASTEXITCODE -ne 0){throw 'Hiding compilation failed'}
    $env:MONO_PATH=$engine
    & $mono $out
    if($LASTEXITCODE -ne 0){throw 'Hiding checks failed'}
} finally {$env:MONO_PATH=$oldPath;Pop-Location}
