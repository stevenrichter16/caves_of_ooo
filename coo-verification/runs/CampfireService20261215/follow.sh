set -eu
cd "$(dirname "$0")"
for n in {1..180};do
 if test -f final-build.log && grep -q 'COO_BUILD_RESULT: Succeeded' final-build.log && ! test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" && ! test -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 sleep 1
done
grep -q 'COO_BUILD_RESULT: Succeeded' final-build.log
test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs"
python3 -u service.py > service.log 2>&1 || { tail -7 service.log|cut -c1-272;exit 1; }
bash playchecks.sh save legacy
python3 recheck.py
