set -eu
cd "$HOME/coo-verification/runs/HousingVisits20261217"
for i in {1..215};do
 if test -s focus2.log && grep -q 'COO_BUILD_RESULT: Succeeded' labeled-build.log; then
  python3 -B -u finalvisit.py > finalvisit.txt 2>&1
  python3 -B -u live-traveler.py > live-confirm.txt 2>&1
  cat live-confirm.txt
  exit 0
 fi
 sleep 1
done
exit 3
