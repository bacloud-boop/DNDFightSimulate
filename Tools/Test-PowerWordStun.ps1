param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
function Read-StunMethod([string]$path,[string]$start,[string]$end){
    $s=Get-Content $path -Raw -Encoding utf8;$a=$s.IndexOf($start);$b=$s.IndexOf($end,$a)
    if($a -lt 0 -or $b -le $a){throw "Stun production method missing in $path"};return $s.Substring($a,$b-$a)
}
$adapter='using System;using System.Collections;using System.Collections.Generic;using UnityEngine;public sealed partial class TrainingGame {'
# No Imprisonment or Guards and Wards in this isolated encounter.
$adapter+='bool PrisonSleep(int id)=>false;void FortStart(int actor){}'
$adapter+=Read-StunMethod 'Assets/Scripts/HealingHands.cs' '    bool HealingHandsTarget(' '    bool HealingHandsCanTouch('
$adapter+=Read-StunMethod 'Assets/Scripts/LaughterSpell.cs' '    void InitializeLaughter()' '    void EndLaughter()'
$adapter+=Read-StunMethod 'Assets/Scripts/BreathWeapon.cs' '    IEnumerator RollMappedAbilitySave(' '    IEnumerator UseBreath('
$adapter+=Read-StunMethod 'Assets/Scripts/WebSpell.cs' '    void StartTerrainTurn(' '    void QueueWebEntry('
$adapter+=Read-StunMethod 'Assets/Scripts/ColorSpraySpell.cs' '    int EndAuxiliaryCondition(' '    string ColorSprayError('
$source=Get-Content Assets/Scripts/FaerieFireSpell.cs -Raw -Encoding utf8
$adapter+=[regex]::Match($source,'bool FaerieAdvantage[^\r\n]+').Value
$source=Get-Content Assets/Scripts/SpiritGuardiansSpell.cs -Raw -Encoding utf8
$adapter+=[regex]::Match($source,'int GuardianSpeed[^\r\n]+').Value
$adapter+='readonly HasteEffect haste=new HasteEffect();}'+(Get-Content Assets/Scripts/HasteEffect.cs -Raw -Encoding utf8).Replace('using System;','').Replace('using System.Collections.Generic;','')
$path=Join-Path (Get-Location) 'Temp/PowerStunProductionAdapter.cs'
[IO.File]::WriteAllText($path,$adapter,[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_PowerWordStunChecks.exe'
& $mono $csc -nologo -nowarn:0649,0414 -main:PowerWordStunChecks "-out:$out" @files Assets/Scripts/DivineWordEffects.cs Assets/Scripts/PowerWordStunEffects.cs Assets/Scripts/PowerWordStunSpell.cs $path Tools/Tests/PowerWordStunChecks.cs
if($LASTEXITCODE -ne 0){throw 'Power Word Stun runtime compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Power Word Stun runtime checks failed'}
