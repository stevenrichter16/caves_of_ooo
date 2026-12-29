set -eu
d=$(dirname "$0")
python3 "$d/chase.py" checked-beam reload >"$d/beam.log" 2>&1
python3 "$d/bystander.py" fixed lost-hidden regain-hidden regain-seen >"$d/fixed.log" 2>&1
python3 "$d/hear.py" checked-sound reload >"$d/checked-sound.log" 2>&1
python3 "$d/traveler.py" >"$d/isolated.log" 2>&1
python3 "$d/recheck.py"
