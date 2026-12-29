set -eu
p=$HOME/coo-verification/runs/HousingWorkroom20261217
cl=$HOME/coo-verification/clone4
f="$cl/Assets/Tests/EditMode/Gameplay/World/CampSurfaceTrial.cs"
export COO_SURFACE_OUTPUT="$p/$1.txt"
test ! -e "$cl/Temp/UnityLockfile" && test ! -e "$f" && test ! -e "$f.meta" && test ! -e "$COO_SURFACE_OUTPUT" || exit 1
trap 'if cmp -s "$p/CampSurfaceTrial.cs" "$f";then mv "$f" "$p/$1-used.cs"; if test -e "$f.meta";then mv "$f.meta" "$p/$1-used.cs.meta";fi;fi' EXIT
cp "$p/CampSurfaceTrial.cs" "$f"
bash "$p/check.sh" "$1" "CampSurfaceTrial" >"$p/$1-summary" 2>&1 || :
if test -e "$p/$1.xml";then python3 "$HOME/coo-verification/runs/HousingKitOffer20261217/lookxml.py" "../HousingWorkroom20261217/$1";else rg -m4 'error CS' "$p/$1.log"|cut -c1-182;fi
