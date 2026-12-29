set -eu
for n in {1..150};do
 if test -s focusmarked.log;then
  grep -q 'COO_BUILD_RESULT: Succeeded' marked-build.log
  python3 -Bu lastplay.py >final-play.txt 2>&1 || { tail -7 final-play.txt|cut -c1-151;exit 1; }
  python3 -Bu after.py >safe.txt
  head -c 148 safe.txt
  exit 0
 fi
 if grep -q 'error CS' marked-build.log;then grep 'error CS' marked-build.log|head -3|cut -c1-154;exit 2;fi
 sleep 1
done
exit 1
