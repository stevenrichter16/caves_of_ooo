#!/bin/bash
set -euo pipefail
ulimit -n 16384
repo="/Users/steven/caves-of-ooo"
work="/Users/steven/coo-verification/mac-82f5cc2df-20261127"
release="/Users/steven/coo-builds/combat-and-recovery-20261216"
commit="$1"
test "$commit" = "$(git -C "$repo" rev-parse HEAD)"
test "$commit" = "$(git -C "$repo" ls-remote origin refs/heads/main | cut -f1)"
test ! -e "$work/Temp/UnityLockfile"
test ! -e "$release"
mkdir "$release"
stage=$(mktemp -d "$release/build-input.XXXXXX")
backup=$(mktemp -d "$release/packaging-workspace.XXXXXX")
out="$release/Caves of Ooo.app"
test ! -e "$out"
test ! -e "$work/Temp/UnityLockfile"
test -d "$work/Library"
printf '%s\n' "$commit" > "$release/source-commit.txt"
git -C "$repo" archive "$commit" Assets Packages ProjectSettings | tar -xf - -C "$stage"
test -s "$stage/Assets/Scenes/Main/SampleScene.unity"
test -s "$stage/Assets/Scripts/Gameplay/Economy/StoredRentalReturn.cs"
rg -q "FindStoredReturns" "$stage/Assets/Scripts/Gameplay/Economy/RentalSystem.cs"
rg -q "stow_selected_carried_item" "$stage/Assets/Scripts/Presentation/UI/InventoryUI.cs"
rg -q 'DrinkFlaskWater' "$stage/Assets/Scripts/Gameplay/Items/WaterVesselService.cs"
rg -q 'Eat one ' "$stage/Assets/Scripts/Gameplay/Inventory/CarriedConsumableUse.cs"
rg -q 'drink water here' "$stage/Assets/Scripts/Gameplay/Settlements/WellDrinkingService.cs"
rg -q 'PlayerFurnitureUse.AddAction' "$stage/Assets/Scripts/Gameplay/AI/PlayerSeatService.cs"
rg -Fq "Emergency(actor, fire" "$stage/Assets/Scripts/Gameplay/Items/HearthDousing.cs"
rg -q "DescribeOpenFire" "$stage/Assets/Scripts/Gameplay/Items/MaterialFieldActions.cs"
rg -Fq "UnpackTrapFish" "$stage/Assets/Scripts/Gameplay/Items/FishTrapPart.cs"
test ! -d "$stage/Assets/Scripts/BuildOnly"
rg -q "AdjacentPackStorage" "$stage/Assets/Scripts/Gameplay/Inventory/InventorySystem.cs"
rg -Fq 'Cooking needs no flame here.' "$stage/Assets/Scripts/Gameplay/Look/CellStatusReadout.cs"
rg -Fq 'Cut off the leather strap first' "$stage/Assets/Scripts/Gameplay/Items/HarvestablePart.cs"
rg -Fq 'dismantle for timber (2)' "$stage/Assets/Resources/Content/Blueprints/Objects.json"
rg -Fq 'internal static string RestLabel(' "$stage/Assets/Scripts/Gameplay/Settlements/RestSystem.cs"
rg -Fq 'cook >>' "$stage/Assets/Scripts"
rg -Fq 'EQUIPMENT CHANGED' "$stage/Assets/Scripts/Presentation/UI/InventoryUI.LedgerPopups.cs"
rg -Fq 'Pour >>' "$stage/Assets/Scripts/Presentation/UI/InventoryUI.cs"
rg -Fq 'IWholeLineSpell' "$stage/Assets/Scripts"
rg -Fq 'IReachAttackSkill' "$stage/Assets/Scripts"
test ! -e "$stage/Assets/Editor/PlayHarnessBuild.cs"
rg -Fq 'The disarm was interrupted.' "$stage/Assets/Scripts/Gameplay/Skills/Cudgel_Disarm.cs"
rg -Fq 'The drop was interrupted.' "$stage/Assets/Scripts/Gameplay/Inventory/Commands/Disposition/DropCommand.cs"
rg -Fq 'hooked digging claw' "$stage/Assets/Scripts/Gameplay/Anatomy/NaturalWeaponFactory.cs"
rg -Fq 'TryBuildSelfDousingCommand' "$stage/Assets/Scripts/Gameplay/Items/EmergencyDousingActions.cs"
rg -Fq '% to swing' "$stage/Assets/Scripts/Presentation/UI/InventoryUI.EquipmentLedger.cs"
for dir in Assets Packages ProjectSettings; do test -d "$work/$dir"; done
restore_inputs() {
  for dir in Assets Packages ProjectSettings; do
    if [ -d "$backup/$dir" ]; then
      if [ -d "$work/$dir" ]; then mv "$work/$dir" "$stage/$dir"; fi
      mv "$backup/$dir" "$work/$dir"
    fi
  done
}
trap restore_inputs EXIT
for dir in Assets Packages ProjectSettings; do
  mv "$work/$dir" "$backup/$dir"
  mv "$stage/$dir" "$work/$dir"
done
DYLD_INSERT_LIBRARIES="$repo/Tools/PlayHarness/nohid.dylib" /Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$work" -buildTarget StandaloneOSX -buildOSXUniversalPlayer "$out" -quit -logFile "$release/build.log" > "$release/editor-output.log" 2>&1
rg -F 'Build Finished, Result: Success.' "$release/build.log"
codesign --verify --deep --strict "$out"
restore_inputs
trap - EXIT
# Remove only the transient export created by this invocation.
case "$stage" in "$release"/build-input.*) rm -rf "$stage";; esac
rmdir "$backup"
