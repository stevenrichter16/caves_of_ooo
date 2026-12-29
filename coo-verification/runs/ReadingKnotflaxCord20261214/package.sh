#!/bin/bash
set -euo pipefail
ulimit -n 16384
repo="/Users/steven/caves-of-ooo"
work="/Users/steven/coo-verification/mac-82f5cc2df-20261127"
release="/Users/steven/coo-builds/village-repairs-and-field-guides-20261214"
mkdir "$release"
commit="$1"
stage=$(mktemp -d "$release/build-input.XXXXXX")
backup=$(mktemp -d "$release/packaging-workspace.XXXXXX")
out="$release/Caves of Ooo.app"
test ! -e "$out"
test ! -e "$work/Temp/UnityLockfile"
test -d "$work/Library"
printf '%s\n' "$commit" > "$release/source-commit.txt"
git -C "$repo" archive "$commit" Assets Packages ProjectSettings | tar -xf - -C "$stage"
test -s "$stage/Assets/Scenes/Main/SampleScene.unity"
rg -q "founding-wall tender" "$stage/Assets/Resources/Content/Data/Concerns/QuietsDoor.json"
rg -q "higher shop prices afterward" "$stage/Assets/Resources/Content/Data/Concerns/LastCounter.json"
rg -q "buy panacea or a warded cloak here" "$stage/Assets/Resources/Content/Data/Concerns/LastCounter.json"
rg -q "That's your chip" "$stage/Assets/Resources/Content/Conversations/FoundingVillage.json"
rg -q 'watch. What brings you here' "$stage/Assets/Resources/Content/Conversations/Wardens.json"
rg -q 'The lantern burns steadily' "$stage/Assets/Scripts/Gameplay/Settlements/LanternSitePart.cs"
rg -q 'IfLocalSettlementCondition' "$stage/Assets/Resources/Content/Conversations/FriendlyNPCs.json"
rg -q 'WellmeetArrivingOathKeeper' "$stage/Assets/Resources/Content/Data/PlaceConditions.json"
rg -q 'Apply one ' "$stage/Assets/Scripts/Gameplay/Inventory/CarriedTonicUse.cs"
rg -q 'How do I look up a file' "$stage/Assets/Resources/Content/Conversations/StillleafArchive.json"
rg -q 'IsDirectMedicine' "$stage/Assets/Scripts/Gameplay/Inventory/CarriedTonicUse.cs"
test -s "$stage/Assets/Scripts/Gameplay/Inventory/Commands/Acquisition/TakeOneCommand.cs"
rg -q 'Take one' "$stage/Assets/Scripts/Presentation/UI/PickupUI.cs"
rg -q "How is the well holding up" "$stage/Assets/Resources/Content/Conversations/Villagers.json"
rg -q "your companions can be caught" "$stage/Assets/Scripts/Gameplay/Items/MaterialUseDescription.cs"
rg -q "Pack with all" "$stage/Assets/Scripts/Presentation/UI/InventoryDecisionDetails.cs"
test ! -d "$stage/Assets/Scripts/BuildOnly"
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
