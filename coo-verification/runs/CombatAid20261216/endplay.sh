set -eu
d=$(dirname "$0")
python3 "$d/recheck.py"
bash "$d/plays.sh" proof sill pack tonic fish
python3 "$d/custody.py" proof > "$d/custody.log" || tail -2 "$d/custody.log"
python3 "$d/traveler.py" > "$d/travel.log" 2>&1 || { tail -6 "$d/travel.log"|cut -c1-170;exit 1; }
tail -1 "$d/travel.log"|cut -c1-160
python3 "$d/mouse.py" pointer sill > "$d/pointer.log" 2>&1 || tail -6 "$d/pointer.log"|cut -c1-160
python3 "$d/gear.py" timings > "$d/timings.log" 2>&1 || tail -6 "$d/timings.log"|cut -c1-158
python3 "$d/recheck.py"
