set -eu
for i in {1..80};do
 if test -e focus.log && grep -q 'COO_BUILD_RESULT: Succeeded' final-build.log;then
  python3 -B -u -c "from travel import *;trip('walk')" >walk.txt 2>&1
  tail -6 walk.txt
  exit 0
 fi
 sleep 1
done
exit 1
