set -eu
d=$(dirname "$0")
python3 "$d/recheck.py"
for key in hidden seen source both;do
 date;python3 "$d/yards.py" "$key" fixed >"$d/live-$key.log" 2>&1 || tail -4 "$d/live-$key.log"|cut -c1-195
 python3 "$d/recheck.py"
done
python3 "$d/traveler.py" >"$d/isolated.log" 2>&1;tail -1 "$d/isolated.log";python3 "$d/recheck.py";date
