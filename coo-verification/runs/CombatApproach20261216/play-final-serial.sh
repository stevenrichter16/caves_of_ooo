set -euo pipefail
cd "$HOME/coo-verification/runs/CombatApproach20261216"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
rg -q 'COO_BUILD_RESULT:.*Succeeded' verified-build.log
run() {
  local f="$1";shift
  date;echo "$f"
  python3 -u "$@" > "$f.log" 2>&1 || { tail -14 "$f.log";return 1; }
  tail -2 "$f.log" |cut -c1-145
}
sed "s/n.archive(j,'yard-save')/n.archive(j,'reader-save')/" yard.py > card.py
run grant-results grant.py drop immediate
run card-results -c "import card; card.study('final-card')"
run final-yard yard.py final-cancel:no final-yes:yes final-controller:pad final-replaced:stale final-open:empty final-covered:hidden
run final-snake hidden_trial.py final-snake-hidden final-snake-seen
run final-comparison compare-approach.py final-cancel final-yes final-snake-hidden final-snake-seen final-replaced final-covered final-open
run traveler-results traveler-final.py
