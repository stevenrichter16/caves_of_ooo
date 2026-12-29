#!/bin/bash
set -eu
cd "$(dirname "$0")"
for i in {1..180}; do 
 if test -s combined.xml && ! grep -q 'test-run .*result="Passed"' combined.xml ; then echo "See combined.xml"; exit 1; fi
 if test -e combined-build.log && grep -q 'COO_BUILD_RESULT: Succeeded' combined-build.log && test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" && test ! -e "$HOME/coo-verification/clone4/Assets/Scripts/BuildOnly" ;then break;fi
 sleep 1
done
bash combined.sh bleed hit witness > matched.log 2>&1 || { tail -10 matched.log|cut -c1-198;exit 1; }
tail -9 matched.log|cut -c1-165
python3 traveler.py > compat.log 2>&1 || { tail -6 compat.log |cut -c1-151;exit 2; }
tail -1 compat.log;python3 recheck.py
