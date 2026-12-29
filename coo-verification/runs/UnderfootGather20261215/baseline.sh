set -eu
w="$(dirname "$0")";n="$HOME/coo-verification/clone4"
test ! -e "$n/Temp/UnityLockfile"
git rev-parse HEAD >"$w/baseline-commit"
while read -r f; do cmp "$n/$f" "$w/last/$f";mkdir -p "$w/stock/$(dirname "$f")";git show "HEAD:$f">"$w/stock/$f";done <"$w/owned"
while read -r f;do cp "$w/stock/$f" "$n/$f";done <"$w/owned"
bash "$w/check.sh" baseline '(Adversarial_RemovedNativeWaterDriesWhileSurvivingWaterRenewsItsLease|FreshPocketPreservesAllOriginalOwnersRoutesReservesAndRandom|ActualOneSouthStoreCarriesOptInAndGladeCellarOffersOnlyTwoTimber|JammedGeneratedStoreReadoutKeepsServiceOpeningClueWithoutClaimingItStillFires)' >"$w/baseline-brief" 2>&1 || :
head -12 "$w/baseline-brief"|cut -c1-177
