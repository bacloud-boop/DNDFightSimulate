param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe";$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$source=Get-Content Assets/Scripts/SanctuaryTargeting.cs -Raw -Encoding utf8
$a=$source.IndexOf(' sealed class SanctuaryPlan ');$b=$source.IndexOf(' static bool SanctuarySpellSight(',$a)
$c=$source.IndexOf(' IEnumerator CheckSanctuary(');$d=$source.IndexOf(' void DrawSanctuaryRetarget(',$c)
if($a -lt 0 -or $b -lt 0 -or $c -lt 0 -or $d -lt 0){throw 'Actual Sanctuary preflight not found'}
$adapter=Join-Path (Get-Location) 'Temp/SanctuaryOrbAdapter.cs'
[IO.File]::WriteAllText($adapter,'using System;using System.Collections;using System.Collections.Generic;public sealed partial class TrainingGame {'+$source.Substring($a,$b-$a)+$source.Substring($c,$d-$c)+'}',[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_SanctuaryOrbRuntimeChecks.exe'
& $mono $csc -nologo -nowarn:0649,0414 -define:SANCTUARY_ORB_RUNTIME -main:SanctuaryOrbChecksMain "-out:$out" Tools/Tests/SpellWardNeutralHost.cs Tools/Tests/SpiritualWeaponRuntimeChecks.cs Tools/Tests/ChromaticOrbRuntimeChecks.cs Tools/Tests/SanctuaryOrbRuntimeChecks.cs Tools/Tests/MapValueStubs.cs Assets/Scripts/SpiritualWeaponEffect.cs Assets/Scripts/SpiritualWeaponSpell.cs Assets/Scripts/RangedSpellAttack.cs Assets/Scripts/CreatureCover.cs Assets/Scripts/AcidArrowResidue.cs Assets/Scripts/DamageTypes.cs Assets/Scripts/ChromaticOrbRules.cs Assets/Scripts/ChromaticOrbSpell.cs Assets/Scripts/SanctuaryEffects.cs $adapter
if($LASTEXITCODE -ne 0){throw 'Sanctuary Orb harness compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Sanctuary Orb checks failed'}
