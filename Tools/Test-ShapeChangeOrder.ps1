param([string]$UnityData='C:/Program Files/Unity 2022.3.62f3c1/Editor/Data')
$ErrorActionPreference='Stop'
$mono="$UnityData/MonoBleedingEdge/bin/mono.exe"
$csc="$UnityData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$out=Join-Path $env:TEMP 'DNDFight_ShapeChangeOrderChecks.exe'
$files=@('Assets/Scripts/ShapeChangeOrder.cs','Assets/Scripts/ShapeChangeRuntime.cs',
    'Assets/Scripts/AnimalShapesSession.cs','Assets/Scripts/AnimalShapesLayers.cs',
    'Assets/Scripts/AnimalShapeBody.cs','Assets/Scripts/RetainedRemains.cs',
    'Assets/Scripts/BodyWeight.cs','Assets/Scripts/WeightUnits.cs',
    'Assets/Scripts/PolymorphEffect.cs','Assets/Scripts/CombatState.cs',
    'Assets/Scripts/PlayerClasses.cs','Assets/Scripts/Subclasses2024.cs',
    'Tools/Tests/ShapeChangeOrderChecks.cs')
& $mono $csc -nologo -main:ShapeChangeOrderChecks "-out:$out" @files
if($LASTEXITCODE -ne 0){throw 'Transformation order native compile failed'}
& $mono $out
if($LASTEXITCODE -ne 0){throw 'Transformation order native checks failed'}
# The actual successful Wild Shape path must use the shared clock, too.
$wild=Get-Content Assets/Scripts/WildShape.cs -Raw -Encoding utf8
if($wild -notmatch 'wildForm=form;wildShapeAppliedAt=worldRounds;wildShapeAppliedOrder=ShapeChangeOrder.Next\(\)'){
    throw 'Wild Shape successful commit is missing its transformation stamp'
}
