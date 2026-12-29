set -eu
cd "$HOME/coo-verification/runs/HousingTrail20261217"
for i in {1..78};do
 if grep -qs 'Verified original save' ../HousingVisits20261217/live-confirm.txt;then
  python3 -B -u - <<'PY' > yard.txt 2>&1
from hut import *
for w,rot in [('north',0),('east',1)]:
 hut(w,rot);sleep(1)
 revisit(w+'return',w,rot)
PY
  exit 0
 fi
 sleep 1
done
exit 3
