set -eu
for i in {1..90};do
 if grep -q 'COO_BUILD_RESULT: Succeeded' release-build.log && ! test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";then break;fi
 sleep 2
done
grep 'COO_BUILD_RESULT: Succeeded' release-build.log |tail -1
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
grep -q 'COO_BUILD_RESULT: Succeeded' release-build.log
python3 -u shadeplay.py >shadeplay.log 2>&1
tail -6 shadeplay.log|cut -c1-180
python3 -u release-copy.py >release-copy.log 2>&1
tail -2 release-copy.log|cut -c1-170
