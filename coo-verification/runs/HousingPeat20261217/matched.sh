set -eu
m=$HOME/coo-verification/runs/HousingPeat20261217
cl=$HOME/coo-verification/clone4
test ! -f "$cl/Temp/UnityLockfile"
test "$(git rev-parse --short=9 HEAD)" = 20465b4c7
mkdir -p "$m/baseline"
while read -r f;do
 cmp "$m/last/$f" "$cl/$f"
 if git cat-file -e "HEAD:$f" 2>/dev/null; then mkdir -p "$m/baseline/$(dirname "$f")";git show "HEAD:$f" >"$m/baseline/$f"
 else test "$f" = "Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.Visit.cs" || test "$f" = "Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.Visit.cs.meta";fi
done < "$m/owned"
while read -r f;do
 if test -e "$m/baseline/$f"; then cp "$m/baseline/$f" "$cl/$f";else mv "$cl/$f" "$m/baseline/$(basename "$f").mine";fi
done < "$m/owned"
filter='(ContainedEnemyTurnsKeepPlayerDoorRefusalsOutOfThePublicLog|RealMenuKeepsRepairAndExamineButOffersDoorUseOnlyWhenRestored|GeneratedDistrictRetainsAModelForEveryActualVisibleOwner|NativeOwnersExposeFiniteWorkStockAndAnInhabitedPreparationStop)'
bash "$m/check.sh" original "$filter" > "$m/original-summary" 2>&1 || :
test ! -f "$cl/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
python3 "$m/lookxml.py" original
