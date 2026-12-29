set -eu
m=$HOME/coo-verification/runs/HousingWorkroom20261217
for n in {1..210};do
 if test -s "$m/focusmarked.xml" && test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"; then
  if test -s "$m/safe.txt"; then
    python3 "$m/lookxml.py" focusmarked | head -4
    bash "$m/mirror.sh" "$m"
    bash "$m/build.sh" receipts
    bash "$m/suite.sh" namescheck
    exit 0
  fi
 fi
 sleep 2
done
exit 1
