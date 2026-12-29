set -eu
m=$HOME/coo-verification/runs/HousingPeat20261217
cl=$HOME/coo-verification/clone4
test ! -f "$cl/Temp/UnityLockfile"
test "$(git rev-parse --short=9 HEAD)" = 20465b4c7
mkdir -p "$m/baseline2"
while read -r f;do
 cmp "$m/last/$f" "$cl/$f"
 if git cat-file -e "HEAD:$f" 2>/dev/null; then mkdir -p "$m/baseline2/$(dirname "$f")";git show "HEAD:$f" >"$m/baseline2/$f"
 else test "$f" = "Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.Visit.cs" || test "$f" = "Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.Visit.cs.meta";fi
done < "$m/owned"
while read -r f;do
 if test -e "$m/baseline2/$f"; then cp "$m/baseline2/$f" "$cl/$f";else mv "$cl/$f" "$m/baseline2/$(basename "$f").mine";fi
done < "$m/owned"
probe=$cl/Assets/Tests/EditMode/Gameplay/World/MireComparison.cs
test ! -e "$probe" && test ! -e "$probe.meta"
cp "$m/MireComparison.cs" "$probe"
bash "$m/check.sh" waterbaseline 'MireComparison' > "$m/waterbaseline-summary" 2>&1 || :
test ! -f "$cl/Temp/UnityLockfile"
cmp "$m/MireComparison.cs" "$probe"
mv "$probe" "$m/baseline2/probe.cs"
if [ -e "$probe.meta" ];then mv "$probe.meta" "$m/baseline2/probe.cs.meta";fi
bash "$m/mirror.sh" "$m"
rg 'PEAT_WATER_COMPARISON:|error CS' "$m/waterbaseline.log" |head -7
python3 "$m/lookxml.py" waterbaseline
