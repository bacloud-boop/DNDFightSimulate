param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData -Animation
$spell=Get-Content Assets/Scripts/AnimatedObjectsSpell.cs -Raw -Encoding utf8
$a=$spell.IndexOf(' void DrawAnimateObjectsChoices(');$b=$spell.IndexOf(' void CastAnimateObjects(',$a)
$spell=$spell.Remove($a,$b-$a);$a=$spell.IndexOf(' void DrawAnimationPreview(');$spell=$spell.Substring(0,$a)+'}'
$life=Get-Content Assets/Scripts/AnimatedObjectsRuntime.cs -Raw -Encoding utf8
$a=$life.IndexOf(' void DrawObjectOverflowPrompt(');$b=$life.IndexOf(' bool IssueAnimatedOrder(',$a)
$life=$life.Remove($a,$b-$a)
$adapter=Join-Path (Get-Location) 'Temp/AnimatedProductionAdapter.cs'
[IO.File]::WriteAllText($adapter,("using System.Collections;"+[Environment]::NewLine+$spell)+[Environment]::NewLine+$life.Substring($life.IndexOf('public sealed partial class TrainingGame')),[Text.UTF8Encoding]::new($false))
$out=Join-Path $env:TEMP 'DNDFight_AnimatedObjectsRuntimeChecks.exe'
& $mono $csc -nologo -main:AnimationRuntimeMain "-out:$out" @files $adapter Tools/Tests/AnimatedObjectsRuntimeChecks.cs Assets/Scripts/SummonTurnQueue.cs
if($LASTEXITCODE -ne 0){throw 'Animation runtime compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Animation runtime checks failed'}
