param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
function Read-ReachMethodRange([string]$path,[string]$start,[string]$end){
    $source=Get-Content $path -Raw -Encoding utf8;$a=$source.IndexOf($start);$b=$source.IndexOf($end,$a)
    if($a -lt 0 -or $b -le $a){throw "Production reach method missing in $path"};return $source.Substring($a,$b-$a)
}
$source=Get-Content Assets/Scripts/SummonOpportunity.cs -Raw -Encoding utf8
$adapter='using System;using System.Collections;using System.Collections.Generic;using UnityEngine;public sealed partial class TrainingGame {'
$adapter+=[regex]::Match($source,'sealed class SummonOpportunity[^\r\n]+').Value
$adapter+=Read-ReachMethodRange 'Assets/Scripts/SummonOpportunity.cs' '    IEnumerator ResolveMonsterMoveSummonReactions(' '    IEnumerator MoveSpiritWithReactions('
$adapter+=Read-ReachMethodRange 'Assets/Scripts/VisionSystem.cs' '    bool OpportunitySight(' '    bool PlayerSeesMonster'
$adapter+=Read-ReachMethodRange 'Assets/Scripts/WildShape.cs' '    int PlayerNaturalReach' '    void NaturalAttack('
$adapter+='}'
$path=Join-Path (Get-Location) 'Temp/NaturalReachProductionAdapter.cs'
[IO.File]::WriteAllText($path,$adapter,[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_NaturalReachChecks.exe'
& $mono $csc -nologo -main:NaturalReachChecks "-out:$out" @files Assets/Scripts/BeastAttack.cs Assets/Scripts/SummonGeometry.cs Assets/Scripts/CreatureCoverRuntime.cs $path Tools/Tests/NaturalReachChecks.cs
if($LASTEXITCODE -ne 0){throw 'Natural reach runtime compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Natural reach runtime checks failed'}
