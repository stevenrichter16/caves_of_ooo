set -eu
cd "$(dirname "$0")"
for i in {1..240};do
 if grep -q 'COO_BUILD_RESULT: Succeeded' final-build.log 2>/dev/null && ! test -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 if grep -q 'error CS' final-build.log 2>/dev/null;then exit 1;fi
 sleep 1
done
grep 'COO_BUILD_RESULT: Succeeded' final-build.log
for role in throw leaf reload wait cover both;do
 if ! python3 trial.py "$role" > new-$role.log 2>&1;then tail -5 new-$role.log|cut -c1-149;else echo "$role OK";fi
done
python3 live-traveler.py > traveler.log 2>&1 || { tail -4 traveler.log|cut -c1-125;exit 1; }
tail -1 traveler.log|cut -c1-163
python3 recheck.py
