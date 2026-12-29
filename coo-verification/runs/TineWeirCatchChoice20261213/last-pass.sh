#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
t="$HOME/coo-verification/runs/TineWeirCatchChoice20261213"
for ((i=0;i<150;i++)); do if test -s "$t/final.xml" && test -d "$t/terms-fixed-sold" && ! coo_busy "$COO_CLONES/clone3"; then break; fi; sleep 1; done
test -d "$t/terms-fixed-sold"
n=$(coo_need_clone clone3)
f=Assets/Resources/Content/Data/Concerns/Tine.json
cp "$f" "$n/$f"
bash "$t/terms-build.sh" final-terms
bash "$t/check.sh" final-wording 'TineElderExplainsPerchPricesBeforeChoosingHowToRepair;TineWeirNeedTests'
