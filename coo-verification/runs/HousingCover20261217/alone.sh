set -e
m=$HOME/coo-verification/runs/HousingCover20261217
cl=$HOME/coo-verification/clone4
test ! -f "$cl/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
bash "$m/check.sh" "$1" '(HousingCoverStepOut|ManyLayers_AllJoinedOnOneLine|DoesNotHideAnExistingHazard)' > "$m/$1-summary" 2>&1 || :
python3 "$m/lookxml.py" "$1"
