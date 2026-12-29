set -euo pipefail
cd "$(dirname "$0")"
for i in {1..230};do
 if grep -q 'COO_BUILD_RESULT: Succeeded' sight-build.log 2>/dev/null && ! test -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 if grep -q 'error CS' sight-build.log 2>/dev/null;then exit 1;fi
 sleep 1
done
grep 'COO_BUILD_RESULT: Succeeded' sight-build.log
for role in clear thaw center field gate diag pillar corner next walk;do
 python3 attempt.py live-$role "$role" > live-$role.log 2>&1||{ tail -6 live-$role.log|cut -c1-190;exit 1; }
 grep -E '^cast|^further' live-$role.log|cut -c1-160
 if test "$role" = walk || test "$role" = next || test "$role" = corner || test "$role" = pillar; then continue;fi
 if ! python3 live-again.py "$role" > live-again-$role.log 2>&1;then echo "Check $role";tail -5 live-again-$role.log|cut -c1-146;else echo "$role PASS";fi
done
python3 still.py live-still > live-still.log 2>&1
python3 live-traveler.py > live-traveler.log 2>&1 || { tail -4 live-traveler.log|cut -c1-170;exit 1; }
tail -1 live-traveler.log|cut -c1-174
python3 recheck.py
