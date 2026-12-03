param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$out=Join-Path $env:TEMP 'DNDFight_AnimalShapeActionsChecks.exe'
& $mono $csc -nologo -main:AnimalShapeActionsChecks "-out:$out" @files Assets/Scripts/AnimalShapesTransaction.cs Assets/Scripts/AnimalShapesLifetime.cs Assets/Scripts/AnimalShapesLayers.cs Assets/Scripts/AnimalShapesSession.cs Assets/Scripts/AnimalShapeCasterTurns.cs Assets/Scripts/ShapeCarryProfile.cs Assets/Scripts/ShapePlacementSearch.cs Assets/Scripts/ShapeHeldRecovery.cs Assets/Scripts/ShapeChangeMap.cs Assets/Scripts/AnimalShapeActions.cs Assets/Scripts/AnimalShapeTargeting.cs Assets/Scripts/AnimalShapeMonsterControl.cs Assets/Scripts/MonsterActionPolicy.cs Tools/Tests/AnimalShapeActionsChecks.cs
if($LASTEXITCODE -ne 0){throw 'Animal Shapes action integration compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Animal Shapes action integration checks failed'}
