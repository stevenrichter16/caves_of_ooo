set -eu
d="$HOME/coo-verification/runs/CombatDisarm20261216"
for x in "$@";do
 IFS=: read -r name way save <<<"$x"
 python3 "$d/try-disarm.py" "$name" "$way" "$save" >"$d/$name.log" 2>&1 || { tail -9 "$d/$name.log"|cut -c1-205;exit 1; }
 echo "$name ok"
done
