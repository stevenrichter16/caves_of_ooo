set -eu
d=$(cd "$(dirname "$0")" && pwd)
for i in {1..275};do
 if test -e "$d/play.log" && ! pgrep -f "^.*Python.*$d/verify.py$" >/dev/null && test -d "$d/satchel-restored";then break;fi
 if test -e "$d/play.log" && grep -q 'Traceback' "$d/play.log" && ! pgrep -f "^.*Python.*$d/verify.py$" >/dev/null;then break;fi
 sleep 1
done
test -e "$d/play.log"
python3 "$d/two-pads.py" >"$d/twopads.log" 2>&1 || { tail -10 "$d/twopads.log"|cut -c1-156;exit 1; }
rg '^(before |choice|after |return )' "$d/twopads.log"|cut -c1-171
python3 "$d/recheck.py"
