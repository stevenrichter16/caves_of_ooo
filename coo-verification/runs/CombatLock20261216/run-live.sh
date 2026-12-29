set -eu
r=$(dirname "$0")
tag=$1;shift
for i in $(seq 1 300);do
 if test -f "$r/$tag.xml" && rg -q '<test-run .*failed="[1-9]' "$r/$tag.xml";then python3 "$r/out.py" "$tag";exit 1;fi
 if test -e "$r/$tag-build.log" && rg -q 'COO_BUILD_RESULT: Succeeded' "$r/$tag-build.log" && test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile";then break;fi
 sleep 1
done
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
rg -q 'COO_BUILD_RESULT: Succeeded' "$r/$tag-build.log"
for i in "$@";do
 k=${i%%:*}
 echo "$k"
 if [ "$k" = "traveler" ];then script=traveler.py;else script=clockplay.py;fi
 python3 "$r/$script" "$i" > "$r/$k.log" 2>&1 || { echo "bad $i";tail -6 "$r/$k.log"|cut -c1-190;exit 1; }
done
python3 "$r/recheck.py"
