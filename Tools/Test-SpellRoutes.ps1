param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference = 'Stop'
$mono = "$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc = "$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$engine = "$UnityData/Managed/UnityEngine"
$out = Join-Path $env:TEMP "DNDFight_SpellRoutes_$PID.exe"
$response = Join-Path $env:TEMP "DNDFight_SpellRoutes_$PID.rsp"
$oldPath = $env:MONO_PATH
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $options = @('-nologo', '-nostdlib+', '-define:UNITY_EDITOR', '-main:TrainingGame', ('-out:"' + $out + '"'))
    Get-ChildItem $engine, "$UnityData/NetStandard/ref/2.1.0" -Filter '*.dll' |
        ForEach-Object { $options += '-r:"' + $_.FullName + '"' }
    Get-ChildItem Assets/Scripts, Assets/Editor -Filter '*.cs' |
        ForEach-Object { $options += '"' + $_.FullName + '"' }
    # The expanded file list can exceed the Windows command line limit in a nested checkout.
    [IO.File]::WriteAllLines($response, [string[]]$options, [Text.UTF8Encoding]::new($true))
    & $mono $csc -noconfig "@$response" Tools/Tests/SpellRouteChecks.cs
    if ($LASTEXITCODE -ne 0) { throw 'Spell route compile failed' }
    $env:MONO_PATH = $engine
    & $mono $out
    if ($LASTEXITCODE -ne 0) { throw 'Spell route checks failed' }
    python -X utf8 Tools/Tests/test_spell_catalog.py
    if ($LASTEXITCODE -ne 0) { throw 'Spell sync checks failed' }
    python -X utf8 Tools/check-spell-status.py
    if ($LASTEXITCODE -ne 0) { throw 'Spell inventory check failed' }
} finally {
    $env:MONO_PATH = $oldPath
    Pop-Location
}
