set -eu
cd "$(dirname "$0")"
for i in {1..72};do if rg -q 'COO_BUILD_RESULT: Succeeded' "before-build.log" && test ! -f "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi;sleep 2;done
rg 'COO_BUILD_RESULT: Succeeded' before-build.log
python3 divider.py old sealed open gap > old-wall.log 2>&1 || { tail -7 old-wall.log|cut -c1-164;exit 1; }
cat old-{sealed,open,gap}/ceiling.txt
