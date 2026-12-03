param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Test-CommandIntegration.ps1" -UnityData $UnityData
$out=Join-Path $env:TEMP 'DNDFight_ShapeChangeMapChecks.exe'
& $mono $csc -nologo -main:ShapeChangeMapChecks "-out:$out" @files Assets/Scripts/AnimalShapesTransaction.cs Assets/Scripts/AnimalShapesLifetime.cs Assets/Scripts/AnimalShapesLayers.cs Assets/Scripts/AnimalShapesSession.cs Assets/Scripts/AnimalShapeEndQueue.cs Assets/Scripts/AnimalShapeCasterTurns.cs Assets/Scripts/ShapeCarryProfile.cs Assets/Scripts/ShapePlacementSearch.cs Assets/Scripts/ShapeHeldRecovery.cs Assets/Scripts/ShapeChangeMap.cs Tools/Tests/ShapeChangeMapChecks.cs
if($LASTEXITCODE -ne 0){throw 'Transformation map native compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Transformation map native checks failed'}
