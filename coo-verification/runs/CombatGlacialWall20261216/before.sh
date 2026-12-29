set -eu
cd "$(dirname "$0")"
for i in {1..55};do
 if grep -q 'COO_BUILD_RESULT: Succeeded' before-build.log && ! test -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 if grep -q 'error CS' before-build.log;then exit 1;fi
 sleep 1
done
grep 'COO_BUILD_RESULT: Succeeded' before-build.log
for role in field center gate clear pillar diag walk thaw;do
 python3 attempt.py before-$role "$role" > before-$role.log 2>&1||{ tail -5 before-$role.log|cut -c1-190;exit 1; }
 grep -E '^cast|^further' before-$role.log|cut -c1-213
done
