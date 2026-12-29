set -eu
d="$HOME/coo-verification/runs/CombatProtection20261216"
cd "$d"
python3 traveler-final.py > compatibility.log 2>&1 || { tail -7 compatibility.log|cut -c1-164; exit 1; }
python3 - <<'PY'
from again import check
a=check('rescue-final-traveler-copy');b=check('rescue-final-traveler-resaved');assert a==b
print('Identical character including',len(a['worn']),'worn items')
PY
tail -1 compatibility.log|cut -c1-190
