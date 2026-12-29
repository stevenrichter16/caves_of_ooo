set -eu
grep -q 'COO_BUILD_RESULT: Succeeded errors=0' setup-build.log
cmp clone-before-setup-build.asset "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset"
cmp PlayHarnessKeyDriver.cs unaltered-driver.txt
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 recheck.py
python3 -u sound.py > supply-rod.log 2>&1 || { tail -10 supply-rod.log|cut -c1-233;exit 1; }
tail -11 supply-rod.log|cut -c1-151
