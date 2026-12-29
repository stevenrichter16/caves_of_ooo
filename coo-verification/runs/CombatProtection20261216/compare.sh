set -eu
d="$(dirname "$0")"
cd "$d"
for a in "$@"; do
 w="${a%%:*}"
 python3 cover.py ${a//:/ } >"$w.log" 2>&1 || { tail -7 "$w.log"|cut -c1-280;exit 1; }
 echo "$w"
 if test -f "$w/hits.txt";then cat "$w/hits.txt"|cut -c1-95;tail -8 "$w/report.labels.txt"|head -4;fi
done
