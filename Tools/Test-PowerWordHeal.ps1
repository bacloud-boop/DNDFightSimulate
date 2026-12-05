param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$source=Get-Content Assets/Scripts/HealingHands.cs -Raw -Encoding utf8
$a=$source.IndexOf('    bool HealingHandsTarget(');$b=$source.IndexOf('    bool HealingHandsCanTouch(',$a)
if($a -lt 0 -or $b -le $a){throw 'Production healing target lookup missing'}
$adapter='using UnityEngine;public sealed partial class TrainingGame {'+$source.Substring($a,$b-$a)+'}'
$path=Join-Path (Get-Location) 'Temp/PowerHealProductionAdapter.cs'
[IO.File]::WriteAllText($path,$adapter,[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_PowerWordHealChecks.exe'
& $mono $csc -nologo -nowarn:0649,0414 -main:PowerWordHealChecks "-out:$out" @files Assets/Scripts/CharmEffects.cs Assets/Scripts/FearEffect.cs Assets/Scripts/WrathfulSmiteEffects.cs Assets/Scripts/PowerWordHealSpell.cs $path Tools/Tests/PowerWordHealChecks.cs
if($LASTEXITCODE -ne 0){throw 'Power Word Heal runtime compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Power Word Heal runtime checks failed'}
