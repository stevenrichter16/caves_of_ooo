set -eu
d="$(dirname "$0")"
rg -q 'COO_BUILD_RESULT:.*Succeeded' "$d/proof-build.log"
test ! -e "$d/cover"
bash "$d/compare.sh" cover:left:left_hand:364 exposed:right:left_hand:364 control:left:left_hand other:right:left_hand torso:left:body torso-right:right:body:pad bare:bare:body cancel:cancel:body
bash "$d/compare.sh" re-cover:re:cover re-exposed:re:exposed re-torso:re:torso re-bare:re:bare re-cancel:re:cancel
bash "$d/check-traveler.sh"
python3 "$d/recheck.py"
