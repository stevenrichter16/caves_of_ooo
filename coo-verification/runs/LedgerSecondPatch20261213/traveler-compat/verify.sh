#!/bin/bash
set -euo pipefail
r="$HOME/coo-verification/runs/LedgerSecondPatch20261213/traveler-compat"
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
for p in Assets/Scripts/Presentation/UI/WorldActionMenuUI.cs Assets/Scripts/Gameplay/Weaponcraft/ForgePart.cs; do cmp "$p" "$n/$p"; done
for p in Assets/Scripts/Gameplay/Economy/PlaceDemandPart.cs Assets/Scripts/Gameplay/Settlements/SettlementManager.cs Assets/Tests/EditMode/Gameplay/Economy/TimberCampNeedTests.cs; do cp "$p" "$n/$p"; done
bash "$r/check.sh" current 'TimberCampNeedTests;PlaceDemandTests;PlaceDemandAdversarialTests;TineWeirNeedTests;PlaceSite;WellmeetBallast;SettlementRepairTests;SavedPartContractTests'
bash "$r/build.sh" current
cd "$r"
for checkpoint in old-v8 saved-temper; do
  python3 play.py start "play-$checkpoint" "$checkpoint"
  python3 play.py keys "play-$checkpoint" 'wait 0.4;tap C;wait 1.1;tap F5;wait 0.45;quit' >/dev/null
  python3 play.py archive "reloaded-$checkpoint"
done
