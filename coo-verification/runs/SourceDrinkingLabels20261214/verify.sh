set -eu
source Tools/CloneVerification/env.sh
v="$HOME/coo-verification/runs/SourceDrinkingLabels20261214"
r="$HOME/coo-verification/runs/DrinkFreshWater20261214"
for i in {1..520};do if [ -s "$v/red.xml" ] && ! coo_busy "$COO_CLONES/clone4";then break;fi;sleep 1;done
[ -e "$v/red.xml" ]
d=$(coo_need_clone clone4)
f=Assets/Scripts/Gameplay/Settlements/WellDrinkingService.cs
cp "$f" "$d/$f"
f=Assets/Tests/EditMode/Gameplay/Items/CarriedFlaskDrinkingTests.cs
cp "$f" "$d/$f"
bash "$v/build.sh" clarified
bash "$r/check.sh" release 'CarriedFlaskDrinkingTests;WaterskinTransactionTests;MeteredHydrationTests;WaterskinMenuAvailabilityTests;WellFlaskFillingTests;DensityLiquidVessel;FlaskTransfer;DouseWorld;AcidRinse;WaterTonicTests;LiquidTransfer;NativeWater;WaterDrink;WaterAudio;WaterFlask;WellSupplyProvenanceTests'
