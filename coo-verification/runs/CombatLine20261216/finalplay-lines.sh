set -eu
d=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
for k in "$@";do
  python3 "$d/sightproof.py" proof- "$k" > "$d/proof-$k.log" 2>&1 || { tail -7 "$d/proof-$k.log"|cut -c1-199;continue; }
  echo "played $k"
done
python3 "$d/recheck-traveler.py" > "$d/release-compat.log" 2>&1 || { tail -7 "$d/release-compat.log"|cut -c1-190;exit 2; }
tail -1 "$d/release-compat.log"
python3 "$d/recheck.py"
