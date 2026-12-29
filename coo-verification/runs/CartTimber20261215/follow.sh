set -eu
cd "$(dirname "$0")"
tag=${1:-final}
for n in {1..250};do
 if test -s "$tag-brief" && grep -q "'failed': '[1-9]" "$tag-brief"; then head -4 "$tag-brief";exit 1;fi
 if test -f "$tag-build.log" && grep -q 'COO_BUILD_RESULT: Succeeded' "$tag-build.log" && ! test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" && ! test -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 sleep 1
done
grep -q 'COO_BUILD_RESULT: Succeeded' "$tag-build.log"
test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs"
python3 -u salvage.py > salvage.log 2>&1 || { tail -8 salvage.log|cut -c1-261;exit 1; }
bash playchecks.sh save cart
python3 recheck.py
