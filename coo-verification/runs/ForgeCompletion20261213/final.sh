#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/ForgeCompletion20261213"
source Tools/CloneVerification/env.sh
for i in {1..120}; do if ! coo_busy "$HOME/coo-verification/clone4"; then break;fi;sleep 1;done
n=$(coo_need_clone clone4)
for p in Assets/Scripts/Presentation/UI/WorldActionMenuUI.cs Assets/Scripts/Gameplay/Weaponcraft/ForgePart.cs Assets/Tests/EditMode/Presentation/Input/GameAuditShortcutAdversarialTests.cs; do cp "$p" "$n/$p"; done
bash "$r/private-build.sh" current
python3 "$r/play.py" start play original-copy
python3 "$r/play.py" keys play 'tap C;wait 2'
bash "$r/check.sh" final 'GameAuditShortcut;ForgeStationActionsTests;MachineFieldWorkRigTests;MachineRigDisabledRowTests;GameAuditCraftingFlowTests;StationReaderTests;MachineUseGuideTests;WeaponTemper'
