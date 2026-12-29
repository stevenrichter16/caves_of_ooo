set -eu
cd "$HOME/coo-verification/runs/HousingPlan20261217"
for i in {1..299};do
 if test -f focus2.log && grep -q 'COO_BUILD_RESULT: Succeeded' checked-build.log;then
  python3 -Bu after.py >safe.txt 2>&1
  cat safe.txt
  python3 -Bu package.py final >purchase.txt 2>&1
  tail -3 purchase.txt
  exit 0
 fi
 sleep 1
done
exit 3
