set -eu
d="$(dirname "$0")"
cd "$d"
for spec in "$@";do
 w="${spec%%:*}"
 python3 interrupt.py "$spec" >"$w.log" 2>&1 || { tail -6 "$w.log"|cut -c1-305;exit 1; }
 echo "$w"
 if [ -f "$w/hook.txt" ];then cat "$w/hook.txt";fi
 if [ -f "$w/result.order" ];then cat "$w/result.order";else cat "$w/match.txt";fi
done
