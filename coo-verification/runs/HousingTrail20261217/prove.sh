set -eu
cd "$HOME/coo-verification/runs/HousingTrail20261217"
for i in {1..100};do
 if test -s focus.log && grep -q 'COO_BUILD_RESULT: Succeeded' final-build.log; then
  python3 -B -u live-traveler.py > live-confirm.txt 2>&1
  cat live-confirm.txt
  python3 -B -u reverse.py > reverse.txt 2>&1
  exit 0
 fi
 sleep 1
done
exit 3
