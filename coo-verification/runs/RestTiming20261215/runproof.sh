set -eu
d="$1";tag="$2"
for i in {1..190};do
 if test -s "$d/$tag-brief" && test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";then break;fi
 sleep 1
done
head -4 "$d/$tag-brief"|cut -c1-161
test -f "$d/baseline-cancel"/*/Quick.json
grep -q "'failed': '0'" "$d/$tag-brief"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$d/build.sh" "$tag"
cd "$d";python3 -u restplay.py > restplay.log 2>&1 || { tail -8 restplay.log|cut -c1-189;exit 1; }
bash playchecks.sh save timed
python3 recheck.py
