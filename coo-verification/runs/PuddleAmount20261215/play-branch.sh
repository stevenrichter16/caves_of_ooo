set -eu
for i in $(seq 1 160);do
  if grep -q 'COO_BUILD_RESULT: Succeeded' run-final;then break;fi
  sleep 1
done
grep -q 'COO_BUILD_RESULT: Succeeded' run-final
python3 -u verifyrope.py check before-beside paired-one unpaired-three pack ledge up > check.log 2>&1 || { tail -9 check.log|cut -c1-175;exit 1; }
python3 -u last-copy.py >last-copy.log 2>&1
tail -2 check.log;cat last-copy.log
