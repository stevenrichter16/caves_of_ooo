set -eu
source Tools/CloneVerification/env.sh
s="$HOME/coo-verification/runs/FurnitureAvailability20261214"
q="$HOME/coo-verification/runs/StoredProvisions20261214"
for i in {1..480}; do if [ -s "$q/release.xml" ] && ! coo_busy "$COO_CLONES/clone4";then break;fi;sleep 1;done
[ -s "$q/release.xml" ]
d=$(coo_need_clone clone4)
printf '%s\n' Assets/Tests/EditMode/Gameplay/AI/{FurnitureUseAvailabilityTests.cs,FurnitureUseAvailabilityTests.cs.meta,DensityPlayerBedTests.cs} > "$s/owned"
while IFS= read -r f;do cp "$f" "$d/$f";done < "$s/owned"
bash "$s/check.sh" red FurnitureUseAvailabilityTests
for f in Assets/Scripts/Gameplay/AI/{ChairPart,BedPart,PlayerSeatService,PlayerBedService}.cs;do cp "$f" "$d/$f";echo "$f" >> "$s/owned";done
if [ -f "$s/extra" ]; then while IFS= read -r f;do cp "$f" "$d/$f";echo "$f" >> "$s/owned";done < "$s/extra";fi
bash "$s/build.sh" furniture
bash "$s/check.sh" final 'FurnitureUseAvailabilityTests;ChairOwnershipTests;DensityPlayerChairTests;DensityPlayerBedTests;InnRest;RestSystemTests;SleepGoal;SittingEffect;GuestBed;ChairPresentation'
