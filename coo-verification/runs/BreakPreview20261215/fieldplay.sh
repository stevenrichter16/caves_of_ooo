set -eu
cd "$(dirname "$0")"
for f in devices pickup reverse; do
 python3 -u "$f.py" >"$f.log" 2>&1 || { tail -7 "$f.log"|cut -c1-202; exit 1; }
 echo "$f passed"
done
bash playchecks.sh save trip
python3 recheck.py
