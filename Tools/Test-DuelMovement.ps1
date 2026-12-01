param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$source=Get-Content Assets/Scripts/CompelledDuelSpell.cs -Raw -Encoding utf8
$move=[regex]::Match($source,' bool DuelMoveAllowed\([^\r\n]+').Value
$reaction=Get-Content Assets/Scripts/ReactionMovementMap.cs -Raw -Encoding utf8
$a=$reaction.IndexOf('    public bool CanReactionStep(');$b=$reaction.IndexOf('    public bool MoveReactionStep(',$a)
if(!$move -or $a -lt 0 -or $b -lt 0){throw 'Actual Duel or reaction predicate not found'}
$adapter=Join-Path (Get-Location) 'Temp/DuelMovementAdapter.cs'
[IO.File]::WriteAllText($adapter,'using System;using UnityEngine;public sealed partial class TrainingGame {'+$move+'} public sealed partial class BattleMap {'+$reaction.Substring($a,$b-$a)+'}',[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_DuelMovementChecks.exe'
& $mono $csc -nologo -main:DuelMapChecksMain "-out:$out" @files $adapter Assets/Scripts/CompelledDuelEffect.cs Tools/Tests/DuelMovementChecks.cs
if($LASTEXITCODE -ne 0){throw 'Duel movement compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Duel movement checks failed'}
