set -eu
cd "$HOME/coo-verification/runs/HousingWorkroom20261217"
for n in {1..220};do
 if test -s namescheck.log;then
  grep -q 'COO_BUILD_RESULT: Succeeded' receipts-build.log
  python3 -Bu finishplay.py > receipt-play.txt 2>&1 || { tail -8 receipt-play.txt|cut -c1-176;exit 1; }
  sed 's/after-traveler/last-traveler/g' after.py > safecheck.py
  python3 -Bu safecheck.py > lastsafe.txt
  head -c 158 lastsafe.txt;exit 0
 fi
 sleep 2
done
exit 1
