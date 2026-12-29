set -eu
cd "$HOME/coo-verification/runs/HousingTrail20261217"
for i in {1..350};do
 if test -s focus3.log && grep -q 'COO_BUILD_RESULT: Succeeded' guard-build.log;then
  python3 -B -u guardcopy.py > final-safe.txt 2>&1
  cat final-safe.txt
  python3 -B -u guardplay.py > guardplay.txt 2>&1
  tail -4 guardplay.txt
  exit 0
 fi
 sleep 1
done
exit 3
