set -eu
stage=/Users/steven/coo-verification/mac-82f5cc2df-20261127
run=/Users/steven/coo-verification/runs/RecipeRequirements20261130
unity=/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity
test ! -e "$stage/Temp/UnityLockfile"
cp Assets/Tests/EditMode/Presentation/Input/GameAuditCraftingFlowTests.cs "$stage/Assets/Tests/EditMode/Presentation/Input/GameAuditCraftingFlowTests.cs"
ulimit -n 16384
"$unity" -batchmode -nographics -projectPath "$stage" -runTests -testPlatform EditMode -testFilter 'ProofingCountsOnlyAFlaskItCanActuallyFill;DistillationCountsOnlySeparateReceiversWithRoomForTheChosenYield;RecipeRefreshKeepsTheExactProofingFlaskWhenItsVolumeChanges' -testResults "$run/flask-preview-baseline.xml" -logFile "$run/flask-preview-baseline.log" || true
test -s "$run/flask-preview-baseline.xml"
test ! -e "$stage/Temp/UnityLockfile"
for file in Assets/Scripts/Gameplay/Items/IgnitionSources.cs Assets/Tests/EditMode/Gameplay/World/CampFireUxTests.cs Assets/Tests/EditMode/Gameplay/World/CampFireQolTests.cs Assets/Tests/EditMode/Gameplay/World/FlintStrikerTests.cs Assets/Tests/EditMode/Gameplay/Items/DensityTorchLightTests.cs Assets/Scripts/Gameplay/Alchemy/ProofingPressActions.cs Assets/Scripts/Gameplay/Alchemy/BrineDistillation.cs Assets/Scripts/Gameplay/Inventory/PackRecipeRequirements.cs Assets/Scripts/Presentation/UI/InventoryUI.PackRecipes.cs; do cp "$file" "$stage/$file"; done
"$unity" -batchmode -nographics -projectPath "$stage" -runTests -testPlatform EditMode -testFilter 'CampFireUxTests;CampFireQolTests;PortableKindlingTests;FlintStrikerTests;FlintStrikerAdversarialTests;DensityTorchLightTests;WorldToolRowsInputTests;VesselOilTorchTests;FireIgnitionTests;MachineTorchReadoutTests;InventoryPackRecipesTests;ProofingPressTests;ProofingDestinationAccessTests;BrineDistillationTests;BrewingBatchTests' -testResults "$run/ignition-flask-green.xml" -logFile "$run/ignition-flask-green.log"
