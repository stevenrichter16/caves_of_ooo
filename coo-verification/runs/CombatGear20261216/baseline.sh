set -euo pipefail
d="$HOME/coo-verification/runs/CombatGear20261216"
cl="$HOME/coo-verification/clone4"
test ! -e "$cl/Temp/UnityLockfile"
while read -r f;do cmp "$d/last/$f" "$f";cmp "$d/last/$f" "$cl/$f";mkdir -p "$d/base/$(dirname "$f")";git show "HEAD:$f" > "$d/base/$f";done < "$d/owned"
git rev-parse HEAD > "$d/baseline-head"
while read -r f;do cp "$d/base/$f" "$cl/$f";done < "$d/owned"
bash "$d/check.sh" baseline 'GameAuditQuantityRefreshAdversarialTests' > "$d/baseline-summary.txt" 2>&1 || :
python3 "$d/out.py" baseline
test ! -e "$cl/Temp/UnityLockfile";bash "$d/mirror.sh" "$d"
bash "$d/build.sh" wide
