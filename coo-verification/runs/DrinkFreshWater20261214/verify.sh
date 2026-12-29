set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/DrinkFreshWater20261214"
d=$(coo_need_clone clone4)
for s in WaterVesselService LiquidVesselPart LiquidTransferActions MaterialUseDescription; do echo "Assets/Scripts/Gameplay/Items/$s.cs"; done > "$r/owned"
f=Assets/Tests/EditMode/Gameplay/Items/CarriedFlaskDrinkingTests.cs
printf '%s\n' "$f" "$f.meta" >> "$r/owned"
while IFS= read -r f; do cp "$f" "$d/$f"; done < "$r/owned"
bash "$r/build.sh" water
bash "$r/check.sh" final 'CarriedFlaskDrinkingTests;WaterskinTransactionTests;MeteredHydrationTests;WaterskinMenuAvailabilityTests;WellFlaskFillingTests;DensityLiquidVessel;FlaskTransfer;DouseWorld;AcidRinse;WaterTonicTests;LiquidTransfer;NativeWater;WaterDrink;WaterAudio;WaterFlask'
