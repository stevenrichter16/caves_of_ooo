set -eu
cd "$HOME/coo-verification/runs/HousingTrail20261217"
for i in {1..350};do
 if test -s focus2.log && grep -q 'COO_BUILD_RESULT: Succeeded' verified-build.log;then
  python3 -B -u after.py > safe.txt 2>&1
  cat safe.txt
  python3 -B -u reviewed.py > reviewed.txt 2>&1
  tail -4 reviewed.txt
  exit 0
 fi
 sleep 1
done
exit 3
