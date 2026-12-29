set -e
m=$HOME/coo-verification/runs/HousingCover20261217
cl=$HOME/coo-verification/clone4
test ! -f "$cl/Temp/UnityLockfile"
for f in $(head -4 "$m/owned");do cmp "$m/last/$f" "$cl/$f";done
for f in $(head -4 "$m/owned");do git show HEAD:"$f" > "$cl/$f";done
bash "$m/check.sh" baseline '(ManyLayers_AllJoinedOnOneLine|DoesNotHideAnExistingHazard)' > "$m/baseline-summary" 2>&1 || :
python3 "$m/lookxml.py" baseline
test ! -f "$cl/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
