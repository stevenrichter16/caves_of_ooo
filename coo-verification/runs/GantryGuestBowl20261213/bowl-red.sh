#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/GantryGuestBowl20261213"
for p in Assets/Resources/Content/Data/Concerns/Gantry.json Assets/Scripts/Gameplay/Concerns/{ConcernConversation.MaterialSupply,ConcernConversation,ConcernData,ConcernRegistry}.cs; do git show "12d92d5ac:$p" | cmp -s - "$n/$p" || { echo "Different baseline $p";exit 1; };done
for p in Assets/Tests/EditMode/Gameplay/Concerns/W{1,3}ContentTests.cs; do cp "$p" "$n/$p";done
bash "$r/request-check.sh" bowl-red 'GuestBowl;TheGuestClothIsRehungOrTheBowlFilled'
