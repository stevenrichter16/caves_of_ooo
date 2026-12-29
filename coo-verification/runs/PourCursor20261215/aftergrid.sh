set -eu
d=$(cd "$(dirname "$0")" && pwd)
for i in {1..180};do if [ -d "$d/pool-check-return" ] && ! pgrep -f "^python.*$d/verify.py|^.*Python.*$d/verify.py$" >/dev/null;then break;fi;sleep 1;done
test -d "$d/pool-check-return"
python3 "$d/recovery.py" > "$d/healing.log" 2>&1 || tail -8 "$d/healing.log"|cut -c1-128
python3 "$d/padcase.py" > "$d/controls.log" 2>&1 || tail -8 "$d/controls.log"|cut -c1-128
python3 "$d/recheck.py"
