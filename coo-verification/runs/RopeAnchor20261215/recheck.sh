set -eu
for i in $(seq 1 650);do
  if grep -q 'COO_BUILD_RESULT: Succeeded' run-crossing;then break;fi
  sleep 1
done
grep -q 'COO_BUILD_RESULT: Succeeded' run-crossing
python3 -u verifyrope.py verified ledge up pack before-beside paired-one unpaired-three > crossing-play.log 2>&1 || { tail -9 crossing-play.log|cut -c1-173;exit 1; }
python3 -u last-copy.py >last-copy.log 2>&1
tail -2 crossing-play.log;cat last-copy.log
