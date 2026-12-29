set -eu
cd "$(dirname "$0")"
python3 recheck.py
for s in operation post; do
 python3 -u "$s.py" >"$s.log" 2>&1 || { tail -6 "$s.log"|cut -c1-193;exit 1; }
 echo "passed $s"
done
bash playchecks.sh save traveler
python3 recheck.py
