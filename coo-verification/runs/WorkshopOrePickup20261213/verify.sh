#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/WorkshopOrePickup20261213"
source Tools/CloneVerification/env.sh
for ((i=0; i<90; i++)); do if ! coo_busy "$COO_CLONES/clone3"; then break; fi; sleep 2; done
n=$(coo_need_clone clone3)
for f in Assets/Scripts/Gameplay/{Look/CellStatusReadout,Economy/MerchantPickupPart,Economy/WorkshopQuenchStock}.cs Assets/Tests/EditMode/Gameplay/{World/CinderholdCompositionTests,Economy/WorkshopQuenchIntakeTests}.cs; do cp "$f" "$n/$f"; done
bash "$r/request-build.sh" candidate
bash "$r/request-check.sh" candidate 'CinderholdCompositionTests;WorkshopQuench;CinderholdWorkedOre;MerchantPickup;CellStatusReadout;GroundLine;WorldToolRowsInputTests;PublicHandoff;SavedRouteQuote'
