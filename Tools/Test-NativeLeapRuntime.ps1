param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
function Read-LeapMethodRange([string]$path,[string]$start,[string]$end){
    $source=Get-Content $path -Raw -Encoding utf8;$a=$source.IndexOf($start);$b=$source.IndexOf($end,$a)
    if($a -lt 0 -or $b -le $a){throw "Native method range missing in $path"};return $source.Substring($a,$b-$a)
}
$adapter='using System;using System.Collections;using UnityEngine;public sealed partial class TrainingGame {'
$adapter+=Read-LeapMethodRange 'Assets/Scripts/OpportunityReactions.cs' '    IEnumerator ResolveMovement(' '    void DrawReactionPrompt('
$adapter+=Read-LeapMethodRange 'Assets/Scripts/MonsterMovement.cs' '    IEnumerator ChasePlayer(' '    IEnumerator AnimateMonsterMovement('
$spirit=Get-Content Assets/Scripts/SummonOpportunity.cs -Raw -Encoding utf8
$a=$spirit.IndexOf('    IEnumerator MoveSpiritWithReactions(');$b=$spirit.LastIndexOf('}')
if($a -lt 0 -or $b -le $a){throw 'Native summon movement coroutine missing'}
$adapter+=$spirit.Substring($a,$b-$a)
$adapter+='}'
$path=Join-Path (Get-Location) 'Temp/NativeLeapProductionAdapter.cs'
[IO.File]::WriteAllText($path,$adapter,[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_NativeLeapRuntimeChecks.exe'
& $mono $csc -nologo -main:NativeLeapRuntimeChecks "-out:$out" @files Assets/Scripts/NativeLeapMap.cs Assets/Scripts/NativeLeapRuntime.cs Assets/Scripts/BeastLeapRules.cs Assets/Scripts/JumpMap.cs Assets/Scripts/JumpEffect.cs Assets/Scripts/BeastAttack.cs Assets/Scripts/ReactionMovementMap.cs $path Tools/Tests/NativeLeapRuntimeChecks.cs
if($LASTEXITCODE -ne 0){throw 'Native leap coroutine integration compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Native leap coroutine integration checks failed'}
