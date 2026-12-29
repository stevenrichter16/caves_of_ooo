set -eu
cd "$(dirname "$0")"
part="$1"
for i in {1..190};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$part-run.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$part-run.log"
function trial_entry(){
 local step="$1" w="$2";shift 2
 python3 pact.py "$step" "$w" "$@" >"$w.log" 2>&1 && tail -1 "$w.log"|cut -c1-132 || { echo "INSPECT $w";tail -4 "$w.log" |cut -c1-152; }
}
trial_entry accept "$part-started"
trial_entry inspect "$part-legacy" old-working
if [ -d "$part-started-working" ];then
 trial_entry act "$part-swear" "$part-started-working" normal
 trial_entry act "$part-decline" "$part-started-working" veto
fi
if [ -d "$part-swear-oath" ];then trial_entry report "$part-reward" "$part-swear-oath";fi
trial_entry inspect "$part-existing" old-return
sed "s/live-traveler/$part-traveler/g" live-traveler.py >"$part-traveler.py"
python3 "$part-traveler.py" >"$part-traveler.log" 2>&1
tail -1 "$part-traveler.log";python3 recheck.py
