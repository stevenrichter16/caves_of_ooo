set -eu
for i in {1..90};do if test -e verified.log;then break;fi;sleep 1;done
test -e verified.log;grep 'COO_BUILD_RESULT: Succeeded' restored-build.log|tail -1
python3 -u press.py new-press >new-press.log 2>&1
grep -q 'LampOil' new-press.log || { tail -4 new-press.log|cut -c1-225;exit 1; }
python3 -u follow.py lamp-return new-press-paid >lamp-check.log 2>&1 || { tail -7 lamp-check.log|cut -c1-228;exit 1; }
tail -4 lamp-check.log|cut -c1-256
