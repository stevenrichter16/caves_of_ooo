set -eu
d=$(dirname "$0")
for a in "$@";do
 j=${a%%:*}
 p=${a#*:}
 l="$d/$j-$p.log"
 python3 "$d/proofs.py" "$j" "$p" >"$l" 2>&1 || { tail -10 "$l" |cut -c1-500;exit 1; }
 tail -1 "$l"|cut -c1-430
 python3 "$d/recheck.py"
done
