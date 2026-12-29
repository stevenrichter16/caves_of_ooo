set -eu
r=$(dirname "$0")
for i in $(seq 1 200); do
 if test -e "$r/$1.xml" && rg -q '<test-run .*failed="[1-9]' "$r/$1.xml";then python3 "$r/out.py" "$1";exit 1;fi
 if test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" && test -e "$r/$1-build.log" && rg -q 'COO_BUILD_RESULT: Succeeded' "$r/$1-build.log";then break;fi
 sleep 1
done
bash "$r/real.sh" "$@"
