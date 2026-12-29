set -eu
cd "$(dirname "$0")"
for i in {1..145};do
 if grep -q 'COO_BUILD_RESULT: Succeeded' proof-build.log 2>/dev/null && ! test -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 if grep -q 'error CS' proof-build.log 2>/dev/null;then exit 1;fi
 sleep 1
done
grep 'COO_BUILD_RESULT: Succeeded' proof-build.log
for role in field center gate clear pillar diag corner walk thaw next;do
 python3 attempt.py after-$role "$role" > after-$role.log 2>&1||{ tail -6 after-$role.log|cut -c1-190;exit 1; }
 grep -E '^cast|^further' after-$role.log|cut -c1-184
done
