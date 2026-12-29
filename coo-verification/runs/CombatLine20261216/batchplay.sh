set -eu
d=$(dirname "$0")
python3 "$d/recheck.py"
for k in "$@";do
   python3 "$d/sightproof.py" live- "$k" > "$d/$k.log" 2>&1 || { tail -9 "$d/$k.log"|cut -c1-173;continue; }
   tail -1 "$d/$k.log"|cut -c1-131
done
python3 "$d/traveler.py" > "$d/compat.log" 2>&1 || { tail -6 "$d/compat.log"|cut -c1-170;exit 1; }
cat "$d/compat.log" |tail -1;python3 "$d/recheck.py"
