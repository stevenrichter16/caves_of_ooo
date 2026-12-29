set -eu
source Tools/CloneVerification/env.sh
v="$HOME/coo-verification/runs/SourceDrinkingLabels20261214"
r="$HOME/coo-verification/runs/DrinkFreshWater20261214"
q="$HOME/coo-verification/runs/StoredProvisions20261214"
for i in {1..600}; do if [ -s "$q/final.xml" ] && ! coo_busy "$COO_CLONES/clone4"; then break;fi;sleep 1;done
[ -s "$q/final.xml" ]
d=$(coo_need_clone clone4)
for f in Assets/Tests/EditMode/Gameplay/Items/DensityLiquidVesselTests.cs Assets/Tests/EditMode/Gameplay/World/MeteredHydrationTests.cs;do cp "$f" "$d/$f";done
bash "$v/check.sh" red 'TheSourceDrinkNamesTheActionAndLeavesTheFlaskAlone;FiniteDosesBatchOnlyTheNeededAvailableWater;ActualSelectedPoolFillsVesselWithoutChangingIdentityOrCreatingVolume'
