set -eu
d="$HOME/coo-verification/runs/CombatHands20261216"
for spec in "$@";do
  name=${spec%:*}; k=${spec#*:};test ! -e "$d/$name"
  python3 "$d/hands.py" "$name" "$k" >"$d/$name.log" 2>&1 || { tail -9 "$d/$name.log" |cut -c1-248;exit 1; }
  echo "$name ok"
done
