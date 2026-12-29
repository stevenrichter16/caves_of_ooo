#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
q="$HOME/coo-verification/runs/QuartzTorchChoice20261213"
sources=(Assets/Scripts/Gameplay/Items/EnhancementGlowQuartz.cs Assets/Scripts/Gameplay/Preparation/MineralPreparationPart.cs Assets/Scripts/Presentation/UI/InventoryUI.LedgerPopups.cs Assets/Scripts/Presentation/UI/InventoryUI.PackRecipes.cs Assets/Resources/Content/Data/Tinkering/Recipes_V1.json)
tests=(Assets/Tests/EditMode/Gameplay/Preparation/FiftySecondPreparationTests.cs Assets/Tests/EditMode/Presentation/UI/InventoryLedgerViewTests.cs)
for p in "${tests[@]}"; do cp "$p" "$n/$p"; done
restore() { for p in "${sources[@]}"; do cp "$p" "$n/$p"; done; }
trap restore EXIT
for p in "${sources[@]}"; do git show "5254c2615:$p" > "$n/$p"; done
bash "$q/check.sh" verified-red 'GlowQuartzQuotesLightConditionForTheActualTarget;AppliedGlowQuartzDescribesTheSameLightCondition;SelectedFourLineQuoteKeepsItsPriceAndSeparateHintVisible;SelectedActionHintShowsCostAndClearsWhenChoiceChanges'
restore
bash "$q/check.sh" verified-green 'FiftySecondPreparationTests;EnhancementGlowQuartzTests;InventoryLedgerViewTests;InventoryLedgerInteractionTests;GameAuditCraftingFlowTests;TorchLight;MineralInfusion;SaveCompatibility'
