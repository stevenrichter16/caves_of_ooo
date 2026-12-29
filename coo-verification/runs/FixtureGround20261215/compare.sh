set -eu
cd "$(dirname "$0")"
for way in blaze coals;do
  python3 -u cookchoice.py "$1-$way" "$way" >"$1-$way.log" 2>&1||:
  tail -7 "$1-$way.log"|cut -c1-208
done
