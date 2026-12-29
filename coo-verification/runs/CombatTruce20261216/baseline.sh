set -eu
t="$HOME/coo-verification/runs/CombatTruce20261216"
source Tools/CloneVerification/env.sh
n="$HOME/coo-verification/clone4"
for i in {1..90};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$t/trial-run.log" && [ ! -e "$n/Temp/UnityLockfile" ];then break;fi;sleep 1;done
n=$(coo_need_clone clone4)
test ! -e "$n/Temp/UnityLockfile"
test "$(git rev-parse --short=9 HEAD)" = 0a49c6d1f
cp "$t/owned" "$t/baseline-paths"
while read -r f;do cmp "$t/last/$f" "$n/$f";done < "$t/baseline-paths"
while read -r f;do git show "HEAD:$f" > "$n/$f";git show "HEAD:$f" |cmp - "$n/$f";done < "$t/baseline-paths"
bash "$t/check.sh" baseline 'EffectRemovalCauseTests' > "$t/baseline-summary" 2>&1 || :
python3 "$t/lookxml.py" baseline |head -4
