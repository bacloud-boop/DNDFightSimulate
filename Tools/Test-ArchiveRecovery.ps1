param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$out=Join-Path $env:TEMP 'DNDFight_ArchiveRecoveryChecks.exe'
& $mono $csc -nologo -main:ArchiveRecoveryChecks "-out:$out" @files Tools/Tests/ArchiveRecoveryChecks.cs
if($LASTEXITCODE -ne 0){throw 'Archive recovery native compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Archive recovery native checks failed'}
