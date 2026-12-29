set -eu
d="$HOME/coo-verification/runs/CombatDisarm20261216"
bash "$d/check.sh" "$1" "$(cat "$d/$2")" >"$d/$1-summary" 2>&1 || :
if [ -e "$d/$1.xml" ];then python3 "$d/summary.py" "$d/$1.xml" |head -20;else rg 'error CS|Error compiling' "$d/$1.log"|head -6|cut -c1-226;fi
