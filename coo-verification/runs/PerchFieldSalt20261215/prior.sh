set -eu
d="$HOME/coo-verification/runs/GroundFlasks20261215";n="$HOME/coo-verification/clone4"
test ! -e "$n/Temp/UnityLockfile";test "$(git rev-parse HEAD)" = 7b239488e10b75433dbe0445ebd3ca3308a867e7
while read -r f;do cmp "$n/$f" "$d/last/$f";cmp "$f" "$d/last/$f";mkdir -p "$d/before/$(dirname "$f")";git show "HEAD:$f" > "$d/before/$f";done < "$d/owned"
while read -r f;do cp "$d/before/$f" "$n/$f";done < "$d/owned"
bash "$d/check.sh" original SpreadExplorationContentTests > "$d/original-brief" 2>&1 || :
head -4 "$d/original-brief"
bash "$d/mirror.sh" "$d"
